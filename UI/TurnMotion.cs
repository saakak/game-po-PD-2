using System.Diagnostics;
using System.Windows;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.UI;

internal readonly record struct TurnOrigin(GridPosition Hero, GridPosition Enemy, GridPosition? Bear,
    bool Repeat, GridPosition[]? Party, int Signature, GridPosition[]? Footprint)
{
    internal static TurnOrigin Capture(CaveEncounter f)=>new(f.Player,f.Enemy.Position,f.State.Cub,
        f.ShotRead,f.Group?f.Foes.Select(e=>e.Position).ToArray():null,
        f.Signature,f.Signature==0?null:f.Grid.Tiles.Cast<GridTile>()
            .Select(tile=>new GridPosition(tile.X,tile.Y)).Where(f.SignatureAt).ToArray());
}

// A committed turn has one clock for the sound mixer, actors and hit flashes.
// This object never writes to the encounter. Aim, pause and save cannot replay a hit.
internal sealed class TurnMotion
{
    internal readonly CaveEncounter Owner;
    internal readonly TurnOrigin From;
    internal readonly string Cue;
    internal readonly HeroAct Act;
    internal readonly ChimeCast? Chime;
    internal readonly int Caught;
    internal readonly LegendPulse[] Pulses;
    internal readonly int SignatureReply;
    internal readonly int TechniqueReply;
    internal const int SignatureDuration=186;
    private const int ReturnDelay=96;
    internal int PulseAt(LegendPulse pulse)=>pulse.Reply<0?Contact:
        ReplyAt(pulse.Reply)+(Owner.Relic=="watchfire"?ReturnDelay:0);
    internal readonly StrikeResult Result;
    internal readonly GridPosition Impact;
    internal readonly int Counter,Contact,ReturnHit,BearHit,TrapAt,KillAt,LastHeroHit;
    internal readonly bool BearAttacks,TrapFired,Clearing;
    internal readonly Track Hero,Enemy,Bear;
    internal readonly EnemyBase Focus;
    internal readonly EnemyBase? CompanionTarget;
    internal readonly EnemyReply[] Replies;
    private readonly Dictionary<EnemyBase,Track>? tracks;
    // A counter needs time to land before we brace for the next attacker.
    internal const int CounterDelay=131;
    internal int ReplyAt(int i)=>ReturnHit+i*(Act==HeroAct.Guard?214:166);
    internal int CounterAt(int i)=>ReplyAt(i)+CounterDelay;
    internal int Release=>Act is HeroAct.Shoot or HeroAct.Thorn or HeroAct.Spring or HeroAct.Pull?66:Contact;
    internal int ReadyAt {get;}
    internal int ThreatAt=>Math.Max(193,(int)Hero.End+52);
    internal Track PathOf(EnemyBase unit)=>tracks!=null?tracks[unit]:Enemy;
    internal int LifeOf(EnemyBase unit,double ms)
    {
        int hp=Math.Max(0,(int)unit.CurrentHp);
        foreach(var (at,target,lost) in hits)if(target==unit && ms<at)hp+=lost;
        return hp;
    }
    internal int DeathTime(UnitBase unit)
    {
        int result=-1;
        foreach(var (at,target,_) in hits)if(unit==target)result=Math.Max(result,at);
        return result;
    }
    internal int BearExit=>Owner.Bear is {IsAlive:false} down?Math.Max(0,DeathTime(down)):Clearing?KillAt:ReturnHit;

    internal int ResponseAt(GridPosition position,double ms)
    {
        for(int i=Replies.Length-1;i>=0;i--)
            if(Replies[i].At==position && Replies[i].Result!=StrikeResult.Miss && ReplyAt(i)<=ms)return i;
        return -1;
    }

    private readonly (int At,UnitBase Target,int Lost)[] hits;
    private readonly (int Hero,int Enemy,int Bear) finalLife;

    internal (int Hero,int Enemy,int Bear) LifeAt(double ms)
    {
        var life=finalLife;
        if(Owner.Group)life.Enemy=Owner.FocusLife;
        foreach(var (at,target,lost) in hits)
        {
            if(ms>=at)continue;
            if(target==Owner.Enemy)life.Enemy+=lost;
            else if(target==Owner.Bear)life.Bear+=lost;
            else if(target is not EnemyBase)life.Hero+=lost;
        }
        return life;
    }

    internal double Recoil(UnitBase unit,double ms)
    {
        double recoil=0;
        foreach(var (at,target,lost) in hits)
            if(unit==target && lost>0)recoil=Math.Max(recoil,Arc((ms-at)/151));
        return recoil;
    }
    internal long Started=Stopwatch.GetTimestamp();
    internal double Age=>Stopwatch.GetElapsedTime(Started).TotalMilliseconds;
    internal double Duration { get; }

    internal static double Unit(double v)=>Math.Clamp(v,0,1);
    internal static double Smooth(double v){v=Unit(v);return v*v*(3-2*v);}
    internal static double Arc(double v)=>Math.Sin(Unit(v)*Math.PI);
    internal static int Frame(double t,double contact,double recovery=198) =>
        t<contact ? Math.Clamp((int)(4*Unit(t/contact)+.35),0,3)
        : Math.Min(8,4+(int)(4.6*Unit((t-contact)/recovery)));

    internal (HeroAct Act,int Frame) HeroPose(double t,int idleFrame=0)
    {
        int index=ResponseAt(Owner.Player,t);
        double hit=t-(index<0?ReturnHit:ReplyAt(index));
        if(index>=0)
        {
            var reply=Replies[index];
            if(reply.Result==StrikeResult.Hit && hit<176)return (HeroAct.Hurt,Frame(hit,49,127));
            if(reply.Counter>0 && hit is >=68 and <275)
                return (HeroAct.Slash,Frame(hit-68,CounterDelay-68,145));
        }
        if(Act==HeroAct.Walk)
            return Hero.Moves && t<Hero.End?(Act,Hero.Footfall(t)):(HeroAct.Rest,idleFrame);
        if(Act==HeroAct.Guard && index>=0 && hit<170)return (Act,Frame(Contact+hit,Contact));
        if(t<Contact+207)
        {
            // Projectile release is a pose, arrival is a later contact.
            double phase=t<Release?t:t<Contact?Release:t-Contact+Release;
            return (Act,Frame(phase,Release));
        }
        return (HeroAct.Rest,idleFrame);
    }
    internal static Point Cell(GridPosition p)=>new(p.X,p.Y);

    internal sealed class Track
    {
        private readonly Point[] path;
        internal readonly double Start,End;
        internal bool Moves=>path.Length>1;
        internal Point Last=>path[^1];

        internal Track(GridPosition from,IEnumerable<GridPosition> steps,int start,int travel,Track? previous,double age)
        {
            var cells=new List<Point>(6);
            // Preserve the tail of a path on rapid input. Going directly from
            // the interpolated position to the next click could cut a corner.
            if(previous!=null && previous.path.Length<12 && previous.Moves && age<previous.End && previous.Last==Cell(from))
            {
                double d=previous.Distance(age);
                cells.Add(previous.At(age));
                for(int i=1+(int)d;i<previous.path.Length;i++)cells.Add(previous.path[i]);
            }
            else cells.Add(Cell(from));
            int carry=cells.Count-1;
            foreach(var p in steps) if(cells[^1]!=Cell(p))cells.Add(Cell(p));
            path=cells.ToArray();
            Start=carry>0 ? 0:start;
            End=Moves ? (carry==path.Length-1?Math.Min(120,40*carry):start+travel) : 0;
        }

        private double Distance(double ms)
        {
            if(!Moves)return 0;
            double t=Unit((ms-Start)/(End-Start));
            return (t*.54+Smooth(t)*.46)*(path.Length-1);
        }
        internal Point At(double ms)
        {
            if(!Moves || ms>=End)return Last;
            double d=Distance(ms);
            int i=Math.Min((int)d,path.Length-2);
            return path[i]+(path[i+1]-path[i])*(d-i);
        }
        internal int Footfall(double ms)=>(int)(Distance(ms)*8)%8;
        internal int Crossed(GridPosition at)
        {
            int i=Array.IndexOf(path,Cell(at),1);
            if(i<1)return 0;
            double lo=Start,hi=End;
            for(int j=0;j<10;j++)
            {
                double mid=(lo+hi)*.5;
                if(Distance(mid)<i)lo=mid;else hi=mid;
            }
            return (int)Math.Round(hi);
        }
    }

    internal TurnMotion(CaveEncounter f,TurnOrigin origin,TurnMotion? previous)
    {
        Owner=f;
        Focus=f.ActedAgainst??f.Enemy;
        CompanionTarget=f.BearTarget;
        if(origin.Party is {} before)
        {
            for(int i=0;i<f.Foes.Count;i++)if(Focus==f.Foes[i])origin=origin with {Enemy=before[i]};
        }
        From=origin;
        Replies=f.Replies.ToArray();
        TechniqueReply=Array.FindIndex(Replies,r=>r.Technique.HasValue);
        Pulses=f.Pulses.ToArray();
        // An interrupted or lethal action has no answering blow to animate.
        SignatureReply=origin.Signature==0?-1:Array.FindIndex(Replies,r=>r.Source==f.Leader);
        if(previous?.Owner!=f)previous=null;
        double age=previous?.Age??0;
        Cue=f.Sound;
        Chime=f.Played;
        Caught=f.CaughtReply;
        var reaction=Replies.FirstOrDefault(r=>r.At==f.Player);
        Result=reaction.Source!=null ? reaction.Result : f.Result;
        Impact=reaction.Source!=null ? reaction.At : f.Impact;
        Counter=reaction.Source!=null ? reaction.Counter:f.CounterDealt;
        TrapFired=f.TrapFired;
        BearAttacks=f.BearStruck;
        Clearing=f.ClearedThisTurn;
        Act=Cue switch
        {
            "chime" or "heal"=>HeroAct.Spell, "sword"=>HeroAct.Slash,"guard"=>HeroAct.Guard,"bash"=>HeroAct.Bash,
            "bolt"=>HeroAct.Shoot,"hook"=>HeroAct.Pull,"spring-bolt"=>HeroAct.Spring,
            "thorn"=>HeroAct.Thorn,"rush"=>HeroAct.Rush,"bear-command"=>HeroAct.Rise,
            "bear-return"=>HeroAct.Call,_=>HeroAct.Walk
        };
        var heroPath=new List<GridPosition>();
        var enemyPath=new List<GridPosition>();
        var bearPath=new List<GridPosition>();
        foreach(var (unit,cell) in f.TrailThisTurn)
        {
            if(unit==Focus)enemyPath.Add(cell);
            else if(unit==f.Bear)bearPath.Add(cell);
            else if(unit is not EnemyBase)heroPath.Add(cell);
        }
        int walk=Cue=="stone"?Math.Min(f.Won?1600:354,heroPath.Count*102):0;
        int range=Math.Abs(origin.Enemy.X-origin.Hero.X)+Math.Abs(origin.Enemy.Y-origin.Hero.Y);
        Contact=Cue switch
        {
            "chime"=>204, "sword"=>106, "guard"=>136, "bash"=>119, "rush"=>139+Math.Max(0,bearPath.Count-1)*42,
            "bear-return" or "bear-command"=>140, "stone"=>Math.Max(70,walk),
            "hook" or "thorn" or "bolt" or "spring-bolt"=>Release+58+Math.Min(6,range)*14,_=>103
        };
        BearHit=Cue switch
        {
            "chime"=>Contact+101, "rush"=>Contact, "bear-command"=>215, "thorn"=>Contact+115, _=>Math.Max(145,walk+85)
        };
        Hero=new Track(origin.Hero,heroPath,Cue=="spring-bolt"?68:0,Cue=="spring-bolt"?207:Math.Max(1,walk),previous?.Hero,age);
        int enemyDelay=Chime!=null?Contact:Math.Max(walk,125);
        Enemy=new Track(origin.Enemy,enemyPath,
            Cue is "hook" or "bash"?Contact:enemyDelay,
            Cue=="hook"?142:Cue=="bash"?155:enemyPath.Count*122,previous?.PathOf(Focus),age);
        if(origin.Party is {} starts)
        {
            tracks=new(f.Foes.Count);
            for(int i=0;i<f.Foes.Count;i++)
            {
                var unit=f.Foes[i];
                tracks[unit]=unit==Focus ? Enemy : new Track(starts[i],
                    f.TrailThisTurn.Where(step=>step.Unit==unit).Select(step=>step.Cell),
                    enemyDelay,122,previous?.PathOf(unit),age);
            }
        }
        var bearStart=origin.Bear??(Cue=="bear-command"?f.SummonedAt:null)??f.State.Cub??f.Bear?.Position??origin.Hero;
        int bearDelay=Cue switch {"rush"=>10,"bear-command"=>74,_=>walk/2};
        Bear=new Track(bearStart,bearPath,bearDelay,Math.Max(1,BearHit-bearDelay),previous?.Bear,age);
        TrapAt=TrapFired ? Math.Max(1,Math.Max(Hero.Crossed(CaveEncounter.Trap),
            Math.Max(Enemy.Crossed(CaveEncounter.Trap),Bear.Crossed(CaveEncounter.Trap)))):0;
        if(TrapFired && tracks!=null)
            foreach(var track in tracks.Values)TrapAt=Math.Max(TrapAt,track.Crossed(CaveEncounter.Trap));
        ReturnHit=Cue=="guard"?Contact:Math.Max(Math.Max(183,TrapAt+50),BearAttacks?BearHit+74:Contact+68);
        // Keep only the irreversible part of the animation exclusive. The
        // recovery can blend into another order, including a walk to the gate.
        ReadyAt=Clearing?0:Math.Max(170,Math.Max(Contact,TrapAt)+38);
        if(Replies.Length>0)ReadyAt=Math.Max(ReadyAt,ReplyAt(Replies.Length-1)+45);
        if(SignatureReply>=0)ReadyAt=Math.Max(ReadyAt,ReplyAt(SignatureReply)+SignatureDuration);
        finalLife=(Math.Max(0,f.State.Hp),f.State.EnemyHp,Math.Max(0,(int)(f.Bear?.CurrentHp??0)));
        hits=new (int,UnitBase,int)[f.HitsThisTurn.Count];
        for(int i=0;i<hits.Length;i++)
        {
            var (target,source,lost,reply)=f.HitsThisTurn[i];
            int at=source switch
            {
                HitSource.Spike=>TrapAt, HitSource.Companion=>BearHit,
                HitSource.Response=>ReplyAt(reply), HitSource.Counter=>CounterAt(reply),
                HitSource.Siphon=>ReplyAt(reply)+110,
                HitSource.Afterglow=>ReplyAt(reply-1)+ReturnDelay,
                HitSource.Echo=>ReturnHit+60, _=>Contact
            };
            hits[i]=(at,target,lost);
            ReadyAt=Math.Max(ReadyAt,at+45);
            if(target is EnemyBase)KillAt=Math.Max(KillAt,at);
            else if(target!=f.Bear)LastHeroHit=Math.Max(LastHeroHit,at);
        }
        Duration=Math.Max(Math.Max(Hero.End,Enemy.End)+186,Math.Max(BearHit+278,Contact+265));
        if(tracks!=null)foreach(var track in tracks.Values)Duration=Math.Max(Duration,track.End+186);
        if(Result!=StrikeResult.None)Duration=Math.Max(Duration,ReplyAt(Math.Max(0,Replies.Length-1))+533);
        if(TrapAt>0)Duration=Math.Max(Duration,TrapAt+231);
        foreach(var pulse in Pulses)Duration=Math.Max(Duration,PulseAt(pulse)+374);
        if(Clearing)Duration=Math.Max(Duration,KillAt+345);
    }
}
