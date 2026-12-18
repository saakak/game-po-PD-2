using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

// Coordinates in the survey are derived from world tiles, never from camera pixels.
// The paper and the pins share this transform. Drawing it doesn't evict playable chunks.
internal readonly record struct SurveyGrid(string Region)
{
    internal const int Width=460, Height=154;
    internal bool Mainland=>Region=="Долина";
    internal bool Island=>Region==Tideway.Isle;
    internal int Columns=>Mainland?194:Island?43:SealMap.Width;
    internal int Rows=>Mainland?Byways.South+3:Island?30:SealMap.Height;
    private double StepX=>Mainland?2.24:Island?9.8:13.9;
    private double StepY=>Mainland?2.04:Island?4.65:6.25;
    internal double X(double tile)=>Width*.5+(tile-(Columns-1)*.5)*StepX;
    internal double Y(double tile)=>Height*.5+(tile-(Rows-1)*.5)*StepY;
    internal System.Windows.Point CellAt(System.Windows.Point point)=>new(
        WorldNavigation.Cell((point.X-Width)/StepX*.5+(Columns-1)*.5),
        WorldNavigation.Cell((point.Y-Height)/StepY*.5+(Rows-1)*.5));
}

internal sealed partial class VelisArt
{
    internal void PocketMap()
    {
        for(int i=0;i<3;i++)
        for(int j=0;j<7;j++)
        {
            int v=5+(i==1?-1:1)*(3-j);
            int x=1+i*7+j;
            Bar(x,v,1,16,Ink);Bar(x,v+1,1,14,i==1?Honey:Cream);
            if(j==0 || j==6) Bar(x,v+1,1,14,Oak);
        }
        Ray(3,10,3,-2,Leaf,2);Ray(6,8,2,2,Leaf,2);
        Ray(5,15,4,0,SeaShade,2);Ray(9,15,2,-3,SeaShade,2);
        Bar(1,4,1,15,Wood);Bar(21,3,1,15,Wood);
        Ray(14,6,4,4,Brick,2);Ray(14,10,4,-4,Roof,2);
    }

    internal void SailingMark()
    {
        Bar(10,2,2,15,Honey);Bar(12,2,6,2,Sun);
        for(int i=1;i<=9;i++)
        {
            Bar(10-i,4+i,i-1,1,Cream);
            Bar(13,4+i,i*3/4,1,0xc3ebd8);
        }
        Bar(1,15,22,2,Honey);Bar(4,17,16,2,Oak);Bar(6,19,12,1,Brick);
        Bar(2,20,7,2,SeaLight);Bar(10,21,5,2,Foam);Bar(16,20,6,2,SeaLight);
    }

    internal void QuayPointer()
    {
        Oval(18,12,18,12,Wood);Oval(18,11,17,11,Honey);Oval(18,11,16,10,SailDeep);
        foreach(int x in new[]{5,30})Bar(x,10,2,2,Cream);
        PlaceSprite(6,0,24,24,a=>a.SailingMark());
        for(int j=0;j<7;j++)
        {
            Bar(8+j,21+j,21-j*2,2,Wood);
            Bar(10+j,21+j,17-j*2,1,j<2?Honey:Cream);
        }
    }

    internal void AtlasPaper(SurveyGrid grid,bool causeway,bool copper=false,bool runes=false)
    {
        bool high=grid.Region==SealMap.Sky, fire=grid.Region==SealMap.Forge;
        int sea=high?0x5691a1:fire?0x512939:0x1d515e;
        int seaLight=high?0x92d0ce:fire?0xc55934:0x367382;
        int green=fire?0x74463e:high?0x94b498:0x779661;
        int grass=fire?0x825c43:high?0xc3ca8f:0x98ab67;
        int track=fire?0xe89646:0xf5cc81;
        Bar(0,0,w,h,sea);
        for(int y=3;y<h;y+=5)
            for(int x=3+(y*23%33);x<w;x+=37)
            {
                Bar(x,y,5,1,seaLight);
                if((x+y)%3==0)Bar(x+4,y-1,4,1,seaLight);
            }
        int X(double x)=>(int)Math.Round(grid.X(x));
        int Y(double y)=>(int)Math.Round(grid.Y(y));
        for(int y=0;y<grid.Rows;y++)
        for(int x=0;x<grid.Columns;x++)
        {
            char tile=Province.Terrain(grid.Region,x,y);
            if(grid.Mainland && y is >=24 and <=26 && Byways.Channel(x) is >0 and var c &&
                (c==Byways.Copper?copper:runes))tile='b';
            if(tile=='~' || tile=='+' && !causeway)continue;
            int left=X(x-.5), top=Y(y-.5), dx=X(x+.5)-left, dy=Y(y+.5)-top;
            int tone=tile switch
            {
                'b' or '+'=>0xbd7848, '='=>track, 't'=>green,
                '#' when grid.Mainland=>0xbc7850, '#'=>0x95513b,
                'p' when grid.Mainland=>0xc2ac6b,
                _=>grass
            };
            Bar(left,top,dx,dy,tone);
            if(tile=='b' || tile=='+')Bar(left,top,dx-1,dy-1,track);
            else if(tile=='t')
            {
                int px=X(x),py=Y(y);
                Bar(px-1,py,3,2,Deep);Bar(px-1,py-1,3,2,Leaf);Bar(px,py-2,1,2,Lime);
            }
            else if(tile=='#' && !grid.Mainland)Bar(left,top,dx,1,Sun);
        }
        // Hand-drawn rooftops and pier distinguish the settlements at atlas scale.
        void Inn(int x,int y,int red)
        {
            int u=X(x),v=Y(y);
            Bar(u-5,v-5,11,7,Deep);Bar(u-4,v-5,9,6,Cream);
            Bar(u-1,v-3,3,4,Wood);
            for(int i=0;i<5;i++) Bar(u-6+i,v-5-i,13-i*2,1,i==0?Brick:i==4?Honey:red);
        }
        if(grid.Mainland)
        {
            Inn(VelisQuarter.Home,20,Roof);Inn(24,20,Roof);Inn(44,20,Roof);
            var mill=NorthBank.Mill;
            Inn(mill.X,mill.Front,Roof);
            int hub=X(mill.X), axle=Y(mill.Front)-6;
            for(int i=-5;i<=5;i++)
            {
                Bar(hub+i,axle+i,2,2,Wood);Bar(hub-i,axle+i,2,2,Wood);
                Bar(hub+i,axle+i,1,1,Cream);Bar(hub-i,axle+i,1,1,Cream);
            }
            Bar(hub-1,axle-1,3,3,Honey);
            Inn(92,20,Roof);Inn(100,20,0x217870);Inn(108,20,Roof);
            Inn(156,20,0x58558d);Inn(164,20,0x58558d);Inn(172,20,0x58558d);
            int a=X(103),b=Y(44);
            Bar(a-4,b,10,2,Wood);Bar(a-3,b+2,8,1,Ink);Bar(a,b-9,1,9,Wood);
            for(int i=1;i<=6;i++) Bar(a+1,b-8+i,i,1,Cream);
        }
        if(grid.Island){Inn(5,15,Roof);Inn(12,16,0x216991);Inn(27,21,Roof);Inn(36,15,Sun);}
        // Small brass compass rose in the open water.
        int cx=w-19,cy=h-17;
        for(int i=-9;i<=9;i++)
        {
            int l=(9-Math.Abs(i))/3;
            Bar(cx-l,cy+i,2*l+1,1,i<0?Cream:Oak);
            Bar(cx+i,cy-l,1,2*l+1,i<0?Honey:Cream);
        }
        Bar(cx-1,cy-1,3,3,Wood);
        Bar(0,0,w,1,Honey);Bar(0,h-1,w,1,Oak);
    }
}
