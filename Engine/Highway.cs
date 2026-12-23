using System.Windows;

namespace LabyrinthOfAncients.Engine;

// The settlement maps and saves keep their original tile addresses. Between
// halves of the two river crossings there are now two more strips of land.
// Movement, camera, collision sweeps and distances use the continuous axis.
// A separate address range per strip leaves old saves and personal pins valid.
internal sealed class Highway(int number, int cut, int first, string name, string west, string east)
{
    internal const int Length=2048, Stage=128;
    internal static readonly Highway Copper=new(0,70,256,"Медный тракт","Велис","Тарва");
    internal static readonly Highway Rune=new(1,133,2560,"Тракт рун","Тарва","Ирден");
    internal static readonly Highway[] Both=[Copper,Rune];
    internal int Index=>number;
    internal int Cut=>cut;
    internal int First=>first;
    internal int Last=>first+Length-1;
    internal int Start=>cut+1+number*Length;
    internal string Title=>name;
    internal string West=>west;
    internal string East=>east;
    internal static Highway? At(double x)=>x>=Copper.First-.5 && x<Copper.Last+.5?Copper:
        x>=Rune.First-.5 && x<Rune.Last+.5?Rune:null;

    internal static double Expand(double x)
    {
        if(x<Copper.Cut+.5)return x;
        if(x<Rune.Cut+.5)return x+Length;
        if(At(x) is {} road)return road.Start+(x-road.First);
        return x+2*Length;
    }
    internal static double Address(double x)
    {
        if(x<Copper.Start-.5)return x;
        if(x<Copper.Start+Length-.5)return Copper.First+(x-Copper.Start);
        if(x<Rune.Start-.5)return x-Length;
        if(x<Rune.Start+Length-.5)return Rune.First+(x-Rune.Start);
        return x-2*Length;
    }
    internal static bool IsIrden(double x)=>x is >=150 and <193;
    internal static int Side(double x)=>x<Copper.Cut+.5?0:x<Rune.Cut+.5?1:2;
    internal string Flag=>"road.walked."+number;

    // A series of distinct stretches on the same road. Main and side trails
    // share both junctions. The loaded chunks only contain the current view.
    private static readonly int[][] Heights=[
        [25,31,20,36,39,26,18,32,41,27,17,28,38,26,34,21,25],
        [25,18,34,25,15,28,44,32,18,38,29,39,19,30,18,34,25]
    ];
    private static readonly string[][] Sections=[
        ["Луговая застава","Ивовая пойма","Лисий бор","Три мельницы",
         "Вересковый холм","Медные пруды","Янтарная роща","Старая почта",
         "Соляная бухта","Затон барж","Каменный лог","Яблоневый сад",
         "Уступ пасечника","Тёплый ручей","Караванный луг","Земли Тарвы"],
        ["Северная арка","Лиственничный лес","Чёрный брод","Каменные чаши",
         "Смотровой кряж","Бирюзовый плёс","Мыс кузнецов","Звёздный пост",
         "Хребет дозора","Озёрные ступени","Серебряный бор","Кварцевый овраг",
         "Столпы ветра","Синие заводи","Рунный подъём","Земли Ирдена"]
    ];
    internal int Part(double x)=>Math.Clamp((int)(x-First)/Stage,0,15);
    internal string Location(double x)=>Sections[number][Part(x)];
    internal static int Noise(int x,int y)
    {
        uint h=unchecked((uint)(x*17389 ^ y*7717));
        h=unchecked((h^(h>>13))*0x5bd1e995);
        return (int)((h^(h>>16))&0x7fffffff);
    }

    private readonly record struct CrossSection(double Lane,double Branch,int North,int South,bool Stream,bool Bridge)
    {
        internal int Main=>(int)Math.Round(Lane);
        internal int Fork=>(int)Math.Round(Branch);
    }
    private static double Ease(double t)
    {
        t=Math.Clamp(t,0,1);
        return (3-2*t)*t*t;
    }
    private CrossSection[]? profile;
    private CrossSection[] Profile=>profile??=Enumerable.Range(0,Length).Select(ProfileAt).ToArray();
    internal int StreamColumn(int part)=>part%2==number?38:91;
    private CrossSection ProfileAt(int d)
    {
        int i=d/Stage, u=d%Stage;
        int[] heights=Heights[number];
        // A bridge is a single level deck. Ease both roads onto its axis
        // before the bank, instead of shifting each column independently.
        int river=StreamColumn(i);
        int span=Math.Abs(u-river);
        double along=i%4==0 || span>=16?u:river+Math.Sign(u-river)*Math.Max(0,span-3)*(16.0/13);
        double t=along/Stage;
        double wave=Math.Sin(t*Math.PI);
        int twist=((i*3+number)%5-2);
        double y=heights[i]+(heights[i+1]-heights[i])*(3-2*t)*t*t+
            wave*(twist*2.7+Math.Sin(t*Math.Tau*2)*3.1);
        // All four bridgeheads share the same centreline as the rest of the
        // road. Ease off the level deck before the first bend in either direction.
        int edge=Math.Min(d,Length-1-d);
        y=25+(y-25)*Ease((edge-10)/21d);
        double fork=y;
        if(i%3!=0 && u is >=17 and <=110)
        {
            double split=Math.Sin(Math.PI*(along-17)/93);
            // The fork, its shoulder and the footprint of a cache must all fit
            // inside the shoreline. Clip the curve here, before any consumer
            // builds paths, bridge lanes, landmarks or the road atlas.
            double offset=split*split*14;
            fork=Math.Clamp(y+((number+i)%2==0?offset:-offset),10,59);
        }
        int main=(int)Math.Round(y),branch=(int)Math.Round(fork);
        int north=Math.Max(5,Math.Min(main,branch)-10-(int)Math.Round(Math.Sin(d*.075)*3));
        int south=Math.Min(64,Math.Max(main,branch)+12+(int)Math.Round(Math.Cos(d*.093)*4));
        if(edge<32)
        {
            // A small headland wraps the cross road down to the last bridge.
            // Its dry side, collision boundary and tidal rim all use this profile.
            double blend=Ease((edge-10)/22d);
            double spit=58.6+1.35*Math.Sin(d*.55)+.65*Math.Cos(edge*.75);
            south=(int)Math.Round(spit+(south-spit)*Ease((edge-10)/17d));
            north=(int)Math.Round(north*blend+(10.1+1.6*Math.Cos(d*.55))* (1-blend));
        }
        // A little inlet reaches the beached boat without cutting the path.
        if((number==0 && i==9 || number==1 && i==5) && Math.Abs(u-64)<13)
            north=Math.Max(north,Math.Min(main,branch)-3-(u-64)*(u-64)/12);
        return new(y,fork,north,south,i%4!=0 && span<=2,i%4!=0 && span<=3);
    }
    // River ambience follows the same banks and streams as collision and art.
    internal (double Distance,double Pan) WaterAt(double x,double y)
    {
        int col=Math.Clamp((int)Math.Round(x-First),0,Length-1);
        var c=Profile[col];
        double best=Math.Max(0,Math.Min(y-c.North,c.South-y));
        double pan=0;
        if(col<21 || col>=Length-21)best=7;
        for(int i=Math.Max(0,col-7);i<=Math.Min(Length-1,col+7);i++)
        {
            if(!Profile[i].Stream && i>=BridgeDepth(First+i) && Length-1-i>=BridgeDepth(First+i))continue;
            double offset=First+i-x;
            if(Math.Abs(offset)>=best)continue;
            best=Math.Abs(offset);
            pan=offset;
        }
        return (best,pan);
    }

    internal (double Main,double Fork) LineAt(int x)
    {
        var c=Profile[Math.Clamp(x-First,0,Length-1)];
        return (c.Lane,c.Branch);
    }
    internal int Centre(int x)=>Profile[Math.Clamp(x-First,0,Length-1)].Main;
    internal (int North,int South) Banks(int x)
    {
        var section=Profile[Math.Clamp(x-First,0,Length-1)];
        return (section.North,section.South);
    }
    internal int Fork(int x)=>Profile[Math.Clamp(x-First,0,Length-1)].Fork;
    // Three old tiles lie to the west of each seam. Complete the original
    // five-board or six-stone crossing at both ends of the new stretch.
    internal int BridgeDepth(int x)=>number==0 && x<First+Length/2?2:3;
    internal static bool BridgeLane(int y)=>y is 14 or 36 or 55 or >=24 and <=26;
    internal static int MarkX(int part)=>part*Stage+64;

    internal char Tile(int x,int y,bool ropeOpen=false)
    {
        if(y<4 || y>65)return '~';
        int d=x-first,edge=Math.Min(d,Length-1-d);
        bool rope=number==0 && y==20;
        int depth=BridgeDepth(x);
        if(edge<depth)return BridgeLane(y)?'b':rope?'r':'~';
        var c=Profile[d];
        if(y<c.North || y>c.South)return '~';
        int gap=Math.Abs(y-c.Main), side=Math.Abs(y-c.Fork);
        bool bypass=c.Main!=c.Fork;
        if(c.Stream)return gap<=1 || bypass && side<=1?'b':'~';
        if(edge<=12)
        {
            if(edge<=9 && BridgeLane(y) || Math.Abs(edge-9)<=1 && y is >=14 and <=55)return '=';
            // Keep the approach clear, but no road ending in water before
            // the Hookman's crossing has been built.
            if(rope && edge<=9)return ropeOpen?'=':'.';
            if(edge==depth || Math.Abs(edge-9)<=2 || edge<=10 && y is 13 or 15 or 35 or 37 or 54 or 56)return gap<=1?'=':'.';
        }
        int u=d%Stage;
        if(RoadThreat.IsSite(d) && y==c.Main-2)return '#';
        if(u==64 && TrailStop.All[number*16+Part(x)].Place.Y-1==y)return '#';
        if(gap<=1 || bypass && side<=1)return '=';
        if(RiverHouse.At(this,x) is {} house)
        {
            if(house.Home.Contains(x,y) || house.Tree(x,y))return '#';
            if(house.Yard(x,y))return x==house.Home.X && y>house.Home.Front && y<Math.Min(c.Main,c.Fork)?'=':'.';
        }
        if(c.Bridge || gap<=3 || bypass && side<=2)return '.';
        if(u is >=58 and <=70)
        {
            var place=TrailStop.All[number*16+Part(x)].Place;
            if(Math.Abs(place.Y-y)<=4 || gap<=6)return '.';
        }
        int noise=Noise(x,y);
        if(y==c.North || y==c.South)return noise%6==0?'t':'.';
        if(edge<21)return noise%13==0?'t':'.';
        if(gap>3 && noise%100<13 && Noise(y+413,x+11)%5!=0)return 't';
        return '.';
    }
}

public sealed partial class Chronicle
{
    // Only the existing short showcase retains its compact crossings.
    internal bool ShortTrip {get;set;}
    // An intention, never a stored path. The current gates and NPC positions
    // are checked again when the player chooses to resume after a rest or load.
    public string? RoadDestination {get;set;}
    internal bool Overland=>!ShortTrip && Region=="Долина";
    internal bool RouteKnown(Highway road)=>ShortTrip || Has(road.Flag);

    // Prior games may already have reached the mine or the College. Never
    // remove a route a returning player demonstrably travelled before.
    internal void RestoreRoads()
    {
        if(!Flags.Add("road.survey"))return;
        foreach(var site in RoadDungeon.KnownRoutes)
        {
            if(site.Door.Region!="Долина" || !Surveyed(site))continue;
            foreach(var road in Highway.Both)
                if(site.Door.X>road.Cut)Flags.Add(road.Flag);
        }
        if(Has("mine.pass") || Has("parcel.taken") || Has("harbour.taken") || Has("mine.paid") ||
            Region==Tideway.Isle || Region=="Долина" && X is >=71 and <=192) Flags.Add(Highway.Copper.Flag);
        if(Has("stair.open") || Has("seal.light") || Region==SealMap.Sky ||
            Region=="Долина" && X is >=134 and <=192)Flags.Add(Highway.Rune.Flag);
        if(Has(Highway.Rune.Flag))Flags.Add(Highway.Copper.Flag);
    }
    internal bool ReachedRoadEnd(Highway road)
    {
        if(!Overland || Road!=null || X<road.Cut+.5 || X>road.Cut+2)return false;
        return Flags.Add(road.Flag);
    }
    internal const int RoadClock=32;
    // Equivalent city tiles for the clock. A long waypoint can cross both a
    // town and a highway. Split that straight segment at the same boundaries
    // used for gameplay even when it is only a preview on the trade screen.
    internal double ClockDistance(Point from,Point to)
    {
        var line=Between(from,to);
        double length=line.Length;
        if(!Overland || length==0)return length;
        double run=Math.Abs(line.X);
        if(run<1e-10)return Highway.At(from.X)==null?length:length*WalkPerMinute/RoadClock;
        double a=GroundX(from.X),b=GroundX(to.X);
        double low=Math.Min(a,b),high=Math.Max(a,b);
        double overland=0;
        foreach(var road in Highway.Both)
        {
            double begin=road.Start-.5;
            overland+=Math.Max(0,Math.Min(high,begin+Highway.Length)-Math.Max(low,begin));
        }
        double fraction=Math.Clamp(overland/run,0,1);
        return length*(1-fraction+fraction*WalkPerMinute/RoadClock);
    }
    internal Highway? Road=>Overland?Highway.At(X):null;
    internal double GroundX(double x)=>Overland?Highway.Expand(x):x;
    internal double StreetX(double x)=>Overland?Highway.Address(x):x;
    internal Vector Between(Point from,Point to)=>new(GroundX(to.X)-GroundX(from.X),to.Y-from.Y);
    internal Point Shift(Point at,Vector delta)=>new(StreetX(GroundX(at.X)+delta.X),at.Y+delta.Y);
}
