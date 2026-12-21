using System.IO;
using System.Text.Json;
using System.Windows;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

internal static class StoryChecks
{
    static void Check(bool ok,string label)
    {
        if(!ok) throw new InvalidOperationException("Vigil: "+label);
    }

    public static void Run()
    {
        BridgeChecks.Run();
        foreach(bool sky in new[]{true,false})
        for(int variant=0;variant<(sky?27:16);variant++)
        {
            var mechanism=new GateTrial(sky?BiomeType.SunkenTemple:BiomeType.HallOfTartarus);
            if(!sky){mechanism.Turn(0);mechanism.Turn(2);}
            int n=variant,radix=sky?3:2;
            for(int i=0;i<mechanism.Count;i++,n/=radix)
                for(int j=0;j<n%radix;j++)mechanism.Turn(i);
            if(!mechanism.Solved)
            {
                var history=new Chronicle();
                history.RememberTrial(mechanism);
                var resumed=JsonSerializer.Deserialize<Chronicle>(history.Snapshot())!.ResumeTrial(sky);
                Check(resumed.SaveWheels().SequenceEqual(mechanism.SaveWheels()),"partial gate "+variant);
                mechanism=resumed;
            }
            for(int step=0;step<(sky?6:4) && !mechanism.Solved;step++)
            {
                int next=mechanism.NextTurn();
                Check(next>=0 && next<mechanism.Count,"gate next step");
                mechanism.Turn(next);
            }
            Check(mechanism.Solved && mechanism.NextTurn()==-1,"gate solution "+variant);
        }
        Console.WriteLine("Locks: all 27 glass combinations and 16 valve settings, current hints and restart passed.");
        var navigation=new WorldNavigation();
        var stops=PostHouse.Stops;
        var passenger=new Chronicle{Region="Долина",X=stops[0].X,Y=stops[0].Y,Rank=1};
        Check(!passenger.TakeCoach(stops[0],stops[1]) && passenger.Coins==120,"barred road");
        passenger.Flags.Add("door");
        Check(!passenger.TakeCoach(stops[0],stops[2]) && passenger.Coins==120,"coach rank");
        passenger.Rank=2;
        Check(!passenger.TakeCoach(stops[0],stops[1]) && passenger.Coins==120,"no coach before discovery");
        passenger.Flags.Add(Highway.Copper.Flag);
        Check(!passenger.TakeCoach(stops[0],stops[2]) && passenger.Coins==120,"no skipping the second road");
        passenger.Flags.Add(Highway.Rune.Flag);
        Check(passenger.TakeCoach(stops[0],stops[2]) && !passenger.TakeCoach(stops[0],stops[2]) &&
            passenger.Minutes==600 && passenger.Coins==90,"coach double charge");
        Check(passenger.Hire(stops[2]) && !passenger.Hire(stops[2]),"one rental");
        passenger.X=134;passenger.Y=25;
        Check(passenger.Mounted && passenger.Pace>5,"mounted road");
        passenger.Rest();
        Check(!passenger.Mounted && passenger.Pace==5,"rental expired");
        foreach(var stop in stops)
            Check(navigation.CanStand(passenger,new Point(stop.X,stop.Y+1)) &&
                navigation.CanInteract(passenger,new Point(stop.X,stop.Y+1),new Point(stop.X,stop.Y)),"station "+stop.Town);
        foreach(var (area,spawn,first,lockId,last,step,unlatched) in new[]{
            (SealMap.Sky,new Point(6,15),"choir","glass","prism","choir.free","glass.open"),
            (SealMap.Forge,new Point(22,14),"kiln","valves","ember","foundry.free","valves.open"),
            (Chronicle.Sanctuary,new Point(14,15),"watchman","circle","heart","circle.seen","circle.ready")})
        {
            var hero=new Chronicle{Region=area};
            bool Reaches(string id)
            {
                var p=SealMap.Sights.Single(p=>p.Id==id);
                return navigation.Path(hero,spawn,new Point(p.X,p.Y),true)!=null;
            }
            Check(navigation.CanStand(hero,spawn) && Reaches(first) && !Reaches(last),area+" first gate");
            hero.Flags.Add(step);
            Check(Reaches(lockId) && !Reaches(last),area+" puzzle");
            hero.Flags.Add(unlatched);
            Check(SealMap.Sights.Where(p=>p.Region==area).All(p=>Reaches(p.Id)),area+" all routes");
        }
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        Chronicle Reload(Chronicle state)
        {
            state.Save(path);
            return Chronicle.Load(path);
        }
        try
        {
            foreach(var bad in new[]{"{}","{\"Name\":\"Мечник\"}","{\"Name\":\"Мечник\",\"Version\":9}",
                "{\"Name\":\"Друид\",\"Version\":1,\"Battle\":{\"Seal\":128}}"})
            {
                File.WriteAllText(path,bad);
                try { Chronicle.Load(path);throw new Exception("Invalid slot accepted."); }
                catch(Exception e) when (e is InvalidDataException or JsonException) {}
                Check(File.ReadAllText(path)==bad,"bad slot preserved");
            }
            foreach(int total in new[]{9,12})
            {
                var h=new Chronicle{CraftPoints=total-4,Rank=2,Trade=Chronicle.SmithName};
                h.Flags.UnionWith(["blade.paid","rune.lesson"]);
                h.Add("Техника",2);h.Add("Точность",2);h.Add(h.HeroDiscipline,3);
                Check(h.ChangeTrade(Chronicle.Runecrafter) && h.Investment==total/2 && h.CraftPoints==total/2 &&
                    h.TechniqueRank==3 && !h.ChangeTrade(Chronicle.Runecrafter),"license and transfer "+total);
            }
            var random=new Random(511);
            for(int i=0;i<100;i++)
            {
                var board=new RuneBoard();
                for(int t=0;t<42;t++) board.Turn(random.Next(9));
                for(int t=0;t<27 && !board.Solved;t++) board.Turn(board.Hint);
                Check(board.Solved && board.Hint==-1,"rune hints");
            }
            foreach(var name in new[]{"Мечник","Друид","Крюкарь"})
            foreach(bool viaWell in new[]{true,false})
            {
                var h=new Chronicle{Name=name,Region="Долина",Rank=1,Experience=800,Points=10};
                h.Flags.UnionWith(["cub.fed","awake","cave","watch.paid","blade.paid","mine.paid","bell.fragment"]);
                Check(!h.AcceptRescue() && !h.RestoreBell() && !h.MayEnter(SealRoom.Stone),"story order");
                h.Flags.Add("rift.heard");
                Check(h.AcceptRescue() && !h.AcceptRescue() && !h.ConfirmRescue(),"accept");
                Check(h.RescueWatch(viaWell) && !h.RescueWatch(!viaWell),"one rescue");
                h=Reload(h);
                Check(h.ConfirmRescue() && !Reload(h).ConfirmRescue() && h.Reputation==2 && h.Coins==195 && h.WellRoute==viaWell,"award");
                h.Flags.Add("nera.spoke");
                Check(h.RestoreBell() && !h.RestoreBell() && !h.OpenSky() && !h.MendLift(),"restore, rank, key");
                Check(h.Certify() && h.OpenSky() && !h.OpenSky() && !h.SetCircle() && !h.DecideHeart(true),"gates");
                h.Bag.Add(new Gear {Slot="Оружие",Name="Клеймо",Worn=true,Power=5});
                for(int i=0;i<4;i++){h.Study(h.HeroDiscipline);h.Study("Стойкость");}
                var route=viaWell ? new[]{SealRoom.Choir,SealRoom.Prism,SealRoom.Stone,SealRoom.Foundry,SealRoom.Ember,SealRoom.Ancient} :
                    new[]{SealRoom.Stone,SealRoom.Foundry,SealRoom.Ember,SealRoom.Choir,SealRoom.Prism,SealRoom.Ancient};
                foreach(var room in route)
                {
                    h.Region=room switch{
                        SealRoom.Choir or SealRoom.Prism=>SealMap.Sky,
                        SealRoom.Foundry or SealRoom.Ember=>SealMap.Forge,
                        SealRoom.Ancient=>Chronicle.Sanctuary,
                        _=>"Долина"
                    };
                    if(room is SealRoom.Prism or SealRoom.Ember)
                    {
                        var test=new GateTrial(SealArena.For(room).Biome);
                        Check(!h.MayEnter(room) && !h.Unlatch(test,false),"gate locked");
                        if(!viaWell){
                            if(test.IsSky){test.Turn(0);test.Turn(1);test.Turn(1);}
                            else {test.Turn(0);test.Turn(2);}
                        }
                        var cash=h.Coins;
                        Check(h.Unlatch(test,viaWell) && !h.Unlatch(test,true) && h.Coins==cash+(viaWell?0:12),"mechanism once");
                    }
                    if(room==SealRoom.Ancient)
                    {
                        h.Region=Chronicle.Sanctuary;
                        Check(h.Seals==3 && h.MissingSeals=="" && !h.MayEnter(room) && h.SetCircle() && !h.SetCircle(),"ritual");
                    }
                    if(h.Tired || h.Energy<h.JourneyPrice(room)) h.Rest();
                    int price=h.JourneyPrice(room),energy=h.Energy,coins=h.Coins;
                    var f=h.CrossThreshold(room) ?? throw new Exception("No entry "+room);
                    Check(!h.LeaveWithSeal(f) && h.Energy==energy-price && !h.MayEnter(room),"no reward at entry");
                    h.Battle=null;
                    f=h.CrossThreshold(room)!;
                    Check(h.Energy==energy-price,"retry without second charge");
                    var trial=f.Trial!;
                    Check(f.Remaining==(room is SealRoom.Foundry or SealRoom.Choir?2:1),"escort count "+room);
                    Check(f.Grid.Tiles[f.Player.X,f.Player.Y].IsWalkable && f.Grid.Tiles[f.Enemy.GridX,f.Enemy.GridY].IsWalkable,"landings");
                    bool reloaded=false;
                    for(int i=0;i<60 && f.State.Hp>0 && !f.Won;i++)
                    {
                        if(f.State.Strike.HasValue && !reloaded)
                        {
                            reloaded=true;
                            var danger=f.Grid.Tiles.Cast<GridTile>().Select(t=>new GridPosition(t.X,t.Y)).Where(f.Marked).ToArray();
                            h=Reload(h);f=new CaveEncounter(h);
                            Check(f.State.Seal==room && danger.Length>0 &&
                                danger.SequenceEqual(f.Grid.Tiles.Cast<GridTile>().Select(t=>new GridPosition(t.X,t.Y)).Where(f.Marked)),
                                "identical danger after load "+room);
                        }
                        var e=f.Enemy.Position;
                        int range=Math.Abs(f.Player.X-e.X)+Math.Abs(f.Player.Y-e.Y);
                        if(f.HealAmount>0 && f.State.Hp*2<f.State.MaxHealth)Check(f.DressWound(),"перевязка");
                    else if(name=="Мечник" && f.Marked(f.Player) && f.Foes.Any(e=>f.Affects(e,f.Player) && f.CounterAgainst(e)>0)) f.Ability();
                        else if(name=="Крюкарь" && f.Landing.HasValue){f.Ability();f.Select(e);}
                        else if(range<=f.AttackRange)
                        {
                            if(!f.Select(e) && f.Deployed) f.Ability();
                        }
                        else
                        {
                            var approach=f.Grid.FindPath(f.Player.X,f.Player.Y,e.X,e.Y,Array.Empty<UnitBase>());
                            if(!f.Select(approach[Math.Min(2,approach.Count-2)]) && f.Deployed) f.Ability();
                        }
                    }
                    Check(f.Won && f.State.Hp>0 && h.Coins==coins && !h.HasWon(room),$"{room} {name} hp {f.State.Hp} enemy {f.Enemy.CurrentHp}");
                    h=Reload(h);
                    f=new CaveEncounter(h);
                    for(int t=0;!f.CanExit && t<20;t++)
                    {
                        var exit=f.Grid.Room.Exit;
                        var walk=f.Grid.FindPath(f.Player.X,f.Player.Y,exit.X,exit.Y,Array.Empty<UnitBase>());
                        Check(f.Select(walk[Math.Min(2,walk.Count-1)]),"exit step");
                    }
                    Check(h.LeaveWithSeal(f) && !h.LeaveWithSeal(f) && h.Coins==coins+trial.Coins && h.HasWon(room),"single token "+room);
                    h.Battle=null;
                    h=Reload(h);
                    Check(!h.MayEnter(room),"locked replay "+room);
                    if(room==SealRoom.Stone) Check(h.MendLift() && !h.MendLift(),"lift repair");
                }
                Check(h.DecideHeart(viaWell) && !h.DecideHeart(!viaWell),"exclusive ending");
                h=Reload(h);
                Check(h.Ended && h.Beating==viaWell && h.Reputation==7 && !h.DecideHeart(!viaWell),"persistent ending");
            }
            Console.WriteLine("Vigil: incomplete saves rejected, 9/12 craft points, 100 rune puzzles, two rescues, 36 battles with reloads, both endings passed.");
        }
        finally { File.Delete(path); }
    }
}
