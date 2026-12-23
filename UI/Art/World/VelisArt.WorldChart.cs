using System.Windows;
using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // At overview size a symbol has only twelve pixels across. Keep the
    // entrance profile distinct from the square turquoise service badges.
    internal void ChartEntrance(string id)
    {
        const int deep=0x291e34,stone=0xb9a49a,light=0xffe6ae,water=0x67e3dc;
        switch(id)
        {
            case RoadDungeon.Spire:
                Bar(3,3,6,8,0x8c779a);Bar(3,4,2,7,0xe7bbc2);
                for(int r=0;r<4;r++)Bar(5-r,r,r*2+2,1,r<2?light:0xfb8353);
                Bar(5,5,2,2,light);Bar(5,8,2,3,deep);Bar(1,10,10,1,stone);
                return;
            case "mine":
                for(int i=1;i<10;i++){Bar(i,10-i,2,2,Wood);Bar(i,10-i,1,1,Honey);}
                Bar(3,1,5,2,stone);Bar(2,2,5,1,light);
                Bar(7,2,2,2,light);Bar(8,3,2,4,stone);Bar(10,5,1,4,light);
                return;
            case "tideVault":
                for(int r=0;r<3;r++)Bar(4-r*2,1+r,4+r*4,1,r==0?light:water);
                Bar(1,4,10,1,0x396881);Bar(2,5,2,4,light);Bar(8,5,2,4,light);
                Bar(5,6,2,2,water);Bar(1,9,10,1,stone);
                Bar(0,10,4,1,water);Bar(4,11,4,1,water);Bar(8,10,4,1,water);
                return;
            case "reedmill" or "sunwheel":
                Bar(4,4,4,7,Honey);Bar(5,8,2,3,deep);
                for(int i=0;i<5;i++)
                {
                    Bar(5-i,5-i,2,1,light);Bar(5+i,5+i,2,1,light);
                    Bar(5-i,5+i,2,1,light);Bar(5+i,5-i,2,1,light);
                }
                Bar(5,5,2,2,Oak);
                return;
            case "kilnRoad" or "kilnlock" or "pitchhouse":
                for(int i=0;i<5;i++)Bar(4-i/2,2+i,4+i/2*2,1,0xe85a35);
                Bar(4,0,2,6,0xf79335);Bar(2,3,2,6,0xf06c25);Bar(8,3,2,6,0xf58d2e);
                Bar(3,6,6,4,Honey);Bar(5,4,2,6,0xfff09d);Bar(4,7,4,3,0xfff09d);
                Bar(2,10,8,1,stone);Bar(0,9,2,2,stone);Bar(10,9,2,2,stone);
                return;
        }
        bool lockhouse=id=="lockhouse";
        Bar(1,4,10,7,stone);Bar(2,2,8,3,stone);Bar(3,1,6,1,light);
        Bar(1,4,2,5,light);Bar(3,5,6,6,deep);Bar(4,4,4,1,deep);
        Bar(5,1,2,2,Honey);
        if(id=="cave"){Bar(5,5,2,4,Honey);Bar(4,7,4,2,light);}
        else if(lockhouse){Bar(4,5,1,4,Honey);Bar(7,5,1,4,Honey);}
        else if(id=="salthouse"){Bar(5,6,2,4,water);Bar(4,7,4,2,light);}
        Bar(0,10,12,1,lockhouse?water:light);
    }

    // One cached terrain layer, sampled from the travel surface. Discovery,
    // doors, characters and destinations are live controls over this drawing.
    internal void WorldSeaChart(bool causeway,bool westBridge,bool eastBridge,bool westPaths,bool eastPaths)
    {
        const int ocean=0x185465,channel=0x227584,shoal=0x379b9c,foam=0xa8e4cb;
        const int pine=0x245650,bark=0x694331,sand=0xf5c679,road=0xffdb8b;
        int R(double x)=>(int)Math.Round(x);
        int Hash(int x,int y)=>Highway.Noise(x+247,y+91);
        bool[,] land=new bool[w,h],span=new bool[w,h];
        bool Solid(int x,int y)=>(uint)x<w && (uint)y<h && land[x,y];
        bool Close(int x,int y,int r)=>Solid(x+r,y)||Solid(x-r,y)||Solid(x,y-r)||Solid(x,y+r);
        int X(int x)=>R(WorldChart.LandX(x));
        for(int x=0;x<w;x++)
        for(int y=0;y<h;y++)
        {
            var p=new Point(x,y);
            bool isle=WorldChart.Island(p);
            var position=WorldChart.Address(p);
            int i=WorldNavigation.Cell(position.X),j=WorldNavigation.Cell(position.Y);
            if(isle)
            {
                char t=Tideway.Terrain(i,j);
                land[x,y]=t is not ('~' or 'b' or '+');
                span[x,y]=t=='b'||t=='+' && causeway;
            }
            else if(WorldChart.Crossing(p) is {} tract)
            {
                var (north,south)=tract.Banks(i);
                land[x,y]=j>=north && j<=south;
            }
            else if(i is >=2 and <=192 && j is >=0 and <=Byways.South)
            {
                char t=Province.Terrain(WorldChart.Valley,i,j);
                int river=Byways.Channel(i);
                if(river>0 && j is >=24 and <=26 && (river==Byways.Copper?westBridge:eastBridge))t='b';
                if(river>0 && j is 14 or 36 && !(river==Byways.Copper?westPaths:eastPaths))t='~';
                land[x,y]=t is not ('~' or 'b');
                span[x,y]=t=='b';
            }
        }
        // Underwater shelves, breaking crests, exposed cliff foot and beach.
        for(int y=0;y<h;y++)
        for(int x=0;x<w;x++)
        {
            if(Solid(x,y))continue;
            int n=Hash(x/4,y/3);
            int c=Close(x,y,1)?foam:Close(x,y,2)||Close(x,y,3)?shoal:
                Close(x,y,5)||Close(x,y,7+n%4)?channel:
                Math.Sin(x*.034+y*.081)+Math.Cos(x*.067-y*.039)>.82?0x1b5b69:ocean;
            if(Solid(x,y-1))c=0xae683f;
            else if(Solid(x,y-2))c=0x75483a;
            else if(Solid(x,y-3))c=0x4a4b41;
            else if(Solid(x,y-4))c=foam;
            Bar(x,y,1,1,c);
        }
        for(int y=6;y<h-5;y+=5)
        for(int x=5+Hash(0,y)%17;x<w-7;x+=13+Hash(x,y)%15)
        {
            if(Close(x,y,6)||Solid(x,y)||Close(x,y,2))continue;
            int ink=Hash(x+4,y)%6==0?0x71b9b3:0x357486;
            Bar(x,y,3+Hash(x,y+3)%4,1,ink);
            if(Hash(y+3,x)%3==0)Bar(x+3,y-1,4,1,ink);
        }
        for(int y=0;y<h;y++)
        for(int x=0;x<w;x++)
        {
            if(!land[x,y])continue;
            bool autumn=x is >116 and <189, island=WorldChart.Island(new Point(x,y));
            bool north=x>=296 && !island;
            double m=Math.Sin(x*.225+y*.081)+Math.Cos(y*.29)+Math.Sin((x-y)*.34);
            int tone=island?m>.45?0x9aca74:0x78b977:
                north?m>.88?0x83a96e:m<-.75?0x5b946a:0x719f6a:
                autumn?m>.65?0xdeb561:m<-.64?0xb7ae5e:0xc2b45f:
                m>.8?0xb9c96a:m<-.92?0x8cac5d:0x9fbd62;
            if(!Solid(x,y+1)||!Solid(x+1,y))tone=0xd59656;
            else if(!Solid(x,y-1)||!Solid(x-1,y)||!Solid(x,y+2))tone=sand;
            else if(!Solid(x,y-2))tone=0xe7d076;
            Bar(x,y,1,1,tone);
        }

        // Continuous avenues, footpaths and actual open crossings. Local
        // streets are intentionally left for the neighbourhood sheet.
        // Draw the two edges before the surface so the next dab never
        // overwrites a previous centre pixel on a bend.
        for(int r=2;r>=1;r--)
        for(int x=X(6);x<=X(186);x++)
        {
            double column=WorldChart.Address(new(x,65)).X;
            int y=R(WorldChart.Crossing(x) is {} tract?WorldChart.TrackY(tract,column):WorldChart.LandY(column,25));
            for(int j=-r;j<=r;j++)
            for(int i=-r;i<=r;i++)
                if(Solid(x+i,y+j) && i*i+j*j<=r*r+1)Bar(x+i,y+j,1,1,r==2?0xa16843:road);
        }
        for(int y=0;y<h;y++)
        for(int x=0;x<w;x++)
        {
            if(span[x,y])
            {
                Bar(x,y,1,1,(y+1==h||!span[x,y+1])?bark:x%3==0?0xad6a39:0xe1ab60);
                continue;
            }
            if(!land[x,y]||WorldChart.Crossing(new Point(x,y))!=null)continue;
            var at=WorldChart.Address(new(x,y));
            int u=R(at.X),v=R(at.Y);
            if(WorldChart.Island(new(x,y)))
            {
                if(Tideway.Terrain(u,v)=='=')Bar(x,y,1,1,road);
            }
            else if(u is >=58 and <=147 && v>=36 && Byways.Lane(at.X,at.Y)<.08 ||
                u is >=95 and <=105 && v is >=25 and <=43 && Math.Abs(at.X-100)<.85 ||
                u is >=60 and <=144 && v is 14 or 36 && !Byways.IsRiver(u) ||
                u is 64 or 80 or 87 or 116 or 123 or 144 && v is >=14 and <=36)
                Bar(x,y,1,1,road);
        }
        void Tree(int x,int y,int type)
        {
            int green=type switch{0=>0x36734c,1=>0xad5d33,2=>0x22615b,_=>0x397551};
            int mid=type switch{0=>0x64a44d,1=>0xe39439,2=>0x34877b,_=>0x5da858};
            int sun=type switch{0=>0xb5ce52,1=>0xffc64a,2=>0x77b280,_=>0xb0d352};
            Oval(x+1,y,3,1,0x557c4e);Bar(x,y-3,1,4,bark);
            if(type==2)
            {
                for(int i=0;i<7;i++)
                {
                    int r=i/2;
                    Bar(x-r,y-8+i,2*r+1,1,i==6?pine:green);
                    if(i<6)Bar(x-r,y-8+i,r+1,1,i%3==0?sun:mid);
                }
            }
            else
            {
                Oval(x,y-4,3,3,green);Oval(x-1,y-5,2,2,mid);
                Bar(x-2,y-6,2,1,sun);Bar(x,y-7,1,1,sun);
            }
        }
        for(int y=7;y<h-5;y+=3)
        for(int x=5+Hash(y,1)%4;x<w-5;x+=4)
        {
            int xx=x+(Hash(x,y)%3)-1,yy=y+Hash(y,x)%2;
            if(!Solid(xx,yy)||!Solid(xx-2,yy)||!Solid(xx+2,yy)||!Solid(xx,yy-3))continue;
            if(Math.Sin(xx*.13+yy*.029)+Math.Sin(yy*.34-xx*.21)<.46 || Hash(x,y)%4==0)continue;
            bool path=false;
            for(int dy=-7;dy<=1 && !path;dy+=2)
            for(int dx=-2;dx<=2;dx++)
                if((pixels[(yy+dy)*w+xx+dx]&0xffffff) is road or 0xa16843){path=true;break;}
            if(!path)Tree(xx,yy,WorldChart.Island(new(xx,yy))?3:xx<116?0:xx<189?1:xx<296?0:2);
        }
        void Range(int x,int y,int height,bool snow)
        {
            for(int i=0;i<=height;i++)
            {
                int r=i*4/5,crag=i<4?i%2:i/4+Hash(i,y)%3;
                Bar(x-r,y-height+i,r*2+1,1,0x41444c);
                if(i==height)continue;
                Bar(x-r+1,y-height+i,Math.Max(1,r+crag),1,snow?0x929498:0xb9784b);
                Bar(x+crag,y-height+i,Math.Max(1,r-crag),1,snow?0x645d71:0x854d40);
                if(i<height/3 || i<height*.5 && i%4>1)
                    Bar(x-r+1,y-height+i,r+2,1,snow?0xffefcf:0xf0b95c);
                if(i%4==0)Bar(x+crag-2,y-height+i,2,1,snow?0xbbada4:0xd29160);
            }
        }
        Range(88,44,12,false);Range(95,47,18,false);Range(103,46,9,false);
        Range(257,45,13,false);Range(268,47,18,false);Range(278,48,11,false);
        Range(379,50,12,true);Range(389,49,20,true);Range(397,52,10,true);Range(443,48,16,true);
        void House(int x,int y,int wide,int high,int slope,int tile,int glint)
        {
            Oval(x+1,y,wide+2,2,0x547349);
            Box(x-wide,y-high,2*wide+1,high+1,0xffd88b,0x673c32);
            Bar(x-wide+1,y-high+1,wide*2-1,2,0xc57844);
            Bar(x+wide-2,y-high+1,2,high-1,0xc98a56);
            Bar(x-1,y-3,3,4,0x714039);
            if(wide>4){Bar(x-4,y-4,2,2,0x375261);Bar(x+3,y-4,2,2,0x375261);}
            for(int r=0;r<=slope;r++)
            {
                int half=wide+1-r*(wide+1)/slope;
                Bar(x-half-1,y-high-r,2*half+3,1,Ink);
                Bar(x-half,y-high-r,half+1,1,r==0?glint:tile);
                Bar(x+1,y-high-r,half,1,r==0?tile:0x603445);
                Bar(x-half,y-high-r,1,1,glint);
            }
        }
        void Flag(int x,int y,int c)
        {
            Bar(x,y,1,6,Ink);Bar(x+1,y,5,3,c);Bar(x+1,y,4,1,Cream);Bar(x+4,y+1,3,1,c);
        }
        // Three silhouettes at the road hubs. A bell tower and mill,
        // blue market awnings, then the spires of the rune college.
        House(42,57,5,7,5,Roof,Sun);House(64,58,5,8,7,Roof,Sun);
        House(52,59,5,13,9,0xc64230,0xff9a41);Flag(52,32,0xc73539);
        Bar(51,48,3,4,0x6a483d);Bar(52,49,1,2,Honey);
        House(78,55,3,9,5,Roof,Sun);
        for(int d=-5;d<=5;d++){Bar(78+d,44+d,1,2,Cream);Bar(78+d,44-d,1,2,Cream);}
        House(227,58,5,8,6,0x217580,0x5ed1ba);House(247,58,5,9,7,0x217580,0x5ed1ba);
        House(237,55,5,12,8,0x217580,0x5ed1ba);Flag(237,30,0xed9044);
        for(int i=0;i<13;i++)Bar(231+i,55,1,4-(i%3==0?1:0),i/2%2==0?Cream:Roof);
        House(419,55,4,13,9,0x575399,0xbfa7ec);House(441,55,4,13,9,0x575399,0xbfa7ec);
        House(430,57,6,15,12,0x554795,0xbba7fd);Flag(430,25,0x6554c7);
        Box(428,46,5,9,0x603c4d);Bar(429,47,3,2,Cream);
        House(413,170,5,7,5,0x197585,0x79cac2);House(424,168,4,9,5,Roof,Sun);
        House(459,171,3,13,5,Roof,Sun);Box(457,156,5,4,Cream);
        for(int u=0;u<3;u++)Bar(458,160+u*3,3,1,Roof);
        // Nautical details sit in open sea, away from travel markers.
        for(int k=0;k<8;k++)
        {
            int x=20+(k*157)%428, y=8+Hash(7,k)%10;
            Bar(x,y,2,1,0xf5e3b4);Bar(x+2,y+1,2,1,0xf5e3b4);Bar(x+4,y,2,1,0xf5e3b4);
        }
        int cx=32,cy=h-36;
        for(int i=-14;i<=14;i++)
        {
            int side=(14-Math.Abs(i))/4;
            Bar(cx-side,cy+i,side*2+1,1,i<0?Cream:0xb47448);
            Bar(cx+i,cy-side,1,side*2+1,i<0?0xf0b454:Cream);
        }
        Box(cx-2,cy-2,5,5,Honey);
    }
}
