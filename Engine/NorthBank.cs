namespace LabyrinthOfAncients.Engine;

// The rear lanes of Velis share the province and the same 16-pixel world grid.
// Rows are measured at the feet. The north side faces the lake.
internal static class NorthBank
{
    internal const int PierX=44, PierEnd=2, PierRoot=6;
    internal const string Perch="Озёрный окунь", FishPie="Расстегай с окунем", Bun="Булочка с ягодами";
    internal static readonly Landmark Fishing=new("Долина",PierX,3,"lake","Рыбный мосток");
    internal static readonly Landmark Bakery=new("Долина",51,9,"mill","Мельница у озера");
    internal static readonly Landmark Orchard=new("Долина",39,11,"orchard","Ягоды в яблоневом саду");
    internal static readonly Building Mill=new(Bakery.X,Bakery.Y-1,5,4);
    internal static readonly (int X,int Y)[] Trees=
    [
        (6,9),(8,8),(10,9),(14,7),(15,8),(18,7),(21,8),(23,7),(28,8),(30,7),
        (5,13),(10,13),(16,13),(21,13),(25,12),(28,13),
        (32,7),(34,8),(36,7),(38,8),(42,7),(47,7),(54,8),
        (34,13),(36,12),(38,13),(41,13),(46,13),(54,13)
    ];
    internal static readonly (int X,int Y,int Length)[] Rails=
    [
        (7,12,2),(22,12,2),(26,12,2),
        (34,14,4),(40,14,2),(50,14,4)
    ];
    internal static readonly (int X,int Y)[] Benches=[(12,9),(26,8),(40,8),(45,8)];
    internal static readonly (int X,int Y)[] Wheat=[(50,12),(51,12),(52,12),(53,12),(51,13),(52,13),(53,13)];

    internal static bool Dock(int x,int y)=>Math.Abs(x-PierX)<=1 && y>=PierEnd && y<=PierRoot;
    internal static int FirstGrass(int x)=>x switch
    {
        >=11 and <=12 or >=24 and <=25 or >=39 and <=40 or 60=>7,
        >=9 and <=14 or >=22 and <=27 or >=37 and <=42 or >=58 and <=62 or 17 or 31 or 32 or 47=>6,
        _=>5
    };
    internal static bool Solid(int x,int y)=>Mill.Contains(x,y) ||
        Benches.Any(b=>b.Y==y && (b.X==x || b.X+1==x)) ||
        Rails.Any(p=>p.Y==y && x>=p.X && x<p.X+p.Length) || Wheat.Contains((x,y));

    // The branch from the square goes between the houses rather than under a roof.
    internal static double Lane(double x,double y)
    {
        double quay=9.8+.45*Math.Sin((x-6)*.52);
        double path=Math.Max(Math.Abs(y-quay)-.79,Math.Max(5.5-x,x-54.5));
        if(x<30.5)
        {
            double forks=Math.Min(Math.Abs(x-13.1-.39*Math.Cos(y*.7)),Math.Abs(x-18.7-.41*Math.Sin(y*.71)));
            path=Math.Min(path,Math.Max(forks-.77,quay-y));
        }
        else
        {
            double forks=Math.Min(Math.Abs(x-32),Math.Min(Math.Abs(x-40),Math.Abs(x-48)));
            path=Math.Min(path,Math.Max(forks-.74,quay-y));
            path=Math.Min(path,Math.Max(Math.Abs(x-PierX)-1.04,y-quay));
            path=Math.Min(path,Math.Max(Math.Abs(x-Bakery.X)-.92,y-quay));
            path=Math.Min(path,Math.Max(Math.Abs(y-15)-.45,Math.Max(32-x,x-54)));
        }
        return path;
    }
}
