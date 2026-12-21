using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LabyrinthOfAncients;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;

// Wall-clock rehearsal. The actual dispatcher animates the map and every approach.
internal static class ShowcasePlaythrough
{
    internal static void Run(MainWindow w, string output,bool trade)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var clock = Stopwatch.StartNew();
        var trace = Path.Combine(output,trade?"showcase-trade.txt":"showcase-route.txt");
        File.WriteAllText(trace,"");
        void Log(string message)
        {
            string line=$"{clock.Elapsed:mm\\:ss}   {message}";
            Console.WriteLine(line);
            File.AppendAllText(trace,line+Environment.NewLine);
        }
        void Test(bool ok,string message)
        {
            if(!ok) throw new InvalidOperationException(message);
            Log(message);
        }
        object? Call(string method,params object?[] values) => typeof(MainWindow).GetMethod(method,flags)!.Invoke(w,values);
        object? Get(string name) => typeof(MainWindow).GetField(name,flags)!.GetValue(w);
        Chronicle Hero() => (Chronicle)Get("story")!;
        CaveEncounter Fight() => (CaveEncounter)Get("fight")!;
        void HearTrack(string key)
        {
            var (actual,frames,starved)=((GameAudio)Get("gameAudio")!).Monitor();
            Test(actual==key && frames>44100 && starved==0,
                $"WPF • {actual} • {frames/44100d:0.00} с • потеряно кадров {starved} • ожидался {key}");
        }
        void Wait(double seconds)
        {
            var frame = new DispatcherFrame();
            var timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(seconds) };
            timer.Tick += (_,_)=>{timer.Stop();frame.Continue=false;};
            timer.Start();
            Dispatcher.PushFrame(frame);
        }
        void Capture(string name)
        {
            w.UpdateLayout();
            var root=(Grid)w.Content;
            var bitmap=new RenderTargetBitmap((int)root.ActualWidth,(int)root.ActualHeight,96,96,PixelFormats.Pbgra32);
            bitmap.Render(root);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var stream=File.Create(Path.Combine(output,"showcase-"+name+".png"));encoder.Save(stream);
        }
        void Press(Key key, double seconds=3)
        {
            Call("JourneyKey",key);
            Wait(seconds);
        }
        void Pick(string text, double seconds=4)
        {
            // A covered window may skip WPF's render pass. Resolve the new
            // ScrollViewer contents before testing their effective visibility.
            w.UpdateLayout();
            var button=((StackPanel)w.FindName("Options")).Children.OfType<Button>()
                .FirstOrDefault(b=>b.IsVisible && b.IsEnabled && b.Content is TextBlock t && t.Text.Contains(text));
            button??=BagActions.Select((StackPanel)w.FindName("Options"),text);
            if (button==null)
            {
                Capture("failure");
                var options=((StackPanel)w.FindName("Options")).Children.OfType<Button>()
                    .Select(b=>$"{(b.Content as TextBlock)?.Text} (visible={b.IsVisible}, enabled={b.IsEnabled})");
                throw new InvalidOperationException($"Не найдена кнопка {text}. {((TextBlock)w.FindName("SheetTitle")).Text} • {string.Join(" / ",options)}");
            }
            button.BringIntoView();
            Wait(.45);
            w.UpdateLayout();
            var scroll=(ScrollViewer)w.FindName("SheetScroll");
            var center=button.TranslatePoint(new Point(button.ActualWidth/2,button.ActualHeight/2),scroll);
            if(!new Rect(scroll.RenderSize).Contains(center) || !button.IsVisible || !button.IsEnabled)
                throw new InvalidOperationException($"Кнопка вне окна {text} ({center}).");
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Log(text);
            if(seconds>0)Wait(seconds);
        }
        void Go(string title)
        {
            var direct=(Button)w.FindName("RouteButton");
            if(direct.IsVisible && direct.IsEnabled && Get("displayedStop") is Landmark next &&
                next.Title.Contains(title) && !((Grid)w.FindName("Shade")).IsVisible)
            {
                Log(direct.Content+" • "+title);
                bool alreadyThere=Call("Nearby") is Landmark local && local.Id==next.Id;
                direct.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if(alreadyThere)
                {
                    Wait(4);
                    Test(Get("destination")==null && ((Grid)w.FindName("Shade")).IsVisible &&
                        ((WorldNavigation)Get("navigation")!).CanInteract(Hero(),new Point(Hero().X,Hero().Y),(Point)Call("PositionOf",next)!) &&
                        ((TextBlock)w.FindName("SheetTitle")).Text.Contains(title),"Взаимодействие на месте • "+title);
                    return;
                }
            }
            else
            {
                Press(Key.J,2.4);
                var menu=((StackPanel)w.FindName("Options")).Children.OfType<Button>();
                if(!menu.Any(b=>b.Content is TextBlock t && t.Text.Contains(title)) &&
                    menu.Any(b=>b.Content is TextBlock t && t.Text=="Все маршруты"))Pick("Все маршруты",.65);
                Pick(title,0);
            }
            var expected=Get("destination") as Landmark;
            if(expected==null || !expected.Title.Contains(title))
                throw new InvalidOperationException($"Журнал отправил к «{expected?.Title}» вместо «{title}».");
            var start=clock.Elapsed;
            while(Get("destination") is Landmark actual && (clock.Elapsed-start).TotalSeconds<36)
            {
                if(actual.Id!=expected.Id)throw new InvalidOperationException($"Маршрут {expected.Id} сменился на {actual.Id}.");
                Wait(.1);
            }
            if(Get("destination")!=null) throw new TimeoutException(title);
            if(expected.Id=="guild")
            {
                var pos=(Point)Call("PositionOf",expected)!;
                var from=new Point(Hero().X,Hero().Y);
                var nav=(WorldNavigation)Get("navigation")!;
                Test(nav.CanInteract(Hero(),from,pos) && ((TextBlock)w.FindName("SheetTitle")).Text.Contains("Гильдия"),
                    $"У Вельта • {from.X:0.0}, {from.Y:0.0} • {((TextBlock)w.FindName("SheetTitle")).Text}");
            }
            Wait(4);
            if(title!="Выйти на улицу" && !((Grid)w.FindName("Shade")).IsVisible)
                throw new InvalidOperationException($"Не удалось подойти к «{title}» в {Hero().X:0.00}, {Hero().Y:0.00}. {((TextBlock)w.FindName("StatusLine")).Text}");
        }
        void Click(GridPosition at)
        {
            Call("SelectCell", Call("Arena",at));
            Wait(2.6);
        }
        string folder=Path.Combine(AppContext.BaseDirectory,"SaveData");
        Directory.CreateDirectory(folder);
        string Fingerprint()=>string.Join("|",Directory.GetFiles(folder,"world-v1-*").OrderBy(p=>p)
            .Select(p=>Path.GetFileName(p)+"/"+Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p)))+"/"+File.GetLastWriteTimeUtc(p).Ticks));
        foreach(string role in new[]{"Мечник","Друид","Крюкарь"})
        {
            var path=Path.Combine(folder,$"world-v1-{role}.json");
            if(!File.Exists(path)) new Chronicle {Name=role,Coins=701,Reputation=12}.Save(path);
        }
        string baseline=Fingerprint();
        w.Width=w.MinWidth;w.Height=w.MinHeight;
        Wait(2);
        var demo=((Grid)w.FindName("MainMenuOverlay")).FindName("ShowcaseButton") as Button;
        if (demo==null || !demo.IsVisible) throw new InvalidOperationException("Нет входа из меню");
        demo.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Wait(5);
        Capture("pick");Pick("Мечник");
        Capture("home");
        Test(Hero().Coins==120 && Hero().Region=="Дом" && (bool)Get("showing")! && (bool)Get("activeJourney")!,
            $"Начало временной истории • {Hero().Name} • {Hero().Region} • {Hero().Coins} м. • показ {Get("showing")} • игра {Get("activeJourney")}");
        for (int i=0;i<2;i++)
        {
            Go("Угол героя");Pick("Тренировка у груши");
        }
        Test(Hero().TrainingStage==4,"Две тренировки до четвёртой ступени");
        Capture("trained");
        HearTrack(GameAudio.Velis);
        Go("Выйти на улицу");
        Wait(2);Capture("street");
        Go("Наставница Эйра");Pick("Начать урок",2);Press(Key.D1,2);Capture("windup");Press(Key.Q,2);Capture("mentor");Pick("Вернуться");
        Go("Доска заказов");Capture("board");Pick("Принять заказ");
        Go("Засов заставы");Pick("Поднять засов");
        Go("Пещера звона");Pick("Войти в пещеру");
        HearTrack(GameAudio.Encounter);
        Click(new(4,6));Capture("danger");Press(Key.Q);
        Test(Fight().Result==StrikeResult.Block,"Щит изменил удар");
        int count=0;
        while(!Fight().Won && count++<20)
        {
            var f=Fight();
            var e=f.Enemy.Position;
            if(Math.Abs(e.X-f.Player.X)+Math.Abs(e.Y-f.Player.Y)<=f.AttackRange) Click(e);
            else
            {
                var path=f.Grid.FindPath(f.Player.X,f.Player.Y,e.X,e.Y,Array.Empty<UnitBase>());
                Click(path[Math.Min(2,path.Count-2)]);
            }
        }
        Test(Fight().Won && !Hero().Has("watch.badge"),"Врата открылись, автоматического выхода нет");
        Capture("cleared");
        while(!Fight().CanExit && count++<40)
        {
            var f=Fight();
            var gate=f.Grid.Room.Exit;
            var path=f.Grid.FindPath(f.Player.X,f.Player.Y,gate.X,gate.Y,Array.Empty<UnitBase>());
            Click(path[Math.Min(2,path.Count-1)]);
        }
        Press(Key.F);Test(Hero().Has("watch.badge"),"Жетон получен у врат");
        Go("Гильдия");Pick("Сдать жетон");Capture("reward");
        HearTrack(GameAudio.Velis);
        Test(Hero().Reputation==3 && Hero().Coins==275 && Fingerprint()==baseline,"Награда, проверены исходные слоты");
        if(trade)
        {
            int before=Hero().Coins, bid=Hero().TrophyPurse();
            Pick("К Торну",0);
            var arrival=clock.Elapsed;
            while(Get("destination")!=null && (clock.Elapsed-arrival).TotalSeconds<30)Wait(.1);
            Test(Get("destination")==null && Hero().Coins==before && bid>0,"Торн не покупает без согласия");
            Pick("Выбрать трофеи",2);Capture("trade");
            Pick("Продать выбранное",2);
            Test(Hero().Coins==before+bid && Hero().TrophyPurse()==0 && Hero().Get("Медный лом")==2 &&
                Fingerprint()==baseline,"Подтверждена продажа трофея, лом сохранён");
        }
        Pick("Вернуться");
        Go("Доска заказов");Pick("Принять заказ «Клинок");
        Go("Кузница Торна");Pick("Стать учеником");Pick("Разогреть");Pick("Придать форму");Pick("Закалить");
        Pick("Техника");Pick("Техника");
        Pick("Выковать клинок Леты");Pick("Выковать •");Capture("forge");
        Test(Hero().Bag.Any(g=>g.Slot=="Оружие" && !g.Worn),"Личное оружие в сумке");
        Pick("Вернуться");Press(Key.I);Capture("bag");Pick("Надеть");Pick("Вернуться");
        Test(Hero().Bag.Any(g=>g.Slot=="Оружие" && g.Worn),"Экипирован личный клинок");
        Go("Архив Леты");Pick("Передать заказной");Capture("archive");Pick("Вернуться");
        Go("Гильдия");Pick("Подтвердить два заказа");Pick("Вернуться");
        Test(Hero().Rank==2,"Подтверждён ранг D");
        if(trade)
        {
            Go("Тарва · Почта");Pick("Взять посылку");
            Go("Кузница Торна");Pick("Отдать посылку");
            Go("Тарва · Почта");Pick("Вернуть расписку");Capture("receipt");Pick("Вернуться");
            Go("Тарва · Постоялый двор");Pick("Спать до");
            Go("Рунница Сена");Pick("До эпического");Pick("Нанести руну");Capture("irden");Pick("Вернуться");
            Test(Hero().Has("inlay") && Hero().Reputation==7,"Доставка и руна");
        }
        else
        {
            Press(Key.Escape,1.3);
            Pick("Эпизод   ·   Три печати",1.3);
            Capture("jump");
            Pick("Начать эпизод",2);
            Test((bool)Get("showing")! && Hero().Seals==3 && !Hero().Has("circle.ready"),"Предыстория временного эпизода");
            Test(Fingerprint()==baseline,"Слоты кампании при переходе к трём печатям");
            Press(Key.F,2);
            Pick("Спуститься в святилище",2);
            Go("Ритуальный круг");Pick("Вложить три",2);Capture("ritual");
            Test(Hero().Has("circle.ready") && clock.Elapsed.TotalMinutes<5,"Дверь Древнего открыта до пятой минуты");
            Go("Дверь Сердца");Pick("Войти   ·   Зал Древнего");Capture("ancient");
            HearTrack(GameAudio.Keeper);
            Test(Fight().State.Seal==SealRoom.Ancient,"Сражение в зале Древнего");
            count=0;
            while(!Fight().Won && count++<40)
            {
                var f=Fight();
                var enemy=f.Enemy.Position;
                if(f.HealAmount>0 && f.State.Hp*2<f.State.MaxHealth) Press(Key.T,2.1);
                else if(f.Marked(f.Player) && f.CounterDamage>0) Press(Key.Q,2.1);
                else if(Math.Abs(enemy.X-f.Player.X)+Math.Abs(enemy.Y-f.Player.Y)==1) Click(enemy);
                else
                {
                    var path=f.Grid.FindPath(f.Player.X,f.Player.Y,enemy.X,enemy.Y,Array.Empty<UnitBase>());
                    Click(path[Math.Min(2,path.Count-2)]);
                }
            }
            Test(Fight().Won && !Hero().Has("ancient.free"),"Победа, решение ещё не принято");
            while(!Fight().CanExit && count++<60)
            {
                var f=Fight();
                var gate=f.Grid.Room.Exit;
                var path=f.Grid.FindPath(f.Player.X,f.Player.Y,gate.X,gate.Y,Array.Empty<UnitBase>());
                Click(path[Math.Min(2,path.Count-1)]);
            }
            Press(Key.F,2);Pick("Вернуться",2);
            Go("Дверь Сердца");Pick("Обратить тягу");Capture("decision");Pick("Подтвердить решение");
            Pick("Вернуться",1);
            Go("Лестница на Старую");Pick("Подняться на Старую");Capture("epilogue");
            Go("Гильдия");Pick("Вернуться",1);
            Test(Hero().Beating && Hero().Has("witness.home") && Fingerprint()==baseline,"Финал и эпилог без записи кампании");
        }
        Press(Key.Escape);Pick("Перезапустить показ");
        Test(Hero().Region=="Дом" && Hero().Rank==0 && Hero().Reputation==0 && Hero().Training==0,"Быстрый перезапуск");
        Press(Key.Escape);Pick("Завершить показ");
        Test(((Grid)w.FindName("MainMenuOverlay")).IsVisible && Fingerprint()==baseline,
            "Три файла кампании идентичны по SHA-256, именам и времени записи");
        Test(clock.Elapsed.TotalMinutes is >=5 and <=10,"Длительность показа от пяти до десяти минут");
    }
}
