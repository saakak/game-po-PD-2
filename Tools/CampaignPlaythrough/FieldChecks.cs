#nullable disable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LabyrinthOfAncients;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

internal delegate object InvokeGame(string method,params object[] args);
internal sealed partial class FieldChecks(MainWindow w,InvokeGame call,Func<string,object> get,
    Action<string> pick,Action<string> go,Action back,Action<Key> key,Action<int> tick,Action<string> capture,
    Action<bool,string> check,Func<Chronicle> hero,Func<CaveEncounter> fight,Action reload)
{
    private StackPanel Options=>(StackPanel)w.FindName("Options");
    private void Pick(string text){pick(text);tick(2);}
    private void Test(bool ok,string caption)=>check(ok,caption);
    private void Go(string text)=>go(text);
    private void Back()=>back();
    private void KeyPress(Key input){key(input);tick(2);}
    private void Shot(string name){tick(4);capture(name);}
    private Chronicle State=>hero();
    private CaveEncounter Combat=>fight();
    private void Exit(){KeyPress(Key.Escape);Pick("Сохранить и выйти");}
    private void Reload(){reload();tick(2);}
    private void New(string name,int cap=40)
    {
        call("Campaign_Click",null,new RoutedEventArgs());
        w.UpdateLayout();
        var slider=Options.Children.OfType<DockPanel>().SelectMany(d=>d.Children.OfType<Slider>()).Single();
        Test(slider.Minimum==30 && slider.Maximum==50 && slider.Value==40,"new cap defaults to 40");
        slider.Value=cap;
        if(name=="Друид")Shot("homestead-heroes");
        Pick(name);
        Test(State.Name==name && State.Cap==cap && State.Region=="Дом" && State.Level==1,"new "+name+" cap "+cap);
    }
    private void Walk(int x,int y)
    {
        var nav=(WorldNavigation)get("navigation");
        call("Walk",x,y,null);
        int limit=1200;
        while(((Queue<Point>)get("route")).Count>0 && limit-->0)
        {
            tick(1);
            if(!nav.CanStand(State,new Point(State.X,State.Y)) || State.Name=="Друид" && !nav.CanStand(State,(Point)get("bearPosition")))
                throw new Exception("Path crossed a solid");
        }
        Test((new Point(State.X,State.Y)-new Point(x,y)).Length<.01,$"walk {x}, {y}");
        tick(10);
    }

    private void Teach()
    {
        Go("Наставница Эйра");
        Pick(State.Name switch {"Мечник"=>"Поднять щит", "Друид"=>"свистом",_=>"в четырёх"});
        Test(State.Has("awake"),"trained "+State.Technique);
        Back();
    }

    private void CollectCarefully()
    {
        Pick("Бережный сбор");Shot("harvest");
        var field=Options.Children.OfType<System.Windows.Controls.Primitives.UniformGrid>().Single();
        bool Ripe(Button b)=>System.Windows.Automation.AutomationProperties.GetName(b).Contains("звездой");
        var branches=field.Children.OfType<Button>().ToArray();
        branches.First(b=>!Ripe(b)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        foreach(var b in branches.Where(Ripe).Take(3))
        {
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));tick(2);
            Test(!b.IsEnabled,"no second pick");
        }
        Pick("Сложить урожай");
    }

    private void Homes()
    {
        New("Друид",50);
        Guid bear=State.BearId;
        Go("Угол героя");Pick("Покормить Мороша");
        Go("Грядка Друида");Pick("Посадить");Pick("Полить");Pick("Удобрить");Back();
        Reload();
        Test(State.BearId==bear && State.Cap==50 && State.GardenStage==2 && !State.Ripe,"watered crop + ID after restart");
        Go("Постель");Pick("Спать до");
        Walk(10,8);Shot("homestead-room");
        Go("Грядка Друида");Shot("homestead-garden");Pick("Собрать");Pick("Угостить   ·   Звездолист");Pick("Настой звездолиста");
        Reload();
        Test(State.BearId==bear && State.BearGrowth==1 && State.Get("Настой звездолиста")==1 &&
            State.Get("Звездолист")==2 && !State.Sprouting,"harvest to companion and tea");
        Go("Выйти на улицу");Teach();Go("Засов заставы");Pick("Поднять засов");
        Go("Куст у заставы");Shot("homestead-harvest");Pick("Собрать ягоды");Reload();
        Test(State.Picked(Trail.Shrubs[0]),"harvest persists");
        Go("Личный дом");Go("Грядка Друида");Pick("Посадить");Pick("Полить");Back();
        Go("Постель");Pick("Спать до");Go("Грядка Друида");int berries=State.Get("Ягоды");
        Pick("Бережный сбор");Pick("Вернуться без сбора");
        Test(State.Ripe && State.Get("Ягоды")==berries,"harvest cancelled");
        CollectCarefully();
        Test(!State.Ripe && State.Get("Ягоды")==berries+3,"garden manual bonus");
        Back();Go("Выйти на улицу");Go("Куст у заставы");berries=State.Get("Ягоды");
        CollectCarefully();Reload();Test(State.Picked(Trail.Shrubs[0]) &&
            State.Get("Ягоды")==berries+State.GatheringYield+1,"wild manual harvest once");
        Go("Куст у заставы");Test(!Option("Бережный сбор"),"same day garden locked");Back();
        Exit();

        New("Крюкарь",30);
        Go("Выйти на улицу");Teach();
        Go("Кузница Торна");Pick("Стать учеником");Pick("Разогреть");Pick("Придать форму");Pick("Закалить");Back();
        Go("Засов заставы");Pick("Поднять засов");
        Go("Тарва · Лавка");Pick("Сырьё и еда");
        Pick("Медный лом");Pick("Купить ×2");Pick("Янтарь");Pick("Купить ×1");Back();
        Go("Личный дом");Go("Угол героя");Pick("Мишени");Pick("Мишень 1");
        Test(!State.Has("hook.practice"),"wall at target 1");
        Shot("homestead-targets");Pick("Мишень 3");Test(!State.Has("hook.practice"),"target off axis");
        Pick("Мишень 2");Go("Угол героя");Pick("Усилить катушку");Go("Угол героя");Pick("Улучшить болты");
        Reload();
        Test(State.Cap==30 && State.BoltBonus==2 && State.HookReach==6,"bench upgrades after restart");
        Go("Выйти на улицу");Go("Утёс у пещеры");Pick("Натянуть переправу");Walk(70,20);
        Shot("homestead-rope");Reload();Walk(73,20);
        Test(State.Has("rope.bridge"),"rope persists across reload on water");Exit();
    }

    internal void Run(string mode)
    {
        switch(mode)
        {
            case "gear":GearSwap();break;
            case "isolation":ShowcaseIsolation();break;
            case "byways":BywayJourney();break;
            case "ascent":ClimbTower(true);break;
            case "pressure":ClimbTower(false);break;
            case "purse":CoinsAndContract();break;
            case "dusk":Dusk();break;
            case "lens":Lens();break;
            case "welcome":Welcome();break;
            case "squads":Squads();break;
            case "dungeons":Dungeons();break;
            case "walking":FreeWalking();break;
            case "smith":ForgeAndWear();break;
            case "trades":TarvaTrades();break;
            case "supplies":BenchSupplies();break;
            case "gate":EastGate();break;
            case "lake":LakeRun();break;
            case "drills":TrainingGames();break;
            case "patterns":Patterns();break;
            case "pace":Pace();break;
            case "skills":SkillActions();break;
            case "motion":Motion();break;
            case "salt":SaltShortfall();break;
            case "honours":Honours();break;
            case "masters":Masters();break;
            case "letters":Letters();break;
            case "homes":Homes();break;
            case "boards":Boards();break;
            case "roads":Roads();break;
            case "people":People();break;
            case "shifts":Shifts();break;
            case "quarters":Quarters();break;
            case "lights":Lights();break;
            case "patrol":Patrol();break;
            case "progress":Progress();break;
            default:throw new ArgumentOutOfRangeException(nameof(mode));
        }
    }
}
