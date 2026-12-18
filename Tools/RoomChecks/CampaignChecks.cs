using System.IO;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

internal static class CampaignChecks
{
    private sealed class FailRoll : Random
    {
        public override int Next(int maxValue) => maxValue-1;
    }

    private static void Check(bool condition,string name)
    {
        if(!condition) throw new InvalidOperationException("Campaign: "+name);
    }

    public static void Run()
    {
        var grid=new GridManager();
        GridPosition start=new(1,6), end=new(6,6);
        var units=new List<UnitBase>();
        GridPosition? Hook(GridPosition target) => CaveEncounter.Pull(grid,start,target,units);
        Check(Hook(end)==CaveEncounter.Trap,"landing");
        grid.Tiles[3,6].Type=TileType.Obstacle;
        Check(Hook(end)==null,"through wall");
        grid.Tiles[3,6].Type=TileType.Floor;
        var blocker=new BearUnit();
        units.Add(blocker);
        blocker.SetWorldPosition(5,6);
        Check(Hook(end)==null,"occupied landing");
        blocker.SetWorldPosition(2,6);
        Check(Hook(end)==null,"occupied line");
        units.Clear();
        Check(Hook(new(2,6))==null && Hook(new(7,6))==null && Hook(new(4,4))==null &&
              Hook(new(-1,6))==null && Hook(start)==null,"range and direction");

        var hero=new Chronicle {Name="Крюкарь"};
        Check(hero.LearnFirst() && !hero.LearnFirst(),"training once");
        var room=new CaveEncounter(hero);
        room.Ability();
        room.Grid.Tiles[5,6].Type=TileType.Obstacle;
        Check(!room.Select(end) && room.State.Turn==0 && room.State.TrapArmed,"invalid turn");
        room.Grid.Tiles[5,6].Type=TileType.Floor;
        Check(room.Select(end) && room.Enemy.Position==CaveEncounter.Trap && !room.State.TrapArmed,"pull into spikes");

        var sword=new Chronicle();
        sword.LearnFirst();
        var duel=new CaveEncounter(sword);
        duel.Select(new(4,6));
        int hp=duel.State.Hp;
        duel.Ability();
        int guarded=hp-duel.State.Hp;
        hp=duel.State.Hp;
        duel.Select(duel.Enemy.Position);
        Check(guarded>0 && guarded<hp-duel.State.Hp,"guard changes incoming hit");

        var druid=new Chronicle {Name="Друид"};
        Check(!druid.LearnFirst(),"cub needs care");
        druid.Flags.Add("cub.fed");
        druid.LearnFirst();
        var pair=new CaveEncounter(druid);
        pair.Select(new(1,5));pair.Select(new(2,5));pair.Select(new(3,5));
        int wounded=druid.BearHp;
        Check(wounded<36 && pair.Ability() && !pair.Ability(),"call cooldown");
        var save=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            druid.Save(save);
            var loaded=Chronicle.Load(save);
            var resumed=new CaveEncounter(loaded);
            Check(!resumed.Deployed && resumed.Player==pair.Player && resumed.Enemy.Position==pair.Enemy.Position,
                "position after reload");
            resumed.Select(new(2,5));
            Check(resumed.Ability() && resumed.Bear!.Id==druid.BearId && loaded.BearHp<=wounded,"no duplicate or free heal");
        }
        finally { File.Delete(save); }

        var smith=new Chronicle();
        smith.LearnFirst();
        Check(smith.JoinSmiths() && smith.ForgePersonal() && smith.Equip(smith.Bag.Single()),"basic forge");
        var weapon=smith.Bag.Single();
        int iron=smith.Get("Железо"), coal=smith.Get("Уголь");
        Check(smith.Temper(weapon,new FailRoll(),out var success) && !success && weapon.Worn &&
            smith.Get("Железо")==iron && smith.Get("Уголь")==coal-1 && weapon.Power==5,"failed temper");
        Check(!smith.TakeOrder() && !smith.DeliverBadge() && smith.TakeWatch(),"contract prerequisites");
        Check(smith.ReportVictory() && !smith.ReportVictory() && smith.CollectBadge() && smith.DeliverBadge() &&
              !smith.DeliverBadge() && smith.Reputation==3,"watch reward once");
        Check(smith.TakeOrder() && !smith.TakeOrder() && smith.ForgeOrder() && !smith.ForgeOrder() &&
              smith.DeliverOrder() && !smith.DeliverOrder() && smith.Bag.Single()==weapon && smith.Reputation==5,"reserved order");
        var before=(smith.Coins,smith.Experience,smith.Energy);
        var repeat=new CaveEncounter(smith);
        repeat.Select(new(4,6));
        int life=repeat.State.EnemyHp;
        repeat.Select(repeat.Enemy.Position);
        Check(life-repeat.State.EnemyHp==24+smith.Level*2+weapon.Power,"equipped attack");
        for(int i=0;i<5 && !repeat.Won;i++) repeat.Select(repeat.Enemy.Position);
        Check(repeat.Won && before==(smith.Coins,smith.Experience,smith.Energy),"practice no payout");
        foreach(bool slow in new[]{false,true})
        {
            var rhythm=new ForgeBeat(slow);
            Check(!rhythm.Strike(0) && rhythm.Failed,"off-beat");
            rhythm=new ForgeBeat(slow);
            Check(rhythm.Strike(.5*rhythm.Period) && !rhythm.Strike(.51*rhythm.Period),"one strike per sweep");
            Check(rhythm.Strike(2.5*rhythm.Period) && rhythm.Strike(3.5*rhythm.Period) && rhythm.Complete,"skip and retry");
        }
        Console.WriteLine("Campaign: guard, cub, hook, saves, smithing, equipment and both contracts passed.");
    }
}

