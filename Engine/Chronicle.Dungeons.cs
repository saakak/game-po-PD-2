using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine;

// Routes share the old hall layouts, roster and objects. The player's party,
// combat decisions, travel position and rewards belong to the campaign.
internal sealed record DungeonFloor(string Name, EnemyType Kind,int Hp,int Damage,int Reach,
    int Plan,bool Mirror,int Pattern,string Material,string Hint,BossType Boss=BossType.None)
{
    internal EnemyBase Opponent()
    {
        EnemyBase enemy=Boss switch
        {
            BossType.AbyssMinotaur=>new AbyssMinotaurBoss(0),
            BossType.Cerberus=>new CerberusBoss(0),
            BossType.ChronosTimeWeaver=>new ChronosBoss(0),
            BossType.GorgonEuryale=>new GorgonEuryaleBoss(0),
            _=>EnemyFactory.CreateMob(Kind,0)
        };
        enemy.BaseStats.MaxHp=Hp;
        enemy.BaseStats.Damage=Damage;
        enemy.BaseStats.AttackRange=Reach;
        enemy.CurrentHp=Hp;
        return enemy;
    }
}

internal sealed partial record RoadDungeon(Landmark Door,BiomeType Biome,SealRoom Stone,int Level,int Cost,
    string Road,string Warning,string Relic,string Note,DungeonFloor[] Rooms)
{
    internal string Id=>Door.Id;
    internal string Name=>Door.Title;
    internal static readonly RoadDungeon[] All=[
        new(new("Долина",79,22,"crypt","Склеп дозора"),BiomeType.ForgottenCatacombs,SealRoom.Stone,3,20,
            "Медный тракт · за мостом, до Тарвы","Щит, стрелы и таран. Возьми клинок или лёгкую броню.","bell",
            "На медной ленте вырезано имя Орена. Дозорные спускались на звук колокола ещё до первого приказа об эвакуации.",
            [
                new("Караульная",EnemyType.BoneHoplite,72,8,1,1,false,0,"Медный лом","Дождись замаха копья и отойди с красной клетки."),
                new("Бойницы",EnemyType.ChthonicArcher,84,10,3,2,true,2,"Железо","Лучник простреливает полосу. Укройся за колонной."),
                new("Медный рог",EnemyType.StoneColossus,139,14,2,0,false,6,"Кожа","Таран бьёт по линии. Когда у стража останется половина сил, отходи от креста.",BossType.AbyssMinotaur)
            ]),
        new(new("Долина",124,22,"kilnRoad","Угольные своды"),BiomeType.HallOfTartarus,SealRoom.Foundry,6,26,
            "Дорога рун · между Тарвой и рунным мостом","Раскалённый камень и огненные вспышки. Пригодится кольчуга.","claw",
            "В шве остывшего тигля застряла печать мастера. Здесь отливали второй язык колокола. Он должен был отвечать первому.",
            [
                new("Зольная яма",EnemyType.EmberImp,104,11,2,3,true,1,"Уголь","Уходи поперёк горящей полосы. Шипы ранят и врага."),
                new("Красный горн",EnemyType.CinderMage,119,14,3,1,false,4,"Кварц","Смотри на диагонали. У основания колонн огонь не достанет."),
                new("Тройной след",EnemyType.LavaGolem,187,17,2,2,false,3,"Янтарь","Сначала удар накроет крест, а потом весь квадрат вокруг цели.",BossType.Cerberus)
            ]),
        new(new(Tideway.Isle,27,9,"tideVault","Храм отлива"),BiomeType.SunkenTemple,SealRoom.Prism,8,28,
            "Лиор · остров к востоку от мерного столба","Ядовитые укусы и каменный взгляд. Возьми оружие с руной.","coil",
            "На мокром камне осталась запись с маяка. Моряки услышали ответный звон за морем, когда в Велисе уже молчали все колокола.",
            [
                new("Мокрые плиты",EnemyType.GorgonSnake,114,12,1,2,true,3,"Парусная нить","Яд расходится крестом. Выбери безопасную клетку до атаки."),
                new("Хор прилива",EnemyType.HaloArcher,139,14,3,0,false,7,"Лунная соль","Стрела прошивает весь ряд. Соседняя колонна может прикрыть отход."),
                new("Глаз глубин",EnemyType.FallenSentinel,207,18,3,3,false,4,"Перламутр","Статуи смотрят по диагонали. После смены фазы уйди с обеих осей.",BossType.GorgonEuryale)
            ])
    ];
    internal static RoadDungeon? Find(string? id)=>id switch
    {
        "crypt"=>All[0],"kilnRoad"=>All[1],"tideVault"=>All[2],Spire=>HighTower,_=>Byways.Find(id)
    };

    // The same anchor defines the clearing, solid step, road spur and point of interaction.
    internal static RoadDungeon? At(string region,double x,double y)
    {
        if(region=="Долина" && Math.Abs(HighTower.Door.X-x)<=2 && Math.Abs(HighTower.Door.Y-y)<=2)return HighTower;
        foreach(var site in All)
        {
            var door=site.Door;
            if(Math.Abs(door.X-x)<=2 && Math.Abs(door.Y-y)<=2 && door.Region==region)return site;
        }
        return null;
    }
    internal bool Solid(int x,int y)=>y==Door.Y-1 && Math.Abs(x-Door.X)<=1;
}

public sealed partial class Chronicle
{
    internal int DepthOf(RoadDungeon site)=>Get("floor."+site.Id);
    internal bool Surveyed(RoadDungeon site)=>Has("map."+site.Id) || DepthOf(site)>0;
    internal bool Completed(RoadDungeon site)=>DepthOf(site)==RoomCount(site);
    internal int DescentPrice(RoadDungeon site)=>Has("pass."+site.Id)?0:ExpeditionCost(site.Cost);
    internal string? DescentProblem(RoadDungeon site)
    {
        if(!Byways.Active(this,site.Id))return "На этой тропе нет входа.";
        if(Battle!=null)return "Сначала закончи бой.";
        if(Completed(site))return "Все залы пройдены. Страж повержен.";
        if(!Has("awake"))return "Сначала пройди испытание Эйры у колодца Велиса.";
        if(Name=="Друид" && BearHp<=0)return "Морош ранен. Отведи его на ночлег.";
        if(Has("spent") || Energy<DescentPrice(site))return Overseas?
            "Отдохни бесплатно в Доме моряков у пристани.":"Поспи дома или на постоялом дворе в Тарве.";
        return null;
    }

    internal CaveEncounter? Descend(RoadDungeon site)
    {
        if(!ReferenceEquals(RoadDungeon.Find(site.Id),site) || !Trail.Nearby(this,site.Door) ||
            DescentProblem(site)!=null)return null;
        int cost=DescentPrice(site);
        var encounter=new CaveEncounter(this,dungeon:site);
        Flags.Add("map."+site.Id);
        Flags.Add("pass."+site.Id);
        Energy-=cost;
        return encounter;
    }

    internal bool ValidDungeon(CaveState room)
    {
        if(room.Site==null)return room.Floor==0 && !room.ChestTaken;
        var site=RoadDungeon.Find(room.Site);
        return site!=null && Byways.Active(this,site.Id) && room.Trip==EncounterId.None && room.Seal==SealRoom.None && room.MineDepth==0 &&
            !room.Practice && Region==site.Door.Region && Has("pass."+site.Id) &&
            (X-site.Door.X)*(X-site.Door.X)+(Y-site.Door.Y)*(Y-site.Door.Y)<WorldNavigation.Reach*WorldNavigation.Reach &&
            room.Floor>0 && room.Floor<=RoomCount(site) && room.Floor==DepthOf(site)+1 &&
            room.Hp>0 && room.EnemyHp>=0 && (!room.ChestTaken || room.AllDefeated) &&
            room.ChestTaken==Has($"chest.{site.Id}.{room.Floor}");
    }

    internal bool TakeDungeonChest(CaveEncounter f)
    {
        if(!ReferenceEquals(f.State,Battle) || f.Dungeon==null || !f.CanLoot || !ValidDungeon(f.State) ||
            !Flags.Add($"chest.{f.State.Site}.{f.State.Floor}"))return false;
        f.State.ChestTaken=f.Grid.Room.ChestOpened=true;
        Add(f.Chamber!.Material,f.MaterialCount);
        Add(f.ChestTrophy);
        Coins+=f.ChestMoney;
        return true;
    }

    // Only the gate commits a floor. A retreat keeps the original entrance,
    // completed floors, opened chests and ticket. Backtracking never pays again.
    internal bool LeaveDungeon(CaveEncounter f)
    {
        if(!ReferenceEquals(f.State,Battle) || f.Dungeon is not {} site || !f.CanExit ||
            !ValidDungeon(f.State) || !f.State.AllDefeated)return false;
        Values["floor."+site.Id]=f.State.Floor;
        Coins+=f.GateMoney;
        Gain(f.GateXp);
        WearOut();
        GivePrize(f,site);
        if(Completed(site))
        {
            if(!site.Tower)Bag.Add(NewGear(Outfitting.Find(site.Relic)!));
            Reputation++;
        }
        Battle=null;
        return true;
    }
}
