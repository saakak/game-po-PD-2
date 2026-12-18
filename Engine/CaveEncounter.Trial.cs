using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine;

public enum TrialRead { None, Shot, Counter }

internal sealed partial class CaveEncounter
{
    // At range Ayra can prepare for the same shot from the same stance.
    // Moving, changing action, and closing to melee all break the read.
    internal bool ShotRead => Trip?.Id==EncounterId.Challenge && State.Read==TrialRead.Shot &&
        Distance(Player,Enemy.Position)>1;
    internal bool CounterRead => Trip?.Id==EncounterId.Challenge && State.Read==TrialRead.Counter;

    private void RememberTrialAction(bool guard,bool basic)
    {
        if(Trip?.Id!=EncounterId.Challenge)return;
        State.Read=Won ? TrialRead.None :
            guard && Result==StrikeResult.Block ? TrialRead.Counter :
            basic && Distance(Player,Enemy.Position)>1 ? TrialRead.Shot :
            TrialRead.None;
    }

    // Alternate longitudinal and transverse sweeps, then crosses and squares.
    // Keep using saved pattern IDs so even old windups retain their exact shape.
    private int TrialPattern(GridPosition target)
    {
        bool even=State.Turn%2==0;
        if(Resonating)return even ? 8 : 5;
        bool horizontal=Math.Abs(target.X-Enemy.GridX)>=Math.Abs(target.Y-Enemy.GridY);
        return horizontal==even ? 6 : 7;
    }

    // A response can cross half health. Price the miss from the saved windup.
    internal int TrialEcho => Trip?.Id!=EncounterId.Challenge ? 0 :
        State.StrikePattern switch { 5 or 8=>18, 3 or 4 or 6 or 7=>12, _=>0 };

    private void ResolveTrialEcho()
    {
        int damage=TrialEcho;
        if(damage==0)return;
        Damage(Enemy,damage,HitSource.Echo);
        Feedback+=$" Эхо рун • Айра −{damage}.";
    }

    private (int Turn,GridPosition Player,GridPosition? Strike,int Pattern)? dodgeKey;
    private GridPosition? cachedDodge;

    internal GridPosition? TrialDodge()
    {
        if(TrialEcho==0 || Aiming)return null;
        var key=(State.Turn,Player,State.Strike,State.StrikePattern);
        if(dodgeKey==key)return cachedDodge;
        dodgeKey=key;
        return cachedDodge=FindTrialDodge();
    }

    private GridPosition? FindTrialDodge()
    {
        if(!Marked(Player))return null;
        foreach(var step in Steps().OrderBy(pair=>pair.Value))
        {
            if(Marked(step.Key))continue;
            var path=RouteTo(step.Key);
            if(path.Count>0 && path.Count<=StepsPerTurn && (!State.TrapArmed || !path.Contains(Trap)))
                return step.Key;
        }
        return null;
    }
}
