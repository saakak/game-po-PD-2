#nullable disable
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using LabyrinthOfAncients.Engine;

internal sealed partial class FieldChecks
{
    // Time only the work on the WPF dispatcher through layout. This is
    // deliberately separate from input cadence and compositor frame rate.
    private void ChartPace()
    {
        New("Мечник");
        w.Width=1340;w.Height=840;w.UpdateLayout();
        void Open()=>call("OpenAtlas");
        void Close()=>call("CloseSheet");
        void Select(string id)
        {
            var surface=(Canvas)Options.Children.OfType<Border>().Select(b=>b.Child).OfType<Viewbox>().Single().Child;
            var target=((Canvas)surface.Children[0]).Children.OfType<Button>().Single(b=>Equals(b.Tag,"world."+id));
            if(!target.IsVisible || !target.IsEnabled)throw new InvalidOperationException(id);
            target.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        var times=new Dictionary<string,List<(double Ms,long Kb)>>();
        void Probe(string name,Action action)
        {
            var start=Stopwatch.GetTimestamp();
            long memory=GC.GetAllocatedBytesForCurrentThread();
            action();
            w.UpdateLayout();
            long kb=(GC.GetAllocatedBytesForCurrentThread()-memory)/1024;
            double ms=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            if(!times.TryGetValue(name,out var log))times.Add(name,log=[]);
            log.Add((ms,kb));
        }
        Probe("first M",Open);
        Close();tick(2);
        Go("Выйти на улицу");
        State.Flags.UnionWith(["door","watch.taken","awake"]);
        State.Rank=2;
        foreach(var site in State.Routes)State.Flags.Add("map."+site.Id);
        call("PlaceTraveller",new Point(51,24));tick(2);
        for(int i=0;i<11;i++)
        {
            Probe(i==0?"first valley":"open",Open);
            Probe("two roads",()=>Select("post.irden"));
            Probe("one road",()=>Select("post.tarva"));
            Probe("reselect",()=>Select("post.irden"));
            Probe("close",Close);
            tick(2);
        }
        foreach(var (label,samples) in times)
        {
            var ordered=samples.OrderBy(x=>x.Ms).ToArray();
            Console.WriteLine($"Map {label} · n={ordered.Length} · median={ordered[ordered.Length/2].Ms:N1} ms · max={ordered[^1].Ms:N1} ms · avg={samples.Average(x=>x.Kb):N0} KiB");
        }
        Test(!AtlasShown && State.Road==null && get("destination")==null,"passive map benchmark");
        CheckResize(false);
    }

    // A native resize may ask for a frame before the previous scene has
    // released its drawing context. Induce that callback deterministically.
    private void CheckResize(bool battle)
    {
        var scene=(System.Windows.Media.DrawingGroup)get("scene");
        int frames=0,nested=0;
        bool active=false;
        void Reenter(object sender,EventArgs args)
        {
            if(!(bool)get("composingScene"))return;
            if(active){nested++;return;}
            active=true;
            frames++;
            var before=get("previousTick");
            call("JourneyTick");
            if(!Equals(before,get("previousTick")))nested++;
            if(battle)call("PaintFightFrame",Combat);
            else call("DrawProvince",false);
            active=false;
        }
        scene.Changed+=Reenter;
        try
        {
            for(int i=0;i<16;i++)
            {
                w.Width=i%2==0?w.MinWidth:1340;
                w.Height=i%2==0?w.MinHeight:840;
                w.UpdateLayout();
                if(battle)call("PaintFightFrame",Combat);
                else call("DrawProvince",false);
            }
        }
        finally {scene.Changed-=Reenter;}
        Test(nested==0 && frames>=16 && !(bool)get("composingScene") && !(bool)get("advancingJourney"),
            $"resize and re-entry · battle={battle}, frames={frames}, nested={nested}");
    }
}
