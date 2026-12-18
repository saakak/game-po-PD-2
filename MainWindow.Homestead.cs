using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void GardenBed(string message="")
    {
        bool gift=story.StartGarden();
        Sheet("Грядка Друида");
        string state=story.GardenStage switch
        {
            0=>"Земля готова к посадке",
            1=>"Семена в земле. Нужен полив",
            2=>$"До урожая {Math.Max(0,story.Ripens-story.Minutes)} мин. игрового времени",
            _=>"Урожай созрел"
        };
        var scene=Art("garden/"+story.GardenStage,48,25,a=>a.GardenBox(story.GardenStage));
        var row=new DockPanel();
        row.Children.Add(BadgeImage(scene,116,true));
        row.Children.Add(Line(state+$"\nСемена ×{story.Get("Семена")}   ·   Перегной ×{story.Get("Перегной")}   ·   Звездолист ×{story.Get("Звездолист")}",16,"#B9E6B0",true));
        Options.Children.Add(Framed(row,"#152F32","#507562"));
        if(gift)Say("Эйра оставила два пакетика семян и горсть перегноя. Ещё припасы есть у Миры в Тарве.");
        if(message.Length>0)Say(message);
        void Update(bool ok,string result)
        {
            if(ok)gameAudio.PlayCue("heal");
            GardenBed(ok?result:"Сначала проверь состояние грядки.");
        }
        if(!story.Sprouting)
            Choice("Посадить звездолист   ·   1 пакетик семян",()=>Update(story.Sow(),"Теперь полей грядку."),story.Get("Семена")>0);
        else if(story.Ripe)
        {
            int amount=story.HarvestCount;
            Choice($"Собрать   ·   Звездолист ×{amount}, ягоды ×2 и новые семена",()=>Update(story.Harvest(),"Урожай в сумке. Приготовь настой или покорми Мороша."));
            Choice("Бережный сбор   ·   +1 мера ягод",()=>HarvestGame(()=>{
                bool ok=story.Harvest();
                if(ok)story.Add("Ягоды");
                Update(ok,$"Собрано вручную. Звездолист ×{amount}, ягоды ×3 и новые семена.");
            },()=>GardenBed()));
        }
        else
        {
            if(!story.Watered) Choice("Полить   ·   До сбора 3 игровых часа",()=>Update(story.Water(),"Можно уйти по делам или поспать до утра. Время в меню стоит."));
            if(!story.Has("garden.rich"))
                Choice("Удобрить   ·   1 перегной   ·   Звездолист ×2 → ×4",()=>Update(story.Fertilise(),"Листья набирают силу."),story.Get("Перегной")>0);
            else Say("Перегной внесён. Урожай будет вдвое больше.");
            if(story.Watered)Choice("К постели   ·   Можно выспаться до утра",()=>Approach("sleep"));
        }
        if(story.Has("cub.fed"))
        {
            Section("Угощение для Мороша");
            Say($"Морош   ·   Здоровье {story.BearHp}/{story.BearMax}   ·   Бонусы роста от корма {story.Get("fed.count")}/3. За первую порцию в день +10 здоровья. В бою Морош тоже растёт.");
            if(story.BearHp<=0)Say("Сначала дай Морошу отдохнуть. Сон восстановит силы.");
            else if(story.Get("fed.day")==story.Day)Say("Сегодня Морош уже получил лакомство.");
            else if(story.Get("fed.count")>=3 && story.BearHp>=story.BearMax)Say("Морош здоров и сыт.");
            else foreach(string food in new[]{"Звездолист","Спелые ягоды"})
                Choice($"Угостить   ·   {food} ×1   ·   В сумке {story.Get(food)}",()=>Update(story.FeedBear(food),"Морош слизнул всё до последней крошки."),story.Get(food)>0);
        }
        PrepareTea();
        Back();
    }

    private void PrepareTea()
    {
        if(story.Get("Ягоды")+story.Get("Звездолист")==0)return;
        Illustrated(Choice($"Настой звездолиста   ·   +{story.SnackStrength(32)} энергии\nЯгоды {story.Get("Ягоды")}/2   ·   Звездолист {story.Get("Звездолист")}/1",()=>{
            if(story.Infuse()){gameAudio.PlayCue("heal");FinishAction("Настой в сумке. Выпей его через I.");}
        },story.Get("Ягоды")>=2 && story.Get("Звездолист")>=1),HudArt.Potion);
    }

    private void AtWayside(Landmark p)
    {
        if(Trail.Anchors.Contains(p))
        {
            Say("На противоположной стороне видна вторая скоба. Между ними ровно шесть клеток. На верстаке дома можно усилить катушку.");
            if(story.HookReach==6)
                Choice("Натянуть переправу между утёсами",()=>{
                    if(!story.SetRope())return;
                    gameAudio.PlayCue("hook");
                    FinishAction("Новая переправа открыта навсегда   ·   +35 опыта");
                });
            else Choice("К верстаку в Велисе",()=>Approach("home"));
            Back();return;
        }
        if(story.Picked(p))Say("Здесь уже собирали ягоды. Куст снова даст плоды на следующий игровой день.");
        else
        {
            if(story.Name=="Друид")
            {
                string quality=story.Quality(p) switch {2=>"Редкий куст   ·   Спелые ягоды и звездолист",1=>"Спелый куст   ·   Есть сладкая ягода",_=>"Обычный куст   ·   Лесные ягоды"};
                Say($"Друид чувствует, что даст куст. {quality}. Сбор обычных ягод ×{story.GatheringYield}.");
            }
            else Say("Плоды прячутся под листьями. Загляни в сумку после сбора. Приготовить настой можно в своём углу дома.");
            void PickFruit(bool byHand)
            {
                int ripe=story.Get("Спелые ягоды"),herb=story.Get("Звездолист");
                if(!story.Gather(p)){FinishAction("Здесь уже собирали ягоды сегодня.");return;}
                if(byHand)story.Add("Ягоды");
                gameAudio.PlayCue("equip");
                int n=story.Get("Спелые ягоды")-ripe,leaves=story.Get("Звездолист")-herb;
                FinishAction($"Ягоды ×{story.GatheringYield+(byHand?1:0)}"+(n>0?$"   ·   Спелые ягоды ×{n}":"")+(leaves>0?$"   ·   Звездолист ×{leaves}":""));
            }
            Choice("Собрать ягоды",()=>PickFruit(false));
            Choice("Бережный сбор   ·   +1 мера ягод",()=>HarvestGame(()=>PickFruit(true),()=>Visit(p)));
        }
        Back();
    }

    private void HookWorkbench()
    {
        if(!story.HookBench)
        {
            Say("На верстаке записка от Эйры. «Трос держит только прямую линию. Попробуем у колодца».");
            return;
        }
        Say($"Крюк достаёт на {story.HookReach} клеток. Дополнительный урон болтов +{story.BoltBonus}. Точность тренируют по мишеням на стене.");
        Choice("Мишени   ·   Тренировка точности"+(story.Has("hook.practice")?"   ·   пройдена":"   ·   +20 опыта"),()=>TargetBoard());
        if(!story.Has("hook.practice")){Say("Чтобы начать улучшения, реши задачу с мишенями.");return;}
        Say($"На верстаке   ·   Железо {story.Get("Железо")}    ·    Медный лом {story.Get("Медный лом")}    ·    Янтарь {story.Get("Янтарь")}\nМатериалы есть у Миры в Тарве. Железо даёт Торн, медный лом можно найти в первой пещере.");
        if(!story.Has("hook.reel"))Choice("Усилить катушку   ·   1 железо, 2 лома\nДальность крюка 5 → 6. Откроется переправа у пещеры.",()=>{
            if(story.TuneHook(true)){gameAudio.PlayCue("hook");FinishAction("Катушка готова. Найди утёс у пещеры через J.");}
        },story.Get("Железо")>0 && story.Get("Медный лом")>=2);
        else Say("Катушка усилена. Скобы на обоих берегах Медного тракта выдержат натяжение.");
        if(!story.Has("hook.bolts"))Choice("Улучшить болты   ·   1 железо и 1 янтарь   ·   +2 к обычной атаке",()=>{
            if(story.TuneHook(false)){gameAudio.PlayCue("equip");FinishAction("Болты улучшены. Урон обычной атаки +2.");}
        },story.Get("Железо")>0 && story.Get("Янтарь")>0);
    }

    private void TargetBoard(string hint="")
    {
        Sheet("Мишени   ·   Прямое попадание","Нажми на мишень, которая попадёт на бирюзовый ромб. Трос тянет на одну клетку к тебе. Каменная стенка останавливает крюк.");
        var grid=new GridManager();
        GridPosition origin=new(1,2),spot=new(4,2);
        grid.Tiles[1,3].Type=TileType.Obstacle;
        GridPosition[] targets=[new(1,4),new(5,2),new(6,1)];
        var board=new UniformGrid{Rows=4,Columns=6,Width=336,Height=224,Margin=new Thickness(10)};
        for(int y=1;y<=4;y++)
        for(int x=1;x<=6;x++)
        {
            var tile=new GridPosition(x,y);
            int i=Array.IndexOf(targets,tile);
            bool wall=!grid.Tiles[x,y].IsWalkable;
            int kind=i>=0?4:tile==origin?1:wall?2:tile==spot?3:0;
            var graphic=new Grid();
            var badge=BadgeImage(Art("hook-target/"+kind,34,32,a=>a.TargetTile(kind)),48,true);
            badge.Margin=new Thickness(0);
            graphic.Children.Add(badge);
            if(i>=0)
            {
                var number=Line((i+1).ToString(),14,"#FFF9D1",true);
                number.HorizontalAlignment=HorizontalAlignment.Right;
                number.VerticalAlignment=VerticalAlignment.Top;
                number.Margin=new Thickness(0,0,3,0);
                graphic.Children.Add(number);
            }
            var cell=Framed(graphic,i>=0?"#673338":tile==spot?"#146762":wall?"#504965":tile==origin?"#314F78":"#111B2B","#625C66",1);
            cell.Margin=new Thickness(2);
            if(i>=0)
            {
                cell.Cursor=System.Windows.Input.Cursors.Hand;
                cell.MouseLeftButtonUp+=(_,e)=>{e.Handled=true;Try(tile); SaveJourney();};
            }
            board.Children.Add(cell);
        }
        Options.Children.Add(board);
        if(hint.Length>0)Say(hint);
        void Try(GridPosition target)
        {
            var landed=CaveEncounter.Pull(grid,origin,target,Array.Empty<UnitBase>());
            if(landed!=spot){gameAudio.PlayCue("page");TargetBoard(target.X==1?"Между тобой и мишенью перегородка. Попробуй другую.":"Зацеп не сработал. Ищи цель на одной линии с героем.");return;}
            bool first=story.HookLesson();
            gameAudio.PlayCue("hook");FinishAction(first?"Прямое попадание   ·   +20 опыта   ·   Верстак открыт":"Точное попадание. Мишень на метке.");
        }
        for(int i=0;i<targets.Length;i++){int index=i;Choice("Мишень "+(index+1),()=>Try(targets[index]));}
        Back();
    }
}
