#nullable disable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;

internal sealed partial class FieldChecks
{
    private void WaitForBoard(int ms)
    {
        var frame=new System.Windows.Threading.DispatcherFrame();
        var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};
        timer.Tick+=(_,_)=>{timer.Stop();frame.Continue=false;};
        timer.Start();
        System.Windows.Threading.Dispatcher.PushFrame(frame);
        tick(1);
    }

    private void SolveBench(bool herbs,string picture)
    {
        if(picture!=null)
        {
            var grid=Options.Children.OfType<UniformGrid>().Single();
            grid.Children.OfType<Button>().First(b=>b.IsEnabled).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Pick("Сбросить");
        }
        int clicks=0;
        while(Options.Children.OfType<UniformGrid>().Single().IsVisible && ++clicks<=18)
        {
            Pick("Подсказка");
            if(picture!=null && clicks==2)Shot(picture);
            var active=Options.Children.OfType<UniformGrid>().Single().Children.OfType<Button>().Single(b=>b.Content.ToString().Contains("➜"));
            Test(active.IsVisible && active.IsEnabled,"legal puzzle hint "+active.Content);
            active.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if(picture!=null && clicks==2)
            {
                var stage=(Image)Options.Children.OfType<Viewbox>().Single().Child;
                string Pixels()
                {
                    var image=(System.Windows.Media.Imaging.BitmapSource)stage.Source;
                    var pixels=new byte[image.PixelWidth*image.PixelHeight*4];
                    image.CopyPixels(pixels,image.PixelWidth*4,0);
                    return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(pixels));
                }
                var first=Pixels();
                // Simulate a delayed paint. Do not pump the dispatcher during
                // the stall. Remaining 55 ms steps use the game's update loop.
                System.Threading.Thread.Sleep(430);
                call("JourneyTick");
                Test(get("miniFrame")!=null,"delayed first frame still animates "+picture);
                tick(herbs?2:1);
                var moving=Pixels();
                capture(picture+"-moving");
                tick(8);
                var final=Pixels();
                Test(first!=moving && moving!=final && final!=first && get("miniFrame")==null,"moved and settled "+picture);
            }
            else tick(1);
        }
        Test(clicks is >0 and <=18 && Options.Children.OfType<Button>().Any(b=>b.IsVisible &&
            (((TextBlock)b.Content).Text.Contains("Завершить") || ((TextBlock)b.Content).Text.StartsWith("Сдать работу"))),
            (herbs?"flasks":"gears")+" solved in "+clicks);
        if(picture!=null){WaitForBoard(422);Shot(picture+"-done");}
    }

    // Start at level one. Only the shops, the road, contracts and lessons supply
    // this character. All six products must be usable in the same save.
    private void BenchSupplies()
    {
        Apprentice();
        Go("Тарва · Лавка");Pick("Урок   ·   Алхимик");SolveBench(true,null);
        Pick("Завершить урок");Pick("Подтвердить смену");Pick("Изучить   ·   Фильтрация");
        Pick("Ягодный тоник");Pick("Сделать без игры");Pick("Изучить   ·   Перегонка");
        Pick("Живица");Pick("К зарослям");Hike();Pick("Собрать ягоды");
        Test(State.Get("Ягоды")>=3,"follow recipe to a real shrub");
        Go("Личный дом");Go("Постель");Pick("Спать до");Go("Выйти на улицу");
        Test(State.MarketDay,"fair open after sleep");
        Go("Тарва · Лавка");Pick("Открыть   ·   Лаборатория");Pick("Живица");
        if(State.Get("Звездолист")==0)Pick("Докупить   ·   Звездолист");
        Pick("Сделать вручную");SolveBench(true,null);Pick("Завершить изделие");
        Pick("Изучить   ·   Перегонка");Pick("Янтарная фляга");
        int cash=State.Coins;
        int bill=(2-State.Get("Янтарь"))*State.Offer(Chronicle.Goods.Single(g=>g.Name=="Янтарь"));
        Shot("trade-supplies");Pick("Докупить   ·   Янтарь");
        Test(State.Get("Янтарь")==2 && State.Coins==cash-bill && !Option("Докупить   ·   Янтарь"),"fair price and exact shortage");
        Pick("За сырьём");Hike();Pick("Лавка Лиана");
        for(int i=State.Shards;i<2;i++)Pick("Кварц   ·");
        Back();Go("Тарва · Лавка");Pick("Открыть   ·   Лаборатория");Pick("Янтарная фляга");
        Pick("Сделать вручную");SolveBench(true,null);Pick("Завершить изделие");
        Test(State.Get(Chronicle.Flask)==1 && State.Shards==1,"flask made, one quartz saved");
        Back();Reload();
        Go("Тарва · Мастерская");Pick("Урок   ·   Механик");SolveBench(false,null);
        Pick("Завершить урок");Pick("Подтвердить смену");
        Pick("Полевой ремкомплект");Pick("Сделать без игры");
        Pick("Изучить   ·   Раскрой");Pick("Изучить   ·   Подгонка");Pick("Изучить   ·   Подгонка");
        Pick("Лёгкие стремена");Pick("За сырьём");Hike();Pick("Сырьё и еда");
        Pick("Медный лом   ·");Pick("Купить ×5");Pick("Кожа   ·");Pick("Купить ×2");Back();
        Go("Тарва · Мастерская");Pick("Открыть   ·   Верстак");Pick("Лёгкие стремена");
        Pick("Сделать вручную");SolveBench(false,null);Pick("Завершить изделие");
        Pick("Страховочная пружина");Pick("Сделать вручную");SolveBench(false,null);Pick("Завершить изделие");
        Test(Chronicle.BenchRecipes.All(recipe=>State.Get(recipe.Product)==1 && State.Has("bench.made."+recipe.Product)),
            "all six bench goods obtained naturally");
        Pick("Страховочная пружина");cash=State.Coins;Pick("Докупить   ·   Кварц");
        Test(State.Shards==1 && State.Coins==cash-Chronicle.ShardPrice,"usual Lian price");
        Back();Reload();KeyPress(Key.I);Pick("Выпить   ·   Живица");Pick("Установить   ·   Страховочная");Back();
        Go("Тарва · Мастерская");Pick("Лавка Лиана");Pick("Кольчуга дозора");Back();
        KeyPress(Key.I);Pick("Надеть   ·   Кольчуга");Back();
        Walk(78,25);Pin("crypt");int hp=State.BattleHealth;Pick("Пройти в коридор");Go("Войти в зал");
        Test(Combat.State.MaxHealth==hp+12 && !State.Has("ready."+Chronicle.Balm) &&
            State.Has("ready."+Chronicle.Spring),"prepared products live in dungeon");
        Reload();
        Test(Combat.State.MaxHealth==hp+12,"no repeat balm");
        for(int i=0;i<60 && Combat!=null && !Combat.Won;i++)FightTurn(Combat);
        Test(Combat?.Won==true,"cleared with workshop equipment");
        if(!Combat.CanExit)Tile(Combat.Grid.Room.Exit);
        KeyPress(Key.F);Go("Обратно к выходу");KeyPress(Key.I);
        Pick("Применить ремкомплект");Pick("Ягодный тоник");Back();Reload();
        Test(State.Bag.Single(g=>g.Worn).Durability==12 && State.Energy==State.MaxEnergy &&
            State.Get(Chronicle.RepairKit)==0 && State.Get(Chronicle.Tonic)==0 &&
            State.Get(Chronicle.Flask)==1 && State.Get(Chronicle.Stirrups)==1,"field repair, meal, permanent goods after reload");
        Exit();
    }

    private void TarvaTrades()
    {
        Apprentice();
        KeyPress(Key.I);Pick("Книга мастеров");Shot("trade-book");
        Pick("Алхимик   ·   Тарва");Hike();
        int cash=State.Coins;
        Pick("Урок   ·   Алхимик");SolveBench(true,"trade-flasks");Pick("Завершить урок");
        Shot("trade-confirm");Back();Reload();
        Test(State.Coins==cash && State.Smith && State.Has("alch.lesson"),"lesson and review free after reload");
        Go("Тарва · Лавка");Pick("Сменить профессию");Pick("Подтвердить смену");
        Test(State.Trade==Chronicle.Alchemist && State.CraftPoints==1 && State.Investment==1 &&
            State.Coins==cash-45 && State.Get("Ягоды")==3,"3 to 1, paid once and stocked");
        Shot("trade-alchemist");
        Pick("Изучить   ·   Фильтрация");Pick("Ягодный тоник");Pick("Сделать вручную");
        Pick("Назад без затрат");Test(State.Get("Ягоды")==3 && State.Get(Chronicle.Tonic)==0,"cancel costs nothing");
        Pick("Сделать вручную");SolveBench(true,null);Pick("Завершить изделие");
        Test(State.Get(Chronicle.Tonic)==1 && State.Get("Ягоды")==1 && State.Get("Вяленые груши")==1 && State.CraftPoints==1,
            "made tonic with saved pears");
        Pick("Изучить   ·   Перегонка");Pick("Смена у мастера");SolveBench(true,null);
        int start=State.Minutes;
        Pick("Сдать работу");Test(State.CraftPoints==1 && State.Minutes==start+45 && State.CompletedPractice,"one shift, 45 minutes");
        Back();Reload();KeyPress(Key.I);
        int energy=State.Energy;
        Pick("Ягодный тоник");Test(State.Energy==Math.Min(State.MaxEnergy,energy+30) && State.Get(Chronicle.Tonic)==0,"drink from inventory");
        Pick("Книга мастеров");Pick("Механик   ·   Тарва");Hike();
        Pick("Урок   ·   Механик");SolveBench(false,"trade-gears");Pick("Завершить урок");Pick("Подтвердить смену");
        Test(State.Trade==Chronicle.Mechanic && State.CraftPoints==1 && State.Get("Фильтрация")==0 &&
            State.Get("Перегонка")==0 && !Option("Смена у мастера") && State.Coins==cash-90,"new skill reset, daily shift shared");
        Pick("Полевой ремкомплект");Pick("Сделать вручную");SolveBench(false,null);Pick("Завершить изделие");
        Test(State.Get(Chronicle.RepairKit)==1 && State.Get("Полотно")==1 && State.CraftPoints==2,"repair kit assembled");
        Pick("Изучить   ·   Раскрой");Pick("Изучить   ·   Подгонка");Shot("trade-mechanic");Back();Reload();
        Test(State.Get("Подгонка")==1 && State.Trade==Chronicle.Mechanic,"mechanic after restart");
        Go("Кузница Торна");Pick("Вернуться к кузнечному");Pick("Подтвердить смену");Pick("Выковать •");Back();
        Test(State.Smith && State.Get("Раскрой")==0 && State.Get(Chronicle.RepairKit)==1,"old forge and stock retained");
        cash=State.Coins;
        if(State.HoursOpen==0){Go("Личный дом");Go("Постель");Pick("Спать до");Go("Выйти на улицу");}
        Go("Тарва · Лавка");Pick("Сменить профессию");Pick("Подтвердить смену");
        Test(State.Coins==cash && State.Get("Ягоды")==1 && State.Get(Chronicle.RepairKit)==1 &&
            State.Trade==Chronicle.Alchemist,"licence and starter ingredients once");
        Back();Exit();
    }
}
