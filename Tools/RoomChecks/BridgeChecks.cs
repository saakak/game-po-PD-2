using System.IO;
using System.Windows;
using LabyrinthOfAncients.Engine;

internal static class BridgeChecks
{
    internal static void Run()
    {
        var nav=new WorldNavigation();
        foreach(bool sky in new[]{true,false})
        foreach(bool help in new[]{true,false})
        {
            void Check(bool ok,string detail)
            {
                if(!ok)throw new InvalidOperationException($"Spans sky={sky} help={help} · {detail}");
            }
            var h=new Chronicle{Region=sky?SealMap.Sky:SealMap.Forge};
            var start=sky?new Point(6,15):new Point(22,14);
            var boss=sky?new Point(24,5):new Point(5,5);
            var deck=sky?new Point(13,15):new Point(19,5);
            var station=SealMap.Sights.Single(p=>p.Id==(sky?"harp":"winch"));
            var terminal=new Point(station.X,station.Y);
            var post=terminal+new Vector(0,1);
            h.X=post.X;h.Y=post.Y;
            Check(nav.Path(h,start,post)==null && nav.Path(h,start,boss)==null && h.OperateSpan()==null,
                "no early shortcut");
            h.Flags.Add(sky?"choir.free":"foundry.free");
            Check(!nav.CanStand(h,deck) && nav.Path(h,start,boss)==null,"no skipping the lock");
            if(!sky)
            {
                Check(h.OperateSpan()==null && nav.Path(h,start,post)==null,"closed winch");
                h.Flags.Add("valves.open");
            }
            int length=nav.Path(h,post,start)!.Count;
            var pathToStation=nav.TravelPath(h,start,terminal,true)!;
            var feet=nav.Follow(h,start,pathToStation,120,out bool jammed);
            Check(!jammed && !nav.CanStand(h,terminal) && nav.CanInteract(h,feet,terminal) &&
                !nav.CanInteract(h,terminal-new Vector(0,1),terminal) && nav.CanStand(h,post),"stand in front");
            Check(!nav.CanStand(h,deck) &&
                !nav.Straight(h,post,deck),"station reachable, gap impassable");
            var game=h.OperateSpan()!;
            Check(!game.TryMove(9) && !game.TryMove(1) && game.Value==0,"wrong key, wrong start");
            Check(game.TryMove(0) && !h.SetSpan(game),"first action");
            h=Reload(h);
            var trial=h.OperateSpan()!;
            Check(trial.Value==(sky?1:3) && !SealMap.Extended(h),"saved work");
            if(!help)
            {
                for(int i=0;i<6 && !trial.Solved;i++)Check(trial.TryMove(trial.Hint),"correct hint");
                Check(trial.Solved && !trial.TryMove(0),"no further moves");
            }
            h.X=start.X;h.Y=start.Y;
            Check(!h.SetSpan(trial,help),"no activation at a distance");
            h.X=post.X;h.Y=post.Y;
            Check(h.SetSpan(trial,help) && !h.SetSpan(trial) && !h.SetSpan(trial,true),"one completion");
            h=Reload(h);
            Check(h.Experience==(help?0:BridgeTrial.Experience) && h.OperateSpan()==null &&
                SealMap.Extended(h) && nav.CanStand(h,deck),"saved, single reward");
            Check(nav.Path(h,post,start) is {} shorter && shorter.Count<length && shorter.Any(p=>SealMap.Terrain(h.Region,(int)p.X,(int)p.Y)=='s'),
                "shorter return");
            var path=nav.TravelPath(h,post,start)!;
            var at=nav.Follow(h,post,path,120,out bool stuck);
            Check(!stuck && at==start && nav.TravelPath(h,at,post)!=null,"two-way walk");
            if(sky)Check(nav.Path(h,start,boss)==null,"bridge still respects glass");
            h.Flags.Add(sky?"glass.open":"valves.open");
            Check(nav.TravelPath(h,start,boss)!=null && nav.TravelPath(h,boss,start)!=null,"still connected");
        }
        foreach(bool sky in new[]{true,false})
        for(int p=-1;p<=10;p++)
        {
            var trial=new BridgeTrial(sky,p);
            for(int i=0;i<8 && !trial.Solved;i++)trial.TryMove(trial.Hint);
            if(!trial.Solved)throw new InvalidOperationException($"No hint route {sky} {p}");
        }
        Console.WriteLine("Spans: harp and winch, closed gates, manual / assisted, saves, one reward, two-way returns passed.");
    }

    private static Chronicle Reload(Chronicle state)
    {
        var path=Path.GetTempFileName();
        try { state.Save(path);return Chronicle.Load(path); }
        finally { File.Delete(path); }
    }
}
