using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine;

// Items in the drop pool have profiles but no shop price or recipe. Their
// names and effects follow the same stable IDs as gear from the smith.
internal static class Treasury
{
    internal static readonly Blueprint[] Legends=[
        new("vigil","Клятва караула",Chronicle.WeaponSlot,4,13,[],[],Health:12,Unique:true),
        new("brand","Кровь горнила",Chronicle.WeaponSlot,4,16,[],[],Energy:12,Unique:true),
        new("abysmal","Песнь глубин",Chronicle.WeaponSlot,4,15,[],[],Health:9,Energy:8,Unique:true),
        new("watchfire","Десятый огонь",Chronicle.WeaponSlot,4,15,[],[],Health:14,Unique:true),
        new("moonbow","Лунная дуга",Chronicle.WeaponSlot,4,18,[],[],Health:18,Energy:10,Unique:true),
        new("redsky","Алое небо",Chronicle.WeaponSlot,4,21,[],[],Health:20,Energy:15,Unique:true),
        new("zenith","Зенит",Chronicle.WeaponSlot,4,25,[],[],Health:25,Energy:20,Unique:true)
    ];
    // Each family has a silhouette for six different finds. Common salvage
    // and boss trophies can be sold without sacrificing any quest resource.
    internal static readonly Commodity[] Loot=[
        new("Ключ казначея",0,6,"Стёртый ключ из караульной"),
        new("Кольцо караула",0,8,"На внутренней стороне видна клятва"),
        new("Латунный вексель",0,9,"Невыплаченное жалованье часового"),
        new("Перо вестового",0,10,"Медный наконечник сигнальной стрелы"),
        new("Красный вымпел",0,13,"Знак старшего дозорного"),
        new("Корона быка",0,28,"Трофей каменного стража"),
        new("Коралловый ключ",0,10,"Морская соль забилась в зубцы"),
        new("Обруч ныряльщика",0,12,"Внутри всё ещё держится воздух"),
        new("Свиток прилива",0,14,"На нём видны исчезнувшие острова"),
        new("Стеклянное перо",0,16,"С моря доносится гул"),
        new("Флаг флотилии",0,18,"Шёлк из гавани Лиора"),
        new("Венец горгоны",0,36,"Морские камни мерцают в темноте"),
        new("Огарок ключа",0,15,"Отпирал дверцу малого горна"),
        new("Кольцо кузни",0,16,"Тёплый ободок из чёрной стали"),
        new("Огненная грамота",0,18,"Пергамент, который не горит"),
        new("Перо жар-птицы",0,20,"За ним тянутся искры"),
        new("Стяг литейщиков",0,24,"Сажу с него не смыть"),
        new("Диадема пепла",0,44,"Трофей трёхглавого стража"),
        new("Ключ Звонаря",0,22,"Трофей Кристальной штольни"),
        new("Перстень Этта",0,24,"На ободке выгравировано имя Эйры"),
        new("Ноты без голоса",0,26,"Партия безмолвного хора"),
        new("Перо Лиары",0,34,"Ледяное стекло не тает в ладони"),
        new("Знамя Смотрителя",0,32,"Пережило падение моста"),
        new("Гребень Жерла",0,40,"Зубцы ещё дышат огнём"),
        new("Ключ небосвода",0,52,"Первая стража   ·   Этаж 25"),
        new("Пылающий обруч",0,60,"Пасть горнила   ·   Этаж 26"),
        new("Скрижаль часов",0,72,"Окаменевший час   ·   Этаж 27"),
        new("Золотое перо",0,84,"Шаг грома   ·   Этаж 28"),
        new("Ткань созвучия",0,96,"Три голоса   ·   Этаж 29"),
        new("Корона зенита",0,150,"Зенит   ·   Этаж 30 · Вершина башни")
    ];
    internal static int Index(string name)=>Array.FindIndex(Loot,g=>g.Name==name);
    internal static int Family(RoadDungeon site,int floor)=>site.Climate(floor) switch
    {
        BiomeType.SunkenTemple=>1,BiomeType.HallOfTartarus=>2,_=>0
    };
    internal static int Key(string id)=>id switch {"crypt"=>11,"kilnRoad"=>23,"tideVault"=>37,RoadDungeon.Spire=>53,
        "lockhouse"=>61,"reedmill"=>67,"kilnlock"=>73,"sunwheel"=>79,"salthouse"=>83,"pitchhouse"=>89,_=>71};
    internal const int LegendOdds=5;
    // The sign and gate share one table. Looking at the sign never rolls
    // or reveals a seed-specific drop from an ordinary vault.
    internal static (string Id,int Floor)? NextLegend(Chronicle hero,RoadDungeon site,int after)
    {
        if(site.Tower)return after switch
        {
            <10=>("watchfire",10),<20=>("moonbow",20),<25=>("redsky",25),<30=>("zenith",30),_=>null
        };
        int last=hero.RoomCount(site);
        if(after>=last)return null;
        return site.Id switch {"crypt"=>("vigil",last),"kilnRoad"=>("brand",last),"tideVault"=>("abysmal",last),_=>null};
    }
    internal static string? Legendary(Chronicle hero,RoadDungeon site,int floor)
    {
        if(NextLegend(hero,site,floor-1) is not {} prize || prize.Floor!=floor)return null;
        return site.Tower || hero.DrawLot(Key(site.Id)*113,LegendOdds)==0?prize.Id:null;
    }
    internal static string[] BossBundle(RoadDungeon site,int floor)
    {
        int root=Family(site,floor)*6;
        return site.Tower && floor>=25?
            [Loot[floor-1].Name,Loot[root+5].Name,Loot[root+4].Name,Loot[root+3].Name]:
            [Loot[root+5].Name,Loot[root+4].Name,Loot[root+2].Name];
    }
    internal static string[] MineBundle=>[Loot[18].Name,Loot[2].Name,Loot[3].Name,"Шелуха кварца"];
    internal static string[] KeeperBundle(SealRoom seal)=>seal switch
    {
        SealRoom.Stone=>[Loot[19].Name,Loot[0].Name,Loot[1].Name],
        SealRoom.Choir=>[Loot[20].Name,Loot[8].Name,"Осколок нимба"],
        SealRoom.Prism=>[Loot[21].Name,Loot[9].Name,Loot[11].Name,"Осколок нимба"],
        SealRoom.Foundry=>[Loot[22].Name,Loot[12].Name,"Тёплый шлак"],
        SealRoom.Ember=>[Loot[23].Name,Loot[13].Name,Loot[17].Name,"Тёплый шлак"],
        SealRoom.Ancient=>[Loot[5].Name,Loot[11].Name,Loot[17].Name],
        _=>[]
    };
}

internal sealed partial class CaveEncounter
{
    private bool Ascent=>Dungeon?.Tower==true;
    internal int ChestMoney=>Ascent?7+State.Floor:12;
    internal int GateMoney=>Ascent?10+State.Floor+(IsKeeper?12:0)+(State.Floor>=25?5*(State.Floor-24):0):IsKeeper?42:16;
    internal int GateXp=>Ascent?30+State.Floor*2+(IsKeeper?18:0):IsKeeper?75:32;
    internal int MaterialCount=>!Ascent?1:1+(State.Floor-1)/10;
    internal string ChestTrophy=>Treasury.Loot[Treasury.Family(Dungeon!,State.Floor)*6+
        hero.DrawLot(130*Treasury.Key(State.Site!)+State.Floor,5)].Name;
    internal string ChestSummary=>$"{Chamber!.Material}"+(MaterialCount>1?" ×"+MaterialCount:"")+"   ·   "+ChestTrophy+"   ·   "+Chronicle.Money(ChestMoney);
    internal string? Prize=>Dungeon is {} site?Treasury.Legendary(hero,site,State.Floor):null;
}

public sealed partial class Chronicle
{
    internal void Stow(IEnumerable<string> bundle)
    {
        foreach(string name in bundle)Add(name);
    }
    private void GivePrize(CaveEncounter f,RoadDungeon site)
    {
        // A newly lit window is the only source of this recovery. The gate
        // commit owns it, never crossing a corridor or calling the bear.
        if(site.Tower && Name=="Друид" && !Completed(site))
            BearHp=Math.Min(BearMax,BearHp+(BearMax+1)/2);
        if(f.IsKeeper)Stow(Treasury.BossBundle(site,f.State.Floor));
        if(f.Prize is {} key && Flags.Add("unique."+key))
        {
            var legend=NewGear(Outfitting.Find(key)!);
            legend.Quality=GearQuality.Legendary;
            Bag.Add(legend);
        }
    }
}
