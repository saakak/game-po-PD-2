using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

internal static partial class GroupChecks
{
    private static void Pairs()
    {
        static Gear Add(Chronicle h,string id)
        {
            var p=Outfitting.Find(id)!;
            var g=new Gear{Slot=p.Slot,Name=p.Title,Power=p.Power,Blueprint=id,Quality=GearQuality.Epic};
            h.Bag.Add(g);
            return g;
        }
        static Chronicle Kit(GearPair pair,string role="Мечник")
        {
            var h=new Chronicle{Name=role};
            h.Flags.Add("awake");
            var coat=Add(h,pair.Coat);
            var charm=Add(h,pair.Charm);
            var other=Add(h,"gather");
            Check(coat.Slot==Chronicle.CoatSlot && charm.Slot==Chronicle.CharmSlot &&
                GearPair.For(coat.Blueprint)==pair && GearPair.For(charm.Blueprint)==pair,"pair recipes");
            Check(h.Equip(charm) && h.Pair==null && h.PairWith(coat)==pair && !coat.Worn,"preview only");
            Check(h.Equip(coat) && h.Pair==pair && h.PairWith(other)==null && charm.Worn,"lost bonus preview");
            Check(h.Equip(other) && h.Pair==null && h.Equip(charm),"mismatched outfit");
            Check(h.Unequip(coat) && h.Pair==null && h.Equip(coat),"unequip");
            coat.Durability=1;
            h.WearOut();
            Check(h.Pair==null && Reload(h).Pair==null,"damaged outfit stays inactive");
            h.Add(Chronicle.RepairKit);
            Check(h.MendOnRoad(coat) && h.Pair==pair,"repair");
            var copy=Reload(h);
            Check(copy.Pair==pair && copy.Bag.Single(x=>x.Id==coat.Id).Worn,"same pieces on load");
            return copy;
        }
        Check(GearPair.All.SelectMany(p=>new[]{p.Coat,p.Charm}).Distinct().Count()==2*GearPair.All.Length,
            "no ambiguous partner");

        var hurt=Kit(GearPair.Watch);
        hurt.Wounds=hurt.BattleHealth-1;
        var mail=hurt.Bag.Single(x=>x.Blueprint=="guard");
        hurt.Unequip(mail);
        var patrol=new CaveEncounter(hurt);
        Check(patrol.Select(new(2,6)) && patrol.State.Hp==1,"one step, no healing");
        hurt.Battle=null;
        hurt.Equip(mail);
        Check(hurt.JourneyHealth==1,$"no free heal by removing the coat at 1 HP and retreating, got {hurt.JourneyHealth}");
        var lighter=Add(hurt,"quilt");
        var spare=Add(hurt,"guard");
        Check(!hurt.Unequip(mail) && !hurt.Equip(lighter) && hurt.Equip(spare) &&
            hurt.JourneyHealth==1 && spare.Worn && !mail.Worn,"only a fatal downgrade is blocked");
        Check(hurt.DressOnRoad() && hurt.Equip(lighter) && hurt.Unequip(lighter),"can change after bandaging");
        hurt.Coins=150;
        var sword=Add(hurt,"dawn");
        Check(hurt.Equip(sword),"blade with health");
        hurt.Wounds=hurt.BattleHealth-1;
        Check(!hurt.OrderRune(sword) && hurt.Coins==150 && hurt.Service==null && hurt.Bag.Contains(sword),
            "cannot bypass by lending a vital weapon");
        hurt.Rest();
        Check(hurt.OrderRune(sword) && hurt.CollectRune(),"can engrave again at full health");

        var h=Kit(GearPair.Watch);
        var f=new CaveEncounter(h);
        Check(!h.Unequip(h.Bag[0]) && !h.Equip(h.Bag[2]),"outfit locked in combat");
        Check(f.Select(new(4,6)) && f.State.Strike==f.Player && f.Brace==GearPair.Guard,"ward preview");
        int before=f.State.Hp,damage=f.IncomingDamage(f.Enemy,f.Player);
        Check(f.Select(f.Enemy.Position) && before-f.State.Hp==damage-GearPair.Guard && f.State.BraceUsed,
            "first unblocked strike reduced");
        f=new CaveEncounter(Reload(h));
        Check(f.Brace==0,"ward spent survives reload");
        h=Kit(GearPair.Watch);
        f=new(h);
        Check(f.Select(new(4,6)) && f.Ability() && !f.State.BraceUsed && f.Brace>0,"block saves the ward");

        h=Kit(GearPair.Scout,"Крюкарь");
        f=new(h);
        var far=f.Steps().First(kv=>kv.Value==4 && !f.RouteTo(kv.Key).Contains(CaveEncounter.Trap)).Key;
        Check(f.StepsPerTurn==4 && f.Select(far) && f.Player==far,"extra step used");
        f=new(Reload(h));
        Check(f.State.Turn==1 && f.StepsPerTurn==4 && f.Select(f.Steps().First(x=>x.Value==1).Key) &&
            f.StepsPerTurn==3 && f.Steps().All(x=>x.Value<=3),"stride expires on third turn");

        h=Kit(GearPair.Tide,"Друид");
        f=new(h);
        f.State.ChimePattern=3;
        f.State.Turn=1;
        f=new(Reload(h));
        f.AimChime();
        f.PreviewChime(f.Enemy.Position);
        before=f.FocusLife;
        int power=h.BasicDamage+Math.Clamp(h.BasicDamage/4,5,14)+GearPair.Ring;
        Check(f.ChimePreview?.Power==power,$"pair preview {f.ChimePreview?.Power} vs {power}, {f.Player}, {f.Enemy.Position}, {f.ChimeProblem}, {f.ChimePower}");
        // On the reply the risen walks onto the spikes. Keep that damage
        // separate from the preview of the player's R.
        Check(f.Select(f.Enemy.Position) &&
            f.HitsThisTurn.Single(x=>x.Unit==f.Enemy && x.Source==HitSource.Action).Lost==power &&
            f.HitsThisTurn.Single(x=>x.Unit==f.Enemy && x.Source==HitSource.Spike).Lost==CaveEncounter.SpikeDamage &&
            before-f.FocusLife==power+CaveEncounter.SpikeDamage &&
            f.State.ChimeSpent && !f.ChimeReady,"single-use R and subsequent trap resolve separately");

        h=Kit(GearPair.Dew);
        h.Wounds=h.BattleHealth-5;
        int road=h.TravelHeal;
        f=new(h);
        int amount=f.HealAmount;
        Check(amount==(h.BattleHealth+1)/2 && amount>road && f.DressWound() && f.State.Hp==5+amount &&
            f.State.Turn==1 && f.HealAmount==0,"one enhanced dressing, one turn");
        h=Reload(h);
        h.Battle=null;
        Check(h.JourneyHealth==5+amount && h.TravelHeal==0 && !h.DressOnRoad(),"no second dressing on retreat");
        Console.WriteLine("Gear pairs · watch, scout, tide, dew, previews, wear, repair and reload passed");
    }
}
