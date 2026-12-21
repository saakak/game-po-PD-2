using System.IO;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

internal static class MasteryGearChecks
{
    private static void Check(bool ok,string detail)
    {
        if(!ok)throw new InvalidOperationException("Mastery gear · "+detail);
    }

    private static Chronicle Hero(string name,int rank,int sense=0,int brace=0)
    {
        var h=new Chronicle{Name=name,Cap=40,Rank=3};
        h.Flags.UnionWith(["cub.fed","mine.paid","smith.license","rune.license","home.furnace","home.anvil"]);
        Check(h.LearnFirst(),"awakening");
        h.Gain(38*80);
        foreach(var (id,n) in new[]{(h.Mastery,rank),("Чутьё",sense),("Закалка",brace)})
            for(int i=0;i<n;i++)Check(h.Study(id),id);
        foreach(string id in Outfitting.Plans.SelectMany(p=>p.Materials).Select(m=>m.Item).Distinct())
            h.Add(id,50);
        return h;
    }

    private static Gear Craft(Chronicle h,string id)
    {
        var plan=Outfitting.Find(id)!;
        var parts=plan.Parts.Select(key=>Craft(h,key).Id).ToArray();
        h.Trade=plan.Rune ? Chronicle.Runecrafter : Chronicle.SmithName;
        Check(h.Make(plan,parts),"craft "+id);
        return h.Bag.Last();
    }

    private static Gear Wear(Chronicle h,string id)
    {
        var item=Craft(h,id);
        Check(h.Equip(item) && h.Wears(id),"wear "+id);
        return item;
    }

    private static Chronicle Reload(Chronicle h)
    {
        string path=Path.GetTempFileName();
        try { h.Save(path);return Chronicle.Load(path); }
        finally { File.Delete(path); }
    }

    // Keep the mine's real floor, damage and navigation. Give the keeper enough
    // life to survive the opening skill and the subsequent cooldown turns.
    private static CaveEncounter Arena(Chronicle h,int player,int enemy,int? cub=null)
    {
        var s=new CaveEncounter(h,3).State;
        s.Player=new(player,6);
        s.Enemy=new(enemy,6);
        s.Cub=cub is int x ? new GridPosition(x,6):null;
        // This isolated gear fixture deliberately exceeds the live boss's
        // maximum HP. Use the single-actor format also read by veteran slots.
        s.Guards=null;
        s.EnemyHp=600;
        return new CaveEncounter(h);
    }

    internal static void Run()
    {
        foreach(string role in new[]{"Мечник","Друид","Крюкарь"})
        {
            foreach(int rank in new[]{1,3,5})
            foreach(bool twin in new[]{false,true})
            foreach(bool glow in new[]{false,true})
                Technique(role,rank,twin,glow);
            foreach(int brace in new[]{0,2,5})
            foreach(bool plate in new[]{false,true})
                Armour(role,brace,plate);
            foreach(int sense in new[]{0,2,5})
            foreach(bool fleece in new[]{false,true})
                Spikes(role,sense,fleece);
            Condition(role);
            ReinforcedSet(role);
        }
        BearWalk();
        var invalid=Hero("Мечник",1);
        Wear(invalid,"fleece");
        invalid.Values["Чутьё"]=7;
        Check(invalid.TrapCost==0,"invalid rank cannot heal");
        bool rejected=false;
        try { Reload(invalid); }
        catch(InvalidDataException){rejected=true;}
        Check(rejected,"reject out-of-range passive");
        Console.WriteLine("Mastery gear: 3 heroes, cooldown, armour, spikes, no false danger, saved ranks and equipment passed.");
    }

    private static void Technique(string role,int rank,bool twin,bool glow)
    {
        string label=$"{role} E{rank} twin={twin} glow={glow}";
        var h=Hero(role,rank,2);
        if(twin)Wear(h,"twin");
        if(glow)Wear(h,"glow");
        var coat=Wear(h,"fleece");
        bool sword=role=="Мечник",bear=role=="Друид";
        int basic=104+(twin?12:0)+(glow?3:0);
        int expected=(bear?20:basic)+4*rank+(twin?8:0);
        int wait=Math.Max(1,(rank==1?3:rank==3?2:1)-(glow?1:0));
        var f=sword ? Arena(h,3,4) : bear ? Arena(h,2,6,4) : Arena(h,4,3);
        Check(f.AttackDamage==basic && h.MasterDamage==expected && f.State.MaxHealth==204,label+" stats");
        string before=h.Snapshot();
        Check(!h.Unequip(coat) && !h.Equip(coat) && !h.Study("Чутьё") && h.Snapshot()==before,label+" locked");
        f.AimMastery();
        Check(f.Preview is {} move && move.Path.Contains(CaveEncounter.Trap) &&
            move.Description.Contains(sword?"−18":"−9") && !f.Select(f.Player) && h.Snapshot()==before,label+" forecast");
        Check(f.Select(f.Enemy.Position) && f.TrapFired && !f.State.TrapArmed &&
            600-f.State.EnemyHp==expected+(sword?18:0) && f.State.Hp==204-(role=="Крюкарь"?9:0) &&
            h.BearHp==(bear?27:36) && f.TurnsLeft==wait,label+" resolution");
        h=Reload(h);
        f=new CaveEncounter(h);
        Check(!f.State.TrapArmed && f.TurnsLeft==wait && h.MasterDamage==expected &&
            (!bear || f.Bear?.CurrentHp==27 && f.Deployed),label+" reload");
        for(int remaining=wait;remaining>0;remaining--)
        {
            before=h.Snapshot();
            f.AimMastery();
            Check(!f.SpecialAim && before==h.Snapshot(),label+" recast");
            var step=f.Steps().Keys.First(p=>p!=f.Player);
            Check(f.Select(step) && !f.TrapFired && f.TurnsLeft==remaining-1,label+" cooldown");
        }
        // The keeper can wound the cub while the charge is cooling down.
        // Finishing the cooldown must never enable a charge without its actor.
        before=h.Snapshot();
        f.AimMastery();
        Check(f.TurnsLeft==0 && before==h.Snapshot(),label+" cooldown ended without a turn");
        if(bear && h.BearHp==0)
            Check(f.BearDown && !f.SpecialAim && f.Preview==null && f.Feedback.Contains("ранен"),label+" wounded");
        else
            Check(f.SpecialAim && (!bear || f.Deployed),label+" ready");
    }

    private static void Armour(string role,int rank,bool plate)
    {
        var h=Hero(role,1,brace:rank);
        if(plate)Wear(h,"plate");
        var f=Arena(h,3,4);
        int hp=190+(plate?27:0),raw=(int)f.Enemy.EffectiveDamage;
        int saved=Math.Min(raw-1,2*rank+(plate?3:0));
        Check(f.State.Hp==hp && f.Brace==saved,role+" armour");
        f.State.Strike=f.Player;
        if(role=="Мечник")
        {
            hp-=(raw+3)/4;
            Check(f.Ability() && f.Result==StrikeResult.Block && f.State.Hp==hp &&
                !f.State.BraceUsed && f.Brace==saved && f.State.EnemyHp==588,"block preserves armour");
        }
        h=Reload(h);
        f=new CaveEncounter(h);
        hp-=raw-saved;
        Check(f.Select(f.Enemy.Position) && f.Result==StrikeResult.Hit && f.State.Hp==hp &&
            f.State.BraceUsed && f.Brace==0,role+" first hit");
        f=new CaveEncounter(Reload(h));
        Check(f.Select(f.Enemy.Position) && f.State.Hp==hp-raw,role+" no second reduction");
    }

    private static void Spikes(string role,int sense,bool fleece)
    {
        var h=Hero(role,3,sense,2);
        if(fleece)Wear(h,"fleece");
        int cost=18-3*sense-(fleece?3:0);
        bool bear=role=="Друид";
        if(bear)h.BearHp=cost+1;
        var f=bear ? Arena(h,2,6,4) : Arena(h,4,3);
        if(!bear)f.State.Hp=cost+1;
        Check(f.AllySpikeDamage==cost,role+" trap price");
        if(role=="Мечник")Check(f.Select(CaveEncounter.Trap),"walk onto spikes");
        else
        {
            if(cost>0)
            {
                var injured=Reload(h);
                if(bear)injured.BearHp=cost;else injured.Battle!.Hp=cost;
                var blocked=new CaveEncounter(injured);
                blocked.AimMastery();
                Check(blocked.Preview==null && !blocked.Select(blocked.Enemy.Position) &&
                    blocked.State.TrapArmed && blocked.State.Turn==0 && blocked.TurnsLeft==0,role+" lethal path");
            }
            f.AimMastery();
            if(cost==0)Check(f.Preview is {Warning:false} forecast &&
                forecast.Description.Contains("без урона") && !forecast.Description.Contains("−0"),role+" safe preview");
            Check(f.Preview!=null && f.Select(f.Enemy.Position),role+" surviving path");
        }
        Check(!f.Feedback.Contains("−0"),role+" no negative zero");
        Check(f.TrapFired && !f.State.TrapArmed && !f.State.BraceUsed &&
            (bear ? h.BearHp==1 && f.Deployed : f.State.Hp==1),role+" spike damage");
    }

    private static void BearWalk()
    {
        var h=Hero("Друид",3,2,2);
        Wear(h,"fleece");
        var f=Arena(h,3,6,4);
        Check(f.Select(new(3,5)) && f.TrapFired && h.BearHp==27 && f.State.Cub==CaveEncounter.Trap &&
            f.BearStruck && f.State.Strike==f.State.Cub,"automatic step");
        f=new CaveEncounter(Reload(h));
        Check(f.Select(new(3,6)) && f.Result==StrikeResult.Hit &&
            f.Bear!.CurrentHp==27-f.Enemy.EffectiveDamage && !f.State.BraceUsed,"bear cannot consume hero protection");
    }

    private static void ReinforcedSet(string role)
    {
        var h=Hero(role,3,brace:2);
        Wear(h,"twin");
        var lamp=Wear(h,"glow");
        var plate=Wear(h,"plate");
        h.Region="Долина";
        h.X=Artisan.College.X;
        h.Y=Artisan.College.Y;
        h.CraftPoints=10;
        Check(h.Practice("Техника") && h.Practice("Клёпка") && h.Stitch(plate),"lining");
        h.Trade=Chronicle.Runecrafter;
        Check(h.Practice("Огранка") && h.Practice("Вязь") && h.Stitch(plate) &&
            h.Stitch(lamp) && h.Practice("Вязь") && h.StitchCandidate(plate),"runes");
        var f=Arena(h,3,4);
        Check(!h.Stitch(plate) && !h.Stitch(lamp) && f.State.Hp==222 && h.MaxEnergy==127,"locked stitching");
        f.State.Strike=f.Player;
        h=Reload(h);
        f=new CaveEncounter(h);
        Check(h.MaxEnergy==127 && h.BattleHealth==222 && f.State.MaxHealth==222 &&
            h.MasterWait==1 && h.MasterDamage==(role=="Друид"?40:139) &&
            f.Select(f.Enemy.Position) && f.State.Hp==222-(int)f.Enemy.EffectiveDamage+7,
            role+" reinforced set");
    }

    private static void Condition(string role)
    {
        var h=Hero(role,1);
        var weapon=Wear(h,"twin");
        var lamp=Wear(h,"glow");
        var coat=Wear(h,"plate");
        var fur=Wear(h,"fleece");
        Check(!coat.Worn && h.GuardStrength==0 && h.TrapCost==15,"exclusive coats");
        Check(h.Equip(coat) && !fur.Worn && h.TrapCost==18 && h.GuardStrength==3,"swap coats");
        Check(h.Unequip(lamp) && h.MasterWait==3 && h.Equip(lamp),"remove lamp");
        weapon.Durability=coat.Durability=1;
        h.WearOut();
        Check(lamp.Durability>0 && h.MasterWait==2 && !h.Equip(weapon) && !h.Equip(coat),"durability");
        h=Reload(h);
        Check(h.BasicDamage==107 && h.MasterDamage==(role=="Друид"?24:111) &&
            h.BattleHealth==190 && h.GuardStrength==0 && !h.Wears("twin"),role+" broken equipment");
        h.Bag.Single(g=>g.Blueprint=="fleece").Worn=true;
        try { Reload(h);throw new InvalidOperationException("stacked coats accepted"); }
        catch(InvalidDataException) { }
    }
}
