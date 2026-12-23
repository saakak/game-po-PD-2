using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

internal static partial class GroupChecks
{
    private static void Techniques()
    {
        var kinds=Enum.GetValues<EnemyType>();
        var moves=kinds.Select(MobAttack.For).ToArray();
        Check(moves.Select(x=>x.Name).Distinct().Count()==kinds.Length,"distinct attack names");
        foreach(var move in moves)
        for(int p=0;p<=8;p++)
        foreach(var from in new[]{new GridPosition(4,6),new GridPosition(6,5)})
        {
            int shape=move.Pattern(from,new(6,6),p);
            Check(shape!=p && shape is >0 and <=8,"reflected shape "+move.Name);
        }
        // Use the ordinary encounter constructor, one normal swing, one
        // reply, and the next committed warning. Do not assign Primed.
        static Chronicle Mine(int depth)
        {
            var story=new Chronicle{Name="Мечник",Experience=400};
            story.Flags.Add("awake");
            var state=new CaveEncounter(story,depth).State;
            foreach(var slot in state.Guards!)slot.Hp=0;
            state.Player=new(5,6);
            state.TrapArmed=false;
            return story;
        }
        var keeper=Mine(2);
        var heavy=Charge(keeper,StrikeTrait.Heavy);
        int hp=heavy.State.Hp,shield=heavy.TotalGuardLoss;
        Check(heavy.IncomingDamage(heavy.Leader,heavy.Player)>heavy.Leader.EffectiveDamage &&
            heavy.Ability() && hp-heavy.State.Hp==shield && heavy.State.Strike==null,"heavy block and breathing room");
        Check(heavy.Ability() && heavy.Replies.Count==0 && heavy.State.Strike!=null && !heavy.State.Primed,"ordinary return after heavy");
        var dodge=new CaveEncounter(Reload(keeper));
        var exit=dodge.Steps().Keys.First(c=>c!=dodge.Player && !dodge.Marked(c));
        Check(dodge.Select(exit) && dodge.Replies.Single().Result==StrikeResult.Miss &&
            dodge.State.Hp==hp && dodge.State.Strike==null,"avoid heavy");
        var mine=Mine(1);
        var spirit=Charge(mine,StrikeTrait.Siphon);
        int before=spirit.State.EnemyHp;
        Check(spirit.Select(spirit.Leader.Position),"damage the spirit");
        var drain=spirit.Replies.Single();
        Check(drain.Result==StrikeResult.Hit && drain.Restored>0 && drain.Restored==(drain.Lost+1)/2 &&
            spirit.State.EnemyHp==before-spirit.AttackDamage+drain.Restored,"siphon only actual damage");
        var blocked=new CaveEncounter(Reload(mine));
        Check(blocked.Ability() && blocked.Replies.Single().Restored==0,"no siphon through shield");

        var squad=Team("Мечник");
        var state=squad.Battle!;
        foreach(var slot in state.Guards!)slot.Hp=0;
        var bow=new CaveEncounter(squad);
        Check(bow.Select(new(2,6)) && bow.Ability() && state.Primed && !state.Strike.HasValue,"archer remembers during reload");
        var saved=Reload(squad);
        bow=new CaveEncounter(saved);
        Check(bow.DressWound() && bow.Technique(bow.Leader)?.Trait==StrikeTrait.Volley,"volley on redraw");
        var volley=new CaveEncounter(Reload(saved));
        int loss=volley.TotalGuardLoss,life=volley.State.Hp;
        Check(volley.Ability() && volley.Replies.Single().Cells is {Length:>=2} && life-volley.State.Hp==loss &&
            !volley.State.Primed && volley.State.Strike==null,"one hit from fan");
        foreach(var c in volley.Replies[0].Cells!)
            Check(volley.Grid.Tiles[c.X,c.Y].IsWalkable &&
                volley.Grid.ClearSegment(volley.Leader.GridX,volley.Leader.GridY,c.X,c.Y),"volley uses clear lanes");
        var hook=Reload(saved);hook.Name="Крюкарь";
        var pull=new CaveEncounter(hook);
        pull.Ability();
        Check(pull.Landing!=null && pull.Select(pull.Leader.Position) && pull.Replies.Count==0,"hook cancels charged shot");
        var afterHook=new CaveEncounter(Reload(hook));
        Check(afterHook.Leader.IsAlive && !afterHook.State.Primed && afterHook.Technique(afterHook.Leader)==null,
            "hook spends the cancelled special across reload");
        var hush=Reload(saved);
        hush.Flags.Add("chime.rune");
        hush.Voice=ChimeVoice.Hush;
        hush.Battle!.ChimePattern=3;
        var ring=new CaveEncounter(hush);
        ring.AimChime();
        ring.PreviewChime(ring.Leader.Position);
        Check(ring.ChimePreview?.Silenced.Contains(ring.Leader)==true && ring.Select(ring.Leader.Position) &&
            ring.Leader.IsAlive && ring.Replies.Count==0 && !ring.State.Primed,"silence also spends a special");
        RejectSave(s=>{s.Primed=true;s.Turn=1;s.Strike=s.Player;s.StrikePattern=0;});
        RejectSave(s=>{s.Turn=2;s.Guards![0].Primed=true;s.Guards[0].Strike=s.Player;});
        DamageTraits();
        Console.WriteLine("Mob attacks · alternate, reload, block, miss, siphon, volley, cancel and invalid saves passed");
    }

    private static CaveEncounter Charge(Chronicle story,StrikeTrait expected)
    {
        var room=new CaveEncounter(story);
        Check(room.Ability() && room.State.Strike==room.Player && room.Technique(room.Leader)==null,"normal windup");
        Check(room.Ability() && room.Replies.Single().Technique==null &&
            room.Technique(room.Leader)?.Trait==expected,"armed "+expected);
        var cells=room.Steps().Keys.Where(room.Marked).ToArray();
        Check(room.Steps().Keys.Any(c=>c!=room.Player && !room.Marked(c)),"escape "+expected);
        var copy=new CaveEncounter(Reload(story));
        Check(copy.Technique(copy.Leader)?.Trait==expected &&
            cells.SequenceEqual(copy.Steps().Keys.Where(copy.Marked)),"stable technique "+expected);
        return copy;
    }

    private static void DamageTraits()
    {
        static Chronicle Door(int index)
        {
            var site=RoadDungeon.All[index];
            var h=new Chronicle{Name="Мечник",Region=site.Door.Region,X=site.Door.X,Y=site.Door.Y+1,Experience=400};
            h.Flags.Add("awake");
            h.Values["Закалка"]=2;
            var state=h.Descend(site)!.State;
            state.Player=new(5,6);
            state.TrapArmed=false;
            foreach(var slot in state.Guards!)slot.Hp=0;
            return h;
        }
        var crypt=Door(0);
        var spear=Charge(crypt,StrikeTrait.Pierce);
        Check(spear.Marked(new(4,6)) && !spear.Marked(new(7,6)),"a lunge cannot hit behind its source");
        int hp=spear.State.Hp;
        Check(crypt.GuardStrength>0 && spear.Brace==0 && !spear.State.BraceUsed &&
            spear.Select(spear.Leader.Position) && hp-spear.State.Hp==(int)spear.Leader.EffectiveDamage &&
            !spear.State.BraceUsed && spear.Brace>0,"spear bypasses first armour, preserves it for a normal attack");
        var shield=new CaveEncounter(Reload(crypt));
        int loss=shield.TotalGuardLoss;
        Check(shield.Ability() && hp-shield.State.Hp==loss && loss<shield.Leader.EffectiveDamage,"shield still stops a spear");

        var kiln=Door(1);
        kiln.Battle!.BraceUsed=true;
        var centre=Charge(kiln,StrikeTrait.Centre);
        int full=centre.IncomingDamage(centre.Leader,centre.Player);
        var edge=new CaveEncounter(Reload(kiln));
        var side=edge.Steps().Keys.First(c=>c!=edge.Player && edge.Marked(c));
        int half=edge.IncomingDamage(edge.Leader,side);
        Check(full>centre.Leader.EffectiveDamage && half==((int)edge.Leader.EffectiveDamage+1)/2 &&
            centre.Select(centre.Leader.Position) && centre.Replies.Single().Lost==full &&
            edge.Select(side) && edge.Replies.Single().Lost==half,"centre and edge match the warning");

        foreach(var trip in Excursion.Events.Where(t=>!t.Boss))
        {
            var h=new Chronicle{Name="Мечник",Region="Долина",Experience=400};
            h.Flags.Add("awake");
            h.Values["ticket."+trip.Id]=h.Day;
            var road=new CaveEncounter(h,trip:trip.Id).State;
            road.Player=new(5,6);road.TrapArmed=false;
            foreach(var slot in road.Guards??[])slot.Hp=0;
            var fight=new CaveEncounter(h);
            Check(fight.Ability() && fight.Ability() && fight.Replies.Single().Technique==null,"opener "+trip.Id);
            if(CaveEncounter.Shoots(fight.Leader))Check(fight.Ability(),"draw "+trip.Id);
            fight=new CaveEncounter(Reload(h));
            var move=MobAttack.For(trip);
            Check(fight.Technique(fight.Leader)==move,"codex and saved attack "+trip.Id);
            if(move.Trait==StrikeTrait.Finisher)
                Check(fight.IncomingDamage(fight.Leader,fight.Player)==fight.Leader.EffectiveDamage,
                    "no execution bonus against healthy target");
            Check(fight.Ability() && fight.Replies.Single().Technique==move,"released "+trip.Id);
        }

        // A poacher and a robber commit against the same target. The
        // earlier arrow must not silently add a bonus to the second hit.
        foreach(bool bear in new[]{false,true})
        foreach(bool weak in new[]{false,true})
        {
            var h=new Chronicle{Name=bear?"Друид":"Мечник",Region="Долина",Experience=400,BearGrowth=15};
            h.Flags.Add("awake");
            h.Values["ticket."+EncounterId.RuneThieves]=h.Day;
            var s=new CaveEncounter(h,trip:EncounterId.RuneThieves).State;
            s.Turn=3;s.Enemy=new(9,6);s.TrapArmed=false;s.BraceUsed=true;
            var victim=new GridPosition(6,6);
            s.Player=bear?new(7,6):victim;
            if(bear){s.Cub=victim;h.BearHp=h.BearMax/2+(weak?0:1);}
            else s.Hp=s.MaxHealth/2+(weak?0:1);
            s.Strike=victim;s.StrikePattern=0;
            var g=s.Guards![0];
            g.At=new(5,6);g.Primed=true;g.Strike=victim;g.Pattern=4;
            var duel=new CaveEncounter(Reload(h));
            var robber=duel.Foes[1];
            int raw=(int)robber.EffectiveDamage;
            int warned=duel.IncomingDamage(robber,victim);
            Check(warned==(weak?raw+raw/2:raw) && duel.SpecialAttacker==robber &&
                duel.Select(bear?duel.Leader.Position:robber.Position) && duel.Replies.Count==2 &&
                duel.Replies[0].Lost>0 && duel.Replies[1].Lost==warned,
                $"simultaneous finisher · bear {bear} · weak {weak} · {duel.Feedback}");
            var extra=Reload(h);
            extra.Battle!.Primed=true;
            extra.Battle.StrikePattern=7;
            Check(!CaveEncounter.ValidTechnique(extra.Battle),"two specials rejected");
        }
    }
}
