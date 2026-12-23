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
    private double StepY=>Mainland?(Height-8d)/Rows:Island?4.65:6.25;
    internal double X(double tile)=>Width*.5+(tile-(Columns-1)*.5)*StepX;
    internal double Y(double tile)=>Height*.5+(tile-(Rows-1)*.5)*StepY;
    // A long crossing occupies just its bridge on the original sheet.
    // Keep X/Y and the inverse used by personal pins strictly local.
    internal System.Windows.Point Project(System.Windows.Point tile)
    {
        if(Mainland && Highway.At(tile.X) is {} road)
            tile=new(road.Cut+.5,25);
        return new(X(tile.X)*2,Y(tile.Y)*2);
    }
    internal System.Windows.Point CellAt(System.Windows.Point point)=>new(
        WorldNavigation.Cell((point.X-Width)/StepX*.5+(Columns-1)*.5),
        WorldNavigation.Cell((point.Y-Height)/StepY*.5+(Rows-1)*.5));
}

// The zoomed sheet uses a single scale for both axes, including across a
// bridge seam. Only the small position indicator spans the entire highway.
internal readonly record struct RoadChart(int Column,int Row)
{
    internal const int Parts=Highway.Length/Highway.Stage;
    internal const int Width=600,Height=144,Scale=6;
    internal static RoadChart Around(Chronicle s)=>new(WorldNavigation.Cell(s.GroundX(s.X)),WorldNavigation.Cell(s.Y));
    internal System.Windows.Point Project(System.Windows.Point p)=>new(
        Width/2+(Highway.Expand(p.X)-Column)*Scale,Height/2+(p.Y-Row)*Scale);
    internal static double Progress(Highway road,double x)=>
        Math.Clamp((Highway.Expand(x)-road.Start+.5)/Highway.Length,0,1);
}

internal sealed partial class VelisArt
{
    // One small bitmap per open sheet. Do not retain a texture for each
    // of the thousands of possible camera positions in quarterSprites.
    internal void AtlasTrack(Chronicle s,RoadChart view)
    {
        const int unit=RoadChart.Scale/2;
        int left=view.Column-RoadChart.Width/(2*RoadChart.Scale);
        int top=view.Row-RoadChart.Height/(2*RoadChart.Scale);
        char TileAt(int col,int row)
        {
            int x=(int)Highway.Address(col);
            if(Highway.At(x) is {} road)
            {
                char t=road.Tile(x,row,s.Has("rope.bridge"));
                return t=='r'?(s.Has("rope.bridge")?'b':'~'):t;
            }
            if(Byways.Shortcut(s,x,row) || Trail.RopeSpan(x,row) && s.Has("rope.bridge"))return 'b';
            if(row is 14 or 36 && Byways.Blocked(s,x,row))return '~';
            return Province.Terrain("Долина",x,row);
        }
        // Two passes keep the trees behind path markings, never under a
        // neighbouring tile. A closed crossing has water instead of a deck.
        for(int j=0;j<=h/unit;j++)
        for(int i=0;i<=w/unit;i++)
        {
            int col=left+i,row=top+j,u=i*unit-1,v=j*unit-1;
            char tile=TileAt(col,row);
            int hash=Highway.Noise(col,row);
            if(tile=='~')
            {
                bool shore=TileAt(col-1,row)!='~' || TileAt(col+1,row)!='~' ||
                    TileAt(col,row-1)!='~' || TileAt(col,row+1)!='~';
                Bar(u,v,unit,unit,shore?0x429e9a:0x256f7b);
                if(hash%13==0)Bar(u,v+1,unit,1,shore?0x9fe0c3:0x409198);
                continue;
            }
            if(tile=='b')
            {
                Bar(u,v,unit,unit,0xd99051);
                Bar(u,v,1,unit,0x965139);
                if(TileAt(col,row-1)!='b')Bar(u,v,unit,1,Wood);
                if(TileAt(col,row+1)!='b')Bar(u,v+unit-1,unit,1,Wood);
                continue;
            }
            if(tile=='=')
            {
                Bar(u,v,unit,unit,0xf5c273);
                if(TileAt(col,row-1)!='=')Bar(u,v,unit,1,0xd29d54);
                if(TileAt(col,row+1)!='=')Bar(u,v+unit-1,unit,1,0xc1894a);
                continue;
            }
            int x=(int)Highway.Address(col);
            var road=Highway.At(x)??s.Road!;
            var palette=TrailColours(road==Highway.Copper,road.Part(x));
            int meadow=TrailTint(palette.Mid,0x405e40,4);
            Bar(u,v,unit,unit,tile=='#' && Highway.At(x)==null?0xa8664a:meadow);
            if(hash%11==0)Bar(u,v+1,2,1,palette.Light);
            if(hash%19==0)Bar(u+1,v,1,1,palette.Dark);
        }
        for(int j=0;j<=h/unit+2;j++)
        for(int i=0;i<=w/unit;i++)
        {
            int col=left+i,row=top+j;
            if(TileAt(col,row)!='t')continue;
            int x=i*unit,y=j*unit,hash=Highway.Noise(col,row);
            bool pine=s.Road==Highway.Rune || hash%5==1;
            Bar(x-2,y,5,1,0x466344);
            Bar(x,y-2,1,3,Wood);
            if(pine)
            {
                for(int n=0;n<6;n++)Bar(x-n/2,y-7+n,1+n/2*2,1,n==5?0x184d48:0x276758);
                Bar(x,y-7,1,4,0x7db46a);Bar(x-1,y-5,1,2,0x539358);
            }
            else
            {
                Oval(x,y-4,2,2,Deep);Bar(x-1,y-7,3,2,Leaf);
                Oval(x,y-5,2,1,hash%7==0?0xb9813f:Leaf);
                Bar(x-1,y-6,2,1,hash%7==0?Honey:Lime);
            }
        }
        Bar(0,0,w,1,0xffd890);Bar(0,h-1,w,1,0xaa7048);
    }

    // The three postal stops have distinct skylines at the scale of the map.
    internal void StationView(int town)
    {
        bool port=town==1,runes=town==2;
        Bar(0,0,w,h,runes?0x6da1bb:0x62b5bf);
        Bar(0,13,w,14,runes?0xc2c9c1:0x9cd6c8);
        Oval(port?54:15,10,6,6,0xffeda4);
        foreach(int x in new[]{3,36,60})
        {
            Bar(x,8,11,2,0xdbead6);Bar(x+3,6,5,2,0xdbead6);
            Bar(x+1,10,7,1,0xa7cec4);
        }
        for(int x=0;x<w;x++)
        {
            int y=16+(int)(3*Math.Sin(.19*x));
            Bar(x,y,1,13,runes?0x567185:0x5d9275);
            Bar(x,20+(int)(2*Math.Cos(.21*x)),1,10,runes?0x345768:0x497856);
        }
        Bar(0,26,w,h-26,port?0x257780:0x6c9a50);
        void House(int x,int y,int roof)
        {
            Box(x-6,y-9,13,10,0xf5c384);
            Bar(x-5,y-7,1,7,Oak);Bar(x+5,y-7,1,7,Oak);
            Box(x-2,y-5,5,6,Wood);Bar(x+3,y-6,2,3,Ink);Bar(x+3,y-6,1,2,Cream);
            Bar(x+3,y-16,3,7,Wood);
            for(int j=0;j<7;j++)
            {
                Bar(x-j-2,y-14+j,5+2*j,2,Ink);
                Bar(x-j-1,y-14+j,3+2*j,1,j==0?Honey:roof);
            }
            Bar(x-6,y-9,4,1,Sun);
        }
        if(port)
        {
            House(7,25,Roof);House(19,26,0x29716c);
            Bar(0,26,39,2,Wood);Bar(0,25,39,1,Honey);
            for(int x=3;x<39;x+=9)Bar(x,26,2,6,Wood);
            for(int x=0;x<w;x+=10)Bar(x,29+x%6,5,1,0x69bdbc);
            Bar(47,4,2,24,Wood);Bar(49,4,8,3,Roof);
            for(int j=0;j<13;j++)
            {
                int width=j*4/5+1;
                Bar(47-width,10+j,width,1,0xffedb5);
                Bar(49,10+j,width,1,0xf6cb80);
            }
            for(int j=0;j<6;j++)Bar(33+j,24+j,30-2*j,1,j==1?Honey:j==0 || j==5?Ink:Wood);
            Bar(35,30,30,1,0xb3ded0);
        }
        else if(runes)
        {
            foreach(var (x,y) in new[]{(16,28),(51,28),(34,21)})
            {
                Box(x-5,y-12,11,17,0xcac0ab);
                Bar(x+2,y-11,3,15,0x887985);
                for(int j=0;j<11;j++)
                {
                    int r=j*2/3;
                    Bar(x-r-1,y-21+j,2*r+3,2,0x413450);
                    Bar(x-r,y-21+j,2*r+1,1,j==0?Honey:0x775698);
                }
                Box(x-1,y-7,3,6,0x79f6de);
            }
            Box(21,19,25,12,0xdbbc91);Bar(21,20,25,1,Oak);
            Box(28,21,11,11,0x413450);Bar(31,22,5,2,0x7cebd4);
            Bar(33,24,1,5,0xa9ffe3);Bar(26,31,15,2,0xc59c75);
        }
        else
        {
            House(47,24,Brick);House(57,28,Roof);House(17,26,Brick);House(34,30,Roof);
            Bar(34,16,2,3,Cream);
            for(int i=0;i<5;i++)Bar(32-i,31+i,5+i*2,1,0xe2af64);
        }
        if(!port)
        {
            foreach(int x in new[]{1,8,59,65})
            {
                Oval(x,32,5,2,Deep);Bar(x,24,2,9,Wood);
                Oval(x,24,5,6,Deep);Oval(x,22,4,5,Leaf);Bar(x-2,18,4,2,Lime);
            }
            Bar(18,33,2,1,Cream);Bar(51,34,2,1,Cream);
        }
    }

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

    internal void AtlasPaper(SurveyGrid grid,bool causeway,bool copper=false,bool runes=false,bool west=true,bool east=true,bool extended=false)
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
            char tile=SealMap.Deck(Province.Terrain(grid.Region,x,y),extended);
            if(grid.Mainland && y is >=24 and <=26 && Byways.Channel(x) is >0 and var c &&
                (c==Byways.Copper?copper:runes))tile='b';
            if(grid.Mainland && y is 14 or 36 && Byways.Channel(x) is >0 and var bank &&
                !(bank==Byways.Copper?west:east))tile='~';
            int left=X(x-.5), top=Y(y-.5), dx=X(x+.5)-left, dy=Y(y+.5)-top;
            if(tile=='~' || tile=='+' && !causeway)
            {
                if(grid.Mainland && x>=1 && y>=3)
                {
                    bool Land(int a,int b)=>a>=0 && a<=192 && b>=2 && Province.Terrain(grid.Region,a,b) is not ('~' or 'b');
                    bool up=Land(x,y-1),down=Land(x,y+1),westShore=Land(x-1,y),eastShore=Land(x+1,y);
                    if(up || down || westShore || eastShore)
                    {
                        Bar(left,top,dx,dy,0x378988);
                        if(up || down)Bar(left,up?top:top+dy-1,dx,1,0x91d5ae);
                        if(westShore || eastShore)Bar(westShore?left:left+dx-1,top,1,dy,0x91d5ae);
                    }
                }
                continue;
            }
            if(grid.Mainland && tile is '=' or '.' or 'p')
                tile=Path(x*16,y*16)<2?'=':tile=='p'?'p':'.';
            int tone=tile switch
            {
                'b' or '+'=>0xbd7848, '='=>track, 't'=>green,
                '#' when grid.Mainland=>0xbc7850, '#'=>0x95513b,
                'p' when grid.Mainland=>0xc2ac6b,
                _=>grass
            };
            if(grid.Mainland && tile is '.' or 'p')
            {
                tone=Highway.Noise(x/3,y/2)%4==0?0x8aa761:grass;
                if((x>=5 && x<=192) && (y<=10 || y>=39 || x>185) &&
                    (ValleyCoast.Sea(x,y+1) || ValleyCoast.Sea(x,y-1) || ValleyCoast.Sea(x+1,y) || ValleyCoast.Sea(x-1,y)))
                    tone=0xe6b478;
            }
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
            foreach(var coast in Byways.Coasts)
            {
                int lamp=X(coast.Beacon.X),pier=Y(coast.Beacon.Y)-2;
                Box(lamp-2,pier-6,5,7,Cream);Bar(lamp-3,pier-7,7,3,Brick);
                Bar(lamp-1,pier-8,3,3,(coast.Channel==Byways.Copper?west:east)?0xa3ffdd:Sun);
            }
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
