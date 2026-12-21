#nullable disable
using System.Diagnostics;
using System.Windows;
using LabyrinthOfAncients.UI;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LabyrinthOfAncients.Engine;

internal sealed partial class FieldChecks
{
    // Observe actual updates of the scene drawing during wall-clock time in
    // the test window. No forced ticks or rendering callbacks in the sample.
    private void Pace()
    {
        // Deterministic callback sequences, separate from the live sampler.
        static long At(double ms)=>(long)((ms+1000)*Stopwatch.Frequency/1000);
        var cadence=new FramePacer();
        for(int i=0;i<60;i++)
        {
            double ms=i*1000d/75;
            if(!cadence.Accept(At(ms),false) || cadence.Accept(At(ms+12),true))
                throw new Exception("timer competed with the compositor");
        }
        Test(cadence.Accept(At(820),false) && cadence.Accept(At(835.6),true) &&
            !cadence.Accept(At(836),false) && cadence.Accept(At(851.2),false),
            "slow frame filled once and following duplicate ignored");
        Test(cadence.Accept(At(1200),true) && !cadence.Accept(At(1216),true) &&
            cadence.Accept(At(1230),true),"idle compositor keeps a bounded fallback rate");

        void RasterTime(string label)
        {
            var viewport=(FrameworkElement)w.Content;
            int width=(int)viewport.ActualWidth,height=(int)viewport.ActualHeight;
            var target=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
            var data=new byte[width*height*4];
            var samples=new List<double>();
            for(int i=0;i<20;i++)
            {
                tick(1);
                var sw=Stopwatch.StartNew();
                target.Clear();target.Render(viewport);
                target.CopyPixels(data,width*4,0);
                if(i>2)samples.Add(sw.Elapsed.TotalMilliseconds);
            }
            samples.Sort();
            Console.WriteLine($"{label} · WPF CPU readback {width}x{height} median {samples[samples.Count/2]:F2} ms, max {samples[^1]:F2}");
        }
        void Observe(double seconds)
        {
            var loop=new DispatcherFrame();
            var timer=new DispatcherTimer(DispatcherPriority.Normal){Interval=TimeSpan.FromSeconds(seconds)};
            timer.Tick+=(_,_)=>{timer.Stop();loop.Continue=false;};
            timer.Start();Dispatcher.PushFrame(loop);
        }
        void Ride(string from,string destination,int x,int y)
        {
            Go(from+" · Почтовая станция");
            var terrain=(MeadowCache)get("meadow");
            int coins=State.Coins,time=State.Minutes,energy=State.Energy;
            var at=new Point(State.X,State.Y);
            Pick("Повозка в "+destination);
            Observe(.85); // Read the quote with the real dispatcher running.
            Pick("Остаться на станции");
            Test(State.Coins==coins && State.Minutes==time && State.Energy==energy && at==new Point(State.X,State.Y),
                 "cancelled coach preview "+destination);
            Pick("Повозка в "+destination);
            int cold=terrain.DrawMisses;
            var sw=Stopwatch.StartNew();
            Pick("Оплатить поездку");
            double elapsed=sw.Elapsed.TotalMilliseconds;
            Pick("Пропустить");
            Test(State.X==x && State.Y==y && State.Coins==coins-18 && State.Minutes==time+60 && State.Energy==energy,
                $"coach {destination} at {x},{y} · debit once · draw {elapsed:F1} ms, cold draw {terrain.DrawMisses-cold}");
        }
        void Watch(string name,double seconds)
        {
            var samples=new List<double>(640);
            var positions=new List<double>(640);
            var scene=(DrawingGroup)get("scene");
            var watch=Stopwatch.StartNew();
            double left=State.X,top=State.Y,prior=0;
            var pictures=(Dictionary<string,BitmapSource>)get("quarterSprites");
            var terrain=(MeadowCache)get("meadow");
            int cold=terrain.DrawMisses;
            var log=new List<string>();
            int keys=pictures.Count,gen0=GC.CollectionCount(0),gen2=GC.CollectionCount(2);
            long operation=0;
            int compositions=0;
            void Presentation(object sender,EventArgs args)=>compositions++;
            void Posted(object sender,DispatcherHookEventArgs args)=>operation=Stopwatch.GetTimestamp();
            void Done(object sender,DispatcherHookEventArgs args)
            {
                if(operation==0)return;
                double elapsed=Stopwatch.GetElapsedTime(operation).TotalMilliseconds;
                if(elapsed>=31)log.Add($"{name} · dispatcher {args.Operation.Priority} {elapsed:F2} ms at {watch.Elapsed.TotalMilliseconds:F1}");
                operation=0;
            }
            void Changed(object sender,EventArgs args)
            {
                double now=watch.Elapsed.TotalMilliseconds;
                if(now-prior<2)return;
                if(prior>=300)
                {
                    if(now-prior>=31 && (log.Count<5 || now-prior>=45))
                    {
                        var changed=pictures.Keys.Skip(keys).Take(12);
                        log.Add($"{name} spike {now-prior:F2}ms · before draw {Stopwatch.GetElapsedTime(((FramePacer)get("framePacer")).Last).TotalMilliseconds:F2}ms · t {now:F1} at {State.X:F2}/{State.Y:F2} · GC {GC.CollectionCount(0)-gen0}/{GC.CollectionCount(2)-gen2} · art {pictures.Count-keys} "+string.Join(" ",changed));
                    }
                    samples.Add(now-prior);
                    positions.Add(State.Between(new Point(left,top),new Point(State.X,State.Y)).Length);
                }
                prior=now;left=State.X;top=State.Y;
                keys=pictures.Count;gen0=GC.CollectionCount(0);gen2=GC.CollectionCount(2);
            }
            scene.Changed+=Changed;
            CompositionTarget.Rendering+=Presentation;
            var hooks=w.Dispatcher.Hooks;
            hooks.OperationStarted+=Posted;
            hooks.OperationCompleted+=Done;
            try { Observe(seconds); }
            finally
            {
                CompositionTarget.Rendering-=Presentation;
                scene.Changed-=Changed;
                hooks.OperationStarted-=Posted;
                hooks.OperationCompleted-=Done;
            }
            Console.WriteLine($"{name} · {compositions} WPF callbacks / {seconds:F1}s · tier {RenderCapability.Tier>>16}");
            foreach(string message in log)Console.WriteLine(message);
            Test(terrain.Count<=terrain.Limit,$"terrain {name} cache {terrain.Count}/{terrain.Limit}   ·   cold draw {terrain.DrawMisses-cold}");
            Test(samples.Count>=10,"real drawing updates "+name);
            samples.Sort();positions.Sort();
            double Mid(List<double> list,double q)=>list[(int)(q*list.Count)];
            Console.WriteLine($"{name} · {samples.Count} intervals, median {Mid(samples,.50):F2} ms p95 {Mid(samples,.95):F2} ms, " +
                $"max {samples.Last():F2} ms, >33 ms {samples.Count(n=>n>33.33)}, travel {positions.Sum():F2} cells, stationary {positions.Count(x=>x==0)}");
        }
        w.Width=1280;w.Height=800;w.UpdateLayout();
        New("Мечник");Go("Выйти на улицу");
        call("Walk",37,25,null);Watch("Velis",4);
        Test(State.X>16,"movement with a live dispatcher");
        RasterTime("Velis");
        Walk(48,20);
        call("Walk",44,3,null);Watch("Quay",3.5);
        Test(State.Y<12,"from the Old Square to the lake with a live dispatcher");
        Hike();RasterTime("Quay");
        State.Rank=2;State.Flags.UnionWith(["door",Highway.Copper.Flag,Highway.Rune.Flag]);State.Coins=70;
        Ride("Велис","Тарву",105,28);
        call("Walk",100,10,null);Watch("Tarva",3);
        Hike();
        Ride("Тарва","Ирден",161,26);
        call("Walk",168,40,null);Watch("Irden",3.3);
        Hike();
        var druid=new Chronicle{Region="Долина",X=144,Y=33,Name="Друид",Experience=2000,Rank=2};
        druid.Flags.UnionWith(["door","awake","cub.fed","mine.paid","help.off"]);
        call("Begin",druid);
        RasterTime("Canopy");
        call("Walk",134,36,null);Watch("Canopy",3);
        Hike();
        var highway=(MeadowCache)get("trailCache");
        var miss=highway.DrawMisses;
        call("PlaceTraveller",new Point(69,25));
        call("Approach","post.tarva");
        Watch("Copper bridge",5);
        Test(State.Road==Highway.Copper && State.X>Highway.Copper.First+10 &&
            highway.Count<=highway.Limit && ((Landmark)get("destination"))?.Id=="post.tarva",
            $"highway cache across the seam {highway.Count}/{highway.Limit} · cold draw {highway.DrawMisses-miss}");
        call("PlaceTraveller",new Point(Highway.Rune.First+3*Highway.Stage+19,
            Highway.Rune.Centre(Highway.Rune.First+3*Highway.Stage+19)));
        call("Approach","post.irden");
        Watch("Rune watch",4);
        Test(State.Road==Highway.Rune && State.X>Highway.Rune.First+3*Highway.Stage+35 &&
             highway.Count<=highway.Limit && ((Landmark)get("destination"))?.Id=="post.irden",
             "pass a clearing and stream without an automatic stop");
        var party=new Chronicle{Region="Долина",X=79,Y=22,Name="Друид",Experience=600,Rank=2};
        party.Flags.UnionWith(["door","awake","cub.fed","help.off"]);
        party.Values["floor.crypt"]=1;
        var fight=party.Descend(RoadDungeon.All[0]);
        Test(fight?.Remaining==3,"prepared three attackers");
        call("Begin",party);
        FightTurn(Combat);Watch("Group",2);
        RasterTime("Group");
        PracticeFight("Крюкарь");
        Tile(Combat.Enemy.Position);Watch("Arena",3);
        RasterTime("Arena");

        // No fast-forwarding here. Walking advances the last three minutes
        // before nightfall while the wide lens reveals the lake and the city.
        var late=new Chronicle{Region="Долина",X=8,Y=24,Name="Мечник",Minutes=18*60+57};
        late.Flags.UnionWith(["awake","help.off"]);
        w.Width=1920;w.Height=1080;w.UpdateLayout();
        call("Begin",late);
        call("ChangeZoom",0);
        Watch("Wide auto",1.7);
        int before=((MeadowCache)get("meadow")).DrawMisses;
        var zoom=Stopwatch.StartNew();
        call("ChangeZoom",-1);call("ChangeZoom",-1);
        Console.WriteLine($"Wide lens · both steps {zoom.Elapsed.TotalMilliseconds:F2} ms, cold draw {((MeadowCache)get("meadow")).DrawMisses-before}");
        call("Walk",37,25,null);
        Watch("Nightfall",4.4);
        Test(State.Hour==19 && ((System.Windows.Controls.Image)w.FindName("JourneyClock")).Source!=HudArt.Clock,
            "nightfall during normal movement");
        Hike();
        call("ChangeZoom",0);
        Watch("Wide reset",1.7);
        w.Width=1280;w.Height=800;w.UpdateLayout();
        Watch("Small reset",1.7);
    }
}
