#nullable disable
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using LabyrinthOfAncients.Engine;

internal sealed partial class FieldChecks
{
    // Do not call tick or advance the clock during the measurement. Run the
    // normal animation, movement and autosave callbacks on the WPF dispatcher.
    private void Trek(bool mounted)
    {
        New("Мечник");
        State.Flags.UnionWith(["door","awake"]);
        State.Rank=2;
        State.Region="Долина";
        call("PlaceTraveller",new Point(51,24));
        tick(2);
        string file=mounted?"gallop":"trek";
        if(mounted)
        {
            State.Add(Chronicle.Stirrups);
            State.Gain(15*80);
            for(int i=0;i<Chronicle.MaxRank("Следопыт");i++)Test(State.Study("Следопыт"),"rider training");
            foreach(var coast in Byways.Coasts)
            {
                var site=Byways.Lock(State,coast.Channel);
                State.Values["floor."+site.Id]=State.RoomCount(site);
            }
            Test(State.Hire(PostHouse.Stops[0]),"hired at station with stirrups and open bridges");
        }
        var times=new List<double>();
        for(int i=1;i<=2;i++)
        {
            var post=PostHouse.Stops[i];
            var loop=new DispatcherFrame();
            var timer=new DispatcherTimer(DispatcherPriority.Normal){Interval=TimeSpan.FromMilliseconds(33)};
            int start=State.Minutes;
            call("WalkToPin",post.X,post.Y+1,post.Town);
            Test(((Queue<Point>)get("route")).Count>0,"walk to "+post.Town);
            var real=Stopwatch.StartNew();
            int checkpoint=1;
            bool hitTopSpeed=false;
            timer.Tick+=(_,_)=>{
                if(State.Road!=null && State.Pace==(mounted?11.25:7))hitTopSpeed=true;
                if(real.Elapsed.TotalSeconds>=checkpoint*30)
                {
                    capture($"{file}-{i}-{checkpoint++}");
                    Console.WriteLine($"{post.Town} {real.Elapsed.TotalSeconds:F2}s  {State.X:F2}, {State.Y:F2}");
                }
                if(((Queue<Point>)get("route")).Count==0 || real.Elapsed.TotalMinutes>9)
                    loop.Continue=false;
            };
            timer.Start();
            try { Dispatcher.PushFrame(loop); }
            finally { timer.Stop();real.Stop(); }
            times.Add(real.Elapsed.TotalSeconds);
            Test(State.X==post.X && State.Y==post.Y+1,$"{post.Town} reached in {times[^1]:F2} real seconds · {State.Minutes-start} world minutes");
            Test(hitTopSpeed && State.RouteKnown(Highway.Both[i-1]),"reached full travel speed and opened coach");
            capture($"{file}-arrival-{i}");
        }
        Reload();
        Test(State.X==161 && State.Y==26,"arrival persists after reload");
        Exit();
        Test(times.All(t=>t>=180),"each journey took at least three real minutes");
    }
}
