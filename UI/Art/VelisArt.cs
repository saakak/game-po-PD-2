using System.Windows.Media;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients.Engine;
using static LabyrinthOfAncients.Engine.VelisQuarter;

namespace LabyrinthOfAncients;

// Original sprites on a 16 px tile grid. Build each pose once, then let WPF
// composite the small, transparent sprites in world space.
internal sealed partial class VelisArt
{
    private const int Ink=0x422f35, Wood=0x824431, Oak=0xb9693b, Honey=0xedab56,
        Cream=0xffe6a1, Leaf=0x52854a, Deep=0x315c46, Lime=0xb3ce59,
        Roof=0xc64e33, Sun=0xf88642, Brick=0x8e3931, Stone=0x928184;
    private readonly int w,h;
    private readonly int[] pixels;
    internal VelisArt(int width,int height)
    {
        w=width; h=height;
        pixels=new int[w*h];
    }
    internal BitmapSource Image()
    {
        var bitmap=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,pixels,w*4);
        bitmap.Freeze();
        return bitmap;
    }
    private void Bar(int x,int y,int width,int height,int color)
    {
        int start=Math.Max(x,0), end=Math.Min(w,x+width);
        if (start>=end) return;
        for(int i=Math.Max(0,y);i<Math.Min(h,y+height);i++)
            Array.Fill(pixels,color | unchecked((int)0xff000000),i*w+start,end-start);
    }
    private void Box(int x,int y,int width,int height,int color,int edge=Ink)
    {
        Bar(x,y,width,height,edge);
        Bar(x+1,y+1,width-2,height-2,color);
    }
    private void Oval(int x,int y,int rx,int ry,int color)
    {
        for(int i=-ry;i<=ry;i++)
        {
            int dx=(int)Math.Round(rx*Math.Sqrt(1-i*i/Math.Pow(ry+.32,2)));
            Bar(x-dx,y+i,2*dx+1,1,color);
        }
    }
    private void Ray(int x,int y,int dx,int dy,int c,int size=1)
    {
        int n=Math.Max(1,Math.Max(Math.Abs(dx),Math.Abs(dy)));
        for(int i=0;i<=n;i++) Bar(x+i*dx/n,y+i*dy/n,size,size,c);
    }

    private static double Path(int x,int y)
    {
        double u=x/16d,v=y/16d;
        if(u>=4.5 && u<54.5 && v<=(u<30.5?15.6:20.55))
            return NorthBank.Lane(u,v)*16;
        if(v>27.5 && u<30.5)return CourtPath(u,v)*16;
        double plaza=Math.Sqrt(Math.Pow((u-16)/1.28,2)+Math.Pow(v-24.8,2))-3.55;
        double road=Math.Abs(v-25+.22*Math.Sin((u-5)*.51))-1.29;
        // A lane ends in a round cap, never at the edge of a map section.
        // Overlap junctions so the same path continues through both districts.
        double Strip(double across,double along,double start,double end,double radius)
        {
            double outside=Math.Max(start-along,along-end);
            if(outside<=0)return Math.Abs(across)-radius;
            return Math.Sqrt(across*across+outside*outside)-radius;
        }
        double Street(double at,double begin,double end,double radius=.74)=>Strip(u-at,v,begin,end,radius);
        double Row(double at,double begin,double end,double radius=.62)=>Strip(v-at,u,begin,end,radius);
        if(u>=30.5)
        {
            if(v>31 && u is >=57 and <=148)
                road=Math.Min(road,Byways.Lane(u,v));
            if(v>20.7 && v<26 && RoadDungeon.At("Долина",u,v-1) is {} passage)
                road=Math.Min(road,Street(passage.Door.X,22,25,.66));
            if(u<58)
            {
                double square=Math.Sqrt(Math.Pow((u-44)/1.8,2)+Math.Pow(v-25,2))-3.2;
                road=Math.Min(road,square);
                if(v>26)road=Math.Min(road,CourtPath(u,v));
                for(int n=36;n<=52;n+=8)road=Math.Min(road,Street(n,20.4,25,.91));
                for(int n=32;n<=48;n+=8)road=Math.Min(road,Street(n,15,25));
            }
            if(u is >=55 and <=151)
            {
                if(u<88)
                {
                    road=Math.Min(road,Math.Min(Street(64,10.4,36),Row(10.4,62,64,.75)));
                    road=Math.Min(road,Street(81,14,36));
                }
                if(u>112)
                {
                    road=Math.Min(road,Math.Min(Street(128,12,36),Street(144,14,36)));
                    road=Math.Min(road,Math.Min(Street(143,36,39),Street(116,14,36)));
                }
                road=Math.Min(road,Math.Min(Row(14,64,88),Row(36,64,88)));
                road=Math.Min(road,Math.Min(Row(14,112,144),Row(36,112,144)));
            }
            if(u is >85 and <115)
            {
                double market=Math.Sqrt(Math.Pow((u-100)/2.15,2)+Math.Pow(v-25,2))-4.55;
                road=Math.Min(road,market);
                if(v<=25)road=Math.Min(road,CourtPath(u,v));
                for(int n=92;n<=108;n+=8)
                {
                    road=Math.Min(road,Street(n,20.25,25,.91));
                    road=Math.Min(road,Street(n,34,36,.85));
                }
                for(int n=88;n<=112;n+=8)road=Math.Min(road,Street(n,24,36,.76));
                road=Math.Min(road,Row(36,87,116));
                road=Math.Min(road,Math.Min(Street(96,36,40.35),Street(104,36,40.35)));
                road=Math.Min(road,Math.Min(Street(100,36,42,1.3),Row(40.35,89,111,.93)));
            }
            if(u>=150.5)
            {
                double terrace=Math.Sqrt(Math.Pow((u-168)/1.9,2)+Math.Pow(v-25,2))-4.3;
                road=Math.Min(Math.Max(road,u-190),terrace);
                road=Math.Min(road,CourtPath(u,v));
                road=Math.Min(road,Street(168,14,36,1.03));
                for(int n=156;n<=180;n+=8)road=Math.Min(road,Street(n,20,25,.94));
            }
            return road*16;
        }
        double lane=Math.Min(Math.Abs(u-13.1-.39*Math.Cos(v*.7)),Math.Abs(u-18.7-.41*Math.Sin(v*.71)))-.85;
        double porch=Math.Min(Math.Abs(u-8),Math.Abs(u-24))-1.18;
        if(v>26) porch=Math.Min(Math.Abs(u-8.6-.41*Math.Sin(v*.84)),Math.Abs(u-23+.36*Math.Cos(v*.64)))-.7;
        return Math.Min(Math.Min(plaza,road),Math.Min(lane,porch))*16;
    }
    private static double CourtPath(double x,double y)
    {
        if(x<30.5)
        {
            double forks=Math.Min(Math.Abs(x-13.1-.39*Math.Cos(y*.7)),Math.Abs(x-18.7-.41*Math.Sin(y*.71)))-.85;
            double outer=Math.Min(Math.Abs(x-8.6-.41*Math.Sin(y*.84)),Math.Abs(x-23+.36*Math.Cos(y*.64)))-.7;
            double bend=40.5+.45*Math.Cos((x-16)*.6);
            double cross=Math.Max(Math.Abs(y-bend)-.77,Math.Max(7.7-x,x-30.5));
            return Math.Min(cross,Math.Max(Math.Min(forks,outer),y-bend));
        }
        bool south=y>26;
        bool tarva=x is >85 and <115;
        double centre=x<55?44:tarva?100:168;
        double reach=x<55?13:tarva?12:18;
        double v=south?y:50-y;
        double crosswalk=40.7+.3*Math.Sin((x-centre)*.53);
        double lane=Math.Max(Math.Abs(v-crosswalk)-.70,Math.Abs(x-centre)-reach);
        double behind=Math.Max(Math.Abs(v-36)-.53,Math.Abs(x-centre)-reach);
        // A short branch to each actual entrance on the south side. At
        // the north end the rear path runs alongside the walls.
        double porch=12,side=12;
        for(int i=centre==168?-12:-8;i<=(centre==168?12:8);i+=8)
        {
            double offset=x-centre-i;
            porch=Math.Min(porch,Math.Abs(offset)-.91);
            side=Math.Min(side,Math.Min(Math.Abs(offset+4),Math.Abs(offset-4))-.72);
        }
        if(x>150)side=Math.Min(side,Math.Abs(x-centre)-1.04);
        if(x<55)side=Math.Min(Math.Abs(x-32),Math.Min(Math.Abs(x-40),Math.Abs(x-48)))-.72;
        double door=south?Math.Max(porch,Math.Max(34-v,v-36)):Math.Max(porch,v-29.8);
        double street=Math.Min(door,Math.Max(side,v-crosswalk));
        double square=Math.Sqrt(Math.Pow((x-centre)*.63,2)+Math.Pow(v-39.4,2))-2.12;
        return Math.Min(square,Math.Min(street,Math.Min(lane,behind)));
    }

    // Ground chunks share global pixel coordinates so bends continue across seams.
    internal void Ground(int left,int top)
    {
        for(int j=0;j<h;j++)
        {
            int y=j+top;
            double bank=Bank(y/16d)*16+.95*Math.Sin(y*.42);
            for(int i=0;i<w;i++)
            {
                int x=left+i;
                double d=Path(x,y)+1.4*Math.Sin(x*.17+y*.28)+.7*Math.Cos(y*.53-x*.35);
                double coast=Math.Min(bank-x,x-bank+53);
                int color;
                if (coast>=0)
                    color=coast switch { <2=>0x317e7d,<4=>0xb5eed0,<8=>0x64d3b8,<13=>0x43bfb2,_=>0x2ba6a4 };
                else if(coast>-8) color=coast switch { >-2=>Wood, >-5=>0xbb7144,>-6=>Honey,_=>0xb5d563 };
                else if(d<0 && x>0)
                    color=d switch { >-1=>0xc79354,>-3=>0xe3aa5e, _=>0xf2c57a };
                else
                {
                    double patch=Math.Sin(x*.047+y*.027)+Math.Cos(y*.085-x*.021)+.4*Math.Sin(y*.19+x*.093);
                    color=d<3 && x>0 ? 0xb9cc62 : patch switch { <-1.3=>0x77ae58, >1.35=>0xa2c959,_=>0x90bf57 };
                }
                pixels[j*w+i]=color|unchecked((int)0xff000000);
            }
        }
        Paving(left,top);
        // Sparse tufts and worn flagstones, distributed independently of chunk edges.
        for(int gy=(top-19)/11;gy<=(top+h+12)/11;gy++)
        for(int gx=(left-19)/13;gx<=(left+w+12)/13;gx++)
        {
            int seed=Math.Abs((gx*917+gy*617+gx*gy*193)%104729);
            int x=gx*13+seed%10,y=gy*11+seed/33%9;
            double d=Path(x,y);
            double bank=Bank(y/16d)*16;
            int a=x-left,b=y-top;
            if(x>bank-68 && x<bank+15) continue;
            if(d < -7 && x>0)
            {
                if(seed%4!=0 || x>186 && x<327) continue;
                int width=4+seed%7;
                Bar(a,b,width,3,0xe2a964);Bar(a+1,b-1,width-2,3,0xffdb91);
                Bar(a,b,width,1,0xffdb91);
                Bar(a-4,b+3,2,1,0xdca15a);
            }
            else if(d>5 || x<0)
            {
                if(seed%4==0)
                {
                    Ray(a,b,-2,-2,Leaf);Ray(a,b,1,-3,Leaf);Ray(a+2,b,2,-1,Lime);
                    Bar(a+3,b-4,2,1,0xd6df69);
                }
                else if(seed%3==0)
                {
                    Bar(a,b,3,1,0xbfd959);Bar(a+5,b+2,2,1,0xd7e86c);
                    if(seed%9==0) Flower(a,b,Cream);
                }
            }
        }
        if(top+h>40*Tile || top<9*Tile || left+w>=185*Tile)Coastline(left,top);
    }

    private void Coastline(int left,int top)
    {
        // Use the entire bank, including the harbour and the two new capes.
        // On steep slopes measure across the contour rather than down a column.
        for(int i=0;i<w;i++)
        {
            int x=left+i;
            if(x<5*Tile-8 || x>192*Tile+8)continue;
            int north=ValleyCoast.North(x),south=ValleyCoast.South(x);
            int dy=Math.Max(0,Math.Min(h,north-top));
            for(int j=0;j<dy;j++)pixels[j*w+i]=0;
            for(int j=Math.Max(0,south-top);j<h;j++)pixels[j*w+i]=0;
            int slopeTop=Math.Abs(ValleyCoast.North(x+2)-ValleyCoast.North(x-2));
            int slopeBottom=Math.Abs(ValleyCoast.South(x+2)-ValleyCoast.South(x-2));
            bool lake=x<72*Tile;
            void Edge(int boundary,int delta,bool upper)
            {
                double gradient=Math.Sqrt(1+delta*delta/16d);
                int reach=Math.Min(64,(int)(gradient*15+2));
                int sign=upper?1:-1;
                for(int k=-reach;k<=reach;k++)
                {
                    int j=boundary-top+sign*k;
                    if((uint)j>=(uint)h)continue;
                    double d=k/gradient;
                    if(Math.Abs(d)>14)continue;
                    int y=top+j;
                    double wash=1.1*Math.Sin(x*.15+y*.11)+.7*Math.Cos(x*.28-y*.36);
                    int c;
                    if(d<0)
                    {
                        if(d< -9+wash)continue;
                        c=d switch {< -6=>0x35b9ae,< -4=>0x52cdb7,< -2=>0x81daba,_=>0xbff5d0};
                    }
                    else
                    {
                        if(d>11+wash)continue;
                        c=d switch {<1=>0x905043,<3=>0xc47a44,<5=>0xe3a159,<7=>0xf2bc73,
                            _=>d<9+wash?0xffdb91:0xb6cf62};
                        if(k>4 && (x+y*11)%67==1)c=Cream;
                    }
                    pixels[j*w+i]=c|unchecked((int)0xff000000);
                }
            }
            if(!lake && north>=top-65)Edge(north,slopeTop,true);
            if(south<=top+h+65)Edge(south,slopeBottom,false);
            if(x>=192*Tile-1)
            {
                int reach=192*Tile+8-x;
                for(int j=Math.Max(0,north-top);j<=Math.Min(h-1,south-top);j++)
                    Bar(i,j,1,1,reach switch{<1=>Wood,<3=>0xd99254,<6=>0xf2bc73,_=>0xffdb91});
            }
        }
    }
    internal void Ring()
    {
        for(int n=0;n<36;n++)
        {
            double t=n*Math.PI/18;
            int x=75+(int)Math.Round(Math.Cos(t)*62);
            int y=59+(int)Math.Round(Math.Sin(t)*47);
            if(Math.Abs(x-75)>48 && Math.Abs(y-59)<19 || Math.Abs(x-75)<9) continue;
            int r=Math.Abs(x-75)>45?3:5;
            Oval(x,y,r,3,0xc89055);Oval(x,y-1,r,3,0xffdfa0);
            Bar(x-r+1,y,r+2,2,0xeeb370);
        }
    }
    private void Flower(int x,int y,int petal)
    {
        Bar(x,y,1,5,Deep);Bar(x-2,y+2,2,1,Leaf);
        Bar(x-2,y-1,5,2,petal);Bar(x-1,y-2,3,4,petal);Bar(x,y-1,1,2,Honey);
    }
    internal void Flowers(int variant)
    {
        Oval(14,11,14,4,Leaf);
        for(int i=0;i<6;i++)
        {
            int x=3+i*4,y=6+(i*3+variant)%5;
            Oval(x,y+2,3,3,Deep);
            Ray(x,y+2,3,-2,Lime);
            Flower(x,y,((i+variant)%3) switch {0=>0xff7046,1=>0xffd64b,_=>0xfff6c6});
        }
    }
    internal void Fence(int length)
    {
        for(int y=4;y<12;y+=6)
        {
            Box(0,y,length*16,5,Oak);
            Bar(1,y+1,length*16-2,1,Honey);
        }
        for(int i=0;i<=length;i++)
        {
            int x=Math.Clamp(i*16-3,0,length*16-6);
            Box(x,2,6,15,Wood);
            Bar(x+1,3,3,11,Oak);Bar(x+1,3,1,9,Honey);
            Box(x,0,6,5,Honey);Bar(x+1,1,4,1,Cream);
            Bar(x+3,7,1,1,Ink);
        }
    }
    internal void Bridge(int extra=0)
    {
        Bar(1,11,80,34+extra,Deep);
        for(int i=0;i<10;i++)
        {
            int x=1+i*8,y=8+Math.Abs(i-5)/2;
            Box(x,y,9,32+extra,i%3==0?0xc47743:0xd98b46);
            Bar(x+1,y+1,2,29+extra,Honey); Bar(x+3,y+1,5,2,Wood);
            Bar(x+5,y+7+i%5,1,8,Oak);
            Bar(x+4,y+12+i%5,1,3,Oak);Bar(x+3,y+11+i%5,1,5,0xf1ad5d);Bar(x+3,y+27,2,2,Wood);
        }
        foreach(int y in new[]{2,34+extra})
        {
            Box(1,y+2,81,5,Wood);Bar(2,y+3,79,1,Honey);
            for(int x=1;x<81;x+=19)
            {
                Box(x,y,6,13,Wood);Box(x-1,y,8,5,Honey);
                Bar(x+1,y+1,3,1,Cream);Bar(x+1,y+5,2,5,Oak);
                Bar(x-1,y+6,8,1,Honey);Bar(x-1,y+8,8,1,Honey);
            }
        }
    }
    internal void Gatepost()
    {
        Box(2,8,12,24,Stone);
        for(int y=10;y<32;y+=6)
        {
            Bar(3,y,10,1,Ink);Bar(3,y+1,8,2,0xd4a379);
        }
        Box(0,5,16,6,Wood);Bar(1,6,14,2,Honey);
        Box(4,0,8,8,Sun);Bar(6,1,4,5,Cream);
    }
    internal void Well()
    {
        Oval(20,34,15,7,Ink);Bar(5,25,31,11,Ink);
        for(int row=0;row<2;row++)
        for(int i=0;i<4;i++)
        {
            int x=6+i*7,y=27+row*5+(i is 1 or 2?3:0);
            Box(x,y,8,6,i<2?0xc29d81:Stone,0x604953);
            Bar(x+1,y+1,6,1,0xf5c58b);
        }
        Oval(20,26,16,6,Ink);Oval(20,26,15,5,0xf4cf93);
        Oval(20,26,12,4,Wood);Oval(20,27,11,2,0x2e747b);Bar(14,27,6,1,0x9bead4);
        foreach(int x in new[]{7,29}) {Box(x,10,5,19,Oak);Bar(x+1,10,1,17,Honey);}
        Box(5,16,32,4,Wood);Box(17,15,7,6,Honey);Bar(21,19,1,8,Wood);
        Box(33,16,4,8,Oak);Box(34,21,5,4,Honey);
        for(int i=0;i<13;i++)
        {
            int x=14-i;
            Bar(x-1,i,43-2*x,1,Ink);
            Bar(x,i,41-2*x,1,i%4==3?Brick:Roof);
            Bar(x,i,3,1,Sun);
            for(int j=x+5;j<41-x;j+=6) Bar(j,i,1,1,Brick);
        }
        Box(0,12,41,4,Wood);Bar(2,13,37,1,Honey);
        Ivy(6,11,8);
        Ray(28,32,2,-4,Ink);Ray(30,28,2,4,Ink);
        Box(26,32,9,8,Oak);Bar(27,33,7,1,Cream);Bar(26,37,9,1,Ink);
    }

    private void Chimney(int x,int y,int width)
    {
        Box(x,y,width,37,0x985446);
        Bar(x+1,y+1,width/2,35,0xc17a54);
        for(int i=1;i<6;i++)
        {
            Bar(x+1,y+6*i,width-2,1,Wood);
            Bar(x+3+i%2*4,y+6*i-5,1,5,Wood);
            Bar(x+1,y+6*i+1,3,1,Honey);
        }
        Box(x-2,y-2,width+4,7,0xb47c63);
        Bar(x-1,y-1,width+2,2,0xf2bc7c);Bar(x,y+5,width,2,Ink);
    }
    private void Tiles(int start,int rows,int inset)
    {
        for(int r=0;r<rows;r++)
        {
            int y=start+r*6,x=inset-r*3;
            Box(x-2,y-1,132-2*x,10,Brick);
            for(int i=x;i<128-x;i+=10)
            {
                int width=Math.Min(9,128-x-i);
                int paint=(i+r*7)%4==0 ? 0xe36838:0xd75432;
                Bar(i,y,width,6,paint);
                Bar(i+1,y+5,width-2,2,paint);
                Bar(i,y,2,5,Sun);Bar(i+1,y+5,width-2,1,Sun);
                Bar(i+1,y+1,width-2,1,0xbf4b31);Bar(i+1,y+2,1,2,0xffa354);
                Bar(i+3,y+5,width-5,1,0xe57839);
                if((i+r)%3==0) Bar(i+4,y+3,2,1,Sun);
                Bar(i+width-1,y,1,5,0xb14431);
            }
            Bar(x-1,y,2,6,0xffab57);
        }
        Box(inset-2,start-4,132-2*inset,6,Roof);
        Bar(inset-1,start-3,130-2*inset,2,Sun);
        for(int x=inset;x<128-inset;x+=12) Bar(x,start-3,2,4,Brick);
        int eave=start+rows*6+1;
        Box(3,eave,122,6,Wood);Bar(4,eave+1,120,1,Honey);
        for(int x=9;x<125;x+=12) Box(x,eave+3,5,5,Wood);
    }
    private void Window(int x,int y)
    {
        Box(x-5,y+2,31,17,Wood);
        for(int j=0;j<3;j++) Bar(x-4,y+4+j*5,29,2,Oak);
        Box(x,y,21,21,Oak);Box(x+2,y+2,17,17,0xf7a641);
        for(int i=0;i<2;i++)
        for(int j=0;j<2;j++)
        {
            int a=x+3+i*8,b=y+3+j*8;
            Bar(a,b,7,7,0xffcc53);Bar(a,b+2,6,5,Cream);Bar(a,b+2,3,4,0xfff9cd);
        }
        Bar(x+10,y+2,1,17,Ink);Bar(x+2,y+10,17,1,Ink);
        Box(x-2,y+19,25,5,Oak);Bar(x-1,y+20,23,1,Honey);
        for(int i=0;i<5;i++) Flower(x+2+i*4,y+19-i%2,i%2==0?0xff7854:Cream);
    }
    internal void House()
    {
        Box(8,38,112,54,0xffd286);
        Bar(9,54,110,9,0xc2774b);Bar(9,63,110,3,0xe29b5d);
        for(int i=0;i<10;i++)
        {
            int x=9+11*i;
            Box(x,83,12,8,Stone,0x6c4541);Bar(x+1,84,10,2,0xd4a379);
        }
        foreach(int x in new[]{10,45,77,112})
        {
            Box(x,53,6,36,Wood);Bar(x+1,62,2,24,Oak);
            Box(x-1,82,8,8,Stone);Bar(x,83,6,2,0xd9b088);
        }
        Chimney(91,9,14);
        Tiles(22,5,17);
        // Timber braces set into the lighter plaster between shutters.
        foreach(int x in new[]{17,86})
        {
            Ray(x,61,23,20,Wood,3);Ray(x+23,61,-23,20,Wood,3);
            Ray(x,61,23,20,Oak);Ray(x+23,61,-23,20,Oak);
        }
        Window(20,62);Window(87,62);
        Ivy(13,49,22);Ivy(17,48,13);Ivy(113,44,21);Ivy(117,46,9);
        Branch(110,45,Lime,Deep);Branch(106,45,Leaf,Deep);
        // Framed oak door recessed in the front gable.
        Box(49,51,30,40,Ink);
        Oval(64,65,13,12,Ink);Oval(64,65,11,10,Oak);
        Bar(53,64,23,25,Oak);
        for(int i=0;i<5;i++)
        {
            int x=54+i*5;
            Bar(x,64,1,25,Wood);Bar(x+1,64,1,24,0xd98945);
        }
        Box(53,73,23,3,Wood);Box(53,84,23,3,Wood);
        Bar(54,74,21,1,Honey);Bar(54,85,21,1,Honey);
        for(int i=0;i<2;i++) {Bar(55,74+i*11,2,1,Ink);Bar(72,74+i*11,2,1,Ink);}
        Box(58,60,13,11,Wood);Bar(60,62,9,7,Cream);Bar(64,62,1,7,Wood);
        Bar(60,65,9,1,Wood);Box(70,76,5,5,Honey);Bar(71,77,2,1,Cream);
        Box(48,89,32,5,0xb88b6d);Bar(49,90,30,1,Cream);
        Box(45,93,38,4,0xb88b6d);Bar(46,94,36,1,0xffd494);
        for(int r=0;r<29;r++)
        {
            int a=64-r;
            Bar(a,21+r,2*r+1,4,Ink);Bar(a+2,23+r,2*r-3,2,0xffd78d);
            Bar(a-3,20+r,7,5,Brick);Bar(60+r,20+r,8,5,Brick);
        }
        for(int sign=-1;sign<=1;sign+=2)
        {
            Ray(63,15,sign*32,32,Ink,6);Ray(63,16,sign*32,32,Roof,4);
            Ray(63,16,sign*32,32,Sun,2);
            Ray(63,23,sign*28,28,Wood,3);
        }
        Oval(64,39,9,9,Wood);Oval(64,39,7,7,Ink);Oval(64,39,6,6,Cream);
        Bar(63,32,2,15,Wood);Bar(57,38,15,2,Wood);
        Box(39,51,50,5,Wood);Bar(40,52,48,1,Honey);
        for(int j=0;j<7;j++) {Bar(45+6*j,54,2,2,Ink);Bar(45+6*j,53,2,1,Honey);}
        Box(61,14,7,6,Roof);Bar(62,15,5,1,Honey);
        Bar(63,21,2,8,Oak);Bar(63,28,2,2,Honey);
        foreach(int x in new[]{51,74}) Box(x,46,3,4,Honey);
        // A little brass porch lantern.
        Bar(42,56,2,5,Ink);Box(39,60,8,11,Sun);Bar(41,62,4,6,Cream);Bar(38,60,10,2,Ink);
    }
    internal void Smithy(int frame)
    {
        Box(8,39,112,51,Wood);Bar(10,48,108,38,0x64373a);
        for(int x=14;x<118;x+=8) Bar(x,50,2,35,Ink);
        Box(8,84,112,9,Oak);Bar(9,85,110,2,Honey);
        Chimney(81,11,22);
        Tiles(24,4,16);
        // Hearth with corbelled masonry and glowing coals.
        for(int i=0;i<5;i++)
        {
            int x=72+i*2;
            Box(x,75-i*6,39-4*i,9,Stone);
            Bar(x+1,76-i*6,36-4*i,1,0xddb07c);
            Bar(x+7+i%2*6,76-i*6,1,6,Ink);
        }
        Oval(91,73,11,10,Ink);Bar(80,73,23,10,Ink);
        for(int i=0;i<6;i++)
        {
            int x=82+3*i, height=5+(i*5+frame*3)%10;
            Bar(x,81-height,3,height,Roof);Bar(x,84-height,3,height-3,Sun);
            Bar(x,79-height/3,3,2+height/3,0xffe055);
        }
        Bar(82,79,18,2,Cream);Box(72,81,39,5,Wood);Bar(73,82,37,1,Sun);
        foreach(int x in new[]{9,54,112})
        {
            Box(x,50,7,44,Wood);Bar(x+1,52,2,41,Oak);Bar(x+1,57,1,31,Honey);
            Box(x-1,86,9,8,Stone);
        }
        // Striped canvas awning, scalloped valance and a hanging hammer sign.
        for(int i=0;i<7;i++)
        {
            int x=4+i*9,c=i%2==0?0xcd5030:0xffd983;
            Box(x,49,11,14,Brick);
            Bar(x+1,50,9,10,c);Bar(x+2,60,7,2,c);
            Bar(x+1,50,9,3,i%2==0?Sun:Cream);
            Bar(x+1,58,9,1,i%2==0?Brick:0xe7984d);
        }
        Bar(22,60,2,6,Ink);Bar(39,60,2,6,Ink);Box(18,64,26,15,Oak);Box(20,66,22,11,Wood);
        Ray(25,75,8,-7,Honey,2);Ray(29,67,6,5,Ink,4);Ray(29,67,6,5,0xc6d3bf,3);
        // Bellows and hanging tools.
        for(int i=0;i<3;i++)
        {
            int x=62+i*4;
            Bar(x,57,1,14,Ink);Bar(x+1,57,1,11,Oak);
            Box(x-1,67+i*2,4,6,Stone);
        }
        for(int i=0;i<4;i++)
        {
            int t=(frame*2+i*3)%11;
            Bar(85+i*4,76-t,1,2,i%2==0?Cream:Sun);
        }
        // Anvil on a stump, with a bright edge and a tapered horn.
        Box(25,87,20,11,Wood);Bar(26,88,9,9,Oak);Bar(28,89,2,7,Honey);
        Box(24,91,22,4,Stone);
        Box(23,84,23,5,0x4b4a57);Box(29,76,12,10,0x555666);
        for(int i=0;i<8;i++) Bar(15+i*2,74+i,34-i*2,1,Ink);
        Bar(18,75,30,3,0x869098);Bar(21,78,25,2,0x525063);
        Bar(16,74,32,1,0xe1e3cc);
    }
    internal void Smoke(int frame)
    {
        for(int i=0;i<3;i++)
        {
            int t=(frame+i*5)%15;
            int x=8+t+(int)Math.Round(2*Math.Sin(t)), y=32-2*t;
            int r=t>10?15-t:3+t/4;
            Oval(x,y,r,r,0xedd7b5);Oval(x-2,y-1,r-1,r-1,0xfff3cf);
        }
    }
}
