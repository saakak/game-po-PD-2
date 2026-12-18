namespace LabyrinthOfAncients.Engine;

// The road crosses the fixed fence from west to east. Only the span
// between these two piers belongs to the latch in the save file.
internal static class EastWatch
{
    internal const int Column=56, Road=25;
    internal const int NorthPier=Road-2, SouthPier=Road+2;
    internal static bool Passage(int row)=>row>NorthPier && row<SouthPier;
    internal static bool Fence(int x,int y)=>x==Column && y>=Province.NorthEdge && y<=Province.SouthEdge && !Passage(y);
}

// Coordinates are tile centres. Only the residential square and the adjoining smithy
// replace the old repeating lots. The main road still connects at (31,25).
internal static class VelisQuarter
{
    // The river drawn by VelisArt.Ground runs the entire height of the valley.
    internal const int Scale = 3, Tile = 16, East = 30, North = Province.NorthEdge, South = Province.SouthEdge;
    internal const int Home = 8, Forge = 24, Door = 22, WellX = 16, WellY = 24;
    internal static bool Contains(int x,int y) => x <= East && y >= North && y <= South;
    internal static readonly (int X,int Y)[] Trees =
    [
        (5,14),(5,16),(7,15),(9,16),(11,15),(12,17),(15,15),(15,19),
        (17,16),(17,18),(22,15),(23,16),(26,16),(28,15),(29,19),
        (3,21),(12,23),(20,21),(28,23),
        (6,29),(7,32),(11,30),(12,33),(21,30),(21,32),(25,31),(27,29),(29,30),
        (5,34),(7,35),(11,37),(14,36),(17,37),(20,35),(22,37),(28,35)
    ];
    internal static readonly (int X,int Y,int Length)[] Fences =
    [
        (5,23,2),(10,23,1),(15,21,3),(21,23,2),(26,23,2),
        (6,28,2),(10,28,3),(19,28,3),(24,28,3)
    ];
    internal const int BridgeY=25, BridgeEnd=4, FeetPixels=5;
    internal static readonly Building Cottage=new(Home,Door-1,7,4);
    internal static readonly Building Smithy=new(Forge,Door-1,7,4);

    public static double Bank(double y)
    {
        double edge=3.45 + .62*Math.Sin((y-23)*.64) + 1.36*Math.Exp(-Math.Pow((y-30)/3.7,2));
        // Keep a continuous lane between the west wall and the river bend.
        return Math.Min(edge,3.5+Math.Max(0,Math.Abs(y-19)-3)*.45);
    }
    internal static bool Wet(double left,double right,double y)
    {
        if(Math.Abs(y-BridgeY)<1 && left<=BridgeEnd+.5) return false;
        double bank=Bank(y);
        return left<bank && right>bank-3.35;
    }

    internal static char TileAt(int x,int y)
    {
        if (x < 0) return '#';
        if (x <= BridgeEnd && y == BridgeY) return 'b';
        if (Wet(x,x,y)) return '~';
        if (Cottage.Contains(x,y) || Smithy.Contains(x,y))
            return '#';
        if (x==East && y is >=16 and <=23 or >=27 and <=34) return '#';
        if (x==WellX && y==WellY || Trees.Contains((x,y)) ||
            Fences.Any(f=>y==f.Y && x>=f.X && x<f.X+f.Length)) return '#';
        return 'p';
    }
}
