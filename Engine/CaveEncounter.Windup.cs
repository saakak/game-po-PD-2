using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine;

internal sealed partial class CaveEncounter
{
    // Persisted pattern numbers. Each 5×5 stamp includes its centre.
    internal const int Horns=9,Crown=10,Fangs=11,Hourglass=12,LastPattern=Hourglass;
    private static int SignatureFor(SealRoom room,BossType keeper)=>room switch
    {
        SealRoom.Stone=>Horns, SealRoom.Prism=>Crown,
        SealRoom.Ember=>Fangs, SealRoom.Ancient=>Hourglass,
        _=>keeper switch
        {
            BossType.AbyssMinotaur=>Horns, BossType.GorgonEuryale=>Crown,
            BossType.Cerberus=>Fangs, BossType.ChronosTimeWeaver=>Hourglass,
            _=>0
        }
    };
    internal int Signature=>State.Strike.HasValue && State.StrikePattern>=Horns?State.StrikePattern:0;
    internal bool SignatureAt(GridPosition p)=>Signature!=0 && State.Strike is {} centre &&
        InPattern(p,centre,Leader,Signature);

    // Check only after Chronicle.ValidDungeon has validated the map and floor.
    internal static bool ValidSignatures(Chronicle hero,CaveState room)
    {
        if(room.StrikePattern<Horns && !(room.Echo?.Pattern>=Horns) && !(room.ChimePattern>=Horns))return true;
        var boss=RoadDungeon.Find(room.Site) is {} site?hero.RoomAt(site,room.Floor).Boss:BossType.None;
        int expected=SignatureFor(room.Seal,boss);
        return expected!=0 &&
            (room.StrikePattern<Horns || room.StrikePattern==expected && room.Strike!=null && room.EnemyHp>0) &&
            (!(room.Echo?.Pattern>=Horns) || room.Echo.Pattern==expected) &&
            (!(room.ChimePattern>=Horns) || room.ChimePattern==expected);
    }

    private bool CleanStep(GridPosition p)=>p!=Player && MarkCount(p,Leader)==0 &&
        (!State.TrapArmed || AllySpikeDamage==0 || !RouteTo(p).Contains(Trap));
    internal GridPosition? SafeStep(IReadOnlyDictionary<GridPosition,int> reachable)
    {
        if(Signature==0 || !Marked(Player))return null;
        return reachable.Where(pair=>!Marked(pair.Key) && CleanStep(pair.Key))
            .OrderBy(pair=>pair.Value)
            .ThenBy(pair=>Threat(pair.Key))
            .ThenByDescending(pair=>pair.Key.Y)
            .Select(pair=>(GridPosition?)pair.Key).FirstOrDefault();
    }

    private bool HasEscape(GridPosition centre,int pattern)
    {
        foreach(var p in Steps().Keys)
            if(!InPattern(p,centre,Leader,pattern) && CleanStep(p))return true;
        return false;
    }

    // A dodge or shield buys a full free turn. The old shape is dormant
    // during that opening and only returns with the next announced swing.
    internal bool EchoActive=>State.Echo!=null && State.Strike!=null && Leader.IsAlive;
    internal bool EchoAt(GridPosition p)=>EchoActive && State.Echo is {} echo && p!=Leader.Position &&
        InPattern(p,echo.At,Leader,echo.Pattern);

    private void PublishEcho(StrikeEcho? prior)
    {
        State.Echo=null;
        if(prior==null || !Leader.IsAlive || State.Hp<=0 || !State.TowerDuel)return;
        if(State.Strike is not {} centre){State.Echo=prior;return;}
        if(!Resonating)return;
        bool extra=false,escape=false;
        foreach(var p in Steps().Keys)
        {
            if(p==Player || InPattern(p,centre,Leader,State.StrikePattern))continue;
            if(InPattern(p,prior.At,Leader,prior.Pattern))extra=true;
            else if(CleanStep(p))escape=true;
        }
        // Never publish a cosmetic duplicate or remove the last safe move.
        if(extra && escape)State.Echo=prior;
    }

    // The committed strike survives a reload. HP and turn parity only decide
    // the next windup, never the description of the current one.
    internal string? WindupName => Intent(Enemy).Strike==null ? null : PatternName(Intent(Enemy).Pattern);
    internal static string PatternName(int pattern)=>pattern switch
    {
        0=>"Точка",
        1=>"Ряд",
        2=>"Столбец",
        3=>"Крест",
        4=>"Диагонали",
        5=>"Квадрат",
        6=>"Длинный ряд",
        7=>"Длинный столбец",
        8=>"Большой крест",
        Horns=>"Каменные рога",
        Crown=>"Венец призм",
        Fangs=>"Три пасти",
        Hourglass=>"Песочные часы",
        _=>"Точка"
    };
}
