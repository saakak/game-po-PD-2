using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine;

internal sealed partial record RoadDungeon
{
    internal const string Spire="spire";
    internal bool Tower=>Id==Spire;
    internal static readonly RoadDungeon HighTower=new(
        new("Долина",144,31,Spire,"Башня тридцати огней"),BiomeType.ForgottenCatacombs,SealRoom.Stone,6,32,
        "Дорога рун · южная тропа","30 этажей. С 25-го тебя ждут только боссы.","zenith",
        "За тридцатой аркой горят тридцать светильников. На каждом — имя того, кто нашёл дорогу домой.",
        BuildTower());
    internal static IEnumerable<RoadDungeon> KnownRoutes=>All.Append(HighTower).Concat(Byways.Sites);

    internal BiomeType Climate(int floor)=>!Tower || floor<=10?Biome:floor<=20?BiomeType.SunkenTemple:BiomeType.HallOfTartarus;
    internal SealRoom Rock(int floor)=>!Tower || floor<=10?Stone:floor<=20?SealRoom.Prism:SealRoom.Foundry;
    internal int Count(JourneyDifficulty difficulty)=>!Tower && difficulty==JourneyDifficulty.Hard?5:Rooms.Length;
    internal int SourceFloor(int number,JourneyDifficulty difficulty)=>Tower || difficulty!=JourneyDifficulty.Hard?number:
        number switch {1 or 2=>1,3 or 4=>2,_=>3};
    internal DungeonFloor FloorAt(int number,JourneyDifficulty difficulty)
    {
        if(number<1 || number>Count(difficulty))throw new ArgumentOutOfRangeException(nameof(number));
        int i=SourceFloor(number,difficulty);
        var hall=Rooms[i-1];
        if(Tower && number>=25 && difficulty!=JourneyDifficulty.Easy)
            return hall with {Hint=hall.Hint+" Фаза II · Ромбы повторяют прошлый удар."};
        if(Tower || difficulty!=JourneyDifficulty.Hard || number is not (2 or 4))return hall;
        bool near=number==2;
        var kind=(Biome,near) switch
        {
            (BiomeType.HallOfTartarus,true)=>EnemyType.LavaGolem,
            (BiomeType.HallOfTartarus,false)=>EnemyType.IronReaver,
            (BiomeType.SunkenTemple,true)=>EnemyType.FallenSentinel,
            (BiomeType.SunkenTemple,false)=>EnemyType.GorgonSnake,
            (_,true)=>EnemyType.MineWarden,_=>EnemyType.EchoWraith
        };
        return hall with {Name=near?"Боковая галерея":"Дозорный коридор",Kind=kind,
            Plan=(hall.Plan+2)%4,Mirror=!hall.Mirror,Reach=near?1:3,Pattern=near?6:1,Hp=hall.Hp+10,
            Hint=near?"Отойди с линии тарана. У арки собирается подкрепление.":"Берегись прострела. Колонна прервёт линию удара."};
    }

    private static DungeonFloor[] BuildTower()
    {
        string[] halls=[
            "Нижний караул","Свечной склад","Ржавая арка","Пыльный хор","Двор скульптора",
            "Перебитый пролёт","Лестница глашатаев","Каменные соты","Пост у чаши","Бык у порога",
            "Сухой док","Жемчужный зал","Купель","Балкон облаков","Звон стекла",
            "Колонны прилива","Корона пены","Верхняя запруда","Стеклянный мост","Взгляд из тумана",
            "Багровая клеть","Сажа на снегу","Горн без огня","У края крыши","Первая стража",
            "Пасть горнила","Окаменевший час","Шаг грома","Три голоса","Зенит"];
        string[] materials=["Железо","Кожа","Уголь","Янтарь","Кварц","Парусная нить","Лунная соль","Перламутр"];
        EnemyType[][] bands=[
            [EnemyType.GraveWalker,EnemyType.BoneHoplite,EnemyType.ChthonicArcher,EnemyType.EchoWraith,EnemyType.StoneColossus],
            [EnemyType.GorgonSnake,EnemyType.HaloArcher,EnemyType.FallenSentinel,EnemyType.EchoWraith],
            [EnemyType.IronReaver,EnemyType.CinderMage,EnemyType.LavaGolem,EnemyType.EmberImp]];
        return Enumerable.Range(1,30).Select(n=>{
            int band=n<=10?0:n<=20?1:2;
            var kind=bands[band][(n-1)%bands[band].Length];
            bool ranged=kind is EnemyType.CinderMage or EnemyType.ChthonicArcher or EnemyType.HaloArcher or EnemyType.EchoWraith;
            var boss=n switch
            {
                10 or 25 or 28=>BossType.AbyssMinotaur,20 or 27=>BossType.GorgonEuryale,30=>BossType.ChronosTimeWeaver,
                26 or 29=>BossType.Cerberus,_=>BossType.None
            };
            bool chief=boss!=BossType.None;
            int pattern=chief?(boss==BossType.AbyssMinotaur?6:boss==BossType.Cerberus?3:4):
                ranged?n%2+1:n%3==0?6:n%4;
            int hp=n>=25?540+(n-25)*82:100+n*7+band*14+(chief?92:0);
            int damage=n>=25?32+(n-25)*4:9+n/2+band+(chief?4:0);
            int reach=chief?n>=25?4:3:ranged?3:1;
            return new DungeonFloor(halls[n-1],kind,hp,damage,reach,(n*3+band)%4,n%3==0 || n%5==1,pattern,
                materials[Math.Min(7,(n-1)/5+(n%3))],
                pattern switch {6=>"Рывок по прямой. Уходи в сторону.",3=>"Удар заденет соседние клетки.",4=>"Уходи с диагоналей.",
                    _=>ranged?"Прячься за колонной.":"Не оставайся под замахом."},boss);
        }).ToArray();
    }
}
