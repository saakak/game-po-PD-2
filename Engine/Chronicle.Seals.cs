using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine;

// Stable values in v1 snapshots. None also covers saves from before the seals.
public enum SealRoom { None=0, Stone=1, Choir=2, Prism=3, Foundry=4, Ember=5, Ancient=6 }

internal sealed record SealArena(string Title, string Guardian, string Hint, BiomeType Biome,
    int Plan, bool Mirror, int Life, int Force, int Reach, int Energy, int Coins, int Xp,
    string Token, string Sound)
{
    internal static SealArena For(SealRoom room) => room switch
    {
        SealRoom.Stone => Stone,
        SealRoom.Choir => Choir,
        SealRoom.Prism => Prism,
        SealRoom.Foundry => Foundry,
        SealRoom.Ember => Ember,
        SealRoom.Ancient => Ancient,
        _=>throw new ArgumentOutOfRangeException(nameof(room))
    };

    private static readonly SealArena Stone=new("Каменный караул","Этт, первый дозорный",
        "Удар по ряду. На половине сил копья отмечают весь крест.",BiomeType.ForgottenCatacombs,
        3,false,212,16,2,25,48,105,"seal.stone","AbyssMinotaur");
    private static readonly SealArena Choir=new("Рай · Галерея ветра","Певчая Иль",
        "Стрела оставляет на полу длинный след. Уходи в сторону.",BiomeType.SunkenTemple,
        2,false,168,14,4,35,32,85,"choir.free","HaloArcher");
    private static readonly SealArena Prism=new("Рай · Сад призм","Лиара, хранительница имён",
        "Свет расходится по диагонали. После смены фазы он бьёт и по соседним клеткам.",BiomeType.SunkenTemple,
        0,false,256,17,3,0,66,135,"seal.light","GorgonEuryale");
    private static readonly SealArena Foundry=new("Ад · Литейная","Смотритель углей",
        "Отметка охватывает центр и клетки слева и справа. За колоннами укрытие.",BiomeType.HallOfTartarus,
        1,true,185,16,2,35,35,85,"foundry.free","IronReaver");
    private static readonly SealArena Ember=new("Ад · Жерло","Горн, три пасти",
        "После первого рёва пламя расходится крестом. На половине сил оно охватывает квадрат.",BiomeType.HallOfTartarus,
        3,true,273,19,2,0,72,145,"seal.fire","Cerberus");
    private static readonly SealArena Ancient=new("Зал Древнего","Древний",
        "Повторяет голоса хранителей. Каждый замах даёт один ход на ответ. Смотри на красные клетки.",BiomeType.ForgottenCatacombs,
        0,true,355,21,3,45,95,205,"ancient.free","ChronosTimeWeaver");
}

public sealed partial class Chronicle
{
    internal const string Sanctuary="Святилище";
    internal bool SeekingSeals => Has("bell.restored") && !Ended;
    internal bool Ended => Has("heart.still") || Has("heart.beats");
    internal bool Beating => Has("heart.beats");
    internal bool HasWon(SealRoom room) => room!=SealRoom.None && Has(SealArena.For(room).Token);
    internal int Seals => (Has("seal.stone")?1:0)+(Has("seal.light")?1:0)+(Has("seal.fire")?1:0);
    internal string MissingSeals => string.Join(", ",new[]{("seal.stone","камень из Пещеры звона"),
        ("seal.light","свет из Рая"),("seal.fire","огонь из Ада")}.Where(k=>!Has(k.Item1)).Select(k=>k.Item2));
    internal bool RestoreBell() => Battle==null && Has("nera.spoke") && Has("mine.paid") &&
        Has("bell.fragment") && Has("rescue.paid") && Flags.Add("bell.restored");
    internal bool OpenSky() => Battle==null && SeekingSeals && Rank>=2 && Flags.Add("stair.open");
    internal bool MendLift() => Battle==null && SeekingSeals && Has("seal.stone") && Flags.Add("lift.open");
    private static string TrialState(bool sky)=>sky?"dial.glass":"dial.valves";
    internal GateTrial ResumeTrial(bool sky)
    {
        var gate=new GateTrial(sky?BiomeType.SunkenTemple:BiomeType.HallOfTartarus);
        int packed=Get(TrialState(sky))-1;
        if(packed<0 || packed>=(1<<(2*gate.Count)))return gate;
        for(int i=0;i<gate.Count;i++)
            if(((packed>>(2*i))&3)>(sky?2:1))return gate;
        var states=Enumerable.Range(0,gate.Count).Select(i=>(packed>>(2*i))&3).ToArray();
        if(sky?states.AsSpan().SequenceEqual(GateTrial.Frieze):states.All(n=>n==0))return gate;
        gate.Resume(states,false);
        return gate;
    }
    internal void RememberTrial(GateTrial gate)
    {
        if(gate.Solved || Has(gate.IsSky?"glass.open":"valves.open"))return;
        int packed=0;
        for(int i=0;i<gate.Count;i++)packed|=gate.Glyph(i)<<(2*i);
        Values[TrialState(gate.IsSky)]=packed+1;
    }
    internal bool Unlatch(GateTrial mechanism,bool help)
    {
        bool sky=mechanism.IsSky;
        if(Battle!=null || !SeekingSeals || Region!=(sky ? SealMap.Sky:SealMap.Forge) ||
           !Has(sky ? "choir.free":"foundry.free") || !help && !mechanism.Solved ||
           !Flags.Add(sky ? "glass.open":"valves.open")) return false;
        Values.Remove(TrialState(sky));
        if(!help) Coins+=GateTrial.Reward;
        return true;
    }
    internal bool SetCircle() => Battle==null && Region==Sanctuary && SeekingSeals && Seals==3 && Flags.Add("circle.ready");
    internal bool DecideHeart(bool keep)
    {
        if(Battle!=null || Region!=Sanctuary || Ended || !Has("ancient.free") || !Has("circle.ready")) return false;
        Flags.Add(keep ? "heart.beats" : "heart.still");
        Reputation+=5;
        Gain(140);
        return true;
    }

    internal int JourneyPrice(SealRoom room) => Has("pass."+room) ? 0 : ExpeditionCost(SealArena.For(room).Energy);
    internal bool Tired => Has("spent") || Name=="Друид" && BearHp<=0;
    internal bool MayEnter(SealRoom room)
    {
        if(room==SealRoom.None || Battle!=null || !SeekingSeals || HasWon(room) || Tired ||
           Energy<JourneyPrice(room)) return false;
        return room switch
        {
            SealRoom.Stone=>Region=="Долина" && Has("cave"),
            SealRoom.Choir=>Region==SealMap.Sky && Rank>=2 && Has("stair.open"),
            SealRoom.Prism=>Region==SealMap.Sky && Rank>=2 && Has("stair.open") && Has("choir.free") && Has("glass.open"),
            SealRoom.Foundry=>Region==SealMap.Forge && Has("lift.open"),
            SealRoom.Ember=>Region==SealMap.Forge && Has("lift.open") && Has("foundry.free") && Has("valves.open"),
            SealRoom.Ancient=>Region==Sanctuary && Seals==3 && Has("circle.ready"),
            _=>false
        };
    }

    internal CaveEncounter? CrossThreshold(SealRoom room)
    {
        if(!MayEnter(room)) return null;
        int cost=JourneyPrice(room);
        var encounter=new CaveEncounter(this,seal:room);
        Flags.Add("pass."+room);
        Energy-=cost;
        return encounter;
    }

    // Only the hero standing at the opened gate can take the seal. A save
    // between victory and departure still has the defeated foe in the room.
    internal bool LeaveWithSeal(CaveEncounter encounter)
    {
        var room=encounter.State.Seal;
        if(!ReferenceEquals(Battle,encounter.State) || room==SealRoom.None || !encounter.CanExit ||
           Battle.Hp<=0 || !Battle.AllDefeated || !Has("pass."+room) || !SeekingSeals) return false;
        var arena=SealArena.For(room);
        if(!Flags.Add(arena.Token)) return false;
        if(room is SealRoom.Prism or SealRoom.Ember) Flags.Add("spent");
        WearOut();
        Stow(Treasury.KeeperBundle(room));
        Coins+=arena.Coins;
        Gain(arena.Xp);
        if(Name=="Друид" && room is SealRoom.Stone or SealRoom.Prism or SealRoom.Ember) BearGrowth++;
        return true;
    }
}
