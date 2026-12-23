#nullable disable
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using LabyrinthOfAncients;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;
class CampaignPlaythrough {
 internal static void Practice(string role,Action<System.Windows.Input.Key> key,Action<int> tick)
 {
    key(role=="Мечник"?System.Windows.Input.Key.D1:System.Windows.Input.Key.Q);
    tick(10);
    key(role switch {"Мечник"=>System.Windows.Input.Key.Q,"Друид"=>System.Windows.Input.Key.D1,_=>System.Windows.Input.Key.D3});
    tick(20);
 }
 [STAThread] static void Main(string[] args) {
 if(args.Length is not (2 or 3 or 5) || !File.Exists(Path.Combine(AppContext.BaseDirectory,"campaign-qa.flag")))
     throw new InvalidOperationException("Run the isolated playthrough with Tools/CampaignPlaythrough/Run.ps1.");
 var app=new App();app.InitializeComponent();
 // Keep QA windows outside the interactive desktop. A physical click or a
 // foreground hotkey must not also play the automated character.
 var w=new MainWindow{
     ShowActivated=false,ShowInTaskbar=false,IsHitTestVisible=false,
     WindowStartupLocation=WindowStartupLocation.Manual,
     Left=SystemParameters.VirtualScreenLeft-2400,Top=SystemParameters.VirtualScreenTop
 };
 // ShowActivated only applies to Show(). Field.Focus after a conversation
 // can otherwise activate an off-screen rehearsal and interrupt live play.
 w.PreviewGotKeyboardFocus+=(_,e)=>e.Handled=true;
 w.Show();w.UpdateLayout();
 if(args[1] is "clip" or "legends-clip" or "mentor-clip" or "descent-clip" or "mastery-clip" or "skills-clip" or "roads-clip" or "craft-clip" or "lake-clip" or "groups-clip" or "tower-clip")
 {
    try { GameplayClip.Record(w,args[0],args[2],args[1]); }
    catch(Exception ex) { Console.Error.WriteLine(ex);Environment.ExitCode=1; }
    finally { w.Close(); }
    return;
 }
 if(args[1]=="audio")
 {
    try { AudioChecks.Run(w,args[0]); }
    catch(Exception ex) { Console.Error.WriteLine(ex);Environment.ExitCode=1; }
    finally { w.Close(); }
    return;
 }
 if (args[1] is "showcase" or "showcase-trade")
 {
    try { ShowcasePlaythrough.Run(w,args[0],args[1]=="showcase-trade"); }
    catch(Exception ex) { Console.Error.WriteLine(ex);Environment.ExitCode=1; }
    finally { w.Close(); }
    return;
 }
 if (args[1]=="descent")
 {
    try { DescentPlaythrough.Run(w,args[0],args.Length>=3 ? int.Parse(args[2]) : -1,
        args.Length==5?args[3]:"Swordsman",args.Length==5?int.Parse(args[4]):1); }
    catch(Exception ex) { Console.Error.WriteLine(ex);Environment.ExitCode=1; }
    finally { w.Close(); }
    return;
 }
 bool realOpening=args[1]=="field" && args[2] is "firstSword" or "firstDruid" or "firstHook";
 var flags=BindingFlags.Instance|BindingFlags.NonPublic;
 // Scripted orders should arrive after the previous hit. Move the
 // presentation clock, then paint its settled HP before issuing the next
 // order. Input-spam tests deliberately bypass this time advance.
 object Call(string name,params object[] args)
 {
    if(!realOpening && (name=="SelectCell" || name=="JourneyKey" && args[0] is System.Windows.Input.Key.Q or System.Windows.Input.Key.E or System.Windows.Input.Key.T) &&
       Get("turnMotion") is TurnMotion m && !m.Owner.Won && m.Age<m.ReadyAt)
    {
        m.Started=System.Diagnostics.Stopwatch.GetTimestamp()-
            (long)(System.Diagnostics.Stopwatch.Frequency*((m.ReadyAt+1)/1000d));
        Call("PaintFightFrame",m.Owner);
    }
    return typeof(MainWindow).GetMethod(name,flags).Invoke(w,args);
 }
 object Get(string name)=>typeof(MainWindow).GetField(name,flags).GetValue(w);
 void Test(bool ok,string text){if(!ok)throw new Exception(text);Console.WriteLine(text);}
 void Pick(string text)
 {
    var options=(StackPanel)w.FindName("Options");
    var wheels=options.Children.OfType<System.Windows.Controls.Primitives.UniformGrid>()
        .Where(r=>Equals(r.Tag,"mechanism")).SelectMany(r=>r.Children.OfType<Button>());
    var button=options.Children.OfType<Button>().Concat(wheels)
        .FirstOrDefault(b=>b.Content is TextBlock label && label.Text.Contains(text))
        ?? BagActions.Select(options,text) ?? throw new Exception("Missing choice "+text);
    if(!button.IsEnabled)throw new Exception("disabled "+text);
    button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
 }
 
 
 void Key(System.Windows.Input.Key k)=>Call("JourneyKey",k);
 void Tick(int n=1){
    if(realOpening)
    {
        // Let normal WPF timers run. Never write previousTick, advance a turn
        // animation or call MoveWorld manually during a real-time playthrough.
        var frame=new System.Windows.Threading.DispatcherFrame();
        var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(55*n)};
        timer.Tick+=(_,_)=>{timer.Stop();frame.Continue=false;};
        timer.Start();
        System.Windows.Threading.Dispatcher.PushFrame(frame);
        w.UpdateLayout();
        return;
    }
    for(int i=0;i<n;i++){
      // Long QA campaigns sample the rural road at larger movement budgets.
      // Keep every collision sweep, waypoint and ordinary frame at either end.
      // The "trek" and "gallop" tests use the real WPF clock throughout.
      if(args[1]!="field" || args[2] is not ("trek" or "gallop"))
      {
          var h=Hero();
          if(h.Road is {} leg && !Dialog() && ((Queue<Point>)Get("route")).Count>0 &&
              h.X>leg.First+17 && h.X<leg.Last-17)
              Call("MoveWorld",new Vector(),1.45);
      }
      typeof(MainWindow).GetField("previousTick",flags).SetValue(w,System.Diagnostics.Stopwatch.GetTimestamp()-System.Diagnostics.Stopwatch.Frequency*55/1000);
      Call("JourneyTick");w.UpdateLayout();
    }
 }
 void Capture(string name){
   w.UpdateLayout();var g=(Grid)w.Content;var bmp=new RenderTargetBitmap((int)g.ActualWidth,(int)g.ActualHeight,96,96,PixelFormats.Pbgra32);
   bmp.Render(g);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));
   using var fs=File.Create(Path.Combine(args[0],name+".png"));enc.Save(fs);
 }
 bool Dialog()=>((Grid)w.FindName("Shade")).IsVisible;
 bool HasButton(string text)=>((StackPanel)w.FindName("Options")).Children.OfType<Button>().Any(b=>((TextBlock)b.Content).Text.Contains(text));
 void Go(string title){
    Key(System.Windows.Input.Key.J);
    if(args[1]=="campaign" && Hero().Name=="Мечник" && !Hero().Has("watch.paid") && title!="Выйти на улицу"){
       var first=((StackPanel)w.FindName("Options")).Children.OfType<Button>().First();
       string label=((TextBlock)first.Content).Text;
       Test(label.StartsWith(title) && label.EndsWith("Идти"),"journal leads to "+title);
    }
    if(!HasButton(title) && HasButton("Все маршруты"))Pick("Все маршруты");
    Pick(title);
    int limit=2000;
    while(Get("destination")!=null && limit-->0) Tick();
    Tick(2);
    if(limit<=0 || !Dialog() && title!="Выйти на улицу" && title!="Личный дом" && title!="Старый сундук" && title!="Войти в зал" && title!="Обратно к выходу") throw new Exception("Approach failed "+title+" "+((TextBlock)w.FindName("StatusLine")).Text);
 }
 void Back(){Pick("Вернуться");Tick();}
 Chronicle Hero()=>(Chronicle)Get("story");
 CaveEncounter Fight()=>(CaveEncounter)Get("fight");
 void Click(GridPosition at){ Call("SelectCell",Call("Arena",at));Tick(); }
 void Skill(){Key(System.Windows.Input.Key.Q);Tick();}
 void CheckEffect(string cue){
    var audio=(LabyrinthOfAncients.UI.GameAudio)Get("gameAudio");
    // Let the actual WinMM driver request the next buffers, including delayed contacts.
    var frame=new System.Windows.Threading.DispatcherFrame();
    var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(245)};
    timer.Tick+=(_,_)=>{timer.Stop();frame.Continue=false;};
    timer.Start();
    System.Windows.Threading.Dispatcher.PushFrame(frame);
    Test(audio.Heard(cue)>0,$"PCM {cue} ×{audio.Heard(cue)}");
    Capture("impact-"+cue);
 }
 void Reload(){
    var name=Hero().Name;
    Key(System.Windows.Input.Key.Escape);Pick("Сохранить и выйти");
    if((bool)Get("activeJourney") || File.ReadAllText((string)Call("Slot",name))!=(string)Get("lastSnapshot"))
       throw new Exception("Save not confirmed before resume · "+name);
    Call("ResumeCampaign_Click",null,new RoutedEventArgs());Pick(name);Tick(3);
 }
 if(args[1]=="field")
 {
    new FieldChecks(w,Call,Get,Pick,Go,Back,Key,Tick,Capture,Test,Hero,Fight,Reload).Run(args[2]);
    w.Close();return;
 }
 if(args[1] is "coast" or "coast-reload" or "coast-return")
 {
    var nav=(WorldNavigation)Get("navigation");
    foreach(string name in new[]{"Мечник","Друид","Крюкарь"})
    {
        bool fresh=args[1]=="coast";
        Call(fresh?"Campaign_Click":"ResumeCampaign_Click",null,new RoutedEventArgs());Pick(name);Tick(4);
        var h=Hero();
        void Route(int x,int y,string shot=null)
        {
            Call("Walk",x,y,null);
            int limit=1200;
            while(((Queue<Point>)Get("route")).Count>0 && limit-->0)
            {
                Tick();
                if(!nav.CanStand(h,new Point(h.X,h.Y)) || h.Name=="Друид" && !nav.CanStand(h,(Point)Get("bearPosition")))
                    throw new Exception("Offshore route crossed a solid");
            }
            Test((new Point(h.X,h.Y)-new Point(x,y)).Length<.01,$"{name} · arrived {x}/{y}");
            Tick(10);
            if(shot!=null && name=="Друид")Capture(shot);
        }
        void Leave() {Key(System.Windows.Input.Key.Escape);Pick("Сохранить и выйти");}
        void Inspect(string title){Go(title);Pick("Вернуться   Esc");Tick(2);}
        if(fresh)
        {
            Go("Выйти на улицу");
            Go("Засов заставы");Pick("Поднять засов");Tick();
            Inspect("Причал Таль");
            Test(!h.Has("harbour.taken") && h.Coins==120 && h.Reputation==0,"preview without penalty");
            Go("Причал Таль");Pick("Взяться за огни");Tick();
            Test(h.SeaGoal()?.Place=="float","glass becomes next objective");
            Go("Склад сигнальных");Pick("Взять янтарное");Tick();
            Go("Западный створ");Pick("Зажечь западный");Tick();
            Route(100,41,"lior-tarva");
            Go("Причал Таль");Pick("Получить плату за огни");Tick();
            Test(h.Has("harbour.paid") && h.Coins==150 && h.Reputation==1,"dock ticket unlocked");
            Go("Причал Таль");int start=h.Minutes;
            Pick("Отплыть в Лиор");Tick(5);
            Test(h.Overseas && h.Coins==120 && h.Minutes-start==180 && nav.CanStand(h,new Point(h.X,h.Y)),name+" · round trip, 3 h, valid spawn");
            Route(8,21,"lior-pier");
            Go("Дом моряков");Pick("Спать до 08:00");Tick();
            Route(9,18,"lior-bay");
            Go("Картограф Ильта");
            if(name=="Друид")Capture("lior-chart");
            Pick("Взять бумагу");Tick();
            Go("Северный мерный");Pick("Снять оттиск");Tick();
            Test(h.Readings==1 && !h.Has("causeway") && !nav.CanStand(h,new Point(18,18)),"one impression, tidal channel closed");
            Route(25,10,"lior-mark");
        }
        else if(args[1]=="coast-reload")
        {
            Test(h.Name==name && h.Overseas && h.Readings==1 && h.Has("chart.north") && h.Coins==120,name+" · island restored after process restart");
            Route(35,17,"lior-beacon");
            Go("Маяк Ракушечного");Pick("Снять оттиск");Tick();
            Test(h.SeaGoal()?.Place=="chart" && h.Readings==2,"return to cartographer");
            Go("Картограф Ильта");Pick("Передать оттиски");Tick();
            Inspect("Картограф Ильта");
            Test(h.Has("chart.paid") && h.Coins==195 && h.Reputation==3 && nav.CanStand(h,new Point(18,18)),"unique reward and open bridge");
            Route(18,18,"lior-causeway");
            Go("Солевар Нис");Pick("Взяться за соль");Tick();
            Route(28,23,"lior-salt");
            Go("Сундук отлива");Pick("Открыть сундук");Tick();
            Test(h.SaltCount==3 && h.Get("Перламутр")==2,"loot added");
            Go("Солевар Нис");Pick("Передать соль");Tick();Inspect("Солевар Нис");
            Test(h.Coins==240 && h.SaltCount==1 && h.Reputation==4 && h.Get("Парусная нить")==2,"salt paid once");
            Go("Дом моряков");Pick("Спать до 08:00");Tick();
            Go("Лавка Кела");Pick("Лимонник");Pick("Вернуться   Esc");Tick();
            Test(h.Coins==232 && h.Get("Лимонник")==1,"local trade");
        }
        else
        {
            Test(h.Name==name && h.Overseas && h.Coins==232 && h.Reputation==4 && h.Has("drift.open") &&
                h.Has("causeway") && nav.CanStand(h,new Point(18,18)),"restored bridge, loot and rewards");
            Inspect("Картограф Ильта");Inspect("Солевар Нис");
            Test(h.Coins==232 && h.Reputation==4,"no duplicate rewards after restart");
            Go("Дом моряков");Pick("Спать до 08:00");Tick();
            Go("Лавка Кела");Pick("Лунная соль");Pick("Вернуться   Esc");Tick();
            Go("Шхуна в Тарву");Pick("Вернуться в Тарву");Tick();
            Test(!h.Overseas && h.Region=="Долина" && h.Coins==207 && h.Has("door") && nav.CanStand(h,new Point(h.X,h.Y)),name+" · mainland return");
            Go("Личный дом");
            Test(h.Region=="Дом" && h.Has("chart.paid") && h.Has("salt.paid"),"back home");
            if(name=="Друид"){Go("Угол героя");Pick("Покормить");Tick();}
            Go("Постель");Pick("Спать до");Tick();
            Go("Выйти на улицу");Go("Наставница Эйра");
            Pick("Начать урок");Practice(name,Key,Tick);Back();
            Go("Кузница Торна");Pick("Стать учеником");Pick("Разогреть");Pick("Придать форму");Pick("Закалить");
            Pick("Домашняя кузница");Pick("Купить   ·   Печь");Pick("Купить   ·   Наковальня");Back();
            Test(h.HomeForge && h.Coins==112,"two fixtures installed");
            Go("Старый сундук");Tick();
            Go("Тарва · Лавка");Pick("Сырьё и еда");Pick("Полотно");Pick("Купить ×1");Back();
            Go("Тарва · Мастерская");Pick("Лавка Лиана");Pick("Стёганка возчика");Pick("Кольчуга дозора");
            Pick("Кварц   ·");Pick("Кварц   ·");Back();
            Test(h.Shards==2 && h.Bag.Count==2 && h.Get("Полотно")==1,"components from mainland");
            Go("Личный дом");Route(9,8,"lior-workshop");
            Test(!nav.CanStand(h,new Point(3,9)) && !nav.CanStand(h,new Point(5,9)),"furnace and anvil are solid");
            int purse=h.Coins;
            Go("Домашняя кузница");Pick("Книга кузнеца");Pick("Броня");Pick("Куртка лоцмана");Pick("Разобрать отмеченные");
            Pick("Панцирь отлива");Pick("Разобрать отмеченные");
            Test(h.Bag.Count==2 && h.Coins==purse && h.Components("shell").Count()==1,"home recipes without rent");
            Pick("Мантия двух берегов");if(name=="Друид")Capture("lior-craft");Pick("Разобрать отмеченные");Back();
            Key(System.Windows.Input.Key.I);Pick("Надеть   ·   Мантия");Back();
            Guid mantle=h.Bag.Single().Id;
            Go("Постель");Pick("Спать до");Tick();
            Reload();h=Hero();
            Test(h.Has("unique.mantle") && h.Bag.Single().Id==mantle && h.Energy==115 && h.EquippedStats==new GearStats(2,24,15),"mantle bonuses and ID restored");
            if(name=="Друид"){Key(System.Windows.Input.Key.I);Capture("lior-pack");Back();}
            Go("Выйти на улицу");Go("Доска заказов");Pick("Принять заказ");Tick();
            Go("Пещера звона");Pick("Войти в пещеру");Tick();
            Test(Fight().State.MaxHealth==94+h.Level*3 && Fight().AttackDamage==26+2*h.Level,name+" · live battle takes outfit stats");
        }
        Leave();
    }
    w.Close();return;
 }
 if(args[1] is "menu" or "menu-reload")
 {
    if(!new DirectoryInfo(AppContext.BaseDirectory).Name.StartsWith("title-qa-"))
        throw new Exception("Test requires an isolated menu directory");
    Button ButtonByName(string key)=>(Button)w.FindName(key);
    void Press(string key)
    {
        var btn=ButtonByName(key);
        if(!btn.IsVisible || !btn.IsEnabled) throw new Exception("Not available "+key);
        btn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        w.UpdateLayout();
    }
    string PathFor(string name)=>(string)Call("Slot",name);
    var file=PathFor("Мечник");
    string[] volume={"MasterVolumeSlider","MusicVolumeSlider","EffectsVolumeSlider","AmbientVolumeSlider"};
    if(args[1]=="menu")
    {
        Test(!ButtonByName("QuickContinueButton").IsVisible && !ButtonByName("ResumeJourneyButton").IsVisible,"clean start");
        Capture("title-new");
        w.Width=1120;w.Height=720;w.UpdateLayout();Capture("title-new-small");
        Press("SettingsButton");Capture("sound-hud");
        w.Width=w.MinWidth;w.Height=w.MinHeight;w.UpdateLayout();Capture("sound-minimum");
        foreach(string name in new[]{"DemoBash","DemoRush","DemoSpring","MusicNext","SaveSettingsButton","SettingsBack"})
        {
            var control=ButtonByName(name);
            var view=(FrameworkElement)w.Content;
            var bounds=control.TransformToAncestor(view).TransformBounds(new Rect(control.RenderSize));
            Test(control.IsEnabled && control.IsVisible && new Rect(view.RenderSize).Contains(bounds),"settings within minimum viewport "+name);
        }
        w.Width=1120;w.Height=720;w.UpdateLayout();
        Test(volume.All(id=>((Slider)w.FindName(id)).Value>0),"nonzero volume on first settings open");
        ((Slider)w.FindName("MusicVolumeSlider")).Value=.28;
        Call("SaveSettings_Click",null,new RoutedEventArgs());Capture("title-settings");
        Test((bool)Call("TitleKey",System.Windows.Input.Key.Escape),"return from settings");
        Test(w.FindName("SetupDescentButton")==null && w.FindName("ReturnToDescentButton")==null &&
            w.FindName("RecordsButton")==null && w.FindName("SettingMode")==null,"campaign-only navigation");
        Press("LibraryButton");Capture("title-codex");
        IEnumerable<Button> Buttons(DependencyObject root)
        {
            if(root is Button btn)yield return btn;
            else foreach(var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
                foreach(var b in Buttons(child))yield return b;
        }
        var tabs=(StackPanel)w.FindName("EncyclopediaTabsPanel");
        foreach(var tab in tabs.Children.OfType<Button>())
        {
            void ClickControl(Button action)
            {
                action.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                w.UpdateLayout();
            }
            Test(tab.TranslatePoint(new Point(tab.ActualWidth,0),tabs).X<tabs.ActualWidth+1,"tab overflow "+tab.Tag);
            ClickControl(tab);
            var contents=(StackPanel)w.FindName("EncyclopediaContentPanel");
            string code=tab.Tag.ToString();
            Capture("codex-"+code);
            var cues=Buttons(contents).ToArray();
            if(code=="dungeons")Test(contents.Children.Count==RoadDungeon.KnownRoutes.Count()+2,"road dungeon list");
            if(code=="heroes")Test(cues.Length==3,"three active campaign heroes");
            if(code=="enemies" || code=="heroes")
            {
                if(code=="enemies")
            {
                Test(cues.Length==4+RoadDungeon.All.Sum(d=>d.Rooms.Length)+Excursion.Events.Length+6,"campaign roster");
                var panel=(DockPanel)((Border)contents.Children[0]).Child;
                var icon=(Image)panel.Children.OfType<Border>().Single().Child;
                var idle=icon.Source;
                var seen=new HashSet<ImageSource>();
                void Sample(int milliseconds)
                {
                    var frame=new System.Windows.Threading.DispatcherFrame();
                    var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(20)};
                    var watch=System.Diagnostics.Stopwatch.StartNew();
                    timer.Tick+=(_,_)=>{
                        if(icon.Source!=idle)seen.Add(icon.Source);
                        if(watch.ElapsedMilliseconds>=milliseconds){timer.Stop();frame.Continue=false;}
                    };
                    timer.Start();
                    System.Windows.Threading.Dispatcher.PushFrame(frame);
                }
                ClickControl(cues[0]);
                Sample(120);
                Test(icon.Source!=idle,"codex windup");
                Capture("codex-windup");
                ClickControl(cues[0]);
                Sample(960);
                Test(seen.Count==2 && icon.Source==idle,"codex replay, contact and return");
            }
                var sound=(LabyrinthOfAncients.UI.GameAudio)Get("gameAudio");
                foreach(var cue in cues)
                {
                    ClickControl(cue);
                    for(int i=0;i<25 && sound.Heard(cue.Tag.ToString())==0;i++)System.Threading.Thread.Sleep(10);
                    Test(sound.Heard(cue.Tag.ToString())>0,"enemy sound "+cue.Tag);
                    System.Threading.Thread.Sleep(100);
                }
                var scroll=(ScrollViewer)w.FindName("CodexScroll");
                if(code=="enemies"){scroll.ScrollToEnd();w.UpdateLayout();Capture("codex-bosses");}
            }
            if(code=="items")
            {
                Test(contents.Children.Count==Outfitting.Plans.Length+Chronicle.BenchRecipes.Length,"equipment and workshop catalogue");
                ((ScrollViewer)w.FindName("CodexScroll")).ScrollToEnd();w.UpdateLayout();Capture("codex-trades");
            }
        }
        Console.WriteLine("Campaign menu, 3 heroes, road routes, equipment, campaign opponents and sounds passed.");
        Call("CloseEncyclopedia_Click",null,new RoutedEventArgs());
        Press("StartCampaignButton");Capture("title-heroes");Pick("Мечник");Tick(2);
        Test(Hero().Region=="Дом","new story from visible button");
        Key(System.Windows.Input.Key.Escape);Pick("Сохранить и выйти");
        var state=Chronicle.Load(file);
        state.Region="Долина";state.X=64;state.Y=22;state.LearnFirst();state.TakeWatch();
        state.Flags.Add("door");new CaveEncounter(state).Select(new(4,6));state.Save(file);
        var other=new Chronicle{Name="Друид",Region="Дом"};other.Save(PathFor("Друид"));
        File.SetLastWriteTimeUtc(PathFor("Друид"),DateTime.UtcNow.AddMinutes(-2));
        File.WriteAllText(PathFor("Крюкарь"),"{");
    }
    else
    {
        Test(ButtonByName("QuickContinueButton").IsVisible && (string)Get("latestStory")=="Мечник","skipped broken slot");
        w.Width=1120;w.Height=720;w.UpdateLayout();Capture("title-return-small");
        Press("SettingsButton");Test(Math.Abs(((Slider)w.FindName("MusicVolumeSlider")).Value-.28)<.001,"saved music volume");
        var settings=Path.Combine(AppContext.BaseDirectory,"SaveData","settings.json");
        var oldSettings=File.ReadAllText(settings);
        using(var held=File.Open(settings, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            ((Slider)w.FindName("MusicVolumeSlider")).Value=.73;
            Call("SaveSettings_Click",null,new RoutedEventArgs());
            Test(((TextBlock)w.FindName("SettingsSavedText")).Text.Contains("до выхода") &&
                File.ReadAllText(settings)==oldSettings,"locked settings kept + honest message");
        }
        ((Slider)w.FindName("MusicVolumeSlider")).Value=.28;
        Call("SaveSettings_Click",null,new RoutedEventArgs());
        Test(((TextBlock)w.FindName("SettingsSavedText")).Text=="Настройки сохранены","settings retry after unlock");
        Call("TitleKey",System.Windows.Input.Key.Escape);w.UpdateLayout();
        Press("ResumeJourneyButton");Capture("title-saves");Key(System.Windows.Input.Key.Escape);
        w.Width=1680;w.Height=930;w.UpdateLayout();Capture("title-return-wide");
        Press("QuickContinueButton");Tick(3);
        Test(Hero().Name=="Мечник" && Hero().Has("door") && Fight().State.Strike==Fight().Player,"process restart directly in combat");
        Capture("title-resumed-fight");
        // Simulate an older copy of the slot arriving between an autosave
        // and a manual exit. Neither side may be lost, even on a retry.
        var current=Hero().Snapshot();
        Test(File.ReadAllText(file)==current,"combat persisted before conflicting write");
        var older=Chronicle.Load(file);
        older.Battle=null;
        older.Minutes-=1;
        var remote=older.Snapshot();
        Chronicle.WriteSnapshot(file,remote);
        Key(System.Windows.Input.Key.Escape);Pick("Сохранить и выйти");
        Test((bool)Get("activeJourney") && HasButton("Сохранить с копией") && File.ReadAllText(file)==remote,
            "older slot detected on exit without another turn");
        Capture("title-slot-conflict");
        Pick("Вернуться в игру");
        Test(Fight()!=null && Hero().Snapshot()==current && File.ReadAllText(file)==remote,
            "returning keeps the live fight and the other file");
        Hero().Coins++;
        Test(!(bool)Call("SaveJourney") && File.ReadAllText(file)==remote,"autosave cannot overwrite conflicting file");
        current=Hero().Snapshot();
        Key(System.Windows.Input.Key.Escape);Pick("Сохранить и выйти");
        using(var held=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.Read))
        {
            Pick("Сохранить с копией");
            Test((bool)Get("activeJourney") && File.ReadAllText(file)==remote,"locked slot keeps both versions");
        }
        Pick("Сохранить с копией");
        var backups=Directory.GetFiles(Path.GetDirectoryName(file),Path.GetFileName(file)+".*.bak");
        Test(!(bool)Get("activeJourney") && backups.Length==1 && File.ReadAllText(backups[0])==remote &&
            File.ReadAllText(file)==current,"one backup, current battle committed after unlocking");
        Press("QuickContinueButton");Tick(3);
        Test(Fight()!=null && Hero().Snapshot()==current,"chosen battle resumes exactly after conflict");
        using(var held=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.None))
        {
            Key(System.Windows.Input.Key.Escape);Pick("Сохранить и выйти");
            Test((bool)Get("activeJourney") && HasButton("Повторить сохранение"),
                "unreadable slot blocks exit even with unchanged snapshot");
        }
        Pick("Повторить сохранение");
        Test(!(bool)Get("activeJourney") && File.ReadAllText(file)==current,"exit after confirming unchanged slot");
        Test(File.ReadAllText(PathFor("Крюкарь"))=="{","bad slot untouched");
    }
    w.Close();return;
 }
 foreach(string name in new[]{"Мечник","Друид","Крюкарь"}){
    Call("Campaign_Click",null,new RoutedEventArgs());w.UpdateLayout();Capture("cycle-select");Pick(name);
    if(HasButton("Начать новую историю"))Pick("Начать новую историю");
    Tick(3);var h=Hero();
    Test(h.Region=="Дом" && h.Level==1 && h.Badge=="F" && !h.Has("awake"),name+" • home");
    var id=h.BearId;
    void RouteButton(){
       var button=(Button)w.FindName("RouteButton");
       if(!button.IsVisible || !button.IsEnabled) throw new Exception("Unavailable route button");
       button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
    if(name=="Друид"){
       Test(h.BearStage==0 && ((Point)Get("bearPosition")-new Point(h.X,h.Y)).Length>.9,"cub born beside druid");
       Capture("morosh-cub");
       RouteButton();Tick();Test(Get("destination")!=null,"HUD starts route");RouteButton();Tick(2);
       Test(Get("destination")==null && !Dialog(),"HUD cancels route");
       RouteButton();Tick(60);Test(Dialog() && HasButton("Покормить"),"HUD reaches current quest");Pick("Покормить");Tick();
    }
    Go("Выйти на улицу");
    var nav=(WorldNavigation)Get("navigation");
    void WalkTo(int x,int y){
       Call("Walk",x,y,null);
       // The walking route now stores turns rather than one point per tile.
       double distance=0;
       var previous=new Point(h.X,h.Y);
       foreach(var target in (Queue<Point>)Get("route"))
       {
          distance+=h.Between(previous,target).Length;
          previous=target;
       }
       int limit=40+(int)Math.Ceiling(6*distance);
       while(((Queue<Point>)Get("route")).Count>0 && limit-->0){
          Tick();
          if(!nav.CanStand(h,new Point(h.X,h.Y))) throw new Exception("Path crossed obstacle");
          if(h.Name=="Друид" && !nav.CanStand(h,(Point)Get("bearPosition"))) throw new Exception("Companion crossed obstacle");
       }
       Test((new Point(h.X,h.Y)-new Point(x,y)).Length<.01,$"walk {x},{y} · arrived {h.X:0.##}/{h.Y:0.##}");
    }
    if(name=="Мечник"){
       Test(h.X==8 && h.Y==24 && nav.CanStand(h,new Point(h.X,h.Y)),"street spawn");
       foreach(int dx in new[]{-1,1}){
          WalkTo(8,22);
          for(int i=0;i<12;i++) Call("MoveWorld",new Vector(dx,-1),.055);
          Test(h.Y>=21.75 && h.Y<22 && Math.Abs(h.X-8)>1 && nav.CanStand(h,new Point(h.X,h.Y)),"diagonal slide "+dx);
       }
       WalkTo(4,22);WalkTo(4,17);WalkTo(11,17);WalkTo(13,17);WalkTo(13,22);
       WalkTo(8,23);
       Test(((Point)Get("camera")).Y>21,"camera follows");
       Key(System.Windows.Input.Key.F);Tick();
       Test(h.Region=="Дом" && h.X==9 && h.Y==9,"home door");
       Go("Выйти на улицу");WalkTo(15,26);Tick(24);Capture("velis-final");
    }
    Go("Наставница Эйра");
    Pick("Начать урок");
    if(name=="Крюкарь"){
       Skill();Key(System.Windows.Input.Key.D1);Tick();Test(!h.Has("awake"),"invalid training");
       Skill();
    }
    Practice(name,Key,Tick);
    Test(h.Has("awake") && h.Get(h.Technique)==1,"learned "+h.Technique);Back();
    if(name=="Мечник"){
       WalkTo(9,22);
       var mentor=((List<Landmark>)Get("places")).Single(p=>p.Id=="mentor");
       var stops=new Point[]{new(13,17),new(4,17),new(4,22),new(8,24),new(14,25)};
       int index=0;
       for(int i=0;i<470 && index<stops.Length;i++){
           Tick();
           var npc=(Point)Call("PositionOf",mentor);
           if(!nav.CanStand(h,npc)) throw new Exception("Eira crossed obstacle "+npc);
           if((stops[index]-npc).Length<.1) index++;
       }
       Test(index==stops.Length,"Eira completed full circuit");
    }
    if(name=="Мечник"){
       w.Width=w.MinWidth;w.Height=w.MinHeight;Tick(4);
       Key(System.Windows.Input.Key.J);Capture("atlas-journal-small");
       var scroll=(ScrollViewer)w.FindName("SheetScroll");
       Test(scroll.ScrollableWidth==0 && scroll.ScrollableHeight==0,"first objective fits at minimum size");
       Pick("Все маршруты");Tick();Capture("atlas-routes-small");
       Test(scroll.ScrollableWidth==0 && scroll.ScrollableHeight>0,"routes wrap at minimum size");
       Key(System.Windows.Input.Key.Escape);Tick();
       w.Width=1340;w.Height=840;Tick(4);
    }
    Go("Доска заказов");Back();Test(h.Reputation==0 && !h.Has("watch.taken"),"preview");
    Go("Доска заказов");Pick("Принять заказ");Tick();
    Go("Засов заставы");Pick("Поднять засов");Tick();
    Go("Пещера звона");Pick("Войти в пещеру");Tick(2);
    var f=Fight();
    Key(System.Windows.Input.Key.Escape);Pick("Звук и настройки");
    Test(((Grid)w.FindName("SettingsOverlay")).IsVisible,"settings during turn");
    Call("ExitSettings_Click",null,new RoutedEventArgs());Key(System.Windows.Input.Key.Escape);Tick();
    Test(Fight()==f && !Dialog() && f.State.Turn==0,"pause preserves turn");
    if(name=="Мечник"){
       typeof(MainWindow).GetField("cursor",flags).SetValue(w,Call("Arena",new GridPosition(4,6)));
       Tick(2);Capture("hud-route");
       Test(((TextBlock)w.FindName("ActionName")).Text.Contains("Шагов"),"preview move");
       typeof(MainWindow).GetField("cursor",flags).SetValue(w,default(Point));
       Click(new(4,6));
       Test(f.State.Strike==f.Player && f.Result==StrikeResult.None,"telegraph before attack");
       Capture("fight-final");
       Reload();h=Hero();f=Fight();
       Test(f.State.Strike==f.Player,"target after reload");
       int hp=f.State.Hp,enemyLife=f.State.EnemyHp; Skill();
       var block=(TurnMotion)Get("turnMotion");
       Test(block.HeroPose(block.ReturnHit)==(HeroAct.Guard,4) &&
           block.HeroPose(block.CounterAt(0))==(HeroAct.Slash,4),"shield and riposte use contact poses");
       Test(block.LifeAt(0).Hero==hp && block.LifeAt(block.ReturnHit).Hero==f.State.Hp &&
           block.LifeAt(block.ReturnHit).Enemy==enemyLife && block.LifeAt(block.ReturnHit+131).Enemy==f.State.EnemyHp,
           "block and counter have separate contact frames");
       Test(f.Result==StrikeResult.Block && f.ImpactCue=="shield","block effect");
       Test(hp-f.State.Hp==CaveEncounter.GuardDamage((int)f.Enemy.EffectiveDamage) && hp-f.State.Hp>0,"block "+f.Feedback);
       CheckEffect(f.ImpactCue);
       CheckEffect("counter");
       CheckEffect("guard");
       hp=f.State.Hp;Click(f.Enemy.Position);
       Test(f.Result==StrikeResult.Hit && f.ImpactCue=="impact" && hp-f.State.Hp==f.Enemy.EffectiveDamage,"full hit "+f.Feedback);
       CheckEffect(f.ImpactCue);
       CheckEffect("sword");
       CheckEffect("GraveWalker-attack");
       hp=f.State.Hp;Click(new(3,6));
       Test(f.Result==StrikeResult.Miss && f.ImpactCue=="miss" && hp==f.State.Hp,"dodged "+f.Feedback);
       CheckEffect(f.ImpactCue);
    }
    if(name=="Крюкарь"){
       Skill();Capture("cycle-hook-preview");Test(((TextBlock)w.FindName("ActionName")).Text.Contains("На шипы"),"preview trap");Click(new(3,6));Test(f.Aiming && f.State.Turn==0,"bad target free");
       int beforePull=f.State.EnemyHp;
       Click(f.Enemy.Position);Test(f.Enemy.Position==CaveEncounter.Trap && !f.State.TrapArmed,"hook "+f.Feedback);
       var pull=(TurnMotion)Get("turnMotion");
       Test(pull.Release<pull.Contact && pull.HeroPose(pull.Release)==(HeroAct.Pull,4) &&
           pull.Enemy.At(pull.TrapAt)==TurnMotion.Cell(CaveEncounter.Trap),"hook leaves hand, lands, then triggers spike");
       Test(pull.TrapAt>pull.Contact && pull.LifeAt(0).Enemy==beforePull &&
           pull.LifeAt(pull.Contact).Enemy==beforePull-f.HookDamage &&
           pull.LifeAt(pull.TrapAt).Enemy==f.State.EnemyHp,"hook, flight, spikes and two contact frames");
       CheckEffect("hook");CheckEffect("trap");
       Test(((ProgressBar)w.FindName("FoeBar")).Value==f.State.EnemyHp,"HP readout settled after spikes");
    }
    if(name=="Друид"){
       Click(new(1,5));int hp=f.State.EnemyHp;Click(new(2,5));Click(new(3,5));
       Test(f.State.EnemyHp<hp && h.BearHp<36 && f.Bear.Id==id,"cub acted "+f.Feedback);
       CheckEffect("claw");
       int wounds=h.BearHp;Skill();Skill();Test(!f.Deployed,"cooldown");
       Reload();h=Hero();f=Fight();Test(Get("turnMotion")==null,"loading does not replay a turn");Test(f.Bear.Id==id && !f.Deployed && h.BearHp==wounds,"reloaded recalled");
       Click(new(2,5));Skill();Test(f.Deployed && f.Bear.Id==id && h.BearHp<=wounds,"same cub, no healing");
       int turn=f.State.Turn;
       Click(f.Enemy.Position);
       Test(f.State.Turn==turn,"cub blocks line of attack without spending turn");
       Click(new(3,6));
    }
    Capture("cycle-"+name);int count=0;
    while(!f.Won && count++<20){
       var e=f.Enemy.Position;
       if(Math.Abs(e.X-f.Player.X)+Math.Abs(e.Y-f.Player.Y)<=f.AttackRange)Click(e);
       else {
          var path=f.Grid.FindPath(f.Player.X,f.Player.Y,e.X,e.Y,Array.Empty<UnitBase>());
          Click(path[Math.Min(2,path.Count-2)]);
       }
    }
    Test(f.Won && Fight()!=null && h.Energy==75 && !h.Has("watch.badge"),"won, manual exit required");
    if(!f.CanExit){
       Key(System.Windows.Input.Key.F);Tick();
       Test(Fight()!=null && !((Button)w.FindName("UseButton")).IsVisible,"no remote exit");
    }
    Reload();h=Hero();f=Fight();Test(f.Won && h.Coins==185 && h.Has("watch.taken"),"reload cleared room");
    while(!f.CanExit && count++<40){
       var e=f.Grid.Room.Exit;
       var path=f.Grid.FindPath(f.Player.X,f.Player.Y,e.X,e.Y,Array.Empty<UnitBase>());
       Click(path[Math.Min(2,path.Count-1)]);
    }
    Test(f.CanExit && ((Button)w.FindName("UseButton")).IsVisible,"exit within reach");
    if(name=="Друид"){
       var arch=(Rect)Call("ArchBounds",f);
       Test(new Rect(((FrameworkElement)w.FindName("Viewport")).RenderSize).Contains(arch),"visible gate");
       Capture("morosh-gate");
       Call("SelectCell",new Point(arch.X+arch.Width*.5,arch.Bottom-4));
    }
    else Key(System.Windows.Input.Key.F);
    Tick();
    Test(Fight()==null && h.Has("watch.badge"),"manual exit and evidence");
    Go("Гильдия");Pick("Сдать жетон");Capture("cycle-pay");Back();
    Reload();h=Hero();Go("Гильдия");
    Test(!HasButton("Сдать жетон") && !h.DeliverBadge() && h.Coins==275 && h.Reputation==3,"paid exactly once after reload");
    if(name=="Друид") Test(h.BearId==id && h.BearGrowth==1 && h.BearStage==1,"same cub after payout");
    Back();
    if(name=="Мечник"){
        Go("Велис · Почтовая станция");Capture("post-closed");
        var noRank=((StackPanel)w.FindName("Options")).Children.OfType<Button>()
            .Single(b=>((TextBlock)b.Content).Text.Contains("Повозка в Ирден"));
        Test(!noRank.IsEnabled && h.Rank==1 && h.Coins==275,"coach respects rank E");
        var unexplored=((StackPanel)w.FindName("Options")).Children.OfType<Button>()
            .Single(b=>((TextBlock)b.Content).Text.Contains("Повозка в Тарву"));
        Test(!unexplored.IsEnabled && !h.TakeCoach(PostHouse.Stops[0],PostHouse.Stops[1]),"no coach to unseen town");
        Back();
        Test(h.Coins==275 && h.X<56,"no charge after review");
    }
    Go("Доска заказов");Test(!h.Has("blade.taken") && h.Reputation==3,"second preview");Pick("Принять заказ «Клинок");Tick();
    Go("Кузница Торна");Pick("Стать учеником");Pick("Закалить в масле");Test(!h.Smith,"mistimed temper");
    Pick("Разогреть");Pick("Придать форму");Pick("Закалить");Test(h.Smith && h.Name==name,"learned blacksmith");
    Pick("Техника");Pick("Техника");Test(h.TemperChance==85 && h.CraftPoints==0,"forge skill");
    void HitMetal(bool capture=false)
    {
        for(int j=0;j<ForgeBeat.Required;j++){
            var beat=(ForgeBeat)Get("rhythm");
            double target=beat.Cooling?1-beat.Target:beat.Target;
            while((double)Get("rhythmElapsed")<(j+target-.012)*beat.Period){System.Threading.Thread.Sleep(9);Tick();}
            if(capture && j==1)Capture("atlas-rhythm");
            Key(System.Windows.Input.Key.Space);Tick();
        }
    }
    if(name=="Мечник"){
       int stock=h.Get("Уголь");
       Pick("Ритм кузницы");Tick();Pick("Снять с огня");
       Test(h.Get("Уголь")==stock && h.Get("Заготовка Леты")==1 && HasButton("Повторить ритм"),"miss keeps blank");
       Pick("Повторить ритм");
       HitMetal(true);
       Test(h.Get("Уголь")==stock+1,"four live beats");
       CheckEffect("forge-3");
    }
    else if(name=="Крюкарь"){Pick("Ритм кузницы");Pick("Обычная ковка");}
    else Pick("Выковать клинок Леты");
    Test(!HasButton("Выковать клинок Леты") && h.OrderBlade!=null,"crafted once");
    Pick("Выковать •");Back();Key(System.Windows.Input.Key.I);Capture("hud-inventory-"+name);Pick("Надеть");
    Test(h.Bag.Count(g=>g.Worn)==1 && h.BasicDamage>24+h.Level*2,"worn item reflected in damage");
    Capture("hud-worn-"+name);Back();
    Go("Кузница Торна");Pick("Открыть кузницу");Pick("Закалить вручную");HitMetal();Capture("cycle-smith");Back();
    Reload();h=Hero();
    var power=h.Bag.Single(x=>x.Worn).Power;
    Test(h.Smith && h.OrderBlade!=null && power==(name=="Мечник"?7:6),"forged, equipped, upgraded and reloaded");
    Go("Архив Леты");Pick("Передать заказной");Back();Reload();h=Hero();
    Go("Архив Леты");Test(!HasButton("Передать заказной") && !h.DeliverOrder() && h.Reputation==5 && h.Coins==389 && h.Bag.Single().Worn && h.CraftPoints==1,"Order paid once; personal gear retained");Back();
    if(name=="Друид"){
       Test(h.BearStage==2 && h.BearId==id,"protector after the archive");
       Go("Гильдия");Pick("Подтвердить два заказа");Back();Test(h.Rank==2 && !h.Certify(),"rank D");
       WalkTo(100,25);Tick(14);Capture("atlas-tarva");
       Go("Тарва · Лавка");Pick("Купить пирог");Tick();Test(h.Energy==85,"lunch");
       Go("Тарва · Почта");Back();Test(h.Reputation==5,"post preview");
       Go("Тарва · Почта");Pick("Взять посылку");Tick();
       Go("Кузница Торна");Pick("Отдать посылку");Tick();Test(h.Has("parcel.signed"),"Torn signed");
       Reload();h=Hero();
       Go("Тарва · Почта");Pick("Вернуть расписку");Capture("atlas-receipt");Back();
       Test(h.Reputation==7 && h.Coins==443 && !h.ReturnReceipt(),"delivery");
       Reload();h=Hero();Go("Тарва · Почта");
       Test(!HasButton("Вернуть расписку") && h.Coins==443 && !h.ReturnReceipt(),"reloaded post");Back();
       Test(h.BearStage==3 && h.BearId==id,"guardian from receipt, reloaded");
       Go("Тарва · Постоялый двор");Pick("Спать до");Tick();Test(h.Hour==8 && h.Energy==100,"inn");
       WalkTo(134,25);Tick(14);Capture("atlas-bridge");
       WalkTo(167,24);Tick(14);Capture("atlas-irden");
       Go("Рунница Сена");Test(!HasButton("Нанести руну"),"rare must be raised to epic");Pick("До эпического");Pick("Нанести руну");Back();Reload();h=Hero();
       w.Width=1680;w.Height=930;Tick(3);Key(System.Windows.Input.Key.J);Capture("atlas-journal-wide");
       Test(((ScrollViewer)w.FindName("SheetScroll")).ScrollableWidth==0,"wide journal");
       Key(System.Windows.Input.Key.Escape);w.Width=1340;w.Height=840;Tick(3);
       Test(h.Has("inlay") && h.Rank==2 && h.Bag.Single(x=>x.Worn).Bonus==power+1,"rune reloaded");
       Go("Рунница Сена");Test(!HasButton("Нанести руну"),"no second rune");Back();
       WalkTo(192,25);WalkTo(134,25);
    }
    Go("Пещера звона");Pick("Повторить бой");Tick();
    f=Fight();Test(f.State.Practice,"practice enabled");
    if(name=="Друид"){
       Test(f.Bear.VisualStage==3 && f.Bear.Id==id,"adult in training");
       Capture("morosh-practice");
       Skill();Click(new(1,5));Skill();Tick(4);
       Test(f.Deployed && f.Bear.Id==id && f.Bear.VisualStage==3,"adult recalled and summoned");
       int wounds=h.BearHp;
       Reload();h=Hero();f=Fight();
       Test(f.Bear.Id==id && f.Bear.VisualStage==3 && f.Deployed && h.BearHp==wounds,"same adult after reload");
       Capture("morosh-recalled");
    }
    if(name=="Мечник"){
       Click(new(4,6));int life=f.State.EnemyHp;Click(f.Enemy.Position);
       Test(life-f.State.EnemyHp==24+h.Level*2+power,"equipped attack in practice");
       for(int i=0;i<5 && !f.Won;i++)Click(f.Enemy.Position);
       Test(f.Won && h.Coins==389 && h.Energy==75,"practice no extra rewards");
    }
    void ThroughGate(){
       f=Fight();
       int turns=0;
       while(!f.CanExit && turns++<25){
          var exit=f.Grid.Room.Exit;
          var path=f.Grid.FindPath(f.Player.X,f.Player.Y,exit.X,exit.Y,Array.Empty<UnitBase>());
          Click(path[Math.Min(2,path.Count-1)]);
       }
       Test(f.CanExit,"gate reachable "+f.GateDirection);
       Rect CheckBounds(){
          var arch=(Rect)Call("ArchBounds",f);
          var a=(Point)Call("Arena",new GridPosition(0,0));
          var size=((Point)Call("Arena",new GridPosition(1,0))).X-a.X;
          var area=new Rect(a.X-size/2,a.Y-size/2,f.Grid.Width*size,f.Grid.Height*size);
          var view=new Rect(((FrameworkElement)w.FindName("Viewport")).RenderSize);
          // Inspect the actual WPF commands, including wall columns and rails.
          // Every floor must cover one walkable square, with no gaps or overdraw.
          IEnumerable<ImageDrawing> Images(Drawing d){
             if(d is ImageDrawing img) yield return img;
             if(d is DrawingGroup group)
                foreach(var child in group.Children) foreach(var leaf in Images(child)) yield return leaf;
          }
          var sprites=((Dictionary<string,BitmapSource>)Get("quarterSprites")).ToDictionary(k=>k.Value,k=>k.Key);
          var covered=new HashSet<GridPosition>();
          foreach(var drawing in Images((DrawingGroup)Get("scene"))){
             if(drawing.ImageSource is not BitmapSource bmp || !sprites.TryGetValue(bmp,out var key)) continue;
             bool floor=key.StartsWith("slab") || key.StartsWith("mine-floor/") || key.StartsWith("seal-floor/");
             if(!floor && key!="column" && !key.StartsWith("mine-wall/") && !key.StartsWith("seal-wall/") && !key.StartsWith("brick")) continue;
             var r=drawing.Rect;
             int x=(int)Math.Round((r.X-area.Left)/size),y=(int)Math.Round((r.Y-area.Top)/size);
             if(!area.Contains(r) || r!=new Rect(area.Left+x*size,area.Top+y*size,size,size) ||
                floor!=f.Grid.Tiles[x,y].IsWalkable || floor && !covered.Add(new GridPosition(x,y)))
                 throw new Exception($"Out-of-grid tile {key}, {r}, cell {x}/{y}");
             if(key.StartsWith("mine-floor/") && key.EndsWith("/True")!=(f.State.MineDepth==2 && x==f.Grid.Room.Exit.X))
                 throw new Exception("Rail outside the lift track");
          }
          if(covered.Count!=f.Grid.Tiles.Cast<GridTile>().Count(t=>t.IsWalkable)) throw new Exception("Missing tile");
          Test(view.Contains(area) && area.Contains(arch) &&
               (GridPosition)Call("Aim",new Point(arch.Right-1,arch.Bottom-1))==f.Grid.Room.Exit,
              $"{covered.Count} floors, walls, gate and hitbox inside grid "+f.GateDirection+" at "+view.Size);
          return arch;
       }
       if(name=="Мечник"){
          w.Width=1120;w.Height=720;Tick(3);CheckBounds();
          w.Width=1680;w.Height=930;Tick(3);CheckBounds();
          w.Width=1340;w.Height=840;Tick(3);
       }
       var bounds=CheckBounds();
       Call("SelectCell",new Point(bounds.X+bounds.Width*.50,bounds.Y+bounds.Height*.7));Tick(2);
    }
    if(Fight().Won) ThroughGate();else { Call("ActionButton_Click",null,new RoutedEventArgs());Tick(); }
    Test(Fight()==null,"left the practice room");
    Key(System.Windows.Input.Key.K);Tick();
    Pick("Улучшить   ·   "+h.HeroDiscipline);Pick("Улучшить   ·   "+h.HeroDiscipline);
    Pick("Улучшить   ·   Стойкость");Pick("Улучшить   ·   Выносливость");
    Capture("shaft-training-"+name);Back();
    Reload();h=Hero();
    Test(h.TechniqueRank==2 && h.Get("Стойкость")==1 && h.MaxEnergy==110,"three disciplines and reload");
    int startCoins=h.Coins,startReputation=h.Reputation,overnight=0;
    Go("Архив Леты");Back();Test(!h.Investigating && h.Reputation==startReputation,"mine quest preview");
    Go("Архив Леты");Pick("Принять поручение");Tick(2);
    Test(h.Investigating && !h.TakeMineOrder() && (string)Call("GoalPlace")=="mine","accepted mine order");
    WalkTo(128,14);Tick(14);if(name=="Друид"){
       Test(((Point)Get("bearPosition")-new Point(h.X,h.Y)).Length<=2.1,"guardian caught up");
       Capture("shaft-door");
    }
    Go("Кристальная штольня");int initialEnergy=h.Energy;
    Pick("Пройти в штольню");Go("Войти в зал");Tick();
    Test(h.Energy==initialEnergy-Chronicle.MineCost,"energy on first use");
    Call("ActionButton_Click",null,new RoutedEventArgs());Tick();Reload();h=Hero();
    Go("Кристальная штольня");Pick("Пройти в штольню");Go("Войти в зал");Tick();
    Test(h.Energy==initialEnergy-Chronicle.MineCost,"no second ticket after retreat");
    for(int depth=1;depth<=3;depth++){
       f=Fight();Test(f.InMine && f.State.MineDepth==depth && !f.Won && !f.State.Practice,"mine "+f.RoomName);
       Capture("shaft-"+depth+"-"+name);
       bool sign=false,phase=false;
       int clock=0;
       while(!f.Won && clock++<50){
          if(f.State.Strike.HasValue && !sign){
             sign=true;Capture("shaft-"+depth+"-windup-"+name);
             var marked=f.State.Strike;int pattern=f.State.StrikePattern;
             Reload();h=Hero();f=Fight();
             Test(f.State.Strike==marked && f.State.StrikePattern==pattern && f.Marked(marked.Value),"same telegraph after restart");
          }
          if(f.Resonating && f.State.StrikePattern==3 && !phase){
             phase=true;System.Threading.Thread.Sleep(680);Tick();Capture("shaft-phase-"+name);
          }
          int before=f.State.Turn;
          AscentPilot.Turn(h,f,Click,Skill,()=>{Key(System.Windows.Input.Key.E);Tick();},
              ()=>{Key(System.Windows.Input.Key.T);Tick();});
          if(f.Group)Console.WriteLine($"Pack {depth}: {name} turn {f.State.Turn} / HP {f.State.Hp} / Morosh {h.BearHp} / enemies {f.Remaining} / {f.Feedback}");
          if(Fight()==null || f.State.Turn==before)throw new Exception($"Stalled in {depth} as {name} • {f.Feedback} hp={f.State.Hp}");
       }
       Test(f.Won && h.MineProgress==depth && Fight()!=null && !h.Has("bell.fragment") && !h.ClearShaft(depth),"cleared, wait for exit");
       if(depth==3 && name=="Мечник") Test(phase,"keeper phase II");
       int paid=h.Coins;
       Reload();h=Hero();f=Fight();Test(f.Won && h.Coins==paid,"cleared mine reload");
       Capture("shaft-"+depth+"-clear-"+name);
       ThroughGate();
       if(depth<3)
       {
           if(h.NeedsRest)
           {
               var cub=h.BearId;
               int old=h.Coins;
               Pick("К ночлегу");int wait=600;
               while(!Dialog() && wait-->0)Tick();
               Pick("Спать до 08:00");Tick();
               Test(h.Coins==old-Chronicle.InnPrice && h.BearId==cub && h.BearHp==h.BearMax &&
                   h.MineProgress==depth && h.Has("mine.pass"),"wounded companion rested between floors");
               overnight+=Chronicle.InnPrice;
               Go("Кристальная штольня");Pick("Пройти в штольню");Go("Войти в зал");Tick();
               Test(h.Energy==h.MaxEnergy,"mine ticket lasts overnight");
           }
           else {Go("Войти в зал");Tick(2);}
       }
    }
    Test(h.Has("bell.fragment") && h.Has("spent") && h.Coins==startCoins+85-overnight,"fragment after manual exit");
    Back();
    Go("Архив Леты");Pick("Сверить осколок");Capture("shaft-reward-"+name);Back();
    Reload();h=Hero();Go("Архив Леты");
    Test(!HasButton("Сверить осколок") && !h.ReturnFragment() && h.Coins==startCoins+235-overnight &&
         h.Reputation==startReputation+3 && h.Has("mine.paid"),"mine reward exactly once "+name);
    Back();Go("Трещина");Test(h.Has("rift.heard"),"rift responds");
    if(name=="Мечник"){
        CheckEffect("watch-call");
        Pick("Прислушаться к сигналу");CheckEffect("watch-call");
        Test(!h.Has("rescue.taken"),"listening does not accept a quest");
    }
    Back();
    Test((string)Call("GoalPlace")=="mentor" && !h.ConfirmRescue() && !h.RescueWatch(true),"ask Eira first");
    Go("Наставница Эйра");Back();
    int purseBefore=h.Coins,repBefore=h.Reputation,xpBefore=h.Experience;
    Test(!h.RescueActive && h.Reputation==repBefore,"rescue preview");
    Go("Наставница Эйра");Pick("Взяться за спасение");Tick();
    Reload();h=Hero();
    Test(h.RescueActive && !h.AcceptRescue() && (string)Call("GoalPlace")=="rift","signal persists");
    Go("Трещина");Capture("story-choice-"+name);
    bool well=name=="Друид";
    if(well)
    {
        Pick("К колодцу");
        int left=460;
        while(!Dialog() && left-->0) Tick();
        Test(Dialog() && HasButton("Спустить верёвку"),"old drain by foot");
        Pick("Спустить верёвку");
    }
    else Pick(h.AnswerCall);
    Test(h.WatchReturned && h.WellRoute==well && !h.RescueWatch(!well),"mutually exclusive rescue paths");
    Capture("story-found-"+name);Back();
    Reload();h=Hero();
    Test((string)Call("GoalPlace")=="guild" && h.WatchReturned && h.WellRoute==well,"rescue before report");
    if(well){WalkTo(16,27);Tick(14);Capture("story-well");}
    else {WalkTo(46,25);Tick(14);Capture("story-square");}
    Go("Гильдия");Pick("Доложить о спасении");Capture("story-report");Back();
    Reload();h=Hero();
    Test((string)Call("GoalPlace")=="nera" && !h.ConfirmRescue() && h.Reputation==repBefore+2 &&
         h.Coins==purseBefore+Chronicle.RescuePay && h.Experience==xpBefore+80,"one rescue reward after reload");
    Go("Гильдия");Test(!HasButton("Доложить о спасении"),"report cannot repeat");Back();
    Go("Дозорная Нэра");Pick("Прочитать последнюю");Capture("story-note");
    Test(h.Has("nera.spoke") && h.Leaves().Last().Id=="name","last letter");
    Pick("Оглавление");Pick("Пятая искра");Capture("story-origins");Pick("К журналу заданий");Back();
    Key(System.Windows.Input.Key.L);Tick();Test(Dialog() && HasButton("Оглавление"),"L opens notebook");Back();
    Reload();h=Hero();Test(h.Has("nera.spoke") && h.WellRoute==well,"vigil and letter persisted");
    Go("Кристальная штольня");Test(!HasButton("Повторить штольню"),"heavy run requires rest");Back();
    Go("Тарва · Постоялый двор");Pick("Спать до");Tick(3);
    Go("Кристальная штольня");Pick("Повторить штольню");Tick(2);
    Test(Fight().State.Practice && h.Energy==h.MaxEnergy,"sleep opens mine training");
    if(name=="Друид"){
       Call("ActionButton_Click",null,new RoutedEventArgs());Tick(2);
       Test(h.Bag.Single().Durability==9,"only three wins cause wear");
       Go("Кузница Торна");Pick("Открыть кузницу");
       int beforeKit=h.Coins;
       Test(!h.HasStock,"first two kits spent");
       Pick("Купить железо");Pick("Выковать •");Back();
       Test(h.Bag.Count==2 && h.Coins==beforeKit-Chronicle.SupplyPrice-h.ForgeFee,"second weapon with purchased supplies");
       var original=h.Bag.Single(x=>x.Worn).Id;
       Go("Тарва · Мастерская");Pick("Починить");Capture("atlas-atelier");
       Test(h.Bag.Single(x=>x.Id==original).Durability==12,"repaired item");
       int purse=h.Coins;
       Test(h.Bag.Single(x=>x.Id==original).AllowsRune && h.Bag.Single(x=>x.Id!=original).Quality==GearQuality.Rare,
          "only original weapon ready for inscription");
       Pick("Отдать на гравировку");Back();
       Test(h.Service==null && h.Coins==purse,"cancel free");
       Go("Тарва · Мастерская");
       h.Minutes=(h.Day-1)*1440+17*60+44;
       Pick("Отдать на гравировку");Pick("Передать за");Back();
       Test(h.Service?.Id==original && h.Bag.Count==1 && h.Coins==purse-Chronicle.EnchantFee &&
            h.HoursOpen==0,"work order and closing time");
       Key(System.Windows.Input.Key.I);Pick("Надеть");Back();
       Go("Личный дом");Reload();h=Hero();
       Test(h.Service?.Id==original && h.Region=="Дом" && h.Bag.Single().Worn,"order survives transition and load");
       Go("Выйти на улицу");Go("Тарва · Мастерская");Capture("atlas-lockbox");Pick("Забрать заказ");Tick();
       Reload();h=Hero();
       Test(h.Service==null && h.Bag.Count==2 && !h.CollectRune() &&
          h.Bag.Single(g=>g.Id==original) is {Worn:false,Rune:2} && h.Bag.Single(g=>g.Worn).Id!=original,"original returned once after hours");
       Go("Тарва · Почта");Test(HasButton("постоялому двору") && !HasButton("Вернуть расписку"),"shutters");Back();
       WalkTo(100,25);Tick(12);Capture("atlas-tarva-night");
       Go("Тарва · Постоялый двор");Pick("Спать до");Tick(3);
       Go("Рунница Сена");Pick("Урок Сены");
       Pick("Подсказка");Capture("atlas-rune-board");
       Pick("Попросить Сену");Pick("Сбросить узор");
       var puzzle=((StackPanel)w.FindName("Options")).Children.OfType<Grid>().Single()
          .Children.OfType<System.Windows.Controls.Primitives.UniformGrid>().Single();
       foreach(int i in new[]{1,2,3,3,4,5,5,5,7})
          ((Button)puzzle.Children[i]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
       Test(((StackPanel)w.FindName("Options")).Children.OfType<Button>().First().IsVisible,"manual nine-tile path");
       Capture("atlas-rune-ready");Pick("Завершить урок");
       var combatPoints=h.Points;var trades=h.Investment;int cash=h.Coins,shards=h.Shards;
       Capture("atlas-rune-transfer");Back();
       Test(h.Smith && h.Investment==trades && cash==h.Coins,"licence preview");
       Go("Рунница Сена");Pick("Стать магом");Pick("Подтвердить смену");
       Test(h.Runist && h.CraftPoints==trades/2 && h.Coins==cash-60 && h.Shards==shards+2 &&
          h.Get("Техника")==0 && h.Points==combatPoints,"licence, half and class");
       Pick("Начертание");Pick("Начертить");Pick("Огранка");Capture("atlas-runes");Back();
       Reload();h=Hero();
       Test(h.Runist && h.RuneGrade==3 && h.ShardCost==1 && h.Bag.Any(g=>g.Rune==3) &&
          h.BearId==id,"runes and bear persist");
       Go("Кузница Торна");Pick("Вернуться к кузнечному");Pick("Подтвердить смену");Back();
       Test(h.Smith && h.Investment==1 && h.Points==combatPoints && h.Bag.Count==2 &&
          h.Bag.Any(g=>g.Rune==3),"return to forge");
    }
    if(Fight()!=null){ Call("ActionButton_Click",null,new RoutedEventArgs());Tick(2); }
    Go("Архив Леты");Pick("Восстановить малый");Capture("story-bell");Back();
    Reload();h=Hero();
    Test(h.SeekingSeals && !h.RestoreBell() && h.Seals==0 && !h.SetCircle(),"restored bell, all three seats empty");
    if(h.Rank<2){Go("Гильдия");Pick("Подтвердить два заказа");Back();}
    Key(System.Windows.Input.Key.K);Tick();
    Pick("Улучшить   ·   "+h.HeroDiscipline);Pick("Улучшить   ·   "+h.HeroDiscipline);
    for(int k=0;k<3;k++) Pick("Улучшить   ·   Стойкость");
    Back();
    void Cross(string way,string action,string area)
    {
       Go(way);Pick(action);Tick(4);
       Test(h.Region==area && !Dialog(),action+" "+h.Region);
    }
    void ShowWorld(string label)
    {
       var at=new Point(h.X,h.Y);var area=h.Region;
       var nav=(WorldNavigation)Get("navigation");
       Test(nav.CanStand(h,at),"passable entry "+label);
       Tick(12);Capture("story-"+label+"-"+name);
       if(h.InChambers)
       {
           Key(System.Windows.Input.Key.M);Tick(2);
           var chart=(Canvas)((StackPanel)w.FindName("Options")).Children.OfType<Viewbox>().Single().Child;
           var boxes=new List<Rect>();
           foreach(var pin in chart.Children.OfType<Button>())
           {
               var rect=new Rect(pin.TranslatePoint(new Point(),chart),pin.RenderSize);
               Test(new Rect(chart.RenderSize).Contains(rect) && !boxes.Any(b=>b.IntersectsWith(rect)),area+" atlas "+pin.Tag);
               boxes.Add(rect);
           }
           Test(boxes.Count>=3,"local atlas markers "+area);
           if(name=="Друид")Capture("map-"+label);
           Key(System.Windows.Input.Key.M);Tick(2);
           Test(!Dialog() && h.Region==area && h.X==at.X && h.Y==at.Y,"atlas inspection has no cost or warp");
       }
       Reload();h=Hero();
       Test(area==h.Region && (at-new Point(h.X,h.Y)).Length<.001,"same region and feet after reload "+label);
    }
    void OpenReturnSpan(bool sky)
    {
       // One untouched campaign, one assisted, one with both puzzles solved.
       if(name=="Крюкарь")return;
       string place=sky?"Облачная арфа":"Цепная лебёдка";
       string label=sky?"harp":"winch";
       int xp=h.Experience,coins=h.Coins;
       bool assisted=name=="Мечник";
       Go(place);
       if(assisted)Pick(sky?"Позвать Иль":"Позвать Смотрителя");
       else
       {
           Key(System.Windows.Input.Key.D2);Tick(4);
           Test(h.OperateSpan()?.Value==0,"wrong first step "+label);
           Pick("Подсказка");Key(System.Windows.Input.Key.D1);Tick(6);Capture("span-"+label);
           Back();Reload();h=Hero();
           Test(h.OperateSpan()?.Value==(sky?1:3) && !SealMap.Extended(h),"saved move "+label);
           Go(place);
           if(sky)
           {
               Pick("Звезда");Tick(5);Key(System.Windows.Input.Key.D2);Tick(5);Pick("Звезда");
               foreach(string note in new[]{"harp-0","harp-1","harp-2"})CheckEffect(note);
           }
           else
           {
               Pick("Поднять +3");Tick(5);Pick("Поднять +3");Tick(5);Pick("Спустить −2");
           }
       }
       Tick(5);
       Test(!Dialog() && SealMap.Extended(h) && h.Experience==xp+(assisted?0:BridgeTrial.Experience) &&
           h.Coins==coins,"span reward "+label);
       ShowWorld(label);
       Test(SealMap.Extended(h) && h.OperateSpan()==null,"span stays open "+label);
       Go(place);
       Test(!HasButton("Подсказка") && !HasButton("Позвать") && h.Experience==xp+(assisted?0:BridgeTrial.Experience),
           "no second bridge reward "+label);
       Pick(sky?"По мосту":"По настилу");
       bool crossed=false;
       for(int i=0;i<220 && Get("destination")!=null;i++)
       {
           Tick();
           crossed|=Province.Terrain(h.Region,WorldNavigation.Cell(h.X),WorldNavigation.Cell(h.Y))=='s';
       }
       Test(crossed && Dialog() && HasButton(sky?"Спуститься в Ирден":"Подняться в штольню"),"crossed span "+label);
       Back();
    }
    void WinSeal(SealRoom room,string place)
    {
       var spec=SealArena.For(room);
       Go(place);
       int coins=h.Coins,energy=h.Energy,price=h.JourneyPrice(room);
       Pick("Войти   ·   "+spec.Title);Tick(3);
       f=Fight();
       Test(f?.State.Seal==room && h.Energy==energy-price && !h.HasWon(room),"enter "+spec.Title);
       bool escorts=room is SealRoom.Choir or SealRoom.Foundry;
       Test(f.Remaining==(escorts?2:1),"correct formation "+room+" "+name);
       Capture("story-"+room+"-"+name);
       bool inspected=false,phase=false;
       for(int t=0;!f.Won && t<55;t++)
       {
           if(f.State.Strike.HasValue && !inspected)
           {
               inspected=true;
               var mark=f.State.Strike;var pattern=f.State.StrikePattern;
               Reload();h=Hero();f=Fight();
               Test(f.State.Strike==mark && f.State.StrikePattern==pattern && f.Marked(mark.Value) && f.State.Seal==room,
                   "telegraph restored "+room);
               Capture("story-threat-"+room+"-"+name);
           }
           if(!phase && f.Resonating && f.State.Strike.HasValue)
           {
               phase=true;
               if(room==SealRoom.Ancient){System.Threading.Thread.Sleep(680);Tick();Capture("story-ancient-phase-"+name);}
           }
           int turn=f.State.Turn;
           AscentPilot.Turn(h,f,Click,Skill,()=>{Key(System.Windows.Input.Key.E);Tick();},
               ()=>{Key(System.Windows.Input.Key.T);Tick();});
           if(Fight()==null || f.State.Turn==turn)throw new Exception($"Stalled in {room} as {name} • {f.Feedback}, {f.State.Hp} hp / {f.State.EnemyHp}");
       }
       Test(f.Won && !h.HasWon(room) && h.Coins==coins && Fight()!=null,"won, await manual gate "+room);
       Reload();h=Hero();f=Fight();
       Test(f.Won && !h.HasWon(room) && h.Coins==coins && f.State.Seal==room,"cleared reload "+room);
       ThroughGate();
       Test(h.HasWon(room) && Fight()==null && h.Coins==coins+spec.Coins && !h.MayEnter(room),"claimed once "+room);
       Capture("story-collected-"+room);Back();
       Reload();h=Hero();
       Test(h.Coins==coins+spec.Coins && !h.MayEnter(room) && h.HasWon(room),"single token after load");
    }
    Cross("Трещина","Спуститься в святилище",Chronicle.Sanctuary);
    Go("Ритуальный круг");Test(!HasButton("Вложить три"),"early circle cannot start finale");Back();
    Cross("Лестница на Старую","Подняться на Старую","Долина");
    WinSeal(SealRoom.Stone,"Пещера звона");
    Go("Звонница Ирдена");Pick("Позвонить в малый");Back();
    ShowWorld("stairs");
    Cross("Звонница Ирдена","Подняться в Рай",SealMap.Sky);
    ShowWorld("sky");
    WinSeal(SealRoom.Choir,"Галерея ветра");
    OpenReturnSpan(true);
    Go("Замок витража");Pick("Подсказка");Capture("story-glass");
    Key(System.Windows.Input.Key.D3);Tick();Back();Reload();h=Hero();
    Test(h.ResumeTrial(true).Glyph(2)==1 && !h.Has("glass.open"),"partial glass saved on return");
    Go("Замок витража");Pick("Подсказка");Capture("story-glass-resume");Pick("Сбросить");
    int beforeLock=h.Coins;
    if(name=="Крюкарь") Pick("Позвать Певчую");
    else {Pick("Руна 1");Pick("Руна 2");Pick("Руна 2");}
    Tick(12);Test(h.Has("glass.open") && h.Coins==beforeLock+(name=="Крюкарь"?0:12),"vitreous lock");
    ShowWorld("glass-open");
    WinSeal(SealRoom.Prism,"Сад призм");
    Cross("Лестница в Ирден","Спуститься в Ирден","Долина");
    Test(h.Seals==2 && !h.MissingSeals.Contains("свет") && h.Tired,"two seals, sleep required");
    Go("Тарва · Постоялый двор");Pick("Спать до");Tick(2);
    Go("Кристальная штольня");Pick("Установить ключ");Back();
    Reload();h=Hero();
    Test(h.Has("lift.open") && h.Has("stair.open") && h.Has("glass.open"),"permanent stair, lift, shortcut");
    Cross("Кристальная штольня","Спуститься в Ад",SealMap.Forge);
    ShowWorld("hell");
    WinSeal(SealRoom.Foundry,"Литейная");
    Go("Клапаны Тартара");Pick("Подсказка");Capture("story-valves");Pick("Клапан 2");Back();Reload();h=Hero();
    Test(h.ResumeTrial(false).SaveWheels().SequenceEqual(new[]{0,1,0,1}) && !h.Has("valves.open"),"partial valves saved on return");
    Go("Клапаны Тартара");Pick("Подсказка");Capture("story-valves-resume");Pick("Сбросить");
    beforeLock=h.Coins;
    if(name=="Друид") Pick("Позвать Смотрителя");
    else {Pick("Клапан 1");Pick("Клапан 3");}
    Tick(12);Test(h.Has("valves.open") && h.Coins==beforeLock+(name=="Друид"?0:12),"steam lock");
    ShowWorld("valves-open");
    OpenReturnSpan(false);
    WinSeal(SealRoom.Ember,"Жерло");
    Cross("Подъёмник в штольню","Подняться в штольню","Долина");
    Go("Тарва · Постоялый двор");Pick("Спать до");Tick(2);
    Test(h.Seals==3 && !h.Tired && h.Has("valves.open"),"three seals");
    Cross("Трещина","Спуститься в святилище",Chronicle.Sanctuary);
    ShowWorld("sanctuary");
    Go("Четвёртый фонарь");Back();
    Go("Ритуальный круг");Pick("Вложить три");Tick(4);
    ShowWorld("ritual");
    WinSeal(SealRoom.Ancient,"Дверь Сердца");
    Go("Дверь Сердца");Pick("Обратить тягу");Pick("Обдумать ещё раз");Capture("story-ending");Back();
    Reload();h=Hero();Test(!h.Ended && h.Has("ancient.free") && h.Has("circle.ready"),"decision deferred across restart");
    int rep=h.Reputation,xp=h.Experience;
    bool keep=name!="Друид";
    Go("Дверь Сердца");Pick(keep?"Обратить тягу":"Разомкнуть круг");Pick("Подтвердить решение");Capture("story-choice-final-"+name);Back();
    Cross("Лестница на Старую","Подняться на Старую","Долина");
    ShowWorld("homecoming");
    Go("Гильдия");Pick("Последняя страница");Capture("story-epilogue-"+name);Back();
    Reload();h=Hero();
    Test(h.Has("witness.home") && h.Beating==keep && h.Ended && !h.DecideHeart(!keep) && h.Reputation==rep+5 &&
        h.Experience==xp+140 && h.BearId==id,"persistent ending "+name+" "+h.EndingName);
    Go("Дозорный Орен");
    Test(string.Join(" ",(List<string>)Get("speechPages"))==h.DutyLine("oren").Split('·').Last().Trim() &&
        HasButton(h.EndingName),"Oren in the street after restart "+name);
    Pick("Перечитать");Capture("oren-ending-"+name);Back();
    Go("Гильдия");Back();Test(h.Reputation==rep+5 && h.Experience==xp+140,"no repeat ending");
    Go("Велис · Почтовая станция");
    int purseAfter=h.Coins;
    Pick("Нанять коня");Tick(2);
    Test(h.Hired && !h.Mounted && h.Coins==purseAfter-9,"rental by reputation");
    WalkTo(70,25);Tick(14);Capture("post-horse-"+name);
    Reload();h=Hero();
    Test(h.Hired && h.Mounted && h.Pace>5,"mounted bridge + load");
    Go("Тарва · Почтовая станция");Tick();
    int minute=h.Minutes;
    Pick("Повозка в Велис");Pick("Остаться на станции");
    Test(h.Coins==purseAfter-9 && h.Minutes==minute,"no charge after review on known road");
    Pick("Повозка в Ирден");Capture("post-confirm");
    Test(!h.Mounted && h.Coins==purseAfter-9 && h.Minutes==minute,"price preview");
    Pick("Оплатить поездку");Tick();Pick("Пропустить");Tick();
    Test(h.X==161 && h.Y==26 && h.Minutes==minute+60 && h.Coins==purseAfter-27,"skip without skipping time");
    Reload();h=Hero();
    Test(h.X==161 && h.Y==26 && h.Minutes==minute+60 && h.Coins==purseAfter-27 && h.BearId==id,
         "arrival saved and debited once");
    if(name=="Мечник"){
        Go("Ирден · Почтовая станция");Pick("Повозка в Велис");Pick("Оплатить поездку");
        System.Threading.Thread.Sleep(1700);Tick(2);
        Test(h.X==51 && !Dialog() && h.Coins==purseAfter-57,"long carriage auto-arrival");
    }
    Key(System.Windows.Input.Key.Escape);Pick("Сохранить и выйти");
 }
 w.Close();
 }}
