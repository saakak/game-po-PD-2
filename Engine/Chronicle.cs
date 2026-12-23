using System.IO;
using System.Text.Json;

namespace LabyrinthOfAncients.Engine;

public sealed partial class Chronicle
{
    [System.Text.Json.Serialization.JsonRequired]
    public int Version { get; set; } = 1;
    [System.Text.Json.Serialization.JsonRequired]
    public string Name { get; set; } = "Мечник";
    public string Region { get; set; } = "Дом";
    public double X { get; set; } = 9;
    public double Y { get; set; } = 7;
    public int Minutes { get; set; } = 480;
    public int Coins { get; set; } = 120;
    public int Reputation { get; set; }
    public int Rank { get; set; }
    public int Energy { get; set; } = 100;
    public int Experience { get; set; }
    public int Cap { get; set; } = 40;
    public int Points { get; set; }
    public int CraftPoints { get; set; } = 2;
    public string Trade { get; set; } = "Нет";
    public Guid BearId { get; set; } = Guid.NewGuid();
    public Dictionary<string,int> Values { get; set; } = new();
    public HashSet<string> Flags { get; set; } = new() { "road.survey" };
    public List<Gear> Bag { get; set; } = new();
    public Gear? Service { get; set; }
    public int Training { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public int TrainingStage => Name != "Мечник" ? 0 : Training switch { >=100=>4, >=50=>3, >=20=>2, >=10=>1, _=>0 };
    public int BearGrowth { get; set; }
    public int BearHp { get; set; } = 36;
    public int MaxEnergy => 100 + 10*Get("Выносливость") + EquippedStats.Energy;
    public int HoursOpen => Hour is >= 8 and < 18 ? 1 : 0;
    internal static readonly string[] FieldSkills=["Фильтрация","Перегонка","Раскрой","Подгонка"];
    private static readonly string[] TradeSkills=["Техника","Точность","Начертание","Огранка",..Artisan.Talents.Select(t=>t.Key),..FieldSkills];
    public int Investment => CraftPoints + TradeSkills.Sum(Get);
    public bool CanRide(int place) => place < 150 || Rank >= 2;
    public void Retrain(string trade)
    {
        CraftPoints = Investment / 2;
        foreach(var skill in TradeSkills) Values[skill]=0;
        Trade = trade;
    }
    public void Rest()
    {
        Elapse(Day*1440+480-Minutes);
        Energy=MaxEnergy;
        Wounds=0;
        DressingSpent=false;
        BearHp=BearMax;
        Flags.Remove("spent");
    }
    public int Level => Math.Min(Cap, 1 + Experience / 80);
    public string Badge => new[] { "F", "E", "D", "C", "B", "A" }[Rank];
    public int Day => Minutes / 1440 + 1;
    public int Hour => Minutes / 60 % 24;
    public int Get(string id) => Values.GetValueOrDefault(id);
    public bool Has(string id) => Flags.Contains(id);
    public void Add(string id, int n = 1)
    {
        if(id==Starleaf && n<0 && Get(DriedStock)>0)
            Values[DriedStock]=Math.Max(0,Get(DriedStock)+n);
        Values[id]=Get(id)+n;
    }
    public void Gain(int xp)
    {
        int before = Level;
        Experience += xp;
        Points += Level - before;
    }
    public static (int Gold,int Silver,int Copper) Split(int n)=>(n/300,n/30%10,n%30);
    public static string Money(int n)
    {
        var (gold,silver,copper)=Split(n);
        var parts = new List<string>(3);
        if (gold > 0) parts.Add($"{gold} з.");
        if (silver > 0) parts.Add($"{silver} с.");
        if (copper > 0 || parts.Count == 0) parts.Add($"{copper} м.");
        return string.Join("  ", parts);
    }
    public static Chronicle Load(string path)
    {
        var state = JsonSerializer.Deserialize<Chronicle>(File.ReadAllText(path));
        if (state?.Version != 1 || state.Rank is < 0 or > 5 || state.Cap is < 30 or > 50)
            throw new InvalidDataException("Сохранение другой версии");
        // Old equipment receives a persistent id from its property initializer.
        // Two items of the same type may have different runes and owners.
        if(state.Values==null || state.Bag==null || state.Flags==null || state.Residents==null ||
           state.Contracts==null || state.Tracking==null || state.Residents.Values.Any(r=>r==null))
            throw new InvalidDataException("Не удалось восстановить данные мира");
        if(!state.Knows(state.Voice) || !Enum.IsDefined(state.Difficulty) || state.WorldSeed<=0 || state.Battle!=null && state.Difficulty!=state.Battle.Difficulty ||
           !double.IsFinite(state.WalkRemainder) || state.WalkRemainder<0 || state.WalkRemainder>=WalkPerMinute ||
           state.Wounds is <0 or >10000 || state.Get(DriedStock)<0 || state.FreshLeaves<0 ||
           state.Training is <0 or >100 || state.Get("bag.sessions") is <0 or >BagLimit ||
           state.Name is not ("Мечник" or "Друид" or "Крюкарь") || state.Region is not ("Дом" or "Долина" or Tideway.Isle or Passage.Map) && !SealMap.IsInner(state.Region) ||
           !double.IsFinite(state.X) || !double.IsFinite(state.Y) ||
           state.Bag.Any(item=>item==null || !item.ValidQuality ||
               item.Lining is <0 or >3 || item.Lining>0 && item.Slot!=CoatSlot) ||
           Artisan.Talents.Any(t=>state.Get(t.Key) is <0 or >3) ||
           FieldSkills.Any(skill=>state.Get(skill) is <0 or >2) ||
           BenchRecipes.Any(p=>state.Get(p.Product)<0 || p.Unique && state.Get(p.Product)>1) ||
           state.Values.Any(pair=>state.StudyBranch(pair.Key) && (pair.Value<0 || pair.Value>MaxRank(pair.Key))) ||
           state.Bag.Select(item=>item.Id).Distinct().Count()!=state.Bag.Count ||
           state.Bag.Where(item=>item.Worn).GroupBy(g=>g.Slot).Any(group=>group.Count()>1) ||
           state.Bag.Any(item=>item.Blueprint!=null && Outfitting.Profile(item)?.Slot!=item.Slot) ||
           state.Service!=null && (!state.Service.ValidQuality || state.Bag.Any(item=>item.Id==state.Service.Id)) ||
           RoadDungeon.KnownRoutes.Any(site=>state.DepthOf(site)<0 || state.DepthOf(site)>state.RoomCount(site) ||
               !Byways.Active(state,site.Id) && (state.Surveyed(site) || state.Has("pass."+site.Id))) ||
           (state.Region==Passage.Map)!=state.InPassage || state.Hall!=null && !state.Hall.Valid(state) ||
           state.Battle?.MineDepth is <0 or >3 || state.Battle is {} fight &&
               (!Legend.ValidMemory(state,fight) || fight.ChimePattern is <0 or >CaveEncounter.LastPattern || fight.ChimeSpent && fight.ChimePattern.HasValue ||
                (fight.ChimeSpent || fight.ChimePattern.HasValue) && (fight.Turn<1 || !state.Has("awake")) ||
                fight.Recovering && (fight.Site!=RoadDungeon.Spire || (fight.Floor<25 && fight.Floor is not (10 or 20)) || fight.EnemyHp<=0 || fight.Strike!=null) ||
                fight.TowerWindups<0 || fight.TowerWindups>fight.Turn ||
                fight.Echo is {} echo && (!fight.TowerDuel || fight.Difficulty==JourneyDifficulty.Easy ||
                    !ValidCell(echo.At) || echo.Pattern is <1 or >CaveEncounter.LastPattern || fight.EnemyHp<=0 ||
                    fight.TowerWindups<(fight.Strike==null?1:2)) ||
                !fight.TowerDuel && (fight.TowerWindups>0 || fight.HookBraced || fight.QuickFollow) ||
                fight.HookBraced && (state.Name!="Крюкарь" || fight.Turn==0) ||
                fight.GuardSpent && (fight.BellCave || fight.Trip==EncounterId.Challenge || state.Name!="Мечник" ||
                    fight.Turn<=0 || fight.AllDefeated) ||
                fight.OpenAfterGuard && (!fight.BellCave || state.Name!="Мечник" || fight.Turn<=0 ||
                    fight.EnemyHp<=0 || fight.Strike!=fight.Player) ||
                fight.QuickFollow && (fight.Difficulty!=JourneyDifficulty.Hard || fight.Strike==null || fight.TowerWindups%2!=1) ||
            !state.ValidDungeon(fight) || !CaveEncounter.ValidSignatures(state,fight) || !CaveEncounter.ValidTechnique(fight) ||
                !CaveEncounter.CheckSavedGroup(fight,state.Level) || !Enum.IsDefined(fight.Seal) || !Enum.IsDefined(fight.Trip) || fight.StrikePattern is <0 or >CaveEncounter.LastPattern ||
                !Enum.IsDefined(fight.Read) || fight.Read!=TrialRead.None && fight.Trip!=EncounterId.Challenge ||
                fight.Trip!=EncounterId.None && (fight.MineDepth!=0 || fight.Seal!=SealRoom.None || fight.Practice ||
                    state.Region!="Долина" || state.Get("ticket."+fight.Trip)!=state.Day || state.Get("victory."+fight.Trip)==state.Day) ||
                fight.Seal!=SealRoom.None && (fight.MineDepth!=0 || !state.Has("pass."+fight.Seal)) ||
                !ValidCell(fight.Player) || !ValidCell(fight.Enemy) ||
                fight.Cub is {} cub && !ValidCell(cub) || fight.Strike is {} hit && !ValidCell(hit)))
            throw new InvalidDataException("Не удалось восстановить историю героя");
        static bool ValidCell(Models.GridPosition p) => p.X is >=0 and <12 && p.Y is >=0 and <12;
        if(state.Contracts.Any(s=>s.Value==null ||
            !Notice.All.Any(n=>n.Key==s.Key) || !Enum.IsDefined(s.Value.State) || s.Value.Deadline<0 ||
            s.Value.Stage is <0 or >4 || s.Value.Wins<0 || s.Value.Failures<0))
            throw new InvalidDataException("Не удалось восстановить доску заданий");
        if(!state.FollowingLetter && !state.OnJob(state.Tracking))state.Tracking="";
        state.RestoreRoads();
        state.SettleDeadlines();
        return state;
    }
    private static readonly JsonSerializerOptions SaveOptions=new() { IgnoreReadOnlyProperties=true };
    internal string Snapshot() => JsonSerializer.Serialize(this,SaveOptions);
    public void Save(string path) => WriteSnapshot(path,Snapshot());

    internal static void WriteSnapshot(string path,string snapshot,string? backup=null)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string tmp=path+"."+Guid.NewGuid()+".tmp";
        try
        {
            File.WriteAllText(tmp,snapshot);
            // Readers and sync clients can hold a short-lived Windows file lock.
            // Keep the previous save intact until the atomic rename succeeds.
            for(int attempt=0;;attempt++)
            {
                try
                {
                    if(backup==null) File.Move(tmp,path,true);
                    else File.Replace(tmp,path,backup);
                    return;
                }
                catch(IOException) when(attempt<2) { System.Threading.Thread.Sleep(5); }
                catch(UnauthorizedAccessException) when(attempt<2) { System.Threading.Thread.Sleep(5); }
            }
        }
        finally { if(File.Exists(tmp)) File.Delete(tmp); }
    }
}

public sealed class Gear
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Slot { get; set; } = "";
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? Blueprint { get; set; }
    // Before grades existed all personal equipment accepted runes. Retain
    // those rights on legacy items, including an item already at the shop.
    public GearQuality Quality {get;set;}=GearQuality.Epic;
    internal string Grade=>Quality switch
    {
        GearQuality.Rare=>"Редкий",GearQuality.Epic=>"Эпический",GearQuality.Legendary=>"Легендарный",_=>"Обычный"
    };
    internal bool AllowsHeat=>Quality>=GearQuality.Rare;
    internal bool AllowsRune=>Quality>=GearQuality.Epic;
    internal bool ValidQuality=>Id!=Guid.Empty && Durability is >=0 and <=12 && Rune>=0 && Enum.IsDefined(Quality) && (AllowsRune || Rune==0) && (AllowsHeat || Lining==0) &&
        (Quality==GearQuality.Legendary)==(Outfitting.Profile(this)?.Tier==4);
    public int Power { get; set; }
    public int Durability { get; set; } = 12;
    public int Rune { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int Lining { get; set; }
    public bool Worn { get; set; }
    public int Bonus => Durability > 0 ? Power+Rune : 0;
    public string Label => $"{Name}  +{Power}   •   Руна {Rune}   •   Прочность {Durability}/12";
}

public record Landmark(string Region, int X, int Y, string Id, string Title, string Art = "sign")
{
    internal bool OnRoad=>Art is "road" or "road.fight" or "river";
}

// Centre column and front row of the foundation. Roof overhang is decorative.
internal readonly record struct Building(int X,int Front,int Width,int Depth)
{
    internal bool Contains(int x,int y) => Math.Abs(x-X)<=Width/2 && y<=Front && y>Front-Depth;
}

public sealed class Province
{
    internal static readonly Building[] Buildings=(
        from x in new[]{36,44,52,92,100,108,156,164,172,180}
        from front in new[]{20,34}
        select new Building(x,front,5,5)).ToArray();
    public const int Span = 12;
    internal const int NorthEdge=5, SouthEdge=45;
    private readonly Dictionary<(string,int,int), (char[,] Tiles, LinkedListNode<(string,int,int)> Node)> chunks = new();
    private readonly LinkedList<(string,int,int)> recent = new();
    public int Loaded => chunks.Count;
    public int Misses { get; private set; }

    public char Tile(string region, int x, int y)
    {
        if (x < 0 || y < 0) return '#';
        var key = (region,x/Span,y/Span);
        if (!chunks.TryGetValue(key, out var chunk))
        {
            var cells = new char[Span,Span];
            for (int i=0;i<Span;i++)
            for (int j=0;j<Span;j++)
                cells[i,j] = Terrain(region,key.Item2*Span+i,key.Item3*Span+j);
            chunk=(cells,recent.AddLast(key));
            chunks[key] = chunk;
            Misses++;
            if (chunks.Count > 42)
            {
                chunks.Remove(recent.First!.Value);
                recent.RemoveFirst();
            }
        }
        else if(recent.Last!=chunk.Node)
        {
            recent.Remove(chunk.Node);
            recent.AddLast(chunk.Node);
        }
        return chunk.Tiles[x%Span,y%Span];
    }

    public void Warm(Chronicle s)
    {
        for (int i=-2;i<=2;i++)
        for (int j=-2;j<=2;j++)
            Tile(s.Region,WorldNavigation.Cell(s.StreetX(s.GroundX(s.X)+i*Span)),
                WorldNavigation.Cell(s.Y)+j*Span);
    }

    internal static char Terrain(string region, int x, int y)
    {
        if (region==Passage.Map)return Passage.Terrain(x,y);
        if (region == "Дом")
            return x is >= 2 and <= 16 && y is >= 3 and <= 11 ? 'h' : '#';
        if (region==Tideway.Isle) return Tideway.Terrain(x,y);
        if (SealMap.IsInner(region)) return SealMap.Terrain(region,x,y);
        if (region != "Долина")
            return x is >= 2 and <= 36 && y is >= 3 and <= 19 ?
                (y is >= 10 and <= 12 ? '=' : '.') : '~';
        if (Highway.At(x) is {} roadSection)return roadSection.Tile(x,y);
        if (x is >=5 and <68 && y is >=2 and <16)
        {
            if(NorthBank.Dock(x,y))return 'b';
            if(y<NorthBank.FirstGrass(x))return '~';
            if(x<55)
            {
                if(NorthBank.Trees.Contains((x,y)))return 't';
                if(NorthBank.Solid(x,y))return '#';
                return NorthBank.Lane(x,y)<=0?'=':'p';
            }
        }
        if ((y<=9 || y>=40 || x>=185) && ValleyCoast.Sea(x,y))return '~';
        if ((y<=12 || y>=36) && WatchLight.Tile(x,y,out var outskirts))return outskirts;
        if (VelisQuarter.Contains(x,y)) return VelisQuarter.TileAt(x,y);
        if (Byways.TryTile(x,y,out var road))return road;
        if (x is < 2 or > 192 || y is < NorthEdge or > SouthEdge) return '~';
        if (EastWatch.Fence(x,y)) return '#';
        if (Math.Abs(x-EastWatch.Column)==1 && y is >=27 and <=30)return y==28?'t':'.';
        if (Chronicle.Adit.Contains(x,y)) return '#';
        if (RoadDungeon.At(region,x,y) is {} site)
            return site.Solid(x,y)?'#':x==site.Door.X && y>=site.Door.Y?'=':'.';
        if (x is >55 and <150 && Notice.IsSite(x,y))return '=';
        if (Excursion.IsClearing(x,y))return '.';
        if (x is 67 or 73 && y is 19 or 21 or 22)return '.';
        if (x is >55 and <150 && y is 20 or 24 or 27 && Trail.Approach(x,y))return '=';
        if (Tideway.IsDock(x,y)) return 'b';
        if (x is >=86 and <=115 && y>=42) return '~';
        if (y==39 && (x is >=110 and <=112 or 90))return '#';
        if (x is >= 68 and <= 72 or >= 131 and <= 136)
            return y is >= 24 and <= 26 or 14 or 36 ? 'b' : '~';
        if (x is 130 or 137 && y is 23 or 27) return '#';
        if (x is >= Market.West and <= Market.East)
        {
            if (Market.Counter(x,y)) return '#';
            if (Market.Orchards.Contains((x,y))) return 't';
        }
        if (x is 149 or 151 && y is >= 23 and <= 27) return '=';
        if (x is >= 152 and <= 186 && (x,y) is
            (152,21) or (154,28) or (158,28) or (160,19) or (160,30) or (162,29) or
            (166,21) or (170,21) or (174,29) or (176,31) or (176,18) or (181,28) or
            (184,20) or (186,28) or (158,12) or (162,12) or (170,13) or (178,12) or
            (156,38) or (175,38) or (184,39)) return 't';
        if (x is 8 or 24 or 40 or 64 or 80 or 96 or 112 or 128 or 144 or 160 or 176 or 188
            || y is >= 24 and <= 26 or 14 or 36) return '=';
        if (x == 150) return '#';
        if (x is < 55 or >= 86 and <= 115 or >= 152 and <= 186)
        {
            foreach(var building in Buildings) if (building.Contains(x,y)) return '#';
            return 'p';
        }
        return (x*37+y*97+x*y)%17 < 3 ? 't' : '.';
    }
}
