#nullable disable
using System.Windows.Input;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

internal sealed partial class FieldChecks
{
    // Start from the selection window and earn admission. No prepared rank,
    // fabricated materials, money or extra profession points for this scenario.
    private void Apprentice()
    {
        New("Мечник");Go("Выйти на улицу");Teach();
        Go("Доска заказов");Pick("Принять заказ");
        Go("Засов заставы");Pick("Поднять засов");
        Go("Пещера звона");Pick("Войти в пещеру");
        var f=Combat;
        Tile(new(4,6));KeyPress(Key.Q);
        for(int i=0;i<50 && Combat!=null && !f.CanExit;i++)
        {
            var e=f.Won?f.Grid.Room.Exit:f.Enemy.Position;
            if(!f.Won && f.AttackProblem==null)Tile(e);
            else
            {
                var path=f.Grid.FindPath(f.Player.X,f.Player.Y,e.X,e.Y,Array.Empty<UnitBase>());
                Tile(path[Math.Min(2,path.Count-(f.Won?1:2))]);
            }
        }
        Test(f.Won && f.CanExit && !State.Has("watch.badge"),"cave to apprenticeship");
        KeyPress(Key.F);Go("Гильдия");Pick("Сдать жетон");Back();
        Go("Доска заказов");Pick("Принять заказ «Клинок");
        Go("Кузница Торна");Pick("Стать учеником");Pick("Разогреть");Pick("Придать форму");Pick("Закалить");
        Pick("Выковать клинок Леты");Pick("Техника");Pick("Точность");Back();
        Go("Архив Леты");Pick("Передать заказной");Back();
        Go("Гильдия");Pick("Подтвердить два заказа");Back();Reload();
        Test(State.Has("blade.paid") && State.Rank==2 && State.Smith && State.Investment==3,"D awarded, three points, master smiths unlocked");
    }

    private void Masters()
    {
        Apprentice();
        Go("Тарва · Лавка");
        int cash=State.Coins;
        Pick("Собрать сырьё по рецепту");Pick("Стёганка возчика");Shot("order-quilt");
        Test(State.Coins==cash && Option("Купить комплект"),"quote without purchase");
        Pick("Купить комплект");
        Test(State.Coins==cash-35 && State.Get("Полотно")==2 && State.Get("Кожа")==1 && !Option("Купить комплект"),"bought missing materials once");
        Pick("К прилавку Миры");Pick("Продать трофеи");Pick("Полотно");Pick("Продать ×1");Back();
        Go("Тарва · Лавка");Pick("Собрать сырьё");Pick("Стёганка возчика");
        Test(Option("Купить комплект   ·   10 м."),"one unit needed after resale");
        Pick("Купить комплект");Pick("К списку рецептов");Pick("Куртка лоцмана");Shot("order-sail");Back();
        Reload();
        Test(State.Get("Полотно")==2 && State.Get("Кожа")==1 && State.Coins==cash-43,"basket survives reload");
        Go("Кузница Торна");Pick("Открыть кузницу");Pick("Книга кузнеца");Pick("Броня");Pick("Стёганка возчика");Pick("Создать изделие");Back();
        KeyPress(Key.I);Pick("Надеть   ·   Стёганка");Back();
        var id=State.Bag.Single(x=>x.Worn).Id;
        int hp=State.BattleHealth;
        Walk(156,24);Shot("masters-arrive");
        Go("Ирден · Дом мастеров");Shot("masters-intro");
        cash=State.Coins;Pick("Клеймо кузнеца");Test(State.Coins==cash,"review free");Pick("Получить клеймо за");
        Test(State.Coins==cash-Artisan.Fee && !Option("Клеймо кузнеца"),"single stamp");
        Pick("Изучить   ·   Клёпка");Pick("Усилить подкладку");Pick("Стёганка возчика");Shot("masters-lining");
        Test(State.BattleHealth==hp+3 && !Option("Стёганка возчика"),"immediate lining bonus");
        Pick("Вернуться к Руте");
        for(int i=0;i<6;i++)
        {
            if(i>0)
            {
                Go("Тарва · Постоялый двор");Pick("Спать до");
                Go("Ирден · Дом мастеров");
            }
            int start=State.Minutes,points=State.CraftPoints;
            Pick("Практика у весов");Pick("Груз 1");Pick("Груз 2");
            Test(State.CraftPoints==points && State.Minutes==start,"free retry");
            Pick("Подсказка");if(i==0)Shot("masters-practice");
            var m=State.WorkMarks;
            var pair=(from a in Enumerable.Range(0,4) from b in Enumerable.Range(0,4)
                where a!=b && m[a]+m[b]==State.WorkGoal select (a,b)).First();
            Pick("Груз "+(pair.b+1));
            Test(State.Minutes==start+45 && State.CraftPoints==points+1 && !Option("Практика у весов"),"verified practice "+i);
            if(i==0)
            {
                tick(9);
                Test(Options.Children.OfType<System.Windows.Controls.Viewbox>().Any(),"balanced scales remain visible");
                Shot("masters-balanced");Pick("Изучить   ·   Высокая сталь");Shot("masters-trained");
            }
            Back();
            if(i==0)
            {
                Reload();Go("Ирден · Дом мастеров");
                Test(!Option("Практика у весов") && !Option("Клеймо кузнеца") && State.TemperLimit==11,"daily limit and licence after reload");Back();
            }
        }
        Test(State.Investment==9,"nine earned profession points");
        Go("Рунница Сена");Pick("Урок Сены");Pick("Попросить Сену");Pick("Завершить урок");
        Shot("masters-retrain");Test(Option("9 → 4"),"preview includes spent points");
        Pick("Подтвердить смену");Test(State.CraftPoints==4 && State.Runist && State.BattleHealth==hp+3,"switch without losing armour");
        Pick("Огранка");Pick("Начертание");Back();
        Go("Ирден · Дом мастеров");Pick("Изучить   ·   Вязь");Pick("Изучить   ·   Глубина");
        Pick("Вплести руну в броню");Pick("До эпического");Pick("Стёганка возчика");Shot("masters-combined");Pick("Вернуться   Esc");Reload();
        Test(State.BattleHealth==hp+5 && State.Bag.Single(x=>x.Id==id) is {Lining:1,Rune:1,Worn:true} &&
            State.Shards==1 && State.RuneGrade==4 && State.Get("Клёпка")==0,"two trades on one item, loaded");
        for(int i=0;i<4;i++)
        {
            if(State.HoursOpen==0 || i>0){Go("Тарва · Постоялый двор");Pick("Спать до");}
            Go("Тарва · Лавка");Pick("Собрать сырьё");Pick("Ветвь рассвета");
            if(State.MarketDay)
            {
                Shot("order-fair");cash=State.Coins;
                int cost=State.Offer(Chronicle.Goods.Single(g=>g.Name=="Звездолист"))*2;
                Pick("Купить комплект");
                Test(State.Coins==cash-cost && State.Get("Звездолист")==2 && State.Shards==1 &&
                    !Option("Купить комплект"),"fair sale leaves unavailable parts alone");
                Back();break;
            }
            Test(!Option("Купить комплект"),"no false bundle outside fair");Back();
        }
        Reload();Test(State.Get("Звездолист")==2,"fair purchase persisted");Exit();
    }
}
