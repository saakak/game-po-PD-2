using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine;

// Isolated two-turn exercises. All threat cells, HP, interruption and hit
// lists come from the campaign resolver. This board is never a save slot.
internal sealed class ChimeStudy
{
    internal static readonly GridPosition Start=new(2,6);
    internal ChimeVoice Tune {get;}
    internal CaveEncounter Room {get;}
    internal HashSet<GridPosition> InitialThreats {get;}
    internal bool Retry {get;private set;}
    internal bool Won {get;private set;}
    internal string Note {get;private set;}="";
    internal static string Mark(ChimeVoice tune)=>"chime.practice."+(int)tune;
    internal static bool Mastered(Chronicle s)=>s.Has(Mark(ChimeVoice.Clear)) &&
        s.Has(Mark(ChimeVoice.Roll)) && s.Has(Mark(ChimeVoice.Hush));

    internal ChimeStudy(Chronicle pupil,ChimeVoice tune)
    {
        if(pupil.Battle!=null || !pupil.Has("awake") || !pupil.Knows(tune))
            throw new InvalidOperationException("Сначала разучи напев.");
        Tune=tune;
        Room=CaveEncounter.BellYard(pupil,tune);
        InitialThreats=Room.Grid.Tiles.Cast<GridTile>().Select(t=>new GridPosition(t.X,t.Y)).Where(Room.Marked).ToHashSet();
    }

    internal string Goal=>Tune switch
    {
        ChimeVoice.Roll=>"Накрой крестом три мишени.",
        ChimeVoice.Hush=>"Сорви оба замаха одним ударом.",
        _=>"Задень все три мишени одним рядом."
    };
    internal string Prompt=>Won?Note:Retry?"Попробуй ещё раз.":Room.ChimeAim?Goal:
        Room.ChimeReady?"Удар пойман! Нажми R.":"Шагни с красной клетки на безопасную.";
    internal GridPosition[] Picks=>Retry || Won?[]:Room.ChimeAim?
        Room.ChimeCentres.Where(p=>Room.OpponentAt(p)!=null ||
            Tune==ChimeVoice.Roll && p==new GridPosition(5,5) ||
            Tune==ChimeVoice.Hush && p==new GridPosition(4,6)).OrderBy(p=>p.Y).ThenBy(p=>p.X).ToArray():Room.ChimeReady?[]:
        [new(2,5),new(1,6),new(3,6),new(2,7)];
    internal void Aim()
    {
        if(Won || Retry || !Room.ChimeReady)return;
        Room.AimChime();
        Note="";
    }

    internal bool Choose(GridPosition p)
    {
        if(!Picks.Contains(p) || !Room.Select(p))return false;
        if(Room.Played is not {} cast)
        {
            if(!Room.ChimeReady)
            {
                Note="Красный след достал тебя. Попробуй другое направление.";
                Retry=true;
            }
            else if(Tune==ChimeVoice.Hush && Room.State.Windups!=2)
            {
                Note="Ты слишком далеко. Шагни вправо, к двум мишеням.";
                Retry=true;
            }
            return true;
        }
        Won=Tune==ChimeVoice.Hush?cast.Silenced.Length==2 && Room.Replies.Count==0:cast.Targets.Length==3;
        Retry=!Won;
        Note=Won?Tune==ChimeVoice.Hush?"Оба замаха погасли. Ты цел!":"Три из трёх!":
            Tune==ChimeVoice.Clear?"Целься в среднюю мишень.":Tune==ChimeVoice.Roll?
                "Целься в пустую клетку между мишенями.":"Поставь столбец между двумя замахами.";
        return true;
    }
}

internal sealed partial class CaveEncounter
{
    internal static CaveEncounter BellYard(Chronicle pupil,ChimeVoice voice)
    {
        var practice=new Chronicle{Name=pupil.Name,Voice=voice,BearId=pupil.BearId,BearHp=0,
            Flags=new(){"awake","cave","chime.copper","chime.rune"}};
        return new CaveEncounter(practice,voice);
    }

    private CaveEncounter(Chronicle practice,ChimeVoice voice):this(practice)
    {
        var start=ChimeStudy.Start;
        bool hush=voice==ChimeVoice.Hush;
        EiraLesson.Yard(Grid,false);
        State.Player=start;
        pawn.SetWorldPosition(start.X,start.Y);
        State.TrapArmed=false;
        State.Strike=start;
        State.StrikePattern=voice switch {ChimeVoice.Roll=>0,ChimeVoice.Hush=>2,_=>1};
        var centre=voice==ChimeVoice.Clear?new GridPosition(5,5):voice==ChimeVoice.Roll?new(5,4):new(7,5);
        State.Enemy=centre;
        Enemy.SetWorldPosition(centre.X,centre.Y);
        Enemy.BaseStats.AttackRange=1;
        GridPosition[] sides=hush?[new(4,5),new(4,7)]:[new(4,5),new(6,5)];
        escorts=new GuardPlan[sides.Length];
        State.Guards=new CaveGuard[sides.Length];
        for(int i=0;i<sides.Length;i++)
        {
            var p=sides[i];
            var plan=escorts[i]=new(EnemyType.GraveWalker,60,7,hush?2:1,p.X,p.Y);
            var target=plan.Create();
            target.SetWorldPosition(p.X,p.Y);
            State.Guards[i]=new CaveGuard{At=p,Kind=plan.Kind,Hp=plan.Hp,Strike=start,Pattern=State.StrikePattern};
            foes.Add(target);
            units.Add(target);
        }
    }
}
