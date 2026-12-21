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
            Check(!rhythm.Strike(0) && rhythm.Failed && rhythm.TimingError<0,"early heating");
            foreach(bool late in new[]{true,false})
            {
                var final=new ForgeBeat(slow);
                for(int i=0;i<3;i++)Check(final.Strike((i+final.Target)*final.Period) && final.Centred(i),"perfect hit");
                double miss=late?.9:.1;
                Check(!final.Strike((3+miss)*final.Period) && (final.TimingError>0)==late &&
                    Math.Abs(final.LastPhase-(1-miss))<.001,"reversed quench feedback");
            }
            rhythm=new ForgeBeat(slow);
            for(int j=0;j<ForgeBeat.Required;j++)
            {
                double position=rhythm.Cooling?1-rhythm.Target:rhythm.Target;
                double time=(2*j+position)*rhythm.Period;
                Check(rhythm.Strike(time) && !rhythm.Strike(time+.001) && !rhythm.Failed,"one strike per sweep");
            }
            Check(rhythm.Complete && rhythm.Grade==Metalwork.Masterful && !rhythm.Strike(10*rhythm.Period),"skip and finish once");
            rhythm=new ForgeBeat(slow,"ore");
            for(int j=0;j<ForgeBeat.Required;j++)
            {
                double edge=rhythm.Target+rhythm.Window*.9;
                Check(rhythm.Strike((j+(rhythm.Cooling?1-edge:edge))*rhythm.Period),"edge still counts");
            }
            Check(rhythm.Grade==Metalwork.Accurate && rhythm.Centres==0,"quality depends on precision");
            foreach(var grade in new[]{Metalwork.Standard,rhythm.Grade,Metalwork.Masterful})
            {
                var smithTest=new Chronicle{Name="Мечник",Trade=Chronicle.SmithName};
                smithTest.Flags.Add("blade.paid");
                var plan=Outfitting.Find("ore")!;
                foreach(var (item,n) in plan.Materials)smithTest.Add(item,n);
                Check(smithTest.Make(plan,[],grade) && smithTest.Get("Железо")==0 &&
                    smithTest.Get("Уголь")==(grade==Metalwork.Masterful?1:0) && smithTest.Get("Янтарь")==0 &&
                    !smithTest.Make(plan,[],grade) && smithTest.Bag.Count==1,"refund only for centred work "+grade);
            }
            foreach(string design in new[]{"ore","steel","dawn","echo","twin","zenith"})
            foreach(int exact in new[]{3,4})
            {
                var fine=new ForgeBeat(slow,design,true);
                var plain=new ForgeBeat(slow,"leta");
                for(int j=0;j<ForgeBeat.Required;j++)
                {
                    Check(fine.Window<plain.Window && fine.Bullseye<plain.Bullseye &&
                        fine.Target>fine.Window && fine.Target+fine.Window<1 && fine.StarsNeeded==4,
                        "precision zones "+design);
                    double hit=fine.Target+(j<exact?0:fine.Window*.85);
                    Check(fine.Strike((j+(fine.Cooling?1-hit:hit))*fine.Period),"advanced work "+design);
                    Check(plain.Strike((j+(plain.Cooling?1-plain.Target:plain.Target))*plain.Period),"commission");
                }
                Check(fine.Centres==exact && fine.Grade==(exact==3?Metalwork.Accurate:Metalwork.Masterful),
                    "advanced grade "+design);
            }
        }
        foreach(string role in new[]{"Мечник","Друид","Крюкарь"})
        {
            var broke=new Chronicle{Name=role,Coins=0};
            broke.Flags.UnionWith(["awake","watch.paid"]);
            Check(broke.TakeOrder() && broke.JoinSmiths(),"accept when broke");
            broke.Values["Железо"]=broke.Values["Уголь"]=0;
            Check(broke.ForgeOrder() && !broke.ForgeOrder() && broke.DeliverOrder() &&
                !broke.DeliverOrder() && broke.Coins==Chronicle.CommissionPay &&
                broke.Get("Заготовка Леты")==0 && !broke.HasStock,"commission requires no purchase "+role);
            var apprentice=new Chronicle{Name=role};
            apprentice.Flags.Add("awake");
            Check(apprentice.JoinSmiths() && !apprentice.JoinSmiths() && apprentice.Get("Уголь")==2 && apprentice.Get("Железо")==2,"starter supply once");
            int time=apprentice.Minutes;
            Check(apprentice.TemperChance==65 && apprentice.Practice("Техника") && apprentice.Practice("Техника") &&
                apprentice.TemperChance==85 && apprentice.HeatChance(Metalwork.Accurate)==95,"skill ceiling");
            Check(apprentice.ForgePersonal(Metalwork.Masterful) && apprentice.Bag.Single().Power==apprentice.WeaponPower+1 &&
                apprentice.Bag.Single().Quality==GearQuality.Rare && apprentice.Get("Уголь")==2 &&
                apprentice.Minutes==time+Chronicle.SmithMinutes,"proper hand work");
            Check(apprentice.Temper(apprentice.Bag.Single(),new FailRoll(),out var better,Metalwork.Masterful) && better &&
                apprentice.Get("Железо")==0 && apprentice.Get("Уголь")==1,"master temper uses stock");
            int count=1;
            while(count<12 && apprentice.Supplies() && apprentice.ForgePersonal())count++;
            Check(count==3 && !apprentice.Supplies(),"budget with one upgrade");
            var buyer=new Chronicle{Name=role,Coins=300};
            buyer.Flags.Add("awake");buyer.JoinSmiths();
            foreach(int price in new[]{42,54,66,66})
            {
                var quote=buyer.SupplyOffer;
                int cash=buyer.Coins,stock=buyer.Get("Железо");
                Check(quote.Price==price && buyer.BuySupplies(quote) && !buyer.BuySupplies(quote) &&
                    buyer.Coins==cash-price && buyer.Get("Железо")==stock+1,"one supply and one charge");
            }
            var old=buyer.SupplyOffer;
            buyer.Rest();
            Check(!buyer.BuySupplies(old) && buyer.SupplyOffer.Price==Chronicle.SupplyPrice &&
                buyer.Supplies() && !buyer.Supplies(),"new day and tight purse");
        }
        Console.WriteLine("Campaign: guard, cub, hook, saves, smithing, equipment and both contracts passed.");
    }
}

