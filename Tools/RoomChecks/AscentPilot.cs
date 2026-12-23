using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

// Shared by the model checks and the WPF input tests. The pilot sees exactly
// the displayed warnings, movement cells, skill forecasts and weapon ranges.
// Actions go through the public turn API or the corresponding real WPF input.
internal static class AscentPilot
{
    internal static void Turn(Chronicle s,CaveEncounter f,Action<GridPosition> click,Action skill,Action mastery,Action heal)
    {
        static int Dist(GridPosition a, GridPosition b)=>Math.Abs(a.X-b.X)+Math.Abs(a.Y-b.Y);
        var visible=f.Foes.Where(e=>e.IsAlive).OrderByDescending(e=>f.Affects(e,f.Player))
            .ThenBy(e=>e.CurrentHp).ToArray();
        if(visible.Length==0)throw new InvalidOperationException("No target during play");
        bool danger=f.Marked(f.Player);
        bool blade=s.Name=="Мечник",hook=s.Name=="Крюкарь";
        int raw=visible.Where(e=>f.Affects(e,f.Player)).Sum(e=>f.IncomingDamage(e,f.Player));
        foreach(var foe in visible)
        {
            f.Inspect(foe.Position);
            if(f.AttackProblem==null && f.FocusLife<=f.AttackDamage &&
                (raw==0 || raw<=f.IncomingDamage(foe,f.Player) && f.Affects(foe,f.Player) || raw<s.BattleHealth/6 && raw*3<f.State.Hp))
            {click(foe.Position);return;}
        }
        if(f.HealAmount>0 && f.State.Hp*5<=f.State.MaxHealth*(danger?2:3) &&
            (raw<f.HealAmount || raw>=f.State.Hp && raw<f.State.Hp+f.HealAmount))
        {heal();return;}
        // Two adjacent melee units can alternate their warnings indefinitely.
        // Trade one survivable hit for a two-shot kill instead of running in a loop.
        if(hook && visible.Length>1 && raw>0 && raw*3<f.State.Hp)
            foreach(var foe in visible)
            {
                f.Inspect(foe.Position);
                if(f.AttackProblem==null && f.FocusLife<=2*f.AttackDamage)
                {click(foe.Position);return;}
            }
        if(s.MasterRank>0 && f.TurnsLeft==0 && (f.Bear==null || f.Deployed))
        {
            foreach(var foe in visible)
            {
                f.Inspect(foe.Position);mastery();
                if(!f.SpecialAim)throw new InvalidOperationException("No mastery preview");
                if(f.Preview is {Warning:false} move && (danger || !hook && f.Deployed || blade))
                {click(foe.Position);return;}
                mastery();
            }
        }
        if(hook)
        {
            foreach(var foe in visible)
            {
                f.Inspect(foe.Position);
                // A hook stops one windup. A second attacker can still finish us.
                int through=raw-(f.Affects(foe,f.Player)?f.IncomingDamage(foe,f.Player):0);
                if(through>0 && through*2>=f.State.Hp)continue;
                if(f.Landing is {} at && (f.State.TrapArmed && at==CaveEncounter.Trap ||
                    danger && f.Affects(foe,f.Player) || f.AttackProblem!=null))
                {skill();click(foe.Position);return;}
            }
        }
        // Against a ranged keeper a dodge can leave a swordsman outside
        // melee range for the whole opening. Punish the end of the combo
        // with the shield if the counter is safe.
        // In a corner the only safe dodge can make the next turn a return
        // trip to the same tile. Use the visible counter window instead.
        if(blade && danger && f.IsKeeper && !f.State.QuickFollow && f.CounterDamage>0 &&
            (f.AttackProblem!=null || f.EchoActive && !f.Steps().Keys.Any(p=>p!=f.Player &&
                !f.Marked(p) && Dist(p,f.Enemy.Position)==1)) && 3*f.TotalGuardLoss<f.State.Hp)
        {skill();return;}
        if(blade && danger && f.TotalGuardLoss<f.State.Hp && f.Foes.Any(e=>f.Affects(e,f.Player) && f.CounterAgainst(e)>0) &&
            (f.TotalGuardLoss<s.BattleHealth/25 || f.Remaining>1 || f.FocusLife<=f.CounterDamage || !f.State.TowerDuel))
        {skill();return;}
        if(!danger || visible.Length==1 && raw*2<f.State.Hp && !f.State.TowerDuel && (blade || s.MasterRank==0 || f.State.Turn%3==0) ||
            (raw*2<f.State.Hp || raw<s.BattleHealth/8 && raw<f.State.Hp) && (raw<s.BattleHealth/7 ||
            !blade && raw*2<s.BattleHealth && visible.Length==1 && f.FocusLife<2*f.AttackDamage))
        {
            foreach(var foe in visible)
            {
                f.Inspect(foe.Position);
                if(f.AttackProblem==null){click(foe.Position);return;}
            }
        }
        var moves=f.Steps().Keys.Where(x=>x!=f.Player).ToArray();
        if(moves.Length==0)
        {
            foreach(var e in visible)
            {
                f.Inspect(e.Position);
                if(f.AttackProblem==null){click(e.Position);return;}
            }
            skill();return;
        }
        // With little health left, approach a flank instead of stepping
        // into the overlapping range of the entire squad to get a counter.
        bool avoidCrossfire=visible.Length>1 && (!blade || f.State.Hp*2<=f.State.MaxHealth);
        int Score(GridPosition p)
        {
            int best=400;
            foreach(var e in visible)
            {
                int d=Dist(p,e.Position);
                bool shot=d<=f.AttackRange && f.Grid.ClearSegment(p.X,p.Y,e.GridX,e.GridY);
                int rating=shot?(blade?0:f.AttackRange-d)*4:20+d*3;
                if(d>e.EffectiveAttackRange && shot)rating-=9;
                // Coming out from behind a pillar, leave a lane for the hook.
                // Alternating cover and a melee dead end makes no progress.
                if(hook && f.State.TowerDuel && !danger && d==1)rating+=34;
                if(hook && (p.X==e.GridX || p.Y==e.GridY))rating-=2;
                best=Math.Min(best,rating);
            }
            if(avoidCrossfire && danger)
                best+=visible.Where(e=>Dist(p,e.Position)<=e.EffectiveAttackRange &&
                    f.Grid.ClearSegment(p.X,p.Y,e.GridX,e.GridY)).Sum(e=>(int)e.EffectiveDamage);
            if(f.Marked(p))best+=f.MarkCount(p)*75;
            if(f.State.TrapArmed && f.RouteTo(p).Contains(CaveEncounter.Trap))best+=26;
            return best;
        }
        var step=moves.OrderBy(Score).ThenByDescending(p=>Dist(p,f.Player)).First();
        if(blade && danger && !f.State.GuardSpent && f.Marked(step) && f.TotalGuardLoss<Math.Min(raw,f.State.Hp))
        {skill();return;}
        click(step);
    }
}
