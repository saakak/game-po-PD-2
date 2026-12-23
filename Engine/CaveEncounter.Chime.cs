using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine;

// Resonance belongs to this room. Only the pitch and its one use survive a
// reload. Aim, highlights, damage previews and sound never enter the save.
internal sealed record ChimeCast(GridPosition Centre, int Pattern, ChimeVoice Voice, int Power,
    GridPosition[] Cells, EnemyBase[] Targets, EnemyBase[] Silenced);

internal sealed partial class CaveEncounter
{
    internal const int ChimeRange=5;
    internal bool ChimeAim { get; private set; }
    internal bool ChimeReady=>!Won && State.Hp>0 && !State.ChimeSpent && State.ChimePattern!=null && hero.Has("awake");
    internal ChimeCast? Played { get; private set; }
    internal int CaughtReply { get; private set; }=-1;
    internal ChimeCast? ChimePreview { get; private set; }
    internal string? ChimeProblem { get; private set; }
    private GridPosition? previewCell;
    private readonly Dictionary<GridPosition,ChimeCast> scores=new();
    internal IEnumerable<GridPosition> ChimeCentres=>scores.Keys;
    internal void ExplainChime()
    {
        if(Won || State.Hp<=0 || Aiming)return;
        Feedback=State.ChimeSpent?"Уже прозвучал. Следующий Перезвон в новом бою.":
            "Уйди с красной клетки. Колокол поймает промах.";
    }
    internal int ChimePower=>(hero.Voice switch
    {
        ChimeVoice.Roll=>hero.BasicDamage*4/5,
        ChimeVoice.Hush=>hero.BasicDamage*2/3,
        _=>hero.BasicDamage+Math.Clamp(hero.BasicDamage/4,5,14)
    })+(hero.Pair==GearPair.Tide?GearPair.Ring:0);
    internal string CapturedName=>PatternName(State.ChimePattern??0);
    internal string ShortPattern=>State.ChimePattern switch
    {
        2 or 7=>"Столбец",6=>"Ряд",3 or 8=>"Крест",4=>"Косой",
        Horns=>"Рога",Crown=>"Венец",Fangs=>"Пасти",Hourglass=>"Часы",_=>CapturedName
    };

    // Check the actual result, including the bear, before the next telegraph
    // replaces the old one. In a volley keep the widest missed shape.
    private void CatchChime(int pattern)
    {
        if(!hero.Has("awake") || State.ChimeSpent || State.Hp<=0 ||
            State.ChimePattern is {} old && (CaughtReply<0 || Size(old)>=Size(pattern)))return;
        State.ChimePattern=pattern;
        CaughtReply=Replies.Count-1;
        static int Size(int pattern)
        {
            int area=0;
            for(int y=-2;y<=2;y++)for(int x=-2;x<=2;x++)
                if(PatternOffset(Math.Abs(x),Math.Abs(y),pattern))area++;
            return area;
        }
    }

    private void ResetChimeAim()
    {
        ChimeAim=false;
        scores.Clear();
        ChimePreview=null;
        ChimeProblem=null;
        previewCell=null;
    }

    internal void AimChime()
    {
        if(!ChimeReady)return;
        if(ChimeAim)
        {
            ResetChimeAim();
            Feedback="Перезвон сохранён.";
            return;
        }
        SpecialAim=hookAim=false;
        Preview=null;
        ChimeAim=true;
        ForecastChime();
    }

    internal void NextVoice()
    {
        if(!ChimeAim || !ChimeReady)return;
        hero.CycleVoice();
        ForecastChime();
    }

    // One immutable footprint per legal centre serves the cursor, hint, hit
    // list and animation. Empty centres are useful for catching two enemies.
    private void ForecastChime()
    {
        scores.Clear();
        ChimePreview=null;
        previewCell=null;
        ChimeProblem=null;
        int pattern=State.ChimePattern!.Value;
        int power=ChimePower;
        for(int y=0;y<Grid.Height;y++)
        for(int x=0;x<Grid.Width;x++)
        {
            var centre=new GridPosition(x,y);
            if(!CanRingAt(centre))continue;
            var cells=new List<GridPosition>(9);
            var targets=new List<EnemyBase>();
            var muted=new List<EnemyBase>();
            for(int j=-2;j<=2;j++)
            for(int i=-2;i<=2;i++)
            {
                if(!PatternOffset(Math.Abs(i),Math.Abs(j),pattern) &&
                    !(hero.Voice==ChimeVoice.Roll && Math.Abs(i)+Math.Abs(j)==1))continue;
                var cell=new GridPosition(x+i,y+j);
                if(!Grid.IsInBounds(cell.X,cell.Y) || !Grid.Tiles[cell.X,cell.Y].IsWalkable ||
                    !Grid.ClearSegment(x,y,cell.X,cell.Y) || !Grid.ClearSegment(Player.X,Player.Y,cell.X,cell.Y))continue;
                cells.Add(cell);
                if(OpponentAt(cell) is not {} foe)continue;
                targets.Add(foe);
                if(hero.Voice==ChimeVoice.Hush && Intent(foe).Strike.HasValue && foe.CurrentHp>power)
                    muted.Add(foe);
            }
            if(targets.Count>0)scores[centre]=new(centre,pattern,hero.Voice,power,[..cells],[..targets],[..muted]);
        }
        Feedback=scores.Count>0?"Выбери подсвеченную клетку. R — отменить.":"Подойди ближе. R — отменить.";
    }

    private bool CanRingAt(GridPosition centre)=>Grid.IsInBounds(centre.X,centre.Y) &&
        Grid.Tiles[centre.X,centre.Y].IsWalkable && Distance(Player,centre)<=ChimeReach &&
        Grid.ClearSegment(Player.X,Player.Y,centre.X,centre.Y);

    internal void PreviewChime(GridPosition centre)
    {
        if(!ChimeAim || previewCell==centre)return;
        previewCell=centre;
        ChimePreview=scores.GetValueOrDefault(centre);
        ChimeProblem=ChimePreview!=null?null:!Grid.IsInBounds(centre.X,centre.Y)?null:
            Distance(Player,centre)>ChimeReach?$"До центра — {ChimeReach} клеток.":
            !CanRingAt(centre)?"Стена глушит звон.":"В узоре нет врага.";
    }

    private bool UseChime(GridPosition centre)
    {
        PreviewChime(centre);
        if(!ChimeReady || ChimePreview is not {} cast)return Reject(ChimeProblem??"Выбери подсвеченную клетку.");
        Played=cast;
        ResetChimeAim();
        State.ChimePattern=null;
        State.ChimeSpent=true;
        hero.Flags.Add("chime.used");
        Sound="chime";
        Feedback=$"Перезвон • {cast.Power} урона."+(cast.Silenced.Length>0?" Замах прерван.":"");
        RestoreTide(cast.Targets.Length);
        foreach(var foe in cast.Targets)Damage(foe,cast.Power,HitSource.Action);
        return EndTurn(false);
    }
}
