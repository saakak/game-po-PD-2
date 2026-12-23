using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine;

// Only mutable turn data is saved. GridManager recreates the same room from its seed.
public sealed class CaveState
{
    // Missing in v1 saves from the bell cave, where the depth is always zero.
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public string? Site { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int Floor { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool ChestTaken { get; set; }
    public JourneyDifficulty Difficulty {get;set;}
    public int MineDepth { get; set; }
    public SealRoom Seal { get; set; }
    public EncounterId Trip { get; set; }
    public int StrikePattern { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool Primed {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool Recovering {get;set;}
    internal bool TowerDuel=>Site==RoadDungeon.Spire && Floor is >=25 and <=30;
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int TowerWindups {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public StrikeEcho? Echo {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public WeaponMemory? WeaponMemory {get;set;}
    public int? ChimePattern {get;set;}
    public bool ChimeSpent {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool QuickFollow {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool HookBraced {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public TrialRead Read { get; set; }
    public GridPosition Player { get; set; }
    public int Hp { get; set; }
    public int MaxHealth { get; set; }
    public int Turn { get; set; }
    public GridPosition Enemy { get; set; }
    public int EnemyHp { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CaveGuard[]? Guards {get;set;}
    [System.Text.Json.Serialization.JsonIgnore]
    public bool AllDefeated=>EnemyHp==0 && (Guards==null || Guards.All(g=>g is {Hp:0,Arrival:0}));
    internal int EnemiesLeft=>(EnemyHp>0?1:0)+(Guards?.Count(g=>g.Hp>0 || g.Arrival>0)??0);
    internal int Windups=>(Strike.HasValue?1:0)+(Guards?.Count(g=>g.Strike.HasValue)??0);
    public bool Practice { get; set; }
    public bool TrapArmed { get; set; }=true;
    public GridPosition? Cub { get; set; }
    public GridPosition? Strike { get; set; }
    public int CallAt { get; set; }
    public int MasteryReady { get; set; }
    public bool BraceUsed { get; set; }
    internal bool BellCave=>Site==null && MineDepth==0 && Seal==SealRoom.None && Trip==EncounterId.None;
    // The Walker leaves its guard open after hitting a shield. Old saves
    // without the field simply resume with a normal attack.
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool OpenAfterGuard {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool GuardSpent {get;set;}
}

public sealed record StrikeEcho(GridPosition At,int Pattern);

internal enum StrikeResult { None, Hit, Miss, Block }
internal enum HitSource { Action, Spike, Companion, Response, Counter, Echo, Afterglow, Restore, Siphon }

internal sealed partial class CaveEncounter
{
    public GridManager Grid { get; }=new();
    public static readonly GridPosition Trap=new(5,6);
    public CaveState State { get; }
    public GridPosition Player => State.Player;
    public EnemyBase Enemy { get; private set; }
    public BearUnit? Bear { get; }
    public bool Won => Remaining==0 && Incoming==0;
    public bool Deployed => Bear is {IsAlive:true} && State.Cub.HasValue;
    public StrikeResult Result { get; private set; }
    public GridPosition Impact { get; private set; }
    internal static string SealVoice(SealRoom room,int pattern)=>room switch
    {
        SealRoom.Stone=>pattern is 3 or Horns ? "Ett-phase":"Ett",
        SealRoom.Choir=>"Ile",
        SealRoom.Prism=>pattern is 5 or Crown ? "Liara-phase":"Liara",
        SealRoom.Foundry=>"Charcoal",
        SealRoom.Ember=>pattern is 5 or Fangs ? "Gorn-phase":"Gorn",
        SealRoom.Ancient=>pattern is 5 or 8 or Hourglass ? "Ancient-phase":"Ancient",
        _=>throw new ArgumentOutOfRangeException(nameof(room))
    };

    public string ImpactCue => Result switch
    {
        StrikeResult.Hit=>"impact", StrikeResult.Miss=>"miss", StrikeResult.Block=>"shield", _=>""
    };
    internal bool BearStruck { get; private set; }
    internal GridPosition? SummonedAt { get; private set; }
    internal bool TrapFired { get; private set; }
    internal string? FoeSound { get; private set; }
    internal int CounterDealt { get; private set; }
    public bool ClearedThisTurn { get; private set; }
    private bool hookAim;
    public bool Aiming=>hookAim || SpecialAim || ChimeAim;
    public string Feedback { get; private set; }="";
    public string Sound { get; private set; }="";
    private readonly Chronicle hero;
    private readonly UnitBase pawn=new TravellerUnit();
    private sealed class TravellerUnit : UnitBase { public TravellerUnit() => CurrentHp=1; }
    private readonly List<UnitBase> units=new();
    // Display-only trail of accepted steps. The solver already knows which
    // corners, traps and cells were crossed, even when a unit moved twice.
    internal readonly List<(UnitBase Unit,GridPosition Cell)> TrailThisTurn=new(8);
    internal readonly List<(UnitBase Unit,HitSource Source,int Lost,int Reply)> HitsThisTurn=new(5);

    // Keep the result authoritative immediately. The renderer only receives
    // the actual loss, so a lethal hit never displays excess damage as life.
    private void Damage(UnitBase target,double amount,HitSource source)
    {
        int before=target==pawn ? State.Hp:(int)target.CurrentHp;
        if(source==HitSource.Response)amount=KeepVow(target,before,(int)amount);
        if(target==pawn)State.Hp=Math.Max(0,State.Hp-(int)amount);
        else target.CurrentHp=Math.Max(0,target.CurrentHp-amount);
        int after=target==pawn ? State.Hp:(int)target.CurrentHp;
        int lost=Math.Max(0,before)-Math.Max(0,after);
        if(lost>0)HitsThisTurn.Add((target,source,lost,Replies.Count));
    }

    internal RoadDungeon? Dungeon {get;}
    internal DungeonFloor? Chamber {get;}
    internal bool CanLoot=>Dungeon!=null && Won && !State.ChestTaken && Grid.Room.Chest is {} chest &&
        Distance(Player,chest)==1;

    internal Excursion? Trip {get;}
    internal CaveEncounter(Chronicle story,int mineDepth=0,SealRoom seal=SealRoom.None,EncounterId trip=EncounterId.None,RoadDungeon? dungeon=null)
    {
        hero=story;
        Relic=story.VisibleWeapon is {} key && Legend.Rule(key).Length!=0?key:null;
        int depth=story.Battle?.MineDepth ?? mineDepth;
        if(depth is <0 or >3) throw new System.IO.InvalidDataException("Неизвестный ярус штольни.");
        seal=story.Battle?.Seal ?? seal;
        trip=story.Battle?.Trip??trip;
        Dungeon=story.Battle!=null?RoadDungeon.Find(story.Battle.Site):dungeon;
        int floor=Dungeon==null?0:story.Battle?.Floor??story.DepthOf(Dungeon)+1;
        if(Dungeon!=null)
        {
            if(floor<1 || floor>story.RoomCount(Dungeon) || depth!=0 || seal!=SealRoom.None || trip!=EncounterId.None)
                throw new System.IO.InvalidDataException("Смешаны два маршрута.");
            Chamber=story.RoomAt(Dungeon,floor);
            LayoutDungeon(Grid,Chamber,floor);
            Grid.Room.ChestOpened=story.Battle?.ChestTaken??false;
        }
        else if(trip!=EncounterId.None)
        {
            if(depth!=0 || seal!=SealRoom.None)throw new System.IO.InvalidDataException("Смешаны два места боя.");
            Trip=Excursion.ById(trip);
            Grid.ApplyLayout(Trip.Layout,Trip.Flip);
        }
        else if(seal!=SealRoom.None)
        {
            Trial=SealArena.For(seal);
            Grid.ApplyLayout(Trial.Plan,Trial.Mirror);
        }
        else if(depth==0) Grid.GenerateRoomLayout(BiomeType.ForgottenCatacombs,new Random(117));
        else Grid.ApplyLayout(depth-1,depth==3);
        Enemy=Chamber?.Opponent() ?? Trip?.CreateEnemy(story.Level) ?? (Trial==null ? ChamberEnemy(depth) : SealGuardian(seal,Trial));
        if(Dungeon?.Tower==true && floor>=25)
            Enemy.Name=floor switch {25=>"Тесак, первый страж",26=>"Печь, гончая углей",27=>"Вея, седьмой час",
                28=>"Громовой бык",29=>"Хор трёх пастей",_=>"Ноль, хранитель Зенита"};
        bool entering=story.Battle==null;
        AdjustLeader(Enemy,story.Difficulty,depth==0 && Dungeon==null && Trial==null && Trip==null);
        escorts=GuardPlan.Team(Dungeon?.Id,floor,depth,seal,trip,story.Difficulty);
        State=story.Battle ??=new CaveState
        {
            Difficulty=story.Difficulty,Site=Dungeon?.Id,Floor=floor,MineDepth=depth,Seal=seal,Trip=trip,
            Practice=Dungeon==null && Trip==null && Trial==null && (depth==0 ? hero.Has("cave") : hero.Has("mine."+depth)),
            Player=Grid.Room.Entrance,Hp=hero.BattleHealth,MaxHealth=hero.BattleHealth,Enemy=new(6,6),
            EnemyHp=(int)Enemy.CurrentHp,
            Cub=story.Name=="Друид" && story.BearHp>0 ? new GridPosition(2,6) : null
        };
        if(entering && !State.Practice)State.Hp=hero.JourneyHealth;
        if(entering && !State.Practice && story.Flags.Remove("ready."+Chronicle.Balm))
        {
            State.MaxHealth+=12;
            State.Hp+=12;
        }
        if (State.MaxHealth <= 0) State.MaxHealth = Math.Max(State.Hp,70+story.Level*3);
        pawn.SetWorldPosition(Player.X,Player.Y);
        Enemy.SetWorldPosition(State.Enemy.X,State.Enemy.Y);
        Enemy.CurrentHp=State.EnemyHp;
        units.Add(pawn);
        units.Add(Enemy);
        if(hero.Name=="Друид")
        {
            Bear=new BearUnit(story.BearId) { Name="Морош",CurrentHp=story.BearHp,VisualStage=story.BearStage };
            Bear.BaseStats.MaxHp=story.BearMax;
            Bear.BaseStats.Damage=story.BearStrike;
            if(State.Cub is GridPosition cub)
            {
                Bear.SetWorldPosition(cub.X,cub.Y);
                units.Add(Bear);
            }
        }
        AttachGroup(entering);
        Feedback=Chamber?.Hint ?? Trip?.Advice ?? Trial?.Hint ?? (InMine ? ChamberHint : "Твой ход.");
    }

    private static int Distance(GridPosition a, GridPosition b) => Math.Abs(a.X-b.X)+Math.Abs(a.Y-b.Y);
    public static int GuardDamage(int incoming) => (incoming+3)/4;

    // The grappling line must be straight and clear all the way to the target.
    public static GridPosition? Pull(GridManager grid,GridPosition origin,GridPosition target,IEnumerable<UnitBase> units,int reach=5)
    {
        int n=Distance(origin,target);
        if(!grid.IsInBounds(origin.X,origin.Y) || !grid.Tiles[origin.X,origin.Y].IsWalkable ||
           n<2 || n>reach || origin.X!=target.X && origin.Y!=target.Y ||
           !grid.IsInBounds(target.X,target.Y) || !grid.Tiles[target.X,target.Y].IsWalkable) return null;
        int dx=Math.Sign(target.X-origin.X),dy=Math.Sign(target.Y-origin.Y);
        for(int i=1;i<n;i++)
            if(!grid.CanStandOn(origin.X+dx*i,origin.Y+dy*i,units)) return null;
        return new(target.X-dx,target.Y-dy);
    }

    public GridPosition? Landing => Won || State.HookBraced ? null : Pull(Grid,Player,Enemy.Position,units,hero.HookReach);
    public bool CanExit => Won && Distance(Player,Grid.Room.Exit)<=1;
    public int AttackRange => hero.Name switch { "Друид"=>3,"Крюкарь"=>4,_=>1 }+
        (hero.Name!="Мечник" && hero.TechniqueRank>=3 ? 1:0)+(MoonReady?1:0);
    internal const int OpeningBonus=16;
    internal int AttackDamage => ShotRead ? Math.Max(1,hero.BasicDamage/5) :
        hero.BasicDamage+(State.OpenAfterGuard?OpeningBonus:0)+LegendBonus;
    internal int HookDamage => 16+hero.TechniqueRank*4;
    internal int CounterDamage => CounterAgainst(Enemy);
    internal int CounterAgainst(EnemyBase source) =>
        CounterRead || State.OpenAfterGuard || State.GuardSpent || Distance(Player,source.Position)>1 ? 0 : 12+4*hero.TechniqueRank;
    internal int GuardLoss => BlockCost(Enemy);
    internal const int SpikeDamage=18;
    internal bool ScoutStride=>!Won && State.Turn<GearPair.ScoutTurns && hero.Pair==GearPair.Scout;
    internal int StepsPerTurn=>3+(State.Turn<hero.Get("Первый шаг") && !Won ? 1:0)+(ScoutStride?1:0);
    private bool SpringArmed=>!State.Practice && hero.TrapCost>0 && hero.Has("ready."+Chronicle.Spring);
    internal int AllySpikeDamage=>SpringArmed?0:hero.TrapCost;
    private int BraceAgainst(EnemyBase foe)=>State.BraceUsed || Technique(foe)?.Trait==StrikeTrait.Pierce
        ? 0:Math.Min(hero.GuardStrength,Math.Max(0,IncomingDamage(foe,Player)-1));
    internal int Brace=>BraceAgainst(Enemy);
    internal List<GridPosition> RouteTo(GridPosition cell) =>
        Grid.FindPath(Player.X,Player.Y,cell.X,cell.Y,units,pawn);
    // Once combat has ended, walk the whole corridor on one click. The doorway
    // and solid chest are still operated explicitly from the final approach.
    internal List<GridPosition> ClearedRoute(GridPosition cell)
    {
        if(!Won) return [];
        if(Dungeon!=null && Grid.Room.Chest==cell)
        {
            if(CanLoot || State.ChestTaken)return [];
            return new[]{new GridPosition(cell.X-1,cell.Y),new GridPosition(cell.X+1,cell.Y),
                new GridPosition(cell.X,cell.Y-1),new GridPosition(cell.X,cell.Y+1)}
                .Select(RouteTo).Where(p=>p.Count>0).MinBy(p=>p.Count) ?? [];
        }
        if(cell!=Grid.Room.Exit)return RouteTo(cell);
        if(CanExit)return [];
        // Interact from the last free step in front of the threshold. In
        // particular the party no longer parks on top of a north doorway.
        var route=RouteTo(cell);
        if(route.Count>1)route.RemoveAt(route.Count-1);
        return route;
    }
    internal Dictionary<GridPosition,int> Steps() =>
        Grid.GetReachableCells(Player.X,Player.Y,StepsPerTurn,units,pawn);
    internal string? AttackProblem
    {
        get
        {
            int range=Distance(Player,Enemy.Position);
            if(range>AttackRange)return $"Слишком далеко. Дальность атаки — {AttackRange}.";
            if(Grid.FindPath(Player.X,Player.Y,Enemy.GridX,Enemy.GridY,units,pawn,true).Count==range)return null;
            if(Deployed && Grid.FindPath(Player.X,Player.Y,Enemy.GridX,Enemy.GridY,foes,pawn,true).Count==range)
                return "Путь перекрыт. Обойди Мороша или отзови его (Q).";
            if(Group && Grid.FindPath(Player.X,Player.Y,Enemy.GridX,Enemy.GridY,Array.Empty<UnitBase>(),pawn,true).Count==range)
                return "Другой противник на пути. Смени позицию или выбери ближнюю цель.";
            return "Путь перекрыт стеной. Смени позицию.";
        }
    }
    public bool Threat(GridPosition p)
    {
        foreach(var foe in foes)if(InReach(foe,p))return true;
        return false;
    }
    internal bool BearDown=>Bear is {IsAlive:false};
    internal bool WaitingForBear=>Bear!=null && !Deployed && State.Turn<State.CallAt;
    public string Skill => hero.Name switch
    {
        "Мечник" when State.GuardSpent=>"Уставший щит",
        "Мечник"=>"Блок щитом",
        "Крюкарь" when State.HookBraced=>"Крюк через 1 ход",
        "Крюкарь"=>hookAim ? "Отменить крюк" : "Боевой крюк",
        "Друид" when BearDown=>"Морош ранен",
        "Друид" when WaitingForBear=>"Зов через 1 ход",
        _=>Deployed ? "Отозвать Мороша" : "Позвать Мороша"
    };

    private bool Reject(string why)
    {
        Feedback=why;
        return false;
    }

    private GridPosition? CallCell()=>Grid.GetReachableCells(Player.X,Player.Y,1,units,pawn).Keys
        .Where(p=>p!=Player && (!State.TrapArmed || p!=Trap))
        .OrderBy(p=>foes.Where(e=>e.IsAlive).Min(e=>Distance(p,e.Position)))
        .Select(p=>(GridPosition?)p).FirstOrDefault();

    public bool Ability()
    {
        if(State.Hp<=0)return false;
        TrailThisTurn.Clear();
        HitsThisTurn.Clear();
        Pulses.Clear();
        ClearedThisTurn=false;
        TrapFired=false;
        if(Won || !hero.Has("awake")) return false;
        if(State.HookBraced)return Reject("Хранитель упёрся. Крюк вернётся через ход.");
        ResetChimeAim();
        Played=null;
        SpecialAim=false; Preview=Executed=null;
        if(hero.Name=="Крюкарь")
        {
            hookAim=!hookAim;
            Feedback=Aiming ? $"Выбери врага по прямой в 2–{hero.HookReach} клетках. Бирюзовая клетка — место приземления." : "Крюк убран.";
            return false;
        }
        if(hero.Name=="Мечник")
        {
            Sound="guard";
            Feedback="Щит поднят на один ход.";
            return EndTurn(true);
        }
        if(Bear==null || !Bear.IsAlive) return Reject("Морошу нужен ночлег.");
        if(Deployed)
        {
            units.Remove(Bear);
            State.Cub=null;
            State.CallAt=State.Turn+2;
            Sound="bear-return";
            Feedback="Морош отошёл. До повторного зова сделай один ход.";
        }
        else
        {
            if(State.Turn<State.CallAt) return Reject("Сделай ещё один ход до повторного зова.");
            if(CallCell() is not {} at)return Reject("Рядом нет свободного места для Мороша.");
            SummonedAt=at;
            Bear.SetWorldPosition(at.X,at.Y);
            units.Add(Bear);
            State.Cub=at;
            Sound="bear-command";
            Feedback=$"Морош вернулся с {hero.BearHp} здоровья.";
        }
        return EndTurn(false,called:true);
    }

    public bool Select(GridPosition cell)
    {
        if(State.Hp<=0)return false;
        TrailThisTurn.Clear();
        HitsThisTurn.Clear();
        Pulses.Clear();
        ClearedThisTurn=false;
        TrapFired=false;
        if(!Grid.IsInBounds(cell.X,cell.Y)) return Reject("Вне зала.");
        Played=null;
        Executed=null;
        Inspect(cell);
        if(ChimeAim)return UseChime(cell);
        if(SpecialAim)return UseMastery(cell);
        if(hookAim)
        {
            if(cell!=Enemy.Position || Landing is not GridPosition to)
                return Reject("Нет прямой линии к врагу или клетка занята. Q — убрать крюк.");
            hookAim=false;
            int hook=HookDamage;
            Damage(Enemy,hook,HitSource.Action);
            Feedback=$"Крюк • {hook} урона.";
            Sound="hook";
            Step(Enemy,to);
            return EndTurn(false,true);
        }
        else if(!Won && cell==Enemy.Position)
        {
            if(AttackProblem is string blocked) return Reject(blocked);
            int damage=AttackDamage;
            StrikeWithWeapon(damage);
            Feedback=ShotRead ? $"Айра парирует повтор • {damage} урона." : $"Атака • {damage} урона.";
            Sound=hero.Name=="Мечник" ? "sword" : hero.Name=="Друид" ? "thorn":"bolt";
            return EndTurn(false,basic:true);
        }
        else
        {
            var path=RouteTo(cell);
            if(path.Count==0 || !Won && path.Count>StepsPerTurn)
                return Reject(Won ? "Не удаётся подойти" : $"Выбери свободную клетку. Шагов доступно — {StepsPerTurn}.");
            Feedback="Переход.";
            Sound="stone";
            foreach(var at in path)
            {
                Step(pawn,at);
                State.Player=at;
                if(State.Hp<=0) break;
            }
        }
        return EndTurn(false);
    }

    private void Step(UnitBase unit,GridPosition cell)
    {
        TrailThisTurn.Add((unit,cell));
        unit.SetWorldPosition(cell.X,cell.Y);
        if(!State.TrapArmed || cell!=Trap) return;
        TrapFired=true;
        State.TrapArmed=false;
        if(unit is not EnemyBase && SpringArmed)
        {
            hero.Flags.Remove("ready."+Chronicle.Spring);
            Feedback+=" Пружина остановила шипы.";
            return;
        }
        int damage=unit is EnemyBase ? SpikeDamage:AllySpikeDamage;
        if(damage==0){Feedback+=" Шипы сработали без урона.";return;}
        Damage(unit,damage,HitSource.Spike);
        Feedback+=" Шипы • "+(unit==pawn ? "герой" : unit.Name)+$" −{damage}.";
    }

    private List<GridPosition> PathTo(UnitBase source,UnitBase target) =>
        Grid.FindPath(source.GridX,source.GridY,target.GridX,target.GridY,units,source,true);

    private void ResolveStrike(EnemyBase attacker,GridPosition target,bool guard,int startHealth)
    {
        int prior=State.Hp;
        int previousBear=(int)(Bear?.CurrentHp??0);
        CounterDealt=0;
        Impact=target;
        // The announced pattern, not a phase crossed by the answering hit.
        FoeSound=State.Seal switch
        {
            not SealRoom.None when attacker==Leader=>SealVoice(State.Seal,State.StrikePattern),
            _ when attacker==Leader && State.MineDepth==3=>State.StrikePattern==3 ? "Belfry-phase":"Belfry",
            _=>attacker.AudioCue("attack")
        };
        var technique=Technique(attacker);
        var intent=Intent(attacker);
        var cells=intent.Strike is {} centre?Footprint(attacker,centre,intent.Pattern):null;
        int raw=IncomingDamage(attacker,target,startHealth);
        if(Deployed && Bear!.Position==target)
        {
            Result=StrikeResult.Hit;
            Damage(Bear,raw,HitSource.Response);
            if(previousBear>Bear.CurrentHp)Feedback+=$" Морош −{previousBear-(int)Bear.CurrentHp} здоровья.";
        }
        else if(Player!=target)
        {
            Result=StrikeResult.Miss;
            Feedback+=$" {attacker.Name} • промах.";
        }
        else if(guard)
        {
            Result=StrikeResult.Block;
            int absorbed=GuardCost(raw);
            int counter=CounterAgainst(attacker);
            CounterDealt=counter;
            Damage(pawn,absorbed,HitSource.Response);
            if(counter>0)Damage(attacker,counter,HitSource.Counter);
            Feedback=$"Щит • получено {prior-State.Hp} вместо {raw}. "+(counter>0?$"Ответный удар • {counter}.":
                State.OpenAfterGuard?"Враг открыт. Ударь мечом.":CounterRead?"Айра ушла от контрудара.":
                State.GuardSpent?"Щит устал. Смени действие.":"Враг вне досягаемости меча.");
        }
        else
        {
            Result=StrikeResult.Hit;
            int saved=BraceAgainst(attacker);
            if(technique?.Trait!=StrikeTrait.Pierce)State.BraceUsed=true;
            Damage(pawn,raw-saved,HitSource.Response);
            if(prior>State.Hp)Feedback+=$" Герой −{prior-State.Hp} здоровья.";
            if(saved>0)Feedback+=$" Защита поглотила {saved}.";
        }
        int lost=prior-State.Hp+previousBear-(int)(Bear?.CurrentHp??0);
        int restored=0;
        if(technique?.Trait==StrikeTrait.Siphon && Result==StrikeResult.Hit && lost>0 && attacker.IsAlive)
        {
            restored=Math.Min((int)(attacker.EffectiveMaxHp-attacker.CurrentHp),(lost+1)/2);
            if(restored>0)
            {
                attacker.CurrentHp+=restored;
                HitsThisTurn.Add((attacker,HitSource.Siphon,-restored,Replies.Count));
                Feedback+=$" {attacker.Name} +{restored}.";
            }
        }
        Replies.Add(new(attacker,target,Result,FoeSound,ImpactCue,lost,CounterDealt,technique,cells,restored));
    }

    private bool EndTurn(bool guard,bool restrained=false,bool commanded=false,bool basic=false,bool called=false)
    {
        CounterDealt=0;
        Result=StrikeResult.None;
        FoeSound=null;
        BearStruck=commanded && Bear is {IsAlive:true};
        Replies.Clear();
        CaughtReply=-1;
        ActedAgainst=Enemy;
        BearTarget=commanded ? Enemy:null;
        if(State.AllDefeated) return true;
        State.Turn++;
        PrepareWeapon(guard || called || restrained || Executed!=null);
        if(State.Hp>0 && !commanded)CompanionTurn(basic || restrained || Executed!=null);
        State.HookBraced=State.TowerDuel && restrained && hero.Name=="Крюкарь" && Enemy.IsAlive;
        EnemyTurns(guard,restrained?Enemy:null);
        // Blocking again still protects but cannot chain automatic ripostes.
        // Stepping or striking closes the opening and readies a new riposte.
        if(State.BellCave)State.OpenAfterGuard=!Won && guard && Result==StrikeResult.Block;
        else if(State.Trip!=EncounterId.Challenge)
            State.GuardSpent=!Won && guard && (State.GuardSpent || Replies.Any(r=>r.Result==StrikeResult.Block));
        RememberTrialAction(guard,basic);
        if(Group && (HitsThisTurn.Count>0 || Replies.Count>0)) Feedback=GroupFeedback(guard);
        if(ArrivedThisTurn is {} arrival)Feedback="Из прохода вышел "+arrival.Name+".";
        if(Relic=="vigil" && Pulses.Count>0 && State.Hp>0)
            Feedback=(Pulses[0].At==Player?"Клятва спасла героя. ":"Клятва спасла Мороша. ")+Feedback;
        FocusLiving();
        if(Bear!=null)
        {
            hero.BearHp=Math.Max(0,(int)Bear.CurrentHp);
            State.Cub=Deployed ? Bear.Position : null;
        }
        hero.RememberHealth(State,Won && State.Hp>0);
        if(Won && State.Hp>0)
        {
            // The cleared room remains playable until the player chooses its exit.
            if(Bear!=null) units.Remove(Bear);
            State.Cub=null;
            State.TrapArmed=false;
            State.ChimePattern=null;
            State.WeaponMemory=null;
            CaughtReply=-1;
            ClearedThisTurn=true;
            if(!State.Practice && Trial==null && Trip==null && Dungeon==null)
            {
                bool first=InMine ? hero.ClearShaft(State.MineDepth) : hero.ReportVictory();
                if(first) hero.WearOut();
            }
        }
        return true;
    }
}
