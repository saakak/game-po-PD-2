using System.Buffers;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Reflection;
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
using NAudio.Wave;

// QA build only. Capture only the WPF root and this game's audio buffers.
// No desktop recording. The campaign clip shows separate test chapters.
// The descent clip plays a fresh, seeded short run continuously at game speed.
internal static class GameplayClip
{
    internal static void Record(MainWindow w,string output,string encoder,string scenario)
    {
        bool descent=scenario=="descent-clip",mastery=scenario=="mastery-clip",skills=scenario=="skills-clip",
             roads=scenario=="roads-clip",craft=scenario=="craft-clip",lake=scenario=="lake-clip",
             groups=scenario=="groups-clip",tower=scenario=="tower-clip",mentor=scenario=="mentor-clip";
        int captureSeconds=descent || roads || craft || groups || tower || mentor?120:64;
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        // Use the compact HUD for the close-up battle reel.
        int width=scenario=="legends-clip"?1120:1280,height=scenario=="legends-clip"?688:720;
        const int fps=25;
        object? Call(string method,params object?[] values)=>typeof(MainWindow).GetMethod(method,flags)!.Invoke(w,values);
        object? Get(string name)=>typeof(MainWindow).GetField(name,flags)!.GetValue(w);
        var mix=(GameAudio)Get("gameAudio")!;
        var root=(Grid)w.Content;
        w.Width+=width-root.ActualWidth;
        w.Height+=height-root.ActualHeight;
        w.UpdateLayout();
        if(Math.Abs(root.ActualWidth-width)>1 || Math.Abs(root.ActualHeight-height)>1)
            throw new InvalidOperationException($"Unexpected WPF viewport {root.RenderSize}");
        var info=new ProcessStartInfo(encoder){RedirectStandardInput=true,UseShellExecute=false,CreateNoWindow=true};
        foreach(string value in new[]{"-loglevel","error","-nostdin","-y","-f","rawvideo","-pix_fmt","bgra","-s",$"{width}x{height}","-r",fps.ToString(),
            "-i","pipe:0","-an","-c:v","libx264","-threads","3","-preset","veryfast","-crf","15","-pix_fmt","yuv420p",Path.Combine(output,"game.mp4")})
            info.ArgumentList.Add(value);
        using var video=Process.Start(info)!;
        using var sink=video.StandardInput.BaseStream;
        var image=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        int frameBytes=width*height*4;
        // Raw frames are several megabytes. Keep pipe back pressure off the
        // UI thread, cap memory and return every frame after the writer is done.
        using var queue=new BlockingCollection<(byte[] Pixels,int Repeat)>(5);
        var writer=Task.Factory.StartNew(()=>{
            foreach(var (pixels,repeat) in queue.GetConsumingEnumerable())
            {
                try
                {
                    for(int i=0;i<repeat;i++)sink.Write(pixels,0,frameBytes);
                }
                finally{ArrayPool<byte>.Shared.Return(pixels);}
            }
        },TaskCreationOptions.LongRunning);
        void Send(byte[] pixels,int repeat)
        {
            while(!queue.TryAdd((pixels,repeat),100))
                if(writer.IsCompleted)writer.GetAwaiter().GetResult();
        }
        byte[]? previous=null;
        int written=0,actual=0,largestGap=0;
        // Clock screenshots from completed audio buffers. Dispatch without
        // ever waiting on the UI on the WinMM thread.
        int lastRequested=0,pending=0;
        void RecordFrame()
        {
            int due=(int)(mix.CaptureFrames*(long)fps/44100)+1;
            if(due<=written)return;
            if(due-written>3)Console.WriteLine($"Recorder gap at {due/(double)fps:0.00}s: {due-written-1} frames");
            largestGap=Math.Max(largestGap,due-written-1);
            // Preserve wall time even if a UI frame took longer than a video interval.
            if(previous!=null)Send(previous,due-written);
            previous=ArrayPool<byte>.Shared.Rent(frameBytes);
            w.UpdateLayout();
            image.Clear();image.Render(root);
            image.CopyPixels(previous,width*4,0);
            written=due;actual++;
        }
        void Wait(double seconds)
        {
            var next=new DispatcherFrame();
            var timer=new DispatcherTimer(DispatcherPriority.Normal){Interval=TimeSpan.FromSeconds(seconds)};
            timer.Tick+=(_,_)=>{timer.Stop();next.Continue=false;};
            timer.Start();Dispatcher.PushFrame(next);
        }
        void Beat(string title)=>Console.WriteLine($"{mix.CaptureFrames/44100d:0.00} s    {title}");
        CaveEncounter Fight()=>(CaveEncounter)Get("fight")!;
        void Begin(string hero,bool street=false)
        {
            Beat(hero);
            Call("Showcase_Click",null,new RoutedEventArgs());
            var state=new Chronicle{Name=hero,Region="Долина",X=street?8:64,Y=street?24:22,Minutes=590};
            state.Flags.UnionWith(["awake","door","watch.taken"]);
            state.Add(state.Technique);
            if(hero=="Друид")
            {
                state.BearGrowth=3;state.BearHp=state.BearMax;
                state.Flags.UnionWith(["cub.fed","inlay"]);
            }
            Call("Begin",state);
            if(!street)Call("StartFight");
        }
        void Click(GridPosition at,double seconds=.85)
        {
            var location=Call("Arena",at);
            typeof(MainWindow).GetField("cursor",flags)!.SetValue(w,location);
            Wait(.15);
            Call("SelectCell",location);
            Wait(seconds);
        }
        void KeyPress(Key key,double seconds=.94)
        {
            Call("JourneyKey",key);Wait(seconds);
        }
        void Check(string sound){if(mix.Heard(sound)==0)throw new InvalidOperationException($"Missing {sound}");}
        void Finish()
        {
            var f=Fight();
            for(int i=0;i<12 && !f.Won;i++)
            {
                var cell=f.Enemy.Position;
                if(Math.Abs(f.Player.X-cell.X)+Math.Abs(f.Player.Y-cell.Y)<=f.AttackRange)Click(cell,.58);
                else
                {
                    var path=f.Grid.FindPath(f.Player.X,f.Player.Y,cell.X,cell.Y,Array.Empty<UnitBase>());
                    Click(path[Math.Min(2,path.Count-2)],.5);
                }
            }
            if(!f.Won)throw new Exception("combat");
            Beat("Зачистка");
            Wait(.87);
            for(int i=0;i<10 && !f.CanExit;i++)
            {
                var cell=f.Grid.Room.Exit;
                var path=f.Grid.FindPath(f.Player.X,f.Player.Y,cell.X,cell.Y,Array.Empty<UnitBase>());
                Click(path[Math.Min(2,path.Count-1)],.44);
            }
            if(!f.CanExit)throw new Exception("gate");
            KeyPress(Key.F,1.3);
            Check("gate");
        }
        // Enter the first prepared room before recording. The character
        // chooser and cold WPF layout are not part of this combat clip.
        if(scenario=="legends-clip")
        {
            Call("Campaign_Click",null,new RoutedEventArgs());
            w.UpdateLayout();
            PrepareLegend("Друид","abysmal",SealRoom.Prism,s=>{s.EnemyHp=128;s.Hp-=24;});
        }
        Wait(.9);
        mix.BeginCapture(captureSeconds);
        RecordFrame();
        mix.CaptureUpdated=sample=>{
            int due=(int)(sample*(long)fps/44100);
            if(lastRequested==due)return;
            lastRequested=due;
            if(Interlocked.Exchange(ref pending,1)!=0)return;
            // Queue at most one upcoming capture. The game fallback has the
            // same priority so recording cannot starve the movement clock.
            w.Dispatcher.BeginInvoke(DispatcherPriority.Render,new Action(()=>{
                Volatile.Write(ref pending,0);
                if(mix.CaptureUpdated!=null)RecordFrame();
            }));
        };
        try
        {
            if(descent) RecordDescent(w,mix,Wait,Beat);
            else if(scenario=="legends-clip") Legends();
            else if(groups) GroupTrip();
            else if(craft || lake || mentor) CraftTrip();
            else if(roads || tower) RoadTrip();
            else if(skills) SkillGuide();
            else if(mastery) Mastery();
            else Campaign();
            RecordFrame();
            if(mix.CaptureFrames>=captureSeconds*44100)throw new Exception("Audio buffer full before last scene");
        }
        finally
        {
            mix.CaptureUpdated=null;
            if(previous!=null)Send(previous,1);
            queue.CompleteAdding();
            writer.GetAwaiter().GetResult();
            sink.Close();
            video.WaitForExit();
            var (audio,len)=mix.EndCapture();
            using var wave=new WaveFileWriter(Path.Combine(output,"mix.wav"),new WaveFormat(44100,16,2));
            wave.WriteSamples(audio,0,len);
            Console.WriteLine($"WPF {actual}/{written} frames, max skipped {largestGap} · {len/88200d:0.00}s · {mix.Monitor().Starved} missing samples");
        }
        if(video.ExitCode!=0 || written<500 || actual<.82*written || mix.Monitor().Starved>0)
            throw new Exception("Incomplete clip");

        // Use the live animated examples and descriptions from the guide. Never
        // change the simulation clock, speed or cooldowns to record the guide.
        void SkillGuide()
        {
            string Info(string method,params object[] values)=>(string)typeof(MainWindow)
                .GetMethod(method,BindingFlags.NonPublic|BindingFlags.Static)!.Invoke(null,values)!;
            void Example(HeroClass heroClass,string key,OracleSpell? spell=null)
            {
                string name=Info("GetSkillDisplayName",heroClass,key,"");
                string details=Info("GetSkillPreviewDescription",heroClass,key);
                Beat(spell?.ToString()??name);
                Call("StartExample",heroClass,key,name,details,spell);
                Wait(1.69);
                if((int)Get("soundIndex")!<=0 || (double)Get("previewPhase")!<.65)
                    throw new Exception($"Missing guide animation or cue: {heroClass} {key} {spell}");
                Call("CloseSkillPreview_Click",null,new RoutedEventArgs());
            }
            Wait(.75);
            foreach(var kind in Enum.GetValues<HeroClass>())
            foreach(string k in SkillCatalog.GetSkillsForClass(kind).Keys)
                if(k!="CAST")Example(kind,k);
            foreach(var spell in Enum.GetValues<OracleSpell>())Example(HeroClass.AbyssOracle,"CAST",spell);
            Wait(.85);
        }

        // Seven reproducible campaign positions. Change only the starting
        // snapshot between shots, never the active turn or animation clock.
        CaveEncounter PrepareLegend(string role,string weapon,SealRoom room,Action<CaveState> arrange)
        {
            var h=new Chronicle{Name=role,Region="Долина",Rank=3,Experience=800,Minutes=638};
            h.Flags.UnionWith(["awake","door","cub.fed","pass."+room]);
            h.Add(h.Mastery);
            var p=Outfitting.Find(weapon)!;
            h.Bag.Add(new Gear{Name=p.NameFor(h),Blueprint=p.Id,Slot=p.Slot,Power=p.Power,
                Quality=GearQuality.Legendary,Worn=true});
            var state=room==SealRoom.None?new CaveEncounter(h,3).State:new CaveEncounter(h,seal:room).State;
            state.Player=new(4,6);
            state.Enemy=new(5,6);
            state.Cub=null;
            state.TrapArmed=false;
            state.Turn=4;
            arrange(state);
            Beat(role+" · "+p.Title);
            typeof(MainWindow).GetField("cursor",flags)!.SetValue(w,new Point(-32,-32));
            Call("Begin",h);
            Wait(1.13);
            return Fight();
        }
        void Legends()
        {
            void Evade(CaveEncounter f,double delay=1.5)
            {
                if(f.Signature==0 || f.SafeStep(f.Steps()) is not {} p)throw new Exception("No special tell");
                Click(p,delay);
                if(f.Result!=StrikeResult.Miss || !f.ChimeReady)throw new Exception("Miss not caught");
            }
            void ShowPulse(CaveEncounter f,string cue)
            {
                if(f.Pulses.Count==0)throw new Exception("Missing power "+f.Relic);
                Check(cue);
            }
            var duel=Fight();
            Wait(1.25);
            Click(duel.Leader.Position,1.9);
            Evade(duel);
            KeyPress(Key.R,.62);
            typeof(MainWindow).GetField("cursor",flags)!.SetValue(w,Call("Arena",duel.Leader.Position));
            Wait(1.22);
            Click(duel.Leader.Position,1.66);
            ShowPulse(duel,"heal");
            duel=PrepareLegend("Крюкарь","watchfire",SealRoom.Ember,s=>s.EnemyHp=140);
            Click(duel.Leader.Position,1.7);
            Evade(duel,1.87);ShowPulse(duel,"fire");
            duel=PrepareLegend("Мечник","vigil",SealRoom.Stone,s=>{s.Hp=6;s.EnemyHp=128;});
            Click(duel.Leader.Position,1.76);
            if(duel.Signature==0)throw new Exception("No horns");
            Click(duel.Leader.Position,1.8);ShowPulse(duel,"QQE_MoltenArmor");
            if(duel.State.Hp!=1)throw new Exception("Vow");
            Click(duel.Leader.Position,1.2);
            duel=PrepareLegend("Мечник","moonbow",SealRoom.Ancient,s=>{s.Player=new(1,6);s.EnemyHp=173;});
            Click(new(3,6),2.13);
            if(!duel.MoonReady || duel.Signature==0)throw new Exception("Moon reach");
            Click(duel.Leader.Position,1.72);ShowPulse(duel,"frost");
            duel=PrepareLegend("Крюкарь","brand",SealRoom.None,s=>{
                s.WeaponMemory=new("brand",2);
                s.Player=new(2,6);s.Enemy=new(6,6);
                s.Guards![0].At=new(6,7);s.Guards[1].At=new(7,6);
            });
            typeof(MainWindow).GetField("cursor",flags)!.SetValue(w,Call("Arena",duel.Leader.Position));
            Wait(1.15);
            Click(duel.Leader.Position,1.72);ShowPulse(duel,"forge-3");
            if(duel.Pulses.Count!=3)throw new Exception("Brand area");
            duel=PrepareLegend("Мечник","zenith",SealRoom.None,s=>{
                s.Strike=s.Player;s.StrikePattern=2;
                s.Guards![0].At=new(8,6);s.Guards[1].At=new(6,8);
            });
            KeyPress(Key.Q,1.54);
            Click(duel.Leader.Position,1.75);ShowPulse(duel,"WEE_HeavenlyWrath");
            if(duel.Pulses.Count<2)throw new Exception("Starfall");
            duel=PrepareLegend("Друид","redsky",SealRoom.Ancient,s=>{
                s.EnemyHp=50;s.Player=new(2,6);s.Cub=new(3,7);
            });
            Click(duel.Leader.Position,2.1);ShowPulse(duel,"critical");
            if(!duel.Won || Fight()!=duel)throw new Exception("Manual exit");
            foreach(string cue in new[]{"QWE_TitanEye","EEE_AbyssGaze","QEE_LavaSeal","WWW_VoidSphere",
                "bell-catch","bell-strike","gate"})Check(cue);
            Beat("Все семь эффектов и четыре замаха прошли через микшер");
        }

        // Separate showcase saves with a learned action, using the existing
        // layouts, turn solver, E key and active WPF target selection.
        void Mastery()
        {
            void Prepare(string hero,EncounterId kind)
            {
                Beat(hero+" · "+kind);
                Call("Showcase_Click",null,new RoutedEventArgs());
                bool trial=kind==EncounterId.Challenge;
                var h=new Chronicle{Name=hero,Region="Долина",X=trial?177:83,Y=trial?25:15,Minutes=638,Rank=trial?3:1};
                h.Flags.UnionWith(["awake","door","cub.fed","watch.paid"]);
                h.Contracts["search"]=new GuildJob{State=JobState.Paid,Wins=1,ResolvedDay=1};
                h.Add(h.Technique);
                h.Gain(80*(trial?12:9));
                if(!h.Study(h.Mastery))throw new Exception("Mastery not learned");
                if(hero=="Друид"){h.BearGrowth=3;h.BearHp=h.BearMax;}
                if(h.BeginExcursion(Excursion.ById(kind))==null)throw new Exception("Battle unavailable");
                Call("Begin",h);
                Wait(1.3);
            }
            Wait(1.07);
            foreach(string role in new[]{"Мечник","Крюкарь","Друид"})
            {
                Prepare(role,EncounterId.Postern);
                var f=Fight();
                for(int n=0;n<6;n++)
                {
                    f.AimMastery();
                    bool ready=f.Preview!=null;
                    f.AimMastery();
                    if(ready)break;
                    var path=f.Grid.FindPath(f.Player.X,f.Player.Y,f.Enemy.GridX,f.Enemy.GridY,Array.Empty<UnitBase>());
                    Click(path[Math.Min(2,path.Count-2)],.85);
                }
                KeyPress(Key.E,1.94);
                if(f.Preview==null)throw new Exception(f.Feedback);
                Beat(f.Feedback);
                Click(f.Enemy.Position,1.63);
                if(f.Executed==null)throw new Exception("Action failed");
                Check(role=="Мечник"?"bash":role=="Друид"?"rush":"spring-bolt");
            }
            Prepare("Мечник",EncounterId.Challenge);
            var trialFight=Fight();
            int dodges=0;
            for(int i=0;i<16 && !trialFight.Won;i++)
            {
                bool was=trialFight.Resonating;
                var f=trialFight;
                if(f.TrialDodge() is {} safe && (dodges==0 || f.Resonating && dodges==1))
                {
                    Beat("Уклонение · "+f.WindupName);
                    int echo=f.TrialEcho;
                    int life=f.State.EnemyHp;
                    Wait(1.2);Click(safe,1.45);
                    if(f.Result!=StrikeResult.Miss || f.State.EnemyHp!=life-echo)throw new Exception("Expected echo");
                    dodges++;
                    if(dodges==2)break;
                }
                else if(f.AttackProblem==null)Click(f.Enemy.Position,.85);
                else
                {
                    var path=f.Grid.FindPath(f.Player.X,f.Player.Y,f.Enemy.GridX,f.Enemy.GridY,Array.Empty<UnitBase>());
                    Click(path[Math.Min(2,path.Count-2)],1.05);
                }
                if(!was && f.Resonating){Beat("Смена фазы");Wait(1.3);}
            }
            if(dodges<2)throw new Exception("Both trial phases required");
            Wait(1.17);
            Call("ExitJourney");Wait(1.1);
        }

        // Two chapters recorded in an isolated output directory. The first is a fresh
        // home, the second is a prepared rank-D profile. No edits to resources,
        // quest flags, input clocks or materials once the second chapter starts.
        void CraftTrip()
        {
            var menu=(StackPanel)w.FindName("Options");
            void Press(Button b,double pause=.8)
            {
                if(!b.IsVisible || !b.IsEnabled)throw new Exception("Unavailable choice "+b.Content);
                b.BringIntoView();Wait(.21);
                b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Wait(pause);
            }
            void Pick(string part,double pause=.8)
            {
                var b=menu.Children.OfType<Button>().FirstOrDefault(b=>b.Content is TextBlock t && t.Text.Contains(part));
                b??=BagActions.Select(menu,part);
                if(b==null)throw new Exception("No menu item "+part);
                Press(b,pause);
            }
            void Arrive(double pause)
            {
                var timer=Stopwatch.StartNew();
                while(Get("destination")!=null || ((Queue<Point>)Get("route")!).Count!=0)
                {
                    Wait(.055);
                    if(timer.Elapsed.TotalSeconds>23)throw new Exception("No arrival");
                }
                Wait(pause);
            }
            if(mentor)
            {
                // Three fresh slots in a new QA directory. Record the real
                // training actions and elapsed movement, including a retry.
                Wait(.84);
                foreach(string role in new[]{"Мечник","Друид","Крюкарь"})
                {
                    Beat("Кампания · "+role);
                    Call("Campaign_Click",null,new RoutedEventArgs());Wait(.97);
                    Pick(role,1.12);
                    var hero=(Chronicle)Get("story")!;
                    if(hero.Name!=role || hero.Has("awake") || hero.Region!="Дом" || hero.Level!=1)
                        throw new Exception("Expected a fresh hero");
                    if(role=="Друид")
                    {
                        Call("Approach","training");Arrive(.83);
                        Pick("Покормить Мороша",.56);
                    }
                    Call("Approach","street");Arrive(.7);
                    Call("Approach","mentor");Arrive(1.05);
                    Beat("Эйра · "+hero.Technique);
                    Pick("Начать урок",1.24);
                    if(role=="Мечник")
                    {
                        KeyPress(Key.D1,1.08);KeyPress(Key.D1,1.48);KeyPress(Key.R,.64);
                        KeyPress(Key.D1,1.34);KeyPress(Key.Q,2.1);
                        Check("guard");Check("shield");Check("counter");
                    }
                    else if(role=="Друид")
                    {
                        KeyPress(Key.Q,1.45);KeyPress(Key.D1,2.1);
                        Check("claw");Check("thorn");
                    }
                    else
                    {
                        KeyPress(Key.Q,.88);KeyPress(Key.D1,1.11);
                        KeyPress(Key.D2,1.11);KeyPress(Key.D3,2.1);
                        Check("hook");Check("trap");
                    }
                    if(!hero.Has("awake") || hero.Rank!=1 || hero.Get(hero.Technique)!=1 || hero.Battle!=null)
                        throw new Exception("Lesson incomplete · "+role);
                    Beat("Ранг E · "+hero.Technique);
                    if(role=="Крюкарь")
                    {
                        Pick("Иду к доске",.12);Arrive(1.36);
                        Pick("Принять заказ",1.41);
                        if(!hero.Has("watch.taken"))throw new Exception("First contract unavailable");
                    }
                    else
                    {
                        KeyPress(Key.Escape,.46);KeyPress(Key.Escape,.32);
                        Pick("Сохранить и выйти",.52);
                    }
                }
                return;
            }
            void Tap(double x,double y,double pause=.4)
            {
                var point=(Point)Call("Screen",x,y)!;
                Call("StartPointer",point,Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency);
                Call("EndPointer",true);
                Arrive(pause);
                var actual=(Chronicle)Get("story")!;
                if(Math.Abs(actual.X-x)+Math.Abs(actual.Y-y)>.01)throw new Exception($"Tap {point} did not reach ({x}, {y}), arrived at ({actual.X}, {actual.Y})");
            }
            void TimeHammer()
            {
                var rhythm=(ForgeBeat)Get("rhythm")!;
                for(int beat=0; beat<ForgeBeat.Required; beat++)
                {
                    var clock=Stopwatch.StartNew();
                    while((double)Get("rhythmElapsed")!<(beat+(rhythm.Cooling?1-rhythm.Target:rhythm.Target)-.02)*rhythm.Period)
                    {
                        Wait(.012);
                        if(clock.Elapsed.TotalSeconds>5)throw new Exception("Beat clock stalled");
                    }
                    KeyPress(Key.Space,.28);
                }
                Wait(1.38);
            }
            void Bench()
            {
                for(int i=0;i<15;i++)
                {
                    var keys=menu.Children.OfType<System.Windows.Controls.Primitives.UniformGrid>().Single();
                    if(!keys.IsVisible)return;
                    Pick("Подсказка",.34);
                    var next=keys.Children.OfType<Button>().Single(b=>b.Content.ToString()!.Contains("➜"));
                    Press(next,.48);
                }
                throw new Exception("No puzzle solution");
            }
            if(lake)
            {
                Beat("У восточной заставы");
                Call("Campaign_Click",null,new RoutedEventArgs());
                var druid=new Chronicle {Name="Друид",Region="Долина",X=53,Y=25,Minutes=745,Rank=1,Experience=85};
                druid.Flags.UnionWith(["awake","cub.fed","help.off","watch.taken"]);
                Call("Begin",druid);
                void WalkTo(int x,int y,double pause=.57)
                {
                    Call("Walk",x,y,null);Arrive(pause);
                    if(Math.Abs(druid.X-x)+Math.Abs(druid.Y-y)>.025)throw new Exception($"Travel interrupted {x}, {y}");
                }
                Wait(1.63);
                WalkTo(55,25,.61);KeyPress(Key.F,1.03);Pick("Поднять засов",1.25);
                WalkTo(59,25,.55);WalkTo(53,25);
                Beat("От площади за крыши");
                WalkTo(48,24,.25);WalkTo(48,10,1.12);
                WalkTo(44,8,.39);WalkTo(44,3,1.12);KeyPress(Key.F,1.65);
                Beat("Озёрный окунь");
                Pick("Забросить удочку",.4);
                var elapsed=Stopwatch.StartNew();
                var watch=Get("fishing")??throw new Exception("Fishing unavailable");
                var frame=watch.GetType().GetField("Prior",flags)!;
                while((int)frame.GetValue(watch)! is not (>=24 and <=26))
                {
                    Wait(.02);
                    if(elapsed.Elapsed.TotalSeconds>6)throw new Exception("No bite");
                }
                KeyPress(Key.Space,1.64);
                Beat("Мельница");
                Pick("К мельнице",.14);Arrive(1.18);Pick("Испечь   ·   Расстегай",1.14);
                Beat("Яблоневый сад");
                Pick("В сад за ягодами",.1);Arrive(1);
                Pick("Бережный сбор",1.2);
                var branches=menu.Children.OfType<System.Windows.Controls.Primitives.UniformGrid>().Single();
                foreach(var b in branches.Children.OfType<Button>().Where(b=>b.ToolTip?.ToString()?.StartsWith("Спелые")==true))
                    Press(b,.4);
                Pick("Сложить урожай",1.2);
                Call("Approach","mill");Arrive(.82);Pick("Испечь   ·   Булочка",1.03);
                if(druid.Get(NorthBank.Bun)!=1 || druid.Get(NorthBank.FishPie)!=1 || !druid.Has("door"))
                    throw new Exception("Missing food or closed latch");
                KeyPress(Key.Escape,.5);
                WalkTo(48,10,1.56);
                return;
            }
            Wait(1.2);
            Beat("Первый запуск");
            Call("Campaign_Click",null,new RoutedEventArgs());Wait(.97);
            Call("Begin",new Chronicle());Wait(1.75);
            KeyPress(Key.H,1.56);KeyPress(Key.H,.67);
            Call("Walk",9,10,null);Arrive(.57);KeyPress(Key.F,1.1);
            Beat("Свободный шаг");
            Tap(10.375,26.375,.39);Tap(12.85,24.85,.56);
            Call("Walk",8,24,null);Arrive(.67);
            Beat("Упражнение · подготовленный Мечник");
            var state=new Chronicle{Region="Долина",X=8,Y=24,Energy=72,Rank=2,Experience=475,Coins=240,Points=3,Minutes=532};
            state.Flags.UnionWith(["awake","door","watch.taken","cave","watch.paid","blade.taken","blade.paid"]);
            if(!state.JoinSmiths())throw new Exception("smith");
            state.Add("Янтарь");Call("Begin",state);Wait(.44);
            KeyPress(Key.K,1.3);Pick("Освоить через",.9);Pick("Упражнение   ·   "+state.HeroDiscipline,1.8);
            var sequence=(TrainingDrill)Get("drill")!;
            Pick("С подсказкой",.6);
            foreach(int action in sequence.Pattern)KeyPress((Key)((int)Key.D1+action),.84);
            Pick("Освоить   ·   ",1.14);KeyPress(Key.Escape,.41);
            if(state.TechniqueRank!=1)throw new Exception("training");
            Beat("Дорога к Торну");
            Call("Approach","forge");Arrive(1.15);Pick("Открыть кузницу",1.3);
            Beat("Обычный клинок");
            Pick("Ковать вручную",.08);TimeHammer();Pick("Купить железо",.7);
            Beat("Воронёный сплав");
            Pick("Книга кузнеца");Pick("Оружие",.94);Pick("Воронёный сплав",1.18);Pick("Ковать вручную",.08);
            TimeHammer();
            if(state.Bag.Count!=2)throw new Exception("two swords expected");
            KeyPress(Key.Escape,.46);KeyPress(Key.I,1.16);Pick("Надеть   ·   Воронёный",1.05);
            Beat("Книга мастеров");
            Pick("Книга мастеров",1.49);
            Pick("Алхимик   ·   Тарва",.49);Arrive(1.39);
            Beat("Урок Миры");
            Pick("Урок   ·   Алхимик",1.47);Bench();Pick("Завершить урок",1.72);
            Pick("Подтвердить смену",1.52);Pick("Ягодный тоник",1.08);Pick("Сделать без игры",1.08);
            KeyPress(Key.Escape,.54);KeyPress(Key.I,.9);Pick("Ягодный тоник",1);
            Pick("Книга мастеров",1.18);Pick("Механик   ·   Тарва",.3);Arrive(1.1);
            Beat("Урок Лиана");
            Pick("Урок   ·   Механик",1.25);Bench();Pick("Завершить урок",1.12);Pick("Подтвердить смену",1.25);
            Pick("Полевой ремкомплект",1.05);Pick("Сделать вручную",.94);Bench();Pick("Завершить изделие",1.34);
            if(state.Trade!=Chronicle.Mechanic || state.Get(Chronicle.RepairKit)!=1 || state.Get(Chronicle.Tonic)!=0)
                throw new Exception("Missing finished goods");
            KeyPress(Key.Escape,.34);
            Call("Walk",100,25,null);Arrive(1.36);
            Check("forge-1");Check("forge-2");Check("forge-3");
        }

        // A single temporary story from the Copper Road to the northern island.
        // Set the starting inventory once, then use ordinary movement, pins, F and sheet actions.
        void GroupTurn(CaveEncounter f,Chronicle h,double pace)
        {
            if(FieldChecks.GroupChoice(f,h.Name,p=>Click(p,pace),()=>KeyPress(Key.Q,pace)))return;
            var at=f.Steps().Keys.Where(x=>x!=f.Player)
                .MinBy(x=>Math.Abs(x.X-f.Enemy.GridX)+Math.Abs(x.Y-f.Enemy.GridY)+(x==CaveEncounter.Trap && f.State.TrapArmed?2:0));
            Click(at,pace);
        }

        // Three independent second-floor saves, played through the normal controls.
        void GroupTrip()
        {
            Wait(.92);
            int i=0;
            foreach(string role in new[]{"Мечник","Крюкарь","Друид"})
            {
                var site=RoadDungeon.All[i++];
                var h=new Chronicle{Name=role,Region=site.Door.Region,X=site.Door.X,Y=site.Door.Y+1,Rank=2,Experience=560};
                h.Flags.UnionWith(["awake","door","cub.fed","watch.paid"]);
                h.Add(h.HeroDiscipline,2);h.Add(h.Mastery,3);
                h.Values["floor."+site.Id]=1;
                if(role=="Друид"){h.BearGrowth=3;h.BearHp=h.BearMax;}
                if(h.Descend(site)==null)throw new Exception("Unavailable party");
                Beat(role+" · "+site.Name);
                Call("Showcase_Click",null,new RoutedEventArgs());
                Call("Begin",h);
                var room=Fight();
                if(room.Remaining!=3)throw new Exception("Missing formation");
                Wait(1.7);
                bool special=false;
                for(int turn=0;turn<30 && !room.Won;turn++)
                {
                    if(room.WindingUp)Wait(.53);
                    int n=room.State.Turn;
                    if(!special && (role!="Мечник" || room.Replies.Count>0))
                    {
                        foreach(var foe in room.Foes.Where(e=>e.IsAlive))
                        {
                            room.Inspect(foe.Position);
                            room.AimMastery();
                            var cast=room.Preview;
                            room.AimMastery();
                            if(cast==null)continue;
                            typeof(MainWindow).GetField("cursor",flags)!.SetValue(w,Call("Arena",foe.Position));
                            Wait(.42);KeyPress(Key.E,1.22);Click(foe.Position,1.19);
                            special=true;
                            Beat(h.Mastery);
                            break;
                        }
                    }
                    if(n==room.State.Turn)GroupTurn(room,h,1.05);
                    Beat($"Ход {room.State.Turn}, врагов {room.Remaining}, ответов {room.Replies.Count}");
                    if(n==room.State.Turn || Fight()!=room)throw new Exception("Stalled group "+role+" "+room.Feedback);
                }
                if(!room.Won)throw new Exception("No clear "+role);
                Wait(.84);
                if(!room.CanLoot)Click(room.Grid.Room.Chest!.Value,1.64);
                KeyPress(Key.F,.9);
                if(!room.CanExit)Click(room.Grid.Room.Exit,1.77);
                if(!room.State.ChestTaken || !room.CanExit)throw new Exception("Cannot leave "+role);
                KeyPress(Key.F,1.75);
                if(h.DepthOf(site)!=2 || h.Battle!=null)throw new Exception("No payment "+role);
            }
        }

        // A prepared expedition up to floor 29. Everything from the southern
        // bridge to earning and equipping the last prize is a single WPF take.
        static Chronicle SummitParty()
        {
            var h=new Chronicle{Name="Друид",Region="Долина",X=134,Y=55,Minutes=840,Rank=2,
                Difficulty=JourneyDifficulty.Hard,BearGrowth=7,WorldSeed=7342,Coins=864,Reputation=12};
            h.Flags.UnionWith(["door","awake","cub.fed","inlay","mine.paid","watch.paid","blade.paid",
                "map.spire","pass.spire","help.off","unique.redsky"]);
            h.Values["floor.spire"]=29;
            h.Gain(39*80);
            foreach(string k in new[]{h.HeroDiscipline,h.Mastery,"Стойкость","Закалка","Первый шаг"})
                while(h.Study(k)){}
            h.Add(h.Technique);
            var p=Outfitting.Find("redsky")!;
            h.Bag.Add(new Gear {Blueprint=p.Id,Name=p.NameFor(h),Slot=p.Slot,Power=p.Power,Quality=GearQuality.Legendary});
            if(!h.Equip(h.Bag.Single()) || !h.BuyStockGear("guard") || !h.Equip(h.Bag.Last()))
                throw new Exception("Tower loadout");
            h.Minutes=1200;
            h.Energy=h.MaxEnergy;
            h.BearHp=h.BearMax;
            return h;
        }

        void RoadTrip()
        {
            Wait(1.33);
            Beat(tower?"Друид · с южного моста к башне":"Медный тракт");
            Call("Showcase_Click",null,new RoutedEventArgs());
            var state=tower?SummitParty():new Chronicle{Name="Крюкарь",Region="Долина",X=68,Y=25,Minutes=612,Experience=560,Rank=2};
            state.Flags.UnionWith(["awake","door","watch.taken","cave","watch.paid","blade.taken","blade.paid"]);
            if(!tower)
            {
                state.Add(state.Technique,2);
                state.Add(state.HeroDiscipline,2);
                if(!state.JoinSmiths() || !state.ForgePersonal() || !state.Equip(state.Bag.Single()))
                    throw new Exception("Starting gear");
            }
            Call("Begin",state);Wait(1.12);
            var options=(StackPanel)w.FindName("Options");
            void Press(Button button,double pause=.55)
            {
                if(!button.IsVisible || !button.IsEnabled)throw new Exception("Button unavailable");
                button.BringIntoView();
                Wait(.16);
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Wait(pause);
            }
            void Pick(string part,double pause=.65)
            {
                var item=options.Children.OfType<Button>().FirstOrDefault(b=>b.Content is TextBlock t && t.Text.Contains(part));
                if(item==null)throw new Exception("No option: "+part);
                Press(item,pause);
            }
            void Arrive(double pause)
            {
                var clock=Stopwatch.StartNew();
                double left=state.X,top=state.Y;
                while(Get("destination")!=null || ((Queue<Point>)Get("route")!).Count!=0)
                {
                    Wait(.055);
                    if(clock.Elapsed.TotalSeconds>20)throw new Exception($"Route stalled at {state.X:F1}, {state.Y:F1}");
                }
                Console.WriteLine($"Travel {left:F1}, {top:F1} → {state.X:F1}, {state.Y:F1} in {clock.Elapsed.TotalSeconds:F2}s");
                Wait(pause);
            }
            void Walk(int x,int y,double pause=.8)
            {
                Call("Walk",x,y,null);Arrive(pause);
                if(Math.Abs(state.X-x)+Math.Abs(state.Y-y)>.05)throw new Exception($"No route to {x} {y}");
            }
            void FerryStop(string action)
            {
                KeyPress(Key.M,1.12);
                Pick("В Лиор за море",.12);Arrive(1.38);
                Beat(action);Pick(action,1);
            }
            if(tower)
            {
                Walk(142,54);Walk(144,33,1.3);
                Call("Approach","spire");Arrive(1.7);
                Pick("Пройти в коридор",1.3);
                Beat("Каменный переход");
                Walk(3,8,1.35);Walk(20,5,1.22);
                Call("Approach","hall.in");Arrive(1.65);
                var duel=Fight();
                if(duel?.State.Floor!=30 || !duel.IsKeeper)throw new Exception("Expected tower guardian");
                Beat("Вершина · "+duel.Enemy.Name);
                for(int n=0;n<65 && !duel.Won;n++)
                {
                    int turn=duel.State.Turn;
                    AscentPilot.Turn(state,duel,c=>Click(c,1.13),()=>KeyPress(Key.Q,.6),()=>KeyPress(Key.E,.55),()=>KeyPress(Key.T,.55));
                    if(duel.State.Turn!=turn+1 || duel.State.Hp<=0)throw new Exception($"Failed turn {turn}");
                }
                if(!duel.Won)throw new Exception("Guardian still alive");
                Beat("Победа · сундук и выход");
                Wait(1.1);
                if(!duel.CanLoot)Click(duel.Grid.Room.Chest!.Value,1.95);
                KeyPress(Key.F,1.55);
                if(!duel.CanExit)Click(duel.Grid.Room.Exit,2.1);
                if(!duel.State.ChestTaken || !duel.CanExit)throw new Exception("Tower exit");
                KeyPress(Key.F,2.65);
                Pick("Выйти на дорогу");Walk(144,33,1.6);
                if(!state.Completed(RoadDungeon.HighTower))throw new Exception("No tower reward");
                Beat("Зенит · легендарное оружие");
                KeyPress(Key.I,1.65);
                var prize=state.Bag.Single(g=>g.Blueprint=="zenith");
                var putOn=BagActions.Select(options,"Надеть   ·   "+prize.Name)??throw new Exception("Inspect reward");
                Wait(1.65);
                Press(putOn,1.75);
                if(!prize.Worn)throw new Exception("Cannot equip reward");
                Beat("Трофеи · Корона зенита");
                Press(BagActions.Select(options,"Трофеи")??throw new Exception("No trophies tab"),1.1);
                var amount=state.Coins;
                BagActions.Select(options,"Корона зенита");
                Wait(2.2);
                if(state.Get("Корона зенита")!=1 || state.Coins!=amount || state.TrophyPurse()<150)
                    throw new Exception("Invalid crown or cash after inspection");
                KeyPress(Key.Escape,1.6);
                return;
            }
            Walk(79,25,.82);
            Walk(79,23,.9);
            KeyPress(Key.F,2.1);
            Beat("Вход в склеп");
            Pick("Пройти в коридор",1.1);Call("Approach","hall.in");Arrive(1.3);
            var room=Fight();
            if(room?.Dungeon?.Id!="crypt")throw new Exception("Not inside crypt");
            KeyPress(Key.Q,.84);
            Click(room.Enemy.Position,1.2);
            Check("hook");Check("trap");
            for(int i=0;i<18 && !room.Won;i++)GroupTurn(room,state,.96);
            if(!room.Won)throw new Exception("Enemy alive");
            Wait(.9);
            Beat("Сундук");
            if(!room.CanLoot)Click(room.Grid.Room.Chest!.Value,1.48);
            KeyPress(Key.F,1.06);
            if(!room.State.ChestTaken)throw new Exception("No loot");
            if(!room.CanExit)Click(room.Grid.Room.Exit,1.72);
            if(!room.CanExit)throw new Exception("Distant exit did not approach");
            Beat("Врата");
            KeyPress(Key.F,1.82);
            Call("Approach","hall.out");Arrive(.96);
            Walk(79,25,.16);
            Walk(124,25,1.1);
            Beat("Угольные своды и карта");
            KeyPress(Key.M,2.25);KeyPress(Key.M,.37);
            Walk(100,26,.8);Walk(100,27);
            KeyPress(Key.F,1.5);
            Pick("Идти к причалу Таль",.2);Arrive(1.6);
            Pick("Взяться за огни",.8);
            FerryStop("Взять янтарное");
            FerryStop("Зажечь западный");
            FerryStop("Получить плату за огни");
            FerryStop("Отплыть в Лиор");
            if(!state.Overseas || state.DepthOf(RoadDungeon.All[0])!=1)throw new Exception("Ferry or progress");
            Walk(9,18,1.2);
            Beat("Путь к Храму отлива");
            Walk(26,11);
            KeyPress(Key.M,1.91);
            var chart=(Canvas)options.Children.OfType<Viewbox>().Single().Child;
            Press(chart.Children.OfType<Button>().Single(b=>Equals(b.Tag,"tideVault")),.28);
            Arrive(1.9);Pick("Пройти в коридор",.96);Call("Approach","hall.in");Arrive(1.45);
            room=Fight();
            if(room.Dungeon?.Id!="tideVault")throw new Exception("Wrong island path");
            KeyPress(Key.Q,.75);Click(room.Enemy.Position,1.22);Click(room.Enemy.Position,1.2);
            Beat("Храм отлива");
        }

        void Campaign()
        {
            Wait(1.65);
            Begin("Мечник",true);Wait(1.06);
            Call("Walk",24,23,null);Wait(3.63);
            Check("step"); Check("forge-1");
            Begin("Мечник");Wait(1.34);
            Click(new(4,6),1.1);KeyPress(Key.Q);
            Check("guard");Check("shield");Check("counter");
            Click(Fight().Enemy.Position);
            Check("sword");Check("impact-bone");Click(new(3,6));Check("miss");
            Finish();
            Begin("Крюкарь");Wait(1.23);
            KeyPress(Key.Q,.91);Click(Fight().Enemy.Position,1.34);
            Check("hook");Check("trap");Click(Fight().Enemy.Position,1.08);Check("bolt");
            Begin("Друид");Wait(1.15);
            Click(new(1,5),.62);Click(new(2,5),.62);Click(new(3,5),.87);Check("maul");
            Click(new(3,6),.76);
            if(Fight().AttackProblem!=null){KeyPress(Key.Q,.98);Check("bear-return");}
            if(Fight().AttackProblem is string blocked)throw new Exception(blocked);
            Click(Fight().Enemy.Position,1.46);Check("thorn");
            Beat("Выход");
            Call("ExitJourney");Wait(1.6);
        }
    }

    private static void RecordDescent(MainWindow w,GameAudio mix,Action<double> wait,Action<string> beat)
    {
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var rng=new Random(1);
        var run=new RunManager(rng);
        typeof(MainWindow).GetField("runManager",flags)!.SetValue(w,run);
        void Call(string method,params object?[] values)=>typeof(MainWindow).GetMethod(method,flags)!.Invoke(w,values);
        void Press(string method)=>Call(method,null,new RoutedEventArgs());
        void Move(Point location)=>Call("OrderAt",location);
        wait(1.25);
        Press("OpenSetupRun_Click");
        ((RadioButton)w.FindName("HeroSwordsmanRadio")).IsChecked=true;
        ((RadioButton)w.FindName("ModeFastRadio")).IsChecked=true;
        wait(1.45);
        Press("StartRunButton_Click");
        int warnings=0;
        for(int room=1;room<=5;room++)
        {
            if(run.RoomNumber!=room)throw new Exception("Unexpected room");
            var combat=run.Combat;
            var grid=combat.Grid;
            var scene=grid.Room;
            var hero=run.Hero;
            beat("Вход в зал "+room);
            wait(room==1?1.27:.66);
            if(room==1) Press("DismissTutorial_Click");
            double time=0;
            while(!scene.IsCleared && !combat.IsHeroDefeated && time<27)
            {
                var foe=combat.GetTutorialSuggestedEnemy();
                if(foe!=null && combat.RealtimeAttackTarget!=foe) Move(grid.GridToScreen(foe.WorldX,foe.WorldY));
                if(foe==null && !combat.HasMovementOrder(hero))
                {
                    var path=grid.FindPath(hero.GridX,hero.GridY,scene.Exit.X,scene.Exit.Y,combat.Units,hero,true);
                    if(path.Count>1)
                    {
                        var ahead=path[Math.Min(3,path.Count-1)];
                        Move(grid.GridToScreen(ahead.X,ahead.Y));
                    }
                }
                if(time>.28 && combat.GetRealtimeSkillCooldown("W")<=0 && hero is SwordsmanHero {ShieldBlockCharges:0})
                    Call("ExecuteSkillKey","W");
                if(room>=3 && time>.62 && combat.GetRealtimeSkillCooldown("E")<=0 && hero.GetSkillLevel("E")>0)
                    Call("ExecuteSkillKey","E");
                if(((ProgressBar)w.FindName("ThreatWindup")).IsVisible)warnings++;
                wait(.15);
                time+=.15;
            }
            if(!scene.IsCleared || scene.ExitConsumed || combat.IsHeroDefeated)throw new Exception("Failed battle "+room);
            beat($"Зал {room} зачищен · {hero.CurrentHp} HP");
            wait(1.02);
            if(scene.Chest is { } chest && combat.IsPositionVisible(chest) && room is 1 or 5)
            {
                Point p=grid.GridToScreen(chest.X,chest.Y);
                Move(new Point(p.X,p.Y-grid.TileHeight*.35));
                for(int i=0;i<36 && !scene.ChestOpened;i++)wait(.12);
                if(!scene.ChestOpened)throw new Exception("Chest");
                wait(.77);
            }
            if(room==2 && hero.SkillPoints>0)
            {
                Call("OpenUpgradePanel","E");wait(1.6);
                Press("ConfirmUpgrade_Click");wait(.92);Press("CloseSkillPopup_Click");
                wait(.3);
            }
            for(int i=0;i<48 && !combat.IsPositionVisible(scene.Exit);i++)
            {
                if(!combat.HasMovementOrder(hero))
                {
                    var path=grid.FindPath(hero.GridX,hero.GridY,scene.Exit.X,scene.Exit.Y,combat.Units,hero,true);
                    if(path.Count>1)
                    {
                        var next=path[Math.Min(3,path.Count-1)];
                        Move(grid.GridToScreen(next.X,next.Y));
                    }
                }
                wait(.13);
            }
            if(!combat.IsPositionVisible(scene.Exit))throw new Exception("Missing exit "+room);
            var gate=IsometricRenderer.GateTransform(grid,scene.Exit,scene.GateOpenProgress);
            Move(gate.Transform(new Point(.5,.42)));
            for(int i=0;i<52 && !scene.ExitConsumed;i++)wait(.12);
            if(!scene.ExitConsumed)throw new Exception("Gate "+room);
        }
        wait(2.6);
        if(!((Grid)w.FindName("VictoryOverlay")).IsVisible || warnings==0 || mix.Heard("victory")==0)
            throw new Exception("No final, windup or victory music");
        if(mix.Heard("critical")<2 || mix.Heard("impact-bone")==0 || mix.Heard("impact-rock")==0)
            throw new Exception("Missing material or critical variations");
        beat($"Победа · {warnings} замеров замаха · таран {mix.Heard("AbyssMinotaur-release")} · крит {mix.Heard("critical")} · кость {mix.Heard("impact-bone")} · камень {mix.Heard("impact-rock")}");
        if(mix.CaptureFrames>=120*44100)
            throw new Exception("Incomplete clip");
    }
}
