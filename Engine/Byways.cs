using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine;

// Terrain is immutable across campaigns. The two tributaries and every
// clearing stay in the shared chunk cache. Only the arches and drawbridges
// depend on this hero's seed and actual victories.
internal static class Byways
{
    internal const int South=78, Cross=55, CoastCross=60;
    // The presence of this flag is deliberate. Older saves (including heroes
    // standing on a footbridge) keep all of their existing crossings.
    internal const string Storm="fords.storm";
    internal const int Copper=84, Rune=118;
    internal static readonly Landmark[] Posts=[
        new("Долина",82,27,"copper.ford","Переправа · Медный тракт"),
        new("Долина",120,27,"rune.ford","Переправа · Дорога рун")
    ];
    internal static readonly Landmark Trader=new("Долина",80,26,"wanderer","Сайра · Дорожная лавка");

    internal static readonly CoastTrail[] Coasts=[
        new(Copper,new("Долина",88,59,"copper.fire","Медный маяк"),
            new("Долина",75,70,"copper.crate","Груз с соляной баржи"),"Железо","Янтарь"),
        new(Rune,new("Долина",115,59,"rune.fire","Рунный маяк"),
            new("Долина",139,70,"rune.crate","Сундук смолокура"),"Кожа","Кварц")
    ];
    internal static CoastTrail Coast(int c)=>c==Copper?Coasts[0]:Coasts[1];
    internal static bool Footpaths(Chronicle s,int c)=>!s.Has(Storm) || s.Has(Coast(c).Beacon.Id) || Open(s,c);
    internal static bool Lowered(Chronicle s,int c,int row)=>row switch
    {
        CoastCross=>true,14 or 36=>Footpaths(s,c),25=>Open(s,c),_=>false
    };

    internal static readonly RoadDungeon[] Sites=[
        new(new("Долина",75,12,"lockhouse","Старая плотина"),BiomeType.ForgottenCatacombs,SealRoom.Stone,4,22,
            "Медный тракт · за северным мостом","Страж держит цепь западной переправы.","guard",
            "Цепь снова пошла. Слышно, как на Медном тракте опускается мост.",
            [
                new("Мерный столб",EnemyType.EchoWraith,83,9,3,2,false,2,"Железо","К укрытию! Эхо бьёт через весь ряд."),
                new("Три шлюза",EnemyType.MineWarden,99,11,1,1,true,6,"Уголь","Пропусти рывок мимо себя."),
                new("Цепной вал",EnemyType.StoneColossus,160,14,2,0,true,6,"Кварц","Уйди в сторону от тарана. После замаха заходи сбоку.",BossType.AbyssMinotaur)
            ]),
        new(new("Долина",64,34,"reedmill","Камышовая мельница"),BiomeType.SunkenTemple,SealRoom.Prism,4,22,
            "Медный тракт · на юг от пещеры","Страж держит цепь западной переправы.","guard",
            "Колесо тронулось и натянуло трос. На Медном тракте опустился мост.",
            [
                new("Лопасти",EnemyType.GorgonSnake,83,9,1,1,false,3,"Кожа","Перешагни за угол креста до укуса."),
                new("Жёрнов",EnemyType.ChthonicArcher,94,11,3,2,false,2,"Железо","Прячься за опорой, пока лучник целится."),
                new("Ложе ключницы",EnemyType.FallenSentinel,155,14,3,3,true,4,"Кварц","Не вставай на диагональ взгляда.",BossType.GorgonEuryale)
            ]),
        new(new("Долина",123,12,"kilnlock","Горн мостовщика"),BiomeType.HallOfTartarus,SealRoom.Foundry,6,26,
            "Дорога рун · к западу от штольни","Страж держит цепь восточной переправы.","steel",
            "Жар отпустил шестерню. Первый воз с рудой уже катит по прямому мосту из Тарвы.",
            [
                new("Колёсный цех",EnemyType.IronReaver,107,12,1,0,true,6,"Уголь","Вымани латника на шипы."),
                new("Горячие клёпки",EnemyType.CinderMage,125,14,3,2,false,4,"Железо","Уйди с диагоналей или за колонну."),
                new("Тигель",EnemyType.LavaGolem,192,17,2,3,true,3,"Кварц","Держись вне креста. Во второй фазе разорвёт весь квадрат.",BossType.Cerberus)
            ]),
        new(new("Долина",123,34,"sunwheel","Солнечный привод"),BiomeType.ForgottenCatacombs,SealRoom.Stone,6,26,
            "Дорога рун · к югу от Угольных сводов","Страж держит цепь восточной переправы.","steel",
            "На оси зажглась руна. Мост к востоку от Тарвы вернулся на место.",
            [
                new("Маятник",EnemyType.BoneHoplite,115,12,1,0,false,0,"Железо","Шаг вбок оставит копьё в пустоте."),
                new("Солнечный ход",EnemyType.EchoWraith,123,14,3,3,true,2,"Кварц","Колонна погасит эхо."),
                new("Нулевая отметка",EnemyType.StoneColossus,198,17,2,2,true,6,"Янтарь","Разорви линию тарана. Берегись второго замаха.",BossType.AbyssMinotaur)
            ]),
        new(new("Долина",78,52,"salthouse","Соляной погреб"),BiomeType.SunkenTemple,SealRoom.Prism,5,24,
            "Медный тракт · южная коса","На мокрых плитах держись подальше от стрелков.","dawn",
            "Сквозь стену сочится солёная вода. На ящиках с берега Лиора стоит печать архива Велиса.",
            [
                new("Пустые бочки",EnemyType.HaloArcher,107,11,3,3,true,7,"Полотно","Дождись выстрела за колонной."),
                new("Белый налёт",EnemyType.GorgonSnake,123,12,1,1,false,3,"Кожа","С края креста легче уйти."),
                new("Серебряное зеркало",EnemyType.FallenSentinel,176,16,3,2,false,4,"Янтарь","Сойди с диагонали взгляда до вспышки.",BossType.GorgonEuryale)
            ]),
        new(new("Долина",142,52,"pitchhouse","Смоляная башня"),BiomeType.HallOfTartarus,SealRoom.Foundry,8,28,
            "Дорога рун · южный мыс","Литейная охрана и огненный страж. Возьми закалённое оружие.","steel",
            "В смоле отпечатался герб Ирдена. Здесь делали факелы для тех, кто уходил под площадь.",
            [
                new("Чёрная пристань",EnemyType.EmberImp,132,14,2,0,false,1,"Кожа","Шаг поперёк горящей полосы."),
                new("Котлы",EnemyType.IronReaver,151,16,1,3,true,6,"Янтарь","Не трать блок до замаха."),
                new("Сторожевой огонь",EnemyType.LavaGolem,221,19,2,1,true,3,"Кварц","Уходи от центра. При низком здоровье страж бьёт по площади.",BossType.Cerberus)
            ])
    ];
    internal static RoadDungeon? Find(string? id)=>id switch
    {
        "lockhouse"=>Sites[0],"reedmill"=>Sites[1],"kilnlock"=>Sites[2],"sunwheel"=>Sites[3],
        "salthouse"=>Sites[4],"pitchhouse"=>Sites[5],_=>null
    };
    internal static int Channel(int x)=>x is Copper or Copper+1?Copper:x is Rune or Rune+1?Rune:0;
    internal static int ForPost(string id)=>id=="copper.ford"?Copper:Rune;
    internal static RoadDungeon Lock(Chronicle s,int channel)=>channel==Copper?Sites[s.DrawLot(403,2)]:Sites[2+s.DrawLot(404,2)];
    internal static bool Open(Chronicle s,int channel)=>s.Completed(Lock(s,channel));
    internal static bool Active(Chronicle s,string id)=>id switch
    {
        "lockhouse" or "reedmill"=>Lock(s,Copper).Id==id,
        "kilnlock" or "sunwheel"=>Lock(s,Rune).Id==id,
        _=>true
    };
    internal static bool Blocked(Chronicle s,int x,int y)
    {
        if(y is 14 or 36 && Channel(x) is >0 and var c)return !Footpaths(s,c);
        if(y is not (11 or 33 or 51))return false;
        foreach(var d in Sites)if(d.Solid(x,y))return Active(s,d.Id);
        return false;
    }
    internal static bool Shortcut(Chronicle s,int x,int y)=>
        y is >=24 and <=26 && Channel(x) is >0 and var c && Open(s,c);
    internal static bool IsLock(string id)=>id is "lockhouse" or "reedmill" or "kilnlock" or "sunwheel";

    // Each column ends at an art pixel. Chunks cache the same coastline
    // tested by moving feet. The tile envelope is deliberately conservative.
    private const int Unit=VelisQuarter.Tile, Base=(Province.SouthEdge*2+1)*Unit/2;
    private static readonly int[] Shore=Profile();
    private static readonly int[] PreviousShore=Profile(true);
    private static int[] Profile(bool previous=false)
    {
        int[] pixels=new int[148*Unit];
        for(int i=0;i<pixels.Length;i++)
        {
            double x=(i+.5)/Unit;
            double distance=x<100?Math.Min(x-57.5,(previous?83.5:92.5)-x):
                Math.Min(x-(previous?119.5:108.5),147.5-x);
            double swell=1.1*Math.Sin(x*1.1)+.52*Math.Cos(x*2.7)+.09*Math.Sin(x*13);
            double rise=distance<=0?0:((previous?19:31)+swell)*(1-Math.Exp(-distance*.36));
            // The tidal inlets meet the actual quay at row 41.5. The old
            // southern border at row 45.5 is submerged here.
            if(!previous && x is >=86 and <=115 && distance>=0)
            {
                double acc=Math.Clamp(distance/6.5,0,1);
                rise=-3.82+(rise+3.82)*acc*(2-acc);
            }
            pixels[i]=Math.Min((previous?65:South)*Unit,Base+(int)Math.Round(rise*Unit));
        }
        return pixels;
    }
    internal static int Edge(int px)=>(uint)px<(uint)Shore.Length?Shore[px]:Base;
    internal static int Bank(int x)=>x is >=58 and <=92 or >=109 and <=147?Bank(x,Shore):Province.SouthEdge;
    private static int Bank(int x,int[] pixels)=>
        (Math.Max(pixels[x*Unit-6],Math.Max(pixels[x*Unit],pixels[x*Unit+6]))+Unit/2-1)/Unit;
    internal static bool Inland(double x,double y)=>ValleyCoast.Dry(x,y);
    internal static bool Extension(int x,int y)=>y>Province.SouthEdge && y<=Bank(x);
    internal static bool IsRiver(int x)=>x is >=68 and <=72 or >=131 and <=136;
    internal static double Lane(double x,double y)
    {
        bool west=x<100;
        double a=west?64:123,b=west?80:144;
        double along=Math.Clamp(y-36,0,19);
        double bend=.66*Math.Sin(Math.PI*along/9.5);
        double edge=Math.Min(Math.Abs(x-a-bend),Math.Abs(x-b+bend));
        double banks=Math.Max(edge-.78,Math.Max(36-y,y-Cross));
        double bridge=Math.Max(Math.Abs(y-Cross)-.63,Math.Max(a-x,x-b));
        double turn=Math.Max(Math.Abs(x-(b-2))-.63,Math.Max(52-y,y-Cross));
        double original=Math.Min(banks,Math.Min(bridge,turn));
        // A path down each bank joins the tidal crossing, then a smaller
        // trail leads out to the wreck. The rivers themselves remain water.
        double side=west?87:116,outer=west?80:123;
        double curve=.48*Math.Sin(Math.PI*(y-36)/12);
        double legs=Math.Max(Math.Min(Math.Abs(x-side-curve),Math.Abs(x-outer+curve))-.74,Math.Max(36-y,y-CoastCross));
        double span=Math.Max(Math.Abs(y-CoastCross)-.64,Math.Max(Math.Min(side,outer)-x,x-Math.Max(side,outer)));
        double pier=west?75:139,start=west?58:Cross;
        double bendToSea=west?Math.Clamp((y-start)/8,0,1)*5:0;
        double end=Math.Max(Math.Abs(x-pier-(west?5-bendToSea:0)-.44*Math.Sin((y-start)*.55))-.65,
            Math.Max(start-y,y-70));
        return Math.Min(original,Math.Min(Math.Min(legs,span),end));
    }

    internal static bool TryTile(int x,int y,out char tile)
    {
        tile='.';
        if(x is <58 or >147 || y<Province.NorthEdge)return false;
        if(y>Province.SouthEdge && !Extension(x,y))return false;
        if(Channel(x)!=0)
        {
            tile=y is 14 or 36 or CoastCross?'b':'~';
            return true;
        }
        if(y is >=10 and <=14 or >=32 and <=36 or >=50 and <=54)
            foreach(var d in Sites)
                if(Math.Abs(d.Door.X-x)<=2 && Math.Abs(d.Door.Y-y)<=2)
                {
                    tile=y>=d.Door.Y && x==d.Door.X || y is 14 or 36?'=':'.';
                    return true;
                }
        if(y>=36 && Bank(x)>Province.SouthEdge && !IsRiver(x))
        {
            // Leave Tarva's pier, store, lighthouse and orchard intact.
            if(x is >=86 and <=115 && y<42)return false;
            if(y is 58 or 69)
                foreach(var coast in Coasts)
                    if(y==58 && coast.Beacon.X==x || y==69 && coast.Cargo.X==x){tile='#';return true;}
            double dist=Lane(x,y);
            if(dist<1.1){tile=dist<=0?'=':'.';return true;}
            if(y>Province.SouthEdge || x is >=86 and <=115 && y>=42)
            {
                // Growing trees on old beaches could strand a returning hero.
                int old=Bank(x,PreviousShore);
                bool landing=y is >=60 and <=63 && x is >=81 and <=89 or >=114 and <=122;
                bool cove=y is >=69 and <=73 && (Math.Abs(x-75)<=2 || Math.Abs(x-139)<=2);
                if(!landing && !cove && y<Bank(x)-2 && (y<old-2 || y>old) && y is not (>=55 and <=61 or >=68 and <=71)
                    && (x*37+y*97+x*y)%17<3)tile='t';
                return true;
            }
        }
        if(y>Province.SouthEdge)
        {
            tile=y==Cross?'b':'~';
            return true;
        }
        if(y is >=14 and <=36 && x is 81 or 82 or 83 or 87 or 116 or 120 or 121)
        {
            // Clear banks on both sides, respecting the charted town facades.
            if(x is 81 or 87 or 116 or 121 || y is 14 or 36 or >=24 and <=26)tile='=';
            return true;
        }
        return false;
    }
}

internal sealed record CoastTrail(int Channel,Landmark Beacon,Landmark Cargo,string First,string Second)
{
    internal bool Lit(Chronicle s)=>s.Has(Beacon.Id);
    internal bool Looted(Chronicle s)=>s.Has(Cargo.Id);

    // Travelling along the public causeway is enough. An unattended
    // route should never stop to open a dialogue or take the cargo.
    internal bool Light(Chronicle s)
    {
        if(s.Region!=Beacon.Region || s.Battle!=null || Lit(s))return false;
        int x=WorldNavigation.Cell(s.X),y=WorldNavigation.Cell(s.Y);
        return (y==Byways.CoastCross && Byways.Channel(x)==Channel || Trail.Nearby(s,Beacon)) &&
            s.Flags.Add(Beacon.Id);
    }
    internal bool Take(Chronicle s,string item)
    {
        if(item!=First && item!=Second || !Trail.Nearby(s,Cargo) || !s.Flags.Add(Cargo.Id))return false;
        s.Add(item);
        return true;
    }
}

public sealed partial class Chronicle
{
    internal static Chronicle NewJourney(string name,int cap,JourneyDifficulty difficulty,bool showcase)
    {
        var hero=new Chronicle{Name=name,Cap=cap,Difficulty=difficulty};
        hero.ShortTrip=showcase;
        if(!showcase)hero.Flags.Add(Byways.Storm);
        return hero;
    }
    internal IEnumerable<RoadDungeon> Routes=>RoadDungeon.KnownRoutes.Where(d=>Byways.Active(this,d.Id));
}
