namespace LabyrinthOfAncients.Engine;

// World-pixel contours for the outer bank. The town map, the ground cache
// and the feet sample these same two curves. Bridges keep their tile ids.
internal static class ValleyCoast
{
    private const int Unit=VelisQuarter.Tile, Far=192*Unit+Unit/2;
    private static readonly int[] Top=new int[Far+1], Bottom=new int[Far+1];

    static ValleyCoast()
    {
        for(int i=0;i<=Far;i++)
        {
            double x=i/(double)Unit;
            double ripples=.18*Math.Sin(x*1.72)+.08*Math.Cos(x*5.8);
            double high=4.5,low=Byways.Edge(i)/(double)Unit;
            if(x is >=72.5 and <130.5 or >=136.5)
            {
                double waves=.5+.3*Math.Sin(.56*x)+.2*Math.Cos(.86*x);
                double rise=x is >=85 and <=114 or >=150 and <=185 ? .86 : 2.8;
                high+=Math.Max(0,waves*rise+ripples);
            }
            if(x is >=5 and <57.5 or >=147.5)
                low-=Math.Clamp(.47+.49*Math.Sin(.52*x)+.17*Math.Cos(x*1.31)+ripples,0,1.05);
            if(x is >=92.5 and <=108.5)
                low=41.68+.12*Math.Sin(x*1.65)+ripples*.32;
            if(x>185)
            {
                // Irden ends in two coves and a narrow, walkable lookout.
                double turn=(x-185)/7.5;
                double round=1-Math.Sqrt(Math.Max(0,1-turn*turn));
                high+=round*18.6+turn*(1.9*Math.Sin(x*1.09)+.8);
                low-=round*19.1+turn*(1.72*Math.Cos(x*1.35)+.55);
                high=Math.Min(high,23.5);
                low=Math.Max(low,26.5);
            }
            Top[i]=(int)Math.Round(high*Unit);
            Bottom[i]=(int)Math.Round(low*Unit);
        }
    }

    internal static int North(int px)=>(uint)px<=(uint)Far?Top[px]:72;
    internal static int South(int px)=>(uint)px<=(uint)Far?Bottom[px]:728;

    internal static bool Sea(int x,int y)
    {
        if(x is <5 or >192 || Tideway.IsDock(x,y))return false;
        int px=x*Unit;
        return y*Unit<North(px) || y*Unit>=South(px);
    }

    internal static bool Dry(double x,double y)
    {
        if(x<4.5 || x>192.5 || x is >=98.5 and <=101.5 && y>=41)return true;
        int px=(int)Math.Round(x*Unit);
        if(y<23.5)return y*Unit>=Math.Max(North(px-4),Math.Max(North(px+4),North(px)));
        int limit=Math.Min(South(px-4),Math.Min(South(px+4),South(px)));
        return y*Unit+VelisQuarter.FeetPixels+1<limit;
    }
}
