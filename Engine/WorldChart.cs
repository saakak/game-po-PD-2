using System.Windows;

namespace LabyrinthOfAncients.Engine;

// Coordinates on the chart are in native art pixels. Zoom is applied to
// the whole board, so route, pin, terrain and mouse share this transform.
internal static class WorldChart
{
    internal const int Width=480, Height=220;
    internal const string Valley="Долина";
    internal const double QuayX=394,QuayY=133;
    private const double IsleX=1.87,IsleY=2.44;
    private const double West=14,WestBank=115,MidWest=184,MidEast=296,EastBank=366,East=465;

    private static double Span(double x,double from,double to,double low,double high)=>
        low+(x-from)*(high-low)/(to-from);

    internal static double LandX(double x)=>x<Highway.Copper.Cut+.5?
        Span(x,0,Highway.Copper.Cut+.5,West,WestBank):
        x<Highway.Rune.Cut+.5?Span(x,Highway.Copper.Cut+.5,Highway.Rune.Cut+.5,MidWest,MidEast):
        Span(x,Highway.Rune.Cut+.5,192.5,EastBank,East);
    // The survey uses more space around the towns than along the two
    // long roads. Every meridian has a matching inverse for picking.
    private static double Axis(double x)=>65-4*Math.Sin((x-70.5)*Math.Tau/63);
    private static double Stretch(double x,bool north)
    {
        double wave=north?.29*Math.Cos(.13*x)+.09*Math.Sin(.34*x):.33*Math.Sin(.175*x)+.085*Math.Cos(.31*x);
        double end=Math.Max(0,1-x/13);
        return (north?1.91:2.17)+wave-1.11*end*end;
    }
    internal static double LandY(double x,double y)=>Axis(x)+
        Math.Min(y-25,20)*Stretch(x,y<25)+Math.Max(y-45,0)*1.21;
    private static double LandRow(double x,double y)
    {
        double offset=y-Axis(x),step=Stretch(x,offset<0);
        return offset<=20*step?25+offset/step:45+(offset-20*step)/1.21;
    }

    // The full 2,048-cell crossing has its own longitude, instead of
    // putting everybody on the bridge. Follow every bend on the close map.
    internal static double TrackX(Highway road,double x)=>road==Highway.Copper?
        Span(x,road.First-.5,road.Last+.5,WestBank,MidWest):
        Span(x,road.First-.5,road.Last+.5,MidEast,EastBank);
    internal static double TrackY(Highway road,double x)
    {
        double t=Math.Clamp((x-road.First+.5)/Highway.Length,0,1);
        double bend=road==Highway.Copper ?
            -10*Math.Sin(2*Math.PI*t)+4*Math.Sin(4*Math.PI*t):
            12*Math.Sin(2*Math.PI*t)-5*Math.Sin(3*Math.PI*t);
        return Axis(road.Cut+.5)+bend;
    }
    // About 30 columns share a pixel. Average the two coasts separately
    // instead of choosing one random stream or cliff per column. Project
    // each actual bank to this outline, including the long bridgeheads.
    private readonly record struct Edges(double Top,double Bottom);
    private static readonly Edges[][] Coast=Highway.Both.Select(Survey).ToArray();
    private static Edges[] Survey(Highway road)
    {
        const int radius=Highway.Stage*2;
        var coast=new Edges[Highway.Length];
        var sections=new (int Up,int Down)[Highway.Length];
        for(int i=0;i<sections.Length;i++)
        {
            int x=road.First+i,y=road.Centre(x);
            var (north,south)=road.Banks(x);
            sections[i]=(y-north,south-y);
        }
        for(int i=0;i<coast.Length;i++)
        {
            double top=0,bottom=0,weight=0;
            for(int j=-radius;j<=radius;j+=4)
            {
                var (up,down)=sections[Math.Clamp(i+j,0,sections.Length-1)];
                int k=radius-Math.Abs(j);
                top+=up*k;
                bottom+=down*k;
                weight+=k;
            }
            double phase=i*3d/Highway.Length+road.Index*.4;
            coast[i]=new(10+top/weight*1.35+3*Math.Sin(phase*Math.Tau),
                12+bottom/weight*1.45-3*Math.Cos(phase*Math.Tau));
        }
        return coast;
    }
    private static double RoadScale(Highway road,int x,bool up)
    {
        var (north,south)=road.Banks(x);
        var coast=Coast[road.Index][Math.Clamp(x-road.First,0,Highway.Length-1)];
        return up?coast.Top/(road.Centre(x)-north+.5):coast.Bottom/(south-road.Centre(x)+.5);
    }
    // Keep the main trail straight in longitude. Further out, the
    // meridians follow the shore. Inverse mapping uses the same latitude.
    private static double Drift(double y)
    {
        double margin=Math.Clamp((Math.Abs(y-65)-18)/19,0,1);
        return margin*margin*(3-2*margin)*(2.85*Math.Sin(.142*y)+.83*Math.Cos(.28*y));
    }
    internal static Point Project(string region,Point at)
    {
        if(region==Tideway.Isle)return new(QuayX+IsleX*at.X,QuayY+IsleY*at.Y);
        if(Highway.At(at.X) is {} road)
        {
            int column=WorldNavigation.Cell(at.X);
            double gap=at.Y-road.Centre(column);
            double y=TrackY(road,at.X)+gap*RoadScale(road,column,gap<0);
            return new(TrackX(road,at.X)+Drift(y),y);
        }
        double row=LandY(at.X,at.Y);
        return new(LandX(at.X)+Drift(row),row);
    }
    internal static Point Project(Landmark p)=>Project(p.Region,new(p.X,p.Y));
    internal static Highway? Crossing(double x)=>x is >=WestBank and <MidWest?Highway.Copper:
        x is >=MidEast and <EastBank?Highway.Rune:null;
    internal static Highway? Crossing(Point dot)=>Crossing(dot.X-Drift(dot.Y));
    internal static bool Island(Point p)=>p.X>=QuayX && p.Y>=QuayY;
    internal static bool OnLand(Point tile,bool island,Chronicle state)
    {
        int x=(int)tile.X,y=(int)tile.Y;
        if(island)return Tideway.Terrain(x,y) switch{'~'=>false,'+'=>state.Has("causeway"),_=>true};
        if(y<0 || y>Byways.South || x<2 || x>192 && Highway.At(x)==null)return false;
        if(Byways.Shortcut(state,x,y))return true;
        return Province.Terrain(Valley,x,y)!='~';
    }
    internal static Point Address(Point point)
    {
        if(Island(point))return new((point.X-QuayX)/IsleX,(point.Y-QuayY)/IsleY);
        point.X-=Drift(point.Y);
        if(Crossing(point.X) is {} road)
        {
            double column=Span(point.X,TrackX(road,road.First-.5),TrackX(road,road.Last+.5),road.First-.5,road.Last+.5);
            int cell=WorldNavigation.Cell(column);
            double offset=point.Y-TrackY(road,column);
            return new(column,road.Centre(cell)+offset/RoadScale(road,cell,offset<0));
        }
        double x=point.X<WestBank?Span(point.X,West,WestBank,0,Highway.Copper.Cut+.5):
            point.X<MidEast?Span(point.X,MidWest,MidEast,Highway.Copper.Cut+.5,Highway.Rune.Cut+.5):
            Span(point.X,EastBank,East,Highway.Rune.Cut+.5,192.5);
        return new(x,LandRow(x,point.Y));
    }
    internal static Point Cell(Point paper)
    {
        var p=Address(paper);
        int x=WorldNavigation.Cell(p.X),y=WorldNavigation.Cell(p.Y);
        // A two-pixel stroke is wider than one road cell. Clicks on it
        // select the road proper, never the inaccessible verge beside it.
        if(Highway.At(x) is {} road && Math.Abs(paper.Y-TrackY(road,x))<=1.5)y=road.Centre(x);
        return new(x,y);
    }
}
