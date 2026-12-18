using System.IO;
using System.Windows;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

internal static class DungeonChecks
{
    static void Check(bool value,string label)
    {
        if(!value)throw new InvalidOperationException("Подземелья · "+label);
    }

    static Chronicle Reload(Chronicle hero)
    {
        string file=Path.GetTempFileName();
        try { hero.Save(file);return Chronicle.Load(file); }
        finally { File.Delete(file); }
    }

    internal static void Run()
    {
        var nav=new WorldNavigation();
        foreach(var site in RoadDungeon.All)
        foreach(string role in new[]{"Мечник","Друид","Крюкарь"})
        {
            var door=site.Door;
            var h=new Chronicle{Name=role,Region=door.Region,X=door.X,Y=door.Y+1,
                Experience=80*(site.Level-1),BearGrowth=1,Coins=240};
            h.Flags.Add("door");
            Check(!nav.CanStand(h,new Point(door.X,door.Y-1)) && nav.CanStand(h,new Point(door.X,door.Y)),site.Name+" door");
            var from=h.Overseas?new Point(8,21):new Point(door.X<100?58:104,25);
            Check(nav.Path(h,from,new Point(door.X,door.Y),true)!=null,"trail "+site.Name);
            Check(h.Descend(site)==null,"before mentor");
            h.Flags.Add("awake");
            h.Energy=0;
            Check(h.Descend(site)==null,"no energy");
            h.Rest();
            h.Add(h.HeroDiscipline,2);
            Check(h.JoinSmiths() && h.ForgePersonal() && h.Equip(h.Bag.Single()),"equipment");
            Check(h.BuyStockGear("guard") && h.Equip(h.Bag.Last()),"armour");
            int energy=h.Energy,fee=h.DescentPrice(site);
            Guid bear=h.BearId;
            var start=h.Descend(site);
            Check(start!=null && h.Energy==energy-fee && h.Descend(site)==null,"single ticket");
            h.Battle=null;h=Reload(h);
            for(int i=1;i<=site.Rooms.Length;i++)
            {
                var f=h.Descend(site)??throw new InvalidOperationException("Blocked "+role+" "+site.Name+" "+i);
                Check(f.State.Floor==i && f.Grid.Room.Chest!=null && !f.CanLoot && !h.TakeDungeonChest(f) &&
                    h.Energy==energy-fee && !h.LeaveDungeon(f) && h.BearId==bear,"no early loot");
                var chest=f.Grid.Room.Chest!.Value;
                string prefix=role+" "+site.Name+" "+i;
                var floor=f.Grid.GetReachableCells(f.Player.X,f.Player.Y,180,Array.Empty<UnitBase>());
                Check(floor.ContainsKey(f.Grid.Room.Exit) && floor.Count+1==f.Grid.Tiles.Cast<GridTile>().Count(t=>t.IsWalkable),prefix+" floor");
                bool phase=false;
                for(int n=0;n<50 && !f.Won && f.State.Hp>0;n++)
                {
                    if(n==1)
                    {
                        h=Reload(h);f=new CaveEncounter(h);
                        Check(f.Grid.Room.Chest==chest && f.State.Floor==i && f.State.Turn==1,prefix+" load");
                    }
                    if(f.Resonating)phase=true;
                    if(role=="Крюкарь" && f.Landing.HasValue)
                    {
                        f.Ability();Check(f.Select(f.Enemy.Position),prefix+" pull");
                    }
                    else if(role=="Мечник" && f.Marked(f.Player))Check(f.Ability(),prefix+" guard");
                    else if(f.AttackProblem==null)Check(f.Select(f.Enemy.Position),prefix+" attack");
                    else if(f.Deployed && f.AttackProblem.Contains("Мороша"))Check(f.Ability(),prefix+" recall");
                    else
                    {
                        var steps=f.Steps().Keys.Where(x=>x!=f.Player).OrderBy(x=>Math.Abs(x.X-f.Enemy.GridX)+Math.Abs(x.Y-f.Enemy.GridY)+(x==CaveEncounter.Trap && f.State.TrapArmed?2:0)).ToList();
                        Check(steps.Count!=0 && f.Select(steps.First()),prefix+" approach");
                    }
                }
                Check(f.Won && f.State.Hp>0 && (!f.IsKeeper || phase),prefix+" battle hp="+f.State.Hp+" foe="+f.State.EnemyHp);
                h=Reload(h);f=new CaveEncounter(h);
                Check(f.Won && h.DepthOf(site)==i-1 && f.Grid.Room.Chest==chest,prefix+" manual exit");
                void Walk(CaveEncounter room,GridPosition target)
                {
                    for(int j=0;j<20 && room.Player!=target;j++)
                    {
                        var path=room.RouteTo(target);
                        Check(path.Count>0 && room.Select(path[Math.Min(2,path.Count-1)]),prefix+" reachable");
                    }
                    Check(room.Player==target,prefix+" arrived");
                }
                // Follow the same clear save down both branches. A chest is
                // optional, even on the last floor, and never part of gate pay.
                var skip=Reload(h);
                var bare=new CaveEncounter(skip);
                Walk(bare,bare.Grid.Room.Exit);
                Check(skip.LeaveDungeon(bare) && !skip.TakeDungeonChest(bare),prefix+" skip chest");
                skip=Reload(skip);
                Check(skip.DepthOf(site)==i && skip.Coins==h.Coins+bare.GateMoney &&
                    !skip.Has($"chest.{site.Id}.{i}") && !skip.LeaveDungeon(bare),prefix+" bare gate reward");
                var corrupt=Reload(h);
                corrupt.Battle!.ChestTaken=true;
                try { Reload(corrupt); throw new InvalidOperationException(prefix+" inconsistent chest accepted"); }
                catch(InvalidDataException) { }
                var byChest=floor.Keys.Append(f.Player).First(at=>Math.Abs(at.X-chest.X)+Math.Abs(at.Y-chest.Y)==1);
                int coins=h.Coins;
                Walk(f,byChest);
                Check(h.TakeDungeonChest(f) && !h.TakeDungeonChest(f) && h.Coins==coins+12,prefix+" chest");
                h=Reload(h);f=new CaveEncounter(h);
                Check(!h.TakeDungeonChest(f) && f.Grid.Room.ChestOpened,prefix+" chest reload");
                Walk(f,f.Grid.Room.Exit);
                Check(f.CanExit && h.LeaveDungeon(f) && !h.LeaveDungeon(f) && h.Battle==null &&
                    h.Coins==coins+12+f.GateMoney && h.DepthOf(site)==i,prefix+" single exit");
                if(role=="Друид" && h.BearHp<=0){h.Rest();energy=h.MaxEnergy;fee=0;}
                h=Reload(h);
            }
            Check(h.Completed(site) && h.Descend(site)==null && h.Bag.Count(x=>x.Blueprint==site.Relic)==1 &&
                h.Region==door.Region && h.X==door.X && h.Y==door.Y+1,"return "+role+" "+site.Name);
        }
        Console.WriteLine("Dungeons: 3 routes, 3 heroes, 27 battles, 27 single chests, 27 skips, inconsistent chest data rejected, manual exits, retreat, boss phases, saves and persistent equipment passed.");
    }
}
