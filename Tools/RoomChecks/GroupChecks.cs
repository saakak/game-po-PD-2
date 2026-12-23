using System.IO;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

internal static partial class GroupChecks
{
    private static void Check(bool ok,string label)
    {
        if(!ok)throw new InvalidOperationException("Group encounter: "+label);
    }

    private static Chronicle Reload(Chronicle story)
    {
        string file=Path.GetTempFileName();
        try {story.Save(file);return Chronicle.Load(file);}
        finally {File.Delete(file);}
    }

    private static Chronicle Team(string role,int floor=2)
    {
        var site=RoadDungeon.All[0];
        var h=new Chronicle{Name=role,Region=site.Door.Region,X=site.Door.X,Y=site.Door.Y+1,Experience=400};
        h.Flags.Add("awake");
        h.Values["floor."+site.Id]=floor-1;
        h.Values[h.Mastery]=3;
        var f=h.Descend(site)!;
        Check(f.Remaining==(floor==2?3:2) && f.State.Guards!.Length+1==f.Remaining,"group created");
        return h;
    }

    private static void RejectSave(Action<CaveState> change)
    {
        var h=Team("Мечник");
        change(h.Battle!);
        try {Reload(h);throw new InvalidOperationException("Invalid group save accepted");}
        catch(InvalidDataException){}
    }

    private static void RangeAndAid()
    {
        var h=Team("Мечник");
        var room=h.Battle!;
        room.Guards![0].Hp=room.Guards[1].Hp=0;
        var f=new CaveEncounter(h);
        var archer=f.Leader;
        int hp=f.State.Hp;
        Check(CaveEncounter.Shoots(archer) && !f.DressWound() && !h.DressingSpent && f.State.Turn==0,
            "full health does not spend the dressing");
        Check(f.Select(new(2,6)) && f.State.Strike==f.Player && f.Replies.Count==0 && archer.Position==new GridPosition(6,6),
            "bow winds up four squares away");
        Check(f.Ability() && f.Replies.Count==1 && f.Replies[0].Counter==0 && f.State.Hp<hp &&
            f.State.Strike==null && f.State.GuardSpent,"ranged shot blocked but no sword at range");
        int hurt=f.State.Hp;
        h=Reload(h);f=new(h);
        int heal=f.HealAmount,turn=f.State.Turn;
        Check(heal==hp-hurt && f.DressWound() && f.State.Turn==turn+1 &&
            f.State.Hp==hp && !f.State.GuardSpent && f.State.Strike==f.Player,"use reload turn to bandage");
        Check(f.Ability() && !f.DressWound() && h.DressingSpent,"single charge");
        hurt=f.State.Hp;
        h.Battle=null;
        h=Reload(h);
        Check(h.JourneyHealth==hurt && !h.DressOnRoad(),"retreat and reload preserve spent dressing and wounds");
        f=h.Descend(RoadDungeon.All[0])!;
        Check(f.State.Hp==hurt && f.HealAmount==0,"no refresh on re-entry");
        h.Battle=null;
        h.Rest();
        Check(h.JourneyHealth==h.BattleHealth && !h.DressingSpent && !h.DressOnRoad(),"sleep");
        h=Team("Мечник");
        room=h.Battle!;
        room.Guards![0].Hp=room.Guards[1].Hp=0;
        room.Player=new(5,6);
        f=new(h);
        Check(f.Ability() && f.Replies.Count==0 && f.State.Strike==f.Player &&
            Math.Abs(f.Leader.GridX-5)+Math.Abs(f.Leader.GridY-6)==2,"backstep without instant hit");
        Check(f.Ability() && f.Replies[0].Counter==0 && f.State.Hp<hp,"close shot committed");
        h.Battle=null;
        Check(h.DressOnRoad() && !Reload(h).DressOnRoad(),"road dressing saved");
    }

    internal static void Run()
    {
        RangeAndAid();
        Pairs();
        Techniques();
        var hero=Team("Мечник");
        var room=hero.Battle!;
        room.Player=new(3,6);
        room.Guards![0].At=new(4,6);
        room.Guards[1].At=new(3,5);
        room.Strike=room.Player;room.StrikePattern=2;
        foreach(var guard in room.Guards)guard.Strike=room.Player;
        var copy=Reload(hero);
        var hit=new CaveEncounter(copy);
        var block=hit.TotalGuardLoss;
        Check(hit.MarkCount(hit.Player)==3 && block>0,"all marked");
        int health=hit.State.Hp;
        int counter=hit.CounterAgainst(hit.Foes[1]);
        Check(hit.Ability() && hit.Replies.Count==3 && hit.Replies.All(h=>h.Result==StrikeResult.Block) &&
            health-hit.State.Hp==block && counter>0 && hit.Replies[0].Counter==0 &&
            hit.Replies.Skip(1).All(r=>r.Counter==counter),"block all, counter only adjacent blows");
        Check(hit.Foes.Select(e=>e.CurrentHp).SequenceEqual(new CaveEncounter(Reload(copy)).Foes.Select(e=>e.CurrentHp)),"saved counters");
        var tired=new CaveEncounter(Reload(copy));
        int second=tired.TotalGuardLoss;
        Check(tired.State.GuardSpent && second>block && tired.Ability() &&
            tired.Replies.All(r=>r.Counter==0) && health-tired.State.Hp==block+second,"no repeat Q through save");
        Check(tired.Select(new(2,7)) && !tired.State.GuardSpent,"movement readies shield");
        var dodge=new CaveEncounter(Reload(hero));
        Check(dodge.Select(new(2,7)) && dodge.State.Hp==health && dodge.Replies.Count==3 &&
            dodge.Replies.All(r=>r.Result==StrikeResult.Miss),"dodge all three");
        Check(dodge.Feedback.Contains("Промахи ×3") && !dodge.Feedback.Contains("−0") &&
            hit.Feedback.Contains("Блок ×3") && hit.Feedback.Contains($"Герою −{block}"),"honest summary");
        var lethal=new CaveEncounter(Reload(hero));
        lethal.State.Hp=1;
        Check(lethal.Ability() && lethal.State.Hp==0 && lethal.Replies.Count==1 && lethal.Replies[0].Lost==1 &&
            !lethal.CanLoot && !lethal.CanExit,"stop after lethal reply, no negative health");
        var strike=new CaveEncounter(Reload(hero));
        int turn=strike.State.Turn;
        Check(!strike.Select(new(10,6)) && strike.State.Turn==turn,"rejected step free");
        Check(strike.Select(room.Guards[0].At) && !strike.Foes[1].IsAlive &&
            strike.Replies.Count==2 && strike.Remaining==2,"kill one cancels only its own warning");

        hero=Team("Крюкарь");
        room=hero.Battle!;
        room.Player=new(2,6);room.Enemy=new(7,6);
        room.Guards![0].At=new(6,6);room.Guards[1].At=new(2,5);
        room.Guards[1].Strike=room.Player;
        var hook=new CaveEncounter(hero);
        string before=hero.Snapshot();
        hook.Ability();
        Check(!hook.Select(room.Enemy) && hook.Aiming && hero.Snapshot()==before,"front guard blocks hook");
        Check(hook.Inspect(room.Guards[0].At) && hook.Landing==CaveEncounter.Trap,"hook forecast for guard");
        Check(hook.Select(room.Guards[0].At) && hook.TrapFired && !hook.Foes[1].IsAlive &&
            hook.Foes[1].Position==CaveEncounter.Trap && hook.Replies.Count==1 && hook.Replies[0].Source==hook.Foes[2] &&
            hook.State.Hp==health-5,"targeted pull and independent blow");
        var persisted=new CaveEncounter(Reload(hero));
        Check(!persisted.State.TrapArmed && persisted.Remaining==2 && !persisted.Foes[1].IsAlive &&
            !persisted.CanExit && !persisted.CanLoot,"dead slot stays dead");

        hero=Team("Мечник");
        room=hero.Battle!;
        room.Player=new(3,6);room.Enemy=new(5,6);
        room.Guards![0].At=new(4,6);room.Guards[1].At=new(3,7);
        room.Guards[0].Strike=room.Player;room.Guards[1].Strike=room.Player;
        var bash=new CaveEncounter(hero);
        bash.AimMastery();
        Check(!bash.Select(room.Guards[0].At) && bash.Preview==null && bash.State.Turn==0 && bash.TurnsLeft==0,"cannot push into occupied cell");
        Check(bash.Inspect(room.Guards[1].At) && bash.Preview?.Landing==new GridPosition(3,8) &&
            bash.Preview.Warning && bash.Select(room.Guards[1].At) && bash.Replies.Count==1 && bash.TurnsLeft>0,
            "new preview, remaining threat and one cooldown");

        hero=Team("Друид");
        room=hero.Battle!;
        var id=hero.BearId;
        room.Guards![0].At=new(4,6);room.Guards[1].At=new(8,6);
        var pet=new CaveEncounter(hero);
        pet.AimMastery();
        Check(pet.Select(room.Guards[0].At) && pet.BearStruck && pet.BearTarget==pet.Foes[1] &&
            pet.Bear!.Position==new GridPosition(3,6) && pet.Foes[1].CurrentHp==34-hero.MasterDamage &&
            pet.Leader.CurrentHp==84,"Morosh attacks the chosen guard");
        Check(new CaveEncounter(Reload(hero)).Bear!.Id==id,"same bear after group reload");

        hero=Team("Друид");
        room=hero.Battle!;
        room.Guards![0].At=new(1,5);
        var screened=new CaveEncounter(Reload(hero));
        Check(screened.Enemy==screened.Foes[1] && screened.AttackProblem==null && screened.Inspect(room.Enemy)
            && screened.AttackProblem!=null,"focus open lane, manual target still overrides");

        hero=Team("Мечник",1);
        room=hero.Battle!;
        room.Player=new(3,6);room.Enemy=new(4,6);room.EnemyHp=1;
        room.Guards![0].At=new(7,6);
        int purse=hero.Coins;
        var f=new CaveEncounter(hero);
        Check(f.Select(room.Enemy) && room.EnemyHp==0 && !f.Won && !f.ClearedThisTurn &&
            f.Remaining==1 && !hero.TakeDungeonChest(f) && !hero.LeaveDungeon(f) && hero.Coins==purse,"leader first, gates locked");
        var active=Reload(hero);
        f=new CaveEncounter(active);
        Check(!f.Won && f.Enemy!=f.Leader && f.Enemy.IsAlive && !f.Leader.IsAlive,"focus survivor");
        for(int i=0;i<12 && !f.Won;i++)
        {
            if(f.AttackProblem==null)f.Select(f.Enemy.Position);
            else f.Select(f.Steps().Keys.MinBy(p=>Math.Abs(p.X-f.Enemy.GridX)+Math.Abs(p.Y-f.Enemy.GridY)));
        }
        Check(f.ClearedThisTurn && f.Won && f.State.AllDefeated && !f.WindingUp && active.Coins==purse &&
            active.DepthOf(RoadDungeon.All[0])==0 && active.Battle!=null,"last enemy opens exit, no teleport");

        hero=Team("Друид");
        hero.Battle!.Guards=null;
        Check(!new CaveEncounter(Reload(hero)).Group,"old save stays single");
        RejectSave(s=>s.Guards![0].At=s.Enemy);
        RejectSave(s=>s.Guards![0].At=new(0,0));
        RejectSave(s=>s.Guards![1].At=s.Guards[0].At);
        RejectSave(s=>s.Guards![0].Strike=new(-1,5));
        RejectSave(s=>s.Guards![0].Hp=500);
        RejectSave(s=>s.Guards![1].Kind=EnemyType.EchoWraith);
        RejectSave(s=>s.Guards=[]);
        RejectSave(s=>s.Guards![0]=null!);
        Console.WriteLine("Groups: ranged windups, retreat, aid, guard fatigue, 3 blocks, 3 dodges, lethal damage, clear lane, target-specific Q/E, occupied push, companion, per-actor reload, partial gates, legacy solo and 8 malformed saves passed.");
    }
}
