using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine;

// Slots are stable even after a death. A pre-group save omits Guards entirely:
// an encounter already in progress must never gain opponents on load.
public sealed class CaveGuard
{
    public EnemyType Kind {get;set;}
    public GridPosition At {get;set;}
    public int Hp {get;set;}
    public GridPosition? Strike {get;set;}
    public int Pattern {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool Primed {get;set;}
    public int Arrival {get;set;}
}

internal sealed partial record GuardPlan(EnemyType Kind,int Hp,int Damage,int Reach,int X,int Y,int Pattern=0,int Arrival=0)
{
    internal static GuardPlan[] For(string? site,int floor,int depth,SealRoom seal=SealRoom.None,EncounterId trip=EncounterId.None)
    {
        if(seal==SealRoom.None && trip==EncounterId.None)return Halls(site,floor,depth);
        if(site!=null || floor!=0 || depth!=0)return [];
        return (seal,trip) switch
        {
            (SealRoom.Choir,EncounterId.None)=>[new(EnemyType.FallenSentinel,51,8,1,5,9)],
            (SealRoom.Foundry,EncounterId.None)=>[new(EnemyType.EmberImp,42,7,2,7,3,2)],
            (SealRoom.None,EncounterId.CopperThieves)=>[new(EnemyType.Poacher,43,8,5,8,3,1)],
            (SealRoom.None,EncounterId.RuneThieves)=>[new(EnemyType.Highwayman,79,11,1,6,9,2)],
            (SealRoom.None,EncounterId.Cartguard)=>[new(EnemyType.ChthonicArcher,31,6,3,7,3,2)],
            (SealRoom.None,EncounterId.Windwatch)=>[new(EnemyType.IronReaver,42,7,1,5,9)],
            (SealRoom.None,EncounterId.Postern)=>[new(EnemyType.GraveWalker,34,6,1,8,8)],
            _=>[]
        };
    }

    private static GuardPlan[] Halls(string? site,int floor,int depth) => (site,floor,depth) switch
    {
        ("crypt",1,0)=>[new(EnemyType.GraveWalker,30,5,1,5,3)],
        ("crypt",2,0)=>[new(EnemyType.BoneHoplite,34,6,1,4,3),new(EnemyType.GraveWalker,24,5,1,8,7)],
        ("crypt",3,0)=>[new(EnemyType.ChthonicArcher,34,6,3,7,3,2)],
        ("kilnRoad",1,0)=>[new(EnemyType.IronReaver,38,7,1,4,8)],
        ("kilnRoad",2,0)=>[new(EnemyType.EmberImp,30,6,1,4,3),new(EnemyType.IronReaver,42,7,1,7,9)],
        ("kilnRoad",3,0)=>[new(EnemyType.CinderMage,42,7,3,8,8,1)],
        ("tideVault",1,0)=>[new(EnemyType.HaloArcher,36,7,3,7,3,1)],
        ("tideVault",2,0)=>[new(EnemyType.GorgonSnake,32,6,1,4,3),new(EnemyType.FallenSentinel,46,8,1,7,9)],
        ("tideVault",3,0)=>[new(EnemyType.GorgonSnake,39,7,1,4,8),new(EnemyType.GorgonSnake,39,7,1,8,3)],
        (null,0,1)=>[new(EnemyType.GraveWalker,28,5,1,5,3)],
        (null,0,2)=>[new(EnemyType.EchoWraith,32,6,3,7,8)],
        (null,0,3)=>[new(EnemyType.MineWarden,38,7,1,4,3),new(EnemyType.EchoWraith,30,5,2,7,8)],
        _=>[]
    };

    internal EnemyBase Create()
    {
        var foe=EnemyFactory.CreateMob(Kind,0);
        foe.BaseStats.MaxHp=Hp;
        foe.BaseStats.Damage=Damage;
        foe.BaseStats.AttackRange=CaveEncounter.Shoots(foe)?Math.Max(5,Reach):Reach;
        foe.CurrentHp=Hp;
        return foe;
    }
}

internal readonly record struct EnemyReply(EnemyBase Source,GridPosition At,StrikeResult Result,
    string? Cue,string ImpactCue,int Lost,int Counter,MobAttack? Technique=null,
    GridPosition[]? Cells=null,int Restored=0);

internal sealed partial class CaveEncounter
{
    private readonly List<EnemyBase> foes=new(3);
    private readonly GuardPlan[] escorts;
    internal IReadOnlyList<EnemyBase> Foes=>foes;
    internal EnemyBase Leader=>foes[0];
    internal bool Group=>foes.Count>1;
    internal int Remaining
    {
        get { int count=0;foreach(var foe in foes)if(foe.IsAlive)count++;return count; }
    }
    internal EnemyBase? ActedAgainst { get; private set; }
    internal EnemyBase? BearTarget { get; private set; }
    internal readonly List<EnemyReply> Replies=new(3);
    internal int FocusIndex=>foes.IndexOf(Enemy);
    internal int FocusLife=>Math.Max(0,(int)Enemy.CurrentHp);
    internal bool WindingUp
    {
        get {foreach(var foe in foes)if(Intent(foe).Strike.HasValue)return true;return false;}
    }

    private void AttachGroup(bool entering)
    {
        foes.Add(Enemy);
        if(entering && escorts.Length>0)
        {
            // Search the real grid after furnishing. Keep the entrance, trap,
            // exit and the hook lane clear on every mirrored plan.
            var occupied=new HashSet<GridPosition>{Player,Enemy.Position,Trap,Grid.Room.Exit};
            if(State.Cub is {} companion)occupied.Add(companion);
            State.Guards=new CaveGuard[escorts.Length];
            for(int i=0;i<escorts.Length;i++)
            {
                var plan=escorts[i];
                if(plan.Arrival>0)
                {
                    State.Guards[i]=new CaveGuard{Kind=plan.Kind,At=Grid.Room.Exit,Hp=0,Arrival=plan.Arrival};
                    continue;
                }
                var preferred=new GridPosition(plan.X,plan.Y);
                var cell=Grid.Tiles.Cast<GridTile>().Where(t=>t.IsWalkable && t.X>=3 && t.Y!=6)
                    .Select(t=>new GridPosition(t.X,t.Y))
                    .Where(p=>!occupied.Contains(p) && Distance(p,Player)>=4 &&
                        (!State.Cub.HasValue || Distance(State.Cub.Value,p)>2))
                    .MinBy(p=>Distance(p,preferred));
                occupied.Add(cell);
                State.Guards[i]=new CaveGuard{Kind=plan.Kind,At=cell,Hp=plan.Hp};
            }
        }
        if(State.Guards is not {} saved)return;
        if(!ValidGroup(State) || !PositionsValid(State,Grid))
            throw new System.IO.InvalidDataException("Состав или позиции противников не соответствуют залу.");
        for(int i=0;i<saved.Length;i++)
        {
            var guard=saved[i];
            var unit=escorts[i].Create();
            unit.SetWorldPosition(guard.At.X,guard.At.Y);
            unit.CurrentHp=guard.Hp;
            foes.Add(unit);
            units.Add(unit);
        }
        FocusLiving();
    }

    internal static bool ValidGroup(CaveState state)
    {
        if(state.Guards is not {} saved)return true;
        var plans=GuardPlan.Team(state.Site,state.Floor,state.MineDepth,state.Seal,state.Trip,state.Difficulty);
        if(plans.Length==0 || saved.Length!=plans.Length || state.Hp<=0 || state.EnemyHp<0 || state.Turn<0 ||
            state.Practice && (state.Seal!=SealRoom.None || state.Trip!=EncounterId.None) ||
            state.ChestTaken && !state.AllDefeated || state.EnemyHp==0 && state.Strike.HasValue)return false;
        for(int i=0;i<saved.Length;i++)
        {
            var g=saved[i];
            if(g==null || g.Arrival!=0 && (g.Arrival!=plans[i].Arrival || g.Hp!=0 || g.Strike!=null) ||
               g.Kind!=plans[i].Kind || g.Hp<0 || g.Hp>plans[i].Hp ||
               g.Hp==0 && (g.Strike.HasValue || g.Primed) || g.Primed && state.Turn==0)return false;
            int basic=plans[i].Pattern;
            int required=g.Strike is not {} centre?0:g.Primed?MobAttack.For(g.Kind).Pattern(g.At,centre,basic):basic;
            if(g.Pattern!=required)return false;
        }
        return true;
    }

    internal static bool PositionsValid(CaveState state,GridManager grid)
    {
        bool Floor(GridPosition p)=>grid.IsInBounds(p.X,p.Y) && grid.Tiles[p.X,p.Y].IsWalkable;
        var living=new HashSet<GridPosition>();
        bool Place(GridPosition at,int hp,GridPosition? strike)=>Floor(at) && (hp==0 || living.Add(at)) &&
            (!strike.HasValue || Floor(strike.Value));
        return Place(state.Player,1,null) && Place(state.Enemy,state.EnemyHp,state.Strike) &&
            (state.Cub is not {} cub || Place(cub,1,null)) &&
            state.Guards!.All(g=>(g.Arrival==0 || g.At==grid.Room.Exit) && Place(g.At,g.Hp,g.Strike));
    }

    internal static bool CheckSavedGroup(CaveState state,int level)
    {
        if(state.Guards==null)return true;
        if(!ValidGroup(state))return false;
        var grid=new GridManager();
        if(RoadDungeon.Find(state.Site) is {} site)
        {
            if(state.Floor<1 || state.Floor>site.Count(state.Difficulty))return false;
            var floor=site.FloorAt(state.Floor,state.Difficulty);
            LayoutDungeon(grid,floor,state.Floor);
            if(state.EnemyHp>LeaderLife(floor.Hp,state.Difficulty,false))return false;
        }
        else if(state.Seal!=SealRoom.None)
        {
            var arena=SealArena.For(state.Seal);
            if(state.EnemyHp>LeaderLife(arena.Life,state.Difficulty,false))return false;
            grid.ApplyLayout(arena.Plan,arena.Mirror);
        }
        else if(state.Trip!=EncounterId.None)
        {
            var eventRoom=Excursion.ById(state.Trip);
            if(state.EnemyHp>LeaderLife((int)eventRoom.CreateEnemy(level).EffectiveMaxHp,state.Difficulty,false))return false;
            grid.ApplyLayout(eventRoom.Layout,eventRoom.Flip);
        }
        else
        {
            if(state.MineDepth is <1 or >3 || state.EnemyHp>LeaderLife((int)ChamberEnemy(state.MineDepth).EffectiveMaxHp,state.Difficulty,false))return false;
            grid.ApplyLayout(state.MineDepth-1,state.MineDepth==3);
        }
        return PositionsValid(state,grid);
    }

    private static void LayoutDungeon(GridManager grid,DungeonFloor chamber,int floor)
    {
        grid.ApplyLayout(chamber.Plan,chamber.Mirror);
        grid.Room.Chest=grid.PlaceFurnishing(Array.Empty<UnitBase>(),new Random(901+chamber.Plan*17+floor));
    }

    internal EnemyBase? OpponentAt(GridPosition at)
    {
        foreach(var unit in foes)if(unit.IsAlive && unit.Position==at)return unit;
        return null;
    }
    private void FocusLiving()
    {
        // A defeated or screened target should not hide an available attack.
        // This only chooses the initial highlight. Hover/click still wins.
        if(!Group || Enemy.IsAlive && AttackProblem==null)return;
        var fallback=Enemy.IsAlive?Enemy:foes.Where(e=>e.IsAlive).MinBy(e=>Distance(Player,e.Position))??Leader;
        foreach(var candidate in foes.Where(e=>e.IsAlive && Distance(Player,e.Position)<=AttackRange)
            .OrderByDescending(e=>Affects(e,Player)).ThenBy(e=>e.CurrentHp))
        {
            Enemy=candidate;
            if(AttackProblem==null)return;
        }
        Enemy=fallback;
    }
    internal bool Inspect(GridPosition at)
    {
        if(!Group || OpponentAt(at) is not {} chosen || chosen==Enemy)return false;
        Enemy=chosen;
        if(SpecialAim)ForecastMastery();
        return true;
    }
    internal (GridPosition? Strike,int Pattern) Intent(EnemyBase foe)
    {
        if(!foe.IsAlive)return (null,0);
        if(foe==Leader)return (State.Strike,State.StrikePattern);
        var saved=State.Guards![foes.IndexOf(foe)-1];
        return (saved.Strike,saved.Pattern);
    }

    internal bool Affects(EnemyBase foe,GridPosition cell)
    {
        var (strike,pattern)=Intent(foe);
        return strike is {} aim && (InPattern(cell,aim,foe,pattern) || foe==Leader && EchoAt(cell));
    }
    // One impact per telegraph. The bear is exposed when the hero
    // leaves a shared area, even if the attack was aimed at the hero.
    internal GridPosition? VictimOf(EnemyBase foe)=>Affects(foe,Player)?Player:
        Deployed && Affects(foe,Bear!.Position)?Bear.Position:null;

    internal int MarkCount(GridPosition cell,EnemyBase? except=null)
    {
        int count=0;
        foreach(var foe in foes)if(foe!=except && Affects(foe,cell))count++;
        return count;
    }

    private bool InReach(EnemyBase foe,GridPosition cell)=>foe.IsAlive && Distance(cell,foe.Position)<=foe.EffectiveAttackRange &&
        (!InMine && Trial==null && Trip==null && Dungeon==null || Grid.ClearSegment(foe.WorldX,foe.WorldY,cell.X,cell.Y));
    internal int BlockCost(EnemyBase foe)=>GuardCost(IncomingDamage(foe,Player));
    private int GuardCost(int raw)
    {
        int taken=State.GuardSpent?(raw*2+2)/3:GuardDamage(raw);
        return Math.Max(1,taken-(hero.TechniqueRank>=3?1:0));
    }
    internal int TotalGuardLoss=>foes.Where(foe=>Affects(foe,Player)).Sum(BlockCost);

    private string GroupFeedback(bool guard)
    {
        int lost=0,pet=0,dealt=0,healed=0;
        foreach(var hit in HitsThisTurn)
        {
            if(hit.Source==HitSource.Siphon)continue;
            if(hit.Source==HitSource.Restore)healed-=hit.Lost;
            else if(hit.Unit==pawn)lost+=hit.Lost;
            else if(hit.Unit==Bear)pet+=hit.Lost;
            else dealt+=hit.Lost;
        }
        int blocks=Replies.Count(r=>r.Result==StrikeResult.Block);
        int misses=Replies.Count(r=>r.Result==StrikeResult.Miss);
        string action=Sound switch
        {
            "chime"=>Played?.Silenced.Length>0?"Срыв замаха":"Перезвон",
            "hook"=>"Крюк", "bash" or "spring-bolt" or "rush"=>hero.Mastery,
            "heal"=>"Перевязка", "stone"=>"Шаг", "bear-return"=>"Морош отозван", "bear-command"=>"Морош вернулся",
            _ when guard=>blocks>0?$"Блок ×{blocks}":"Щит",
            _=>"Атака"
        };
        var parts=new List<string>(4){action};
        if(dealt>0)parts.Add($"Врагам −{dealt}");
        if(healed>0)parts.Add($"Герою +{healed}");
        if(lost>0)parts.Add($"Герою −{lost}");
        if(pet>0)parts.Add(hero.BearHp<=pet?"Морош ранен":$"Морошу −{pet}");
        if(misses>0)parts.Add(misses==1?"Промах врага":$"Промахи ×{misses}");
        if(TrapFired)parts.Add("Шипы");
        return string.Join("   ·   ",parts);
    }

    private void CompanionTurn(bool direct)
    {
        if(!Deployed || Bear==null || Won)return;
        // A selected target takes priority on attack. Merely moving the cursor
        // does not change the companion's decisions on a movement turn.
        List<GridPosition> Route(EnemyBase target)
        {
            if(Group && State.TrapArmed && AllySpikeDamage>0)
            {
                var safe=Grid.FindPath(Bear.GridX,Bear.GridY,target.GridX,target.GridY,units,Bear,true,(_,p)=>p!=Trap);
                if(safe.Count>0)return safe;
            }
            return PathTo(Bear,target);
        }
        var candidates=foes.Where(e=>e.IsAlive).Select(e=>(enemy:e,path:Route(e)))
            .Where(item=>item.path.Count>0)
            .OrderBy(item=>item.path.Count==1?0:1).ThenBy(item=>direct && item.enemy==Enemy?0:1)
            .ThenBy(item=>item.path.Count).ToList();
        if(candidates.Count==0)return;
        var (target,path)=candidates[0];
        if(path.Count>1)Step(Bear,path[0]);
        if(!Bear.IsAlive || Distance(Bear.Position,target.Position)!=1)return;
        BearStruck=true;
        BearTarget=target;
        Damage(target,Bear.EffectiveDamage,HitSource.Companion);
        Feedback+=$" Морош • {Bear.EffectiveDamage} урона.";
    }

    internal static bool Shoots(EnemyBase foe)=>foe.Kind is EnemyType.ChthonicArcher or EnemyType.HaloArcher or EnemyType.Poacher;
    private static readonly (int dx,int dy)[] BowSteps=[(-1,0),(1,0),(0,-1),(0,1)];
    private int NearestAlly(GridPosition cell)=>Deployed?
        Math.Min(Distance(cell,Player),Distance(cell,Bear!.Position)):Distance(cell,Player);

    // Stay in a clear firing lane. At close quarters spend an action making
    // space, then commit to the displayed shot even if the hero closes in.
    private bool BowPosition(EnemyBase foe)
    {
        bool ready=InReach(foe,Player) || Deployed && InReach(foe,Bear!.Position);
        int nearest=NearestAlly(foe.Position);
        if(ready && nearest>=3)return true;
        bool Lane(GridPosition from,GridPosition to)=>Distance(from,to)<=foe.EffectiveAttackRange &&
            Grid.ClearSegment(from.X,from.Y,to.X,to.Y);
        GridPosition? pick=null;
        int best=ready?nearest:0;
        foreach(var (dx,dy) in BowSteps)
        {
            GridPosition next=new(foe.GridX+dx,foe.GridY+dy);
            int d=NearestAlly(next);
            if(d<=best || State.TrapArmed && next==Trap || !Grid.CanStandOn(next.X,next.Y,units,foe))continue;
            if(!Lane(next,Player) && !(Deployed && Lane(next,Bear!.Position)))continue;
            pick=next;
            best=d;
        }
        if(pick is {} at)Step(foe,at);
        return ready || pick.HasValue;
    }

    private void ApproachParty(EnemyBase foe)
    {
        if(Shoots(foe) && BowPosition(foe))return;
        if((Group || Trip!=null) && (InReach(foe,Player) || Deployed && InReach(foe,Bear!.Position)))return;
        var path=PathTo(foe,pawn);
        var cubPath=Deployed ? PathTo(foe,Bear!) : null;
        if(cubPath is {Count:>0} && (path.Count==0 || cubPath.Count<=path.Count))path=cubPath;
        if(path.Count<=1)return;
        Step(foe,path[0]);
        if(Trip?.Id==EncounterId.Hound && path.Count>2 && !InReach(foe,Player) && !(Deployed && InReach(foe,Bear!.Position)) && foe.IsAlive)
            Step(foe,path[1]);
    }

    private void EnemyTurns(bool guard,EnemyBase? interrupted)
    {
        // Keep the last shape through a dodge, recovery and a break in sight.
        // On interruption the current attack cannot create a fresh echo.
        var echo=State.Strike==null ? State.Echo : null;
        State.Recovering=false;
        // All enemies committed to this beat see the same health. A first
        // arrow must not silently upgrade a later finisher beyond the preview.
        int startHealth=State.Hp,bearHealth=(int)(Bear?.CurrentHp??0);
        // Each unit uses its own previous warning and the current occupancy.
        // No move or new windup can hit on the same turn.
        foreach(var foe in foes)
        {
            if(State.Hp<=0)break;
            if(!foe.IsAlive || foe==interrupted || Played?.Silenced.Contains(foe)==true)continue;
            var (mark,pattern)=Intent(foe);
            if(mark is not {} target){ApproachParty(foe);continue;}
            // The ring and the current shape form one attack, even in an overlap.
            var victim=VictimOf(foe)??target;
            if(foe==Leader && State.TowerDuel && State.Difficulty!=JourneyDifficulty.Easy &&
                pattern>0)echo=new(target,pattern);
            ResolveStrike(foe,victim,guard,victim==Player?startHealth:bearHealth);
            if(Result==StrikeResult.Miss)
            {
                CatchChime(pattern);
                ReturnFlame(foe);
                ResolveTrialEcho();
            }
            // Tower keepers overextend on a miss or a deflection.
            // They can reposition on their next action, but cannot strike
            // until the player has seen another full windup.
            if(foe==Leader && Dungeon?.Tower==true && IsKeeper && !State.QuickFollow &&
                Result is StrikeResult.Block or StrikeResult.Miss && foe.IsAlive && State.Hp>0)
                State.Recovering=true;
        }
        AdmitReinforcements();
        // Save dead slots as well. Killing the leader must not remove, heal or
        // re-order its guards, including when a counter killed it this turn.
        for(int i=0;i<foes.Count;i++)
        {
            var foe=foes[i];
            GridPosition? target=null;
            // A bow has to be drawn again. A close target also gives the archer a
            // chance to step back. No fresh warning on the release turn.
            int reply=Replies.FindIndex(r=>r.Source==foe);
            // A hook or Hush breaks the committed attack. An archer
            // drawing a new arrow still retains its unannounced special.
            bool primed=foe.IsAlive && CanAlternate(foe) &&
                (reply>=0?Replies[reply].Technique==null:Primed(foe) && !Intent(foe).Strike.HasValue);
            bool disengage=reply>=0 && (Shoots(foe) || Replies[reply].Technique?.Trait==StrikeTrait.Heavy);
            if(State.Hp>0 && foe.IsAlive && !disengage && !(i==0 && State.Recovering))
            {
                if(Deployed && InReach(foe,Bear!.Position))target=Bear.Position;
                else if(InReach(foe,Player))target=Player;
            }
            int hp=Math.Max(0,(int)foe.CurrentHp);
            if(i==0)
            {
                State.Enemy=foe.Position;
                State.EnemyHp=hp;
                State.Strike=target;
                State.Primed=primed;
                State.QuickFollow=false;
            }
            else
            {
                var slot=State.Guards![i-1];
                slot.At=foe.Position;
                slot.Hp=hp;
                slot.Strike=target;
                slot.Primed=primed;
                slot.Pattern=target.HasValue?escorts[i-1].Pattern:0;
            }
        }
        // Decide on a wide attack only after the guards have published
        // their new warnings. Otherwise an apparent escape can be a trap.
        State.StrikePattern=NextPattern();
        PublishEcho(echo);
        PrepareTechniques();
    }
}
