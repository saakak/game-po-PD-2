using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine;

// Calculated once when E is pressed. The forecast and the actual movement
// consume the same cells, including the first armed trap along that route.
internal sealed record SpecialMove(GridPosition Start,GridPosition[] Path,string Description,bool Warning,bool Interrupt)
{
    internal GridPosition Landing=>Path.Length>0?Path[^1]:Start;
}

internal sealed partial class CaveEncounter
{
    internal bool SpecialAim { get; private set; }
    internal SpecialMove? Preview { get; private set; }
    internal SpecialMove? Executed { get; private set; }
    internal int TurnsLeft=>Math.Max(0,State.MasteryReady-State.Turn);

    internal void AimMastery()
    {
        if(State.Hp<=0 || Won || hero.MasterRank==0 || !hero.Has("awake"))return;
        if(Bear!=null && !Deployed)
        {
            Feedback=BearDown?"Морош ранен. Отведи его на ночлег.":WaitingForBear?"До зова сделай один ход.":"Сначала позови Мороша (Q).";
            return;
        }
        if(TurnsLeft>0){Feedback=$"{hero.Mastery} · До готовности ходов — {TurnsLeft}.";return;}
        ResetChimeAim();
        hookAim=false;
        SpecialAim=!SpecialAim;
        Preview=null;
        if(!SpecialAim){Feedback="Приём отменён. Ход сохранён.";return;}
        ForecastMastery();
    }

    private void ForecastMastery()
    {
        Preview=null;
        var foe=Enemy.Position;
        int dx=Math.Sign(foe.X-Player.X),dy=Math.Sign(foe.Y-Player.Y);
        GridPosition start;
        GridPosition[] path;
        string summary;
        bool interrupt;
        switch(hero.Name)
        {
            case "Мечник":
                if(Distance(Player,foe)!=1){Feedback="Подойди вплотную к противнику.";return;}
                var beyond=new GridPosition(foe.X+dx,foe.Y+dy);
                if(!Grid.CanStandOn(beyond.X,beyond.Y,units)){Feedback="За спиной противника нет места для толчка.";return;}
                start=foe;
                path=[beyond];
                summary="Противник отлетит на отмеченную клетку. Замах прервётся.";
                interrupt=true;
                break;
            case "Крюкарь":
                if(dx!=0 && dy!=0 || AttackProblem!=null){Feedback=$"Нужна прямая линия до цели в пределах {AttackRange} кл.";return;}
                start=Player;
                path=[new(Player.X-dx,Player.Y-dy),new(Player.X-2*dx,Player.Y-2*dy)];
                if(path.Any(p=>!Grid.CanStandOn(p.X,p.Y,units)))
                {Feedback="Для отскока нужны две свободные клетки за спиной.";return;}
                summary="Герой отойдёт на две клетки.";
                interrupt=false;
                break;
            default:
                if(!Deployed){Feedback=hero.BearHp>0?"Сначала позови Мороша (Q).":"Морош ранен. Отведи его домой.";return;}
                start=Bear!.Position;
                var chase=PathTo(Bear,Enemy);
                if(chase.Count==0 || chase.Count>hero.ChargeLength+1)
                {Feedback=$"Морош не достаёт. До соседней клетки нужно не больше {hero.ChargeLength} шагов.";return;}
                path=chase.SkipLast(1).ToArray();
                interrupt=hero.MasterRank>=3;
                summary=interrupt?"Морош прервёт замах.":"Вместо обычной атаки Мороша.";
                break;
        }
        bool spike=State.TrapArmed && path.Contains(Trap);
        int thorn=hero.Name=="Мечник"?SpikeDamage:AllySpikeDamage;
        if(spike && thorn==0)summary+=" Шипы сработают без урона.";
        else if(spike)
        {
            if(hero.Name=="Друид" && hero.BearHp<=thorn){Feedback="Морош не переживёт шипы. Выбери другой путь.";return;}
            if(hero.Name=="Крюкарь" && State.Hp<=thorn){Feedback="Отскок приведёт на смертельные шипы.";return;}
            summary+=" Шипы • "+(hero.Name=="Мечник"?"враг":hero.Name=="Друид"?"Морош":"герой")+$" −{thorn}.";
        }
        var end=path.Length>0?path[^1]:start;
        var ignored=interrupt || hero.MasterDamage>=FocusLife ? Enemy:null;
        bool exposed=MarkCount(hero.Name=="Мечник"?Player:end,ignored)>0 ||
            hero.Name=="Друид" && MarkCount(Player,ignored)>0;
        if(exposed)summary+=" Удар достанет!";
        Preview=new SpecialMove(start,path,summary,exposed || spike && thorn>0 && hero.Name!="Мечник",interrupt);
        Feedback=$"{hero.Mastery} · Выбери врага. Повторное E отменяет прицеливание.";
    }

    private bool UseMastery(GridPosition target)
    {
        if(!SpecialAim || Preview is not {} move || Won || TurnsLeft>0)return false;
        if(target!=Enemy.Position)return Reject("Нажми на врага. Чтобы отменить приём, нажми E.");
        SpecialAim=false;
        Executed=move;
        Preview=null;
        State.MasteryReady=State.Turn+hero.MasterWait+1;
        Feedback=$"{hero.Mastery} • {hero.MasterDamage} урона.";
        bool command=hero.Name=="Друид";
        Sound=command?"rush":hero.Name=="Мечник"?"bash":"spring-bolt";
        var unit=command ? Bear! : hero.Name=="Мечник" ? (UnitBase)Enemy:pawn;
        foreach(var step in move.Path)
        {
            Step(unit,step);
            if(unit==pawn)State.Player=step;
        }
        Damage(Enemy,hero.MasterDamage,HitSource.Action);
        if(move.Interrupt && Intent(Enemy).Strike.HasValue)Feedback+=" Замах прерван.";
        return EndTurn(false,move.Interrupt,command);
    }
}
