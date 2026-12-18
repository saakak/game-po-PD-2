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
                    if(now-prior>=31)
                    {
                        var changed=pictures.Keys.Skip(keys).Take(12);
                        log.Add($"{name} spike {now-prior:F2}ms · before draw {Stopwatch.GetElapsedTime((long)get("lastPresentation")).TotalMilliseconds:F2}ms · t {now:F1} at {State.X:F2}/{State.Y:F2} · GC {GC.CollectionCount(0)-gen0}/{GC.CollectionCount(2)-gen2} · art {pictures.Count-keys} "+string.Join(" ",changed));
                    }
                    samples.Add(now-prior);
                    positions.Add(Math.Sqrt(Math.Pow(State.X-left,2)+Math.Pow(State.Y-top,2)));
                }
                prior=now;left=State.X;top=State.Y;
                keys=pictures.Count;gen0=GC.CollectionCount(0);gen2=GC.CollectionCount(2);
            }
            scene.Changed+=Changed;
            var hooks=w.Dispatcher.Hooks;
            hooks.OperationStarted+=Posted;
            hooks.OperationCompleted+=Done;
            try { Observe(seconds); }
            finally
            {
                hooks.OperationStarted-=Posted;
                hooks.OperationCompleted-=Done;
            }
            scene.Changed-=Changed;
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
        State.Rank=2;State.Flags.Add("door");State.Coins=70;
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
        call("Walk",133,36,null);Watch("Canopy",3);
        Hike();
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
    }
}
