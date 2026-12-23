using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine;

// Reuse the same footprints as the chime so that dodging and reflecting an
// attack agree. Axis follows the direction of aim, across cuts at right angles.
internal enum StrikeShape { Line, Across, Fan, Cross, Diagonal, Burst, LongCross }
internal enum StrikeTrait { Heavy, Volley, Siphon, Finisher, Pierce, Centre }

internal readonly record struct MobAttack(string Name,StrikeShape Shape,StrikeTrait Trait)
{
    internal static MobAttack For(EnemyType kind)=>kind switch
    {
        EnemyType.BoneHoplite=>new("Выпад копьём",StrikeShape.Line,StrikeTrait.Pierce),
        EnemyType.ChthonicArcher=>new("Веер стрел",StrikeShape.Fan,StrikeTrait.Volley),
        EnemyType.TartarusPriest=>new("Искупление",StrikeShape.Cross,StrikeTrait.Siphon),
        EnemyType.ShadowHound=>new("Бросок к горлу",StrikeShape.Line,StrikeTrait.Finisher),
        EnemyType.StoneColossus=>new("Обвал",StrikeShape.Burst,StrikeTrait.Heavy),
        EnemyType.BusinessCreep=>new("Подсечка",StrikeShape.Across,StrikeTrait.Centre),
        EnemyType.GorgonSnake=>new("Ядовитый укус",StrikeShape.Diagonal,StrikeTrait.Finisher),
        EnemyType.GraveWalker=>new("Рваный взмах",StrikeShape.Across,StrikeTrait.Centre),
        EnemyType.CursedKnight=>new("Клинок ночи",StrikeShape.Across,StrikeTrait.Siphon),
        EnemyType.OssuaryCaller=>new("Сбор душ",StrikeShape.Diagonal,StrikeTrait.Siphon),
        EnemyType.EmberImp=>new("Брызги искр",StrikeShape.Cross,StrikeTrait.Centre),
        EnemyType.IronReaver=>new("Размах секиры",StrikeShape.Across,StrikeTrait.Heavy),
        EnemyType.CinderMage=>new("Пламя горна",StrikeShape.LongCross,StrikeTrait.Centre),
        EnemyType.LavaGolem=>new("Извержение",StrikeShape.Burst,StrikeTrait.Heavy),
        EnemyType.FallenSentinel=>new("Копьё света",StrikeShape.Line,StrikeTrait.Pierce),
        EnemyType.HaloArcher=>new("Звездопад",StrikeShape.Cross,StrikeTrait.Volley),
        EnemyType.DuskSeraph=>new("Закат",StrikeShape.Burst,StrikeTrait.Siphon),
        EnemyType.MineWarden=>new("Раскол",StrikeShape.Line,StrikeTrait.Heavy),
        EnemyType.EchoWraith=>new("Голодное эхо",StrikeShape.Diagonal,StrikeTrait.Siphon),
        EnemyType.Highwayman=>new("Удар исподтишка",StrikeShape.Diagonal,StrikeTrait.Finisher),
        EnemyType.Poacher=>new("Дробящий залп",StrikeShape.Fan,StrikeTrait.Volley),
        _=>throw new ArgumentOutOfRangeException(nameof(kind))
    };

    internal static MobAttack For(Excursion trip)=>trip.Id==EncounterId.Festival
        ? For(trip.Kind) with {Name="Выпад посохом"}:For(trip.Kind);

    internal string Tip=>Trait switch
    {
        StrikeTrait.Heavy=>"Урон +50%. Затем пауза.",
        StrikeTrait.Volley=>"Весь залп ранит лишь раз.",
        StrikeTrait.Siphon=>"Лечится на половину урона.",
        StrikeTrait.Finisher=>"Полздоровья или меньше — урон ×1,5.",
        StrikeTrait.Pierce=>"Пробивает броню, но не щит.",
        _=>"Сильнее в центре. Уйди на край."
    };

    internal int Pattern(GridPosition from,GridPosition to,int normal)
    {
        bool alongX=Math.Abs(from.X-to.X)>=Math.Abs(from.Y-to.Y);
        int shape=Shape switch
        {
            StrikeShape.Line=>alongX?6:7,
            StrikeShape.Across=>alongX?2:1,
            StrikeShape.Fan=>alongX?7:6,
            StrikeShape.Cross=>3,
            StrikeShape.Diagonal=>4,
            StrikeShape.Burst=>5,
            _=>8
        };
        // A few hand-authored rooms (and tower variants) already use
        // one of these shapes for the opening strike.
        if(shape!=normal)return shape;
        return shape switch {6=>7,7=>6,1=>2,2=>1,3=>4,4=>3,_=>3};
    }
}

internal sealed partial class CaveEncounter
{
    // One bit per physical actor survives a reload, a missed attack, and
    // an archer's redraw. No change to already telegraphed legacy saves.
    private bool CanAlternate(EnemyBase foe)=>foe!=Leader ||
        !IsKeeper && Trial==null && (!State.BellCave || State.Practice);

    // Both the saved shape and the live telegraph derive from the same
    // direction. The tower bosses and scripted arenas have separate scores.
    private static int OpeningShape(CaveState state,GridPosition target)
    {
        bool horizontal=Math.Abs(target.X-state.Enemy.X)>Math.Abs(target.Y-state.Enemy.Y);
        return state.Trip switch
        {
            EncounterId.Festival or EncounterId.CopperThieves=>horizontal?2:1,
            EncounterId.Lookout or EncounterId.Windwatch or EncounterId.RuneThieves=>horizontal?6:7,
            _ when state.MineDepth>=2=>horizontal?2:1,
            _=>0
        };
    }

    internal static bool ValidTechnique(CaveState state)
    {
        int armed=state.Guards?.Count(g=>g is {Primed:true,Strike:not null})??0;
        if(state.Primed && state.Strike.HasValue)armed++;
        if(armed>1)return false;
        if(!state.Primed)return true;
        if(state.EnemyHp<=0 || state.Turn<=0 || state.BellCave && !state.Practice ||
            state.Strike==null && state.StrikePattern!=0 || state.MineDepth==3)return false;
        EnemyType kind;
        int basic=state.Strike is {} p?OpeningShape(state,p):0;
        if(state.Site!=null)
        {
            var dungeon=RoadDungeon.Find(state.Site);
            if(dungeon==null || state.Floor<1 || state.Floor>dungeon.Count(state.Difficulty))return false;
            var room=dungeon.FloorAt(state.Floor,state.Difficulty);
            if(room.Boss!=BossType.None)return false;
            kind=room.Kind;basic=room.Pattern;
        }
        else if(state.Seal!=SealRoom.None)return false;
        else if(state.Trip!=EncounterId.None)
        {
            var outing=Excursion.Events.FirstOrDefault(e=>e.Id==state.Trip);
            if(outing==null || outing.Boss)return false;
            kind=outing.Kind;
        }
        else
        {
            kind=state.MineDepth switch {1=>EnemyType.EchoWraith,2=>EnemyType.MineWarden,_=>EnemyType.GraveWalker};
        }
        return state.Strike is not {} centre ||
            state.StrikePattern==MobAttack.For(kind).Pattern(state.Enemy,centre,basic);
    }

    private bool Primed(EnemyBase foe)=>foe==Leader ? State.Primed:State.Guards![foes.IndexOf(foe)-1].Primed;
    internal MobAttack? Technique(EnemyBase foe)
    {
        if(!foe.IsAlive || !Primed(foe) || !Intent(foe).Strike.HasValue)return null;
        return foe==Leader && Trip!=null?MobAttack.For(Trip):MobAttack.For(foe.Kind);
    }

    internal EnemyBase? SpecialAttacker
    {
        get
        {
            foreach(var foe in foes)
                if(Technique(foe)!=null)return foe;
            return null;
        }
    }

    internal int IncomingDamage(EnemyBase foe,GridPosition at,int? startHealth=null)
    {
        int raw=(int)foe.EffectiveDamage;
        if(Technique(foe) is not {} attack)return raw;
        bool bear=Deployed && Bear!.Position==at;
        bool wounded=bear?(startHealth??(int)Bear!.CurrentHp)*2<=Bear!.EffectiveMaxHp:
            (startHealth??State.Hp)*2<=State.MaxHealth;
        return attack.Trait switch
        {
            StrikeTrait.Heavy=>raw+raw/2,
            StrikeTrait.Finisher when wounded=>raw+raw/2,
            StrikeTrait.Centre=>Intent(foe).Strike==at?raw+raw/3:(raw+1)/2,
            _=>raw
        };
    }

    private void PrepareTechniques()
    {
        // Start from the complete set of ordinary warnings. Widen them
        // one at a time, keeping at least one reachable escape without spikes.
        Dictionary<GridPosition,int>? reachable=null;
        // A squad gets one featured strike per beat. Rotate priority so
        // that two guards with the same cadence both get their turn.
        bool used=false;
        for(int j=0;j<foes.Count;j++)
        {
            int i=(j+State.Turn/2)%foes.Count;
            var foe=foes[i];
            var slot=i==0?null:State.Guards![i-1];
            if(foe.IsAlive && CanAlternate(foe) && (!used || !Intent(foe).Strike.HasValue))
            {
                if(!Primed(foe) || Intent(foe).Strike is not {} centre)continue;
                int pattern=MobAttack.For(foe.Kind).Pattern(foe.Position,centre,Intent(foe).Pattern);
                reachable??=Steps();
                bool escape=false;
                foreach(var cell in reachable.Keys)
                {
                    if(cell==Player || InPattern(cell,centre,foe,pattern) || MarkCount(cell,foe)>0)continue;
                    if(State.TrapArmed && AllySpikeDamage>0 && RouteTo(cell).Contains(Trap))continue;
                    escape=true;
                    break;
                }
                if(escape)
                {
                    used=true;
                    if(slot==null)State.StrikePattern=pattern;
                    else slot.Pattern=pattern;
                    continue;
                }
            }
            if(slot==null)State.Primed=false;
            else slot.Primed=false;
        }
    }

    private GridPosition[]? Footprint(EnemyBase foe,GridPosition centre,int pattern)
    {
        if(Technique(foe)==null)return null;
        var cells=new List<GridPosition>(9);
        for(int y=-2;y<=2;y++)
        for(int x=-2;x<=2;x++)
        {
            var cell=new GridPosition(centre.X+x,centre.Y+y);
            if(InPattern(cell,centre,foe,pattern))cells.Add(cell);
        }
        return cells.ToArray();
    }
}
