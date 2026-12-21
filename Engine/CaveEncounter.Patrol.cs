using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine;

// The optional first-fight hint describes ONE normal input. It never advances
// the turn, changes focus or queues a move. The player can always act otherwise.
internal enum PatrolMove { Walk, Attack, Shield, Hook, AimHook, CancelHook, Recall, Call }
internal readonly record struct PatrolHint(PatrolMove Move,string Text,GridPosition? Cell=null);

internal sealed partial class CaveEncounter
{
    // An adjacent bear attacks before the enemy reply. Recalling it just
    // before a guaranteed joint finish wastes a turn and breaks the lesson.
    internal bool JointFinish=>State.BellCave && Deployed && Distance(Bear!.Position,Enemy.Position)==1 &&
        FocusLife>AttackDamage && FocusLife<=AttackDamage+(int)Bear.EffectiveDamage && AttackProblem==null;

    internal PatrolHint? PatrolAdvice(IReadOnlyDictionary<GridPosition,int> reachable)
    {
        if(!State.BellCave || State.Practice || State.Hp<=0 || Won || Group || SpecialAim || ChimeAim)return null;
        var target=Enemy.Position;
        if(Aiming)
        {
            if(Landing==null)return new(PatrolMove.CancelHook,"Q   ·   Убери крюк. Здесь нет прямой линии.");
            return new(PatrolMove.AimHook,Landing==Trap && State.TrapArmed ?
                "Нажми на Восставшего, чтобы стянуть его на шипы.":"Нажми на Восставшего, чтобы притянуть его.",target);
        }

        bool danger=Marked(Player);
        bool inRange=AttackProblem==null;
        if(inRange && AttackDamage>=FocusLife)
            return new(PatrolMove.Attack,"Нажми на Восставшего. Этот удар завершит бой.",target);

        if(JointFinish)
            return new(PatrolMove.Attack,"Нажми на врага. Вместе с Морошем вы победите.",target);

        if(hero.Name=="Мечник" && danger && State.Hp>GuardLoss)
        {
            if(!State.OpenAfterGuard)
                return new(PatrolMove.Shield,$"Q   ·   Подними щит. Получишь {GuardLoss} урона вместо {Enemy.EffectiveDamage:0}.");
            if(inRange && State.Hp>Enemy.EffectiveDamage)
                return new(PatrolMove.Attack,$"Нажми на врага. После блока удар сильнее на {OpeningBonus}.",target);
        }
        if(hero.Name=="Крюкарь" && Landing is {} landing && (danger || !inRange || landing==Trap && State.TrapArmed))
            return new(PatrolMove.Hook,landing==Trap && State.TrapArmed ?
                "Q   ·   Приготовь крюк. Враг стоит за шипами.":"Q   ·   Приготовь крюк, чтобы притянуть врага.");

        if(Deployed && Marked(Bear!.Position) && !danger)
        {
            // The bear still blocks a straight shot. If it can take a hit,
            // sidestep once instead of immediately undoing the last call.
            if(!inRange && Bear.CurrentHp>Enemy.EffectiveDamage && PatrolStep(reachable,false,true) is {} flank)
                return new(PatrolMove.Walk,"Шагни в сторону от Мороша, чтобы открыть линию удара.",flank);
            return new(PatrolMove.Recall,"Q   ·   Отзови Мороша с красной клетки.");
        }
        if(Bear is {IsAlive:true} && !Deployed && !WaitingForBear && !danger && CallCell()!=null)
            return new(PatrolMove.Call,"Q   ·   Позови Мороша обратно в бой.");
        if(inRange && !danger)
            return new(PatrolMove.Attack,Deployed?"Нажми на врага. Морош сделает ход вместе с тобой.":
                "Нажми на Восставшего, чтобы атаковать.",target);

        var next=PatrolStep(reachable,danger);
        if(next!=null)
            return new(PatrolMove.Walk,danger?"Уйди от удара. Нажми на золотую клетку.":
                Deployed?"Шагни на золотую клетку. Морош пойдёт сам.":
                "Нажми на золотую клетку, чтобы подойти к врагу.",next);
        return inRange ? new(PatrolMove.Attack,"Нажми на врага, чтобы атаковать.",target) : null;
    }

    private GridPosition? PatrolStep(IReadOnlyDictionary<GridPosition,int> reachable,bool dodge,bool flank=false)
    {
        // Check the actual click path, not just the destination. A square
        // behind the spikes may be reachable only by walking across them.
        GridPosition? best=null;
        var score=(int.MaxValue,int.MaxValue,int.MaxValue);
        foreach(var (p,steps) in reachable)
        {
            if(p==Player || Marked(p) || p==Grid.Room.Exit)continue;
            var path=RouteTo(p);
            if(path.Count==0 || path.Count>StepsPerTurn || State.TrapArmed && path.Contains(Trap))continue;
            int range=Distance(p,Enemy.Position);
            var toward=Grid.FindPath(p.X,p.Y,Enemy.GridX,Enemy.GridY,units,pawn,true);
            if(toward.Count==0)continue;
            bool clearShot=toward.Count==range && range<=AttackRange;
            if(flank && (!clearShot || Threat(p)))continue;
            int remaining=clearShot ? 0 : Math.Max(1,toward.Count-AttackRange);
            var value=(remaining,dodge && Threat(p)?1:0,steps);
            if(value.CompareTo(score)>=0)continue;
            score=value;
            best=p;
        }
        return best;
    }
}
