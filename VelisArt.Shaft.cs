using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    internal void ShaftMouth(int frame,bool open)
    {
        const int granite=0x5c5364, edge=0x393246, moss=0x52654d;
        for(int i=0;i<5;i++)
        {
            int x=9+i*15,v=16+Math.Abs(i-2)*7;
            Box(x-9,v,19,57-v,granite,edge);
            Oval(x,v,9,10,edge); Oval(x,v,8,9,granite);
            Oval(x-1,v-4,7,5,moss);Oval(x-1,v-6,6,3,Leaf);
            Bar(x-6,v-7,10,1,Lime);
            Bar(x-4,v+2,3,11,0x776a70);
        }
        Oval(40,36,19,22,edge); Oval(40,37,17,20,0x1e1a31);
        Bar(22,35,37,23,0x1e1a31);
        for(int i=0;i<6;i++) Box(23+i%2,46+3*i,34,3,i<3?0x664545:Oak,Ink);
        for(int s=-1;s<=1;s+=2)
        {
            int post=40+19*s;
            Box(post-4,21,9,38,Wood,Ink);Bar(post-2,22,2,35,Ochre);
            foreach(int y in new[]{24,48}) {Box(post-5,y,11,6,granite,Abyss);Bar(post-3,y+1,2,2,Cream);}
            Ray(40+s*7,45,2*s,20,edge,3);Ray(41+s*7,45,2*s,20,Rim);
            int px=40+s*30;
            Quartz(px,54,24,3*s,true);Quartz(px+s*6,56,15,2*s,false);
            Oval(px,56,8,3,edge);Bar(px-6,54,10,1,granite);
            Bar(px+s*2,42-frame,2,2,Cream);
        }
        Box(13,15,54,10,Wood);Bar(15,16,50,2,Honey);
        Ray(15,28,8,-11,Ink,4);Ray(61,16,6,12,Ink,4);
        Box(34,12,13,16,granite,edge);
        Bar(38,14,5,11,SeaLight);Bar(36,18,9,3,SeaLight);
        Bar(39,16,2,6,Chalk);
        for(int x=26;x<=54;x+=7) Bar(x,25,2,(open?2:15)+(x%5),0x55435b);
        Bar(25,open?26:34,31,2,0x55435b);
        if(open)
        {
            for(int i=0;i<3;i++) Bar(36+i,36+i*2,9-2*i,2,SeaLight);
            Bar(39,34,3,7,Chalk);
        }
        Ivy(29,15,10);Ivy(56,15,6);
    }

    internal void Gallery(int depth)
    {
        const int shaft=0x110e1e,shale=0x252138,cut=0x372d4b,edge=0x584261,iron=0x705568;
        int cx=w/2,cy=h/2;
        if(depth==3) Belfry();
        else Bar(0,0,w,h,shaft);
        for(int s=-1;s<=1;s+=2)
        {
            if(depth!=3)
            for(int i=0;i<20;i++)
            {
                int px=cx+s*(82+i*10);
                int y=cy-76-(i*17+i*i*7)%41;
                Bar(px-6,0,13,y+8,shale);Bar(px-5,0,6,y+3,cut);
                for(int n=0;n<6;n++) Bar(px-6+n,y+n*4,13-2*n,4,shale);
                if(i%3==1) Ray(px,y-3,s*3,13,edge,2);
                int v=cy+39+(i*19+i*i)%27;
                Bar(px-6,v,14,h,shale);Bar(px-6,v,7,h,cut);Bar(px-6,v,14,2,edge);
            }
            int baseX=cx+s*164;
            if(depth==1)
            {
                for(int i=-2;i<=2;i++)
                {
                    int x=baseX+i*12,y=cy+39-Math.Abs(i)*2;
                    Quartz(x,y,93-16*Math.Abs(i),5*i,i%2==0);
                }
                Glow(baseX,cy-24,67,0x54cdfe,.31);
                for(int i=0;i<10;i++)
                {
                    int x=baseX+(i-5)*10;
                    Oval(x,cy+35+i%3*3,9,5,shale);Bar(x-4,cy+32+i%3*3,7,1,edge);
                }
            }
            else if(depth==2)
            {
                for(int i=-1;i<=1;i+=2)
                {
                    int x=baseX+i*26;
                    Box(x-5,-1,12,h+2,cut,shaft);Bar(x-4,0,3,h,edge);
                    Bar(baseX+9*i,0,3,h,iron);Bar(baseX+9*i+1,0,1,h,cut);
                }
                int y=cy+(s<0?-28:13);
                Oval(baseX,y-37,15,15,shaft);Oval(baseX,y-37,13,13,iron);
                Oval(baseX,y-37,9,9,cut);Oval(baseX,y-37,4,4,Honey);
                Box(baseX-25,y-22,51,60,shaft,Abyss);
                for(int i=-3;i<=3;i++)
                {
                    int at=baseX+i*7;
                    Bar(at-1,y-20,3,48,iron);
                    Bar(at-1,y-19,1,47,0x986952);
                }
                for(int i=0;i<4;i++)
                {
                    int v=y-24+i*20;
                    Box(baseX-29,v,59,8,Wood,shaft);Bar(baseX-28,v+1,57,1,0xbc7544);
                    foreach(int j in new[]{-1,1})Bar(baseX+j*22-1,v+2,3,3,Honey);
                }
                Box(baseX-7,y+6,15,18,0x904536);
                Bar(baseX-4,y+9,9,10,Sun);Bar(baseX-2,y+9,3,9,Cream);
                Glow(baseX,y+12,39,0xff9837,.55);
            }
            int u=baseX+s*25;
            for(int i=-1;i<=1;i++)
                Quartz(u+8*i,cy+81,47-13*Math.Abs(i),6*i,depth!=3 || i==0);
            for(int i=0;i<5;i++)
            {
                int x=u+i*13-26,y=cy+79+(i*7)%9;
                Oval(x,y,10,7,shale);Bar(x-8,y-4,13,2,cut);
            }
            Glow(u,cy+57,31,depth==3 ? 0xdf5062:0x6844d8,.29);
        }
        CavernDepth(cx,cy,BiomeType.CrystalMine);
    }

    internal void MineStone(int kind,bool rail)
    {
        Bar(0,0,20,20,0x2a233e);
        Bar(0,0,19,19,kind%3==0 ? 0x544e70:0x494664);
        Bar(1,0,17,1,0x75688a);Bar(0,1,1,16,0x675e84);
        Bar(1,18,18,1,0x39354f);
        if(kind%4==0)
        {
            Ray(3,0,3,6,0x312944);Ray(6,6,4,3,0x312944);Ray(10,9,-2,5,0x312944);
            Ray(5,2,2,4,0x568b9b);Bar(9,7,2,1,0x94dce1);Bar(12,9,1,1,SeaLight);
        }
        if(!rail) return;
        for(int y=1;y<20;y+=7)
        {
            Box(1,y,18,5,0x64414a,Abyss);
            Bar(3,y+1,15,1,0x8c5c50);
        }
        foreach(int x in new[]{4,14})
        {
            Bar(x-1,0,4,20,0x33263b);Bar(x,0,2,20,0x88798a);
            Bar(x,0,1,20,0xa0929d);
            Bar(x-1,5,4,2,0x514258);
        }
    }

    internal void ShaftWall(bool pillar,int seed)
    {
        if(pillar)
        {
            Box(2,11,16,9,0x594769,Abyss);
            Box(1,15,18,5,0x76607d,Abyss);
            Quartz(10,14,14,1,true); Quartz(6,15,9,-2,false);Quartz(15,15,8,2,false);
            return;
        }
        Bar(0,0,20,20,0x19162d);
        for(int i=0;i<3;i++)
        {
            int x=i*7,y=2+(i*seed)%6;
            Bar(x,y,6,18,0x332c4b);Bar(x+1,y+1,2,15,0x494065);
        }
        Box(0,0,20,6,0x705061,Abyss);
        Bar(1,1,18,1,0xa56c53);
        if(seed%4==0)
        {
            Box(5,3,10,17,0x573342,Abyss);Bar(6,4,2,15,0x9b624c);
            Box(4,6,12,5,0x615676,Abyss);Bar(8,7,2,2,Honey);
        }
    }

    internal void ShaftFoe(int depth,bool raised,bool resonating)=>ShaftFoe(depth,raised?3:0,resonating);
    internal void ShaftFoe(int depth,int pose,bool resonating)
    {
        if(depth!=3)
        {
            Denizen(depth==1 ? EnemyType.EchoWraith:EnemyType.MineWarden,pose);
            return;
        }
        bool raised=pose==3;
        int fire=resonating?0xff6845:0x78eee3;
        for(int i=-1;i<=1;i+=2)
        {
            int x=18+11*i;
            Ray(x,21,3*i,-12,Abyss,4);Ray(x+1,21,3*i,-12,fire,2);
            Box(x-1,25,8,9,0x493249,Abyss);Bar(x,31,6,1,Ochre);
        }
        Box(6,13,27,17,0x493249,Abyss);Bar(9,16,9,11,0x874746);
        for(int i=0;i<=1;i++)
        {
            int x=1+27*i,y=raised?7:pose==4?22:16;
            Box(x,y,11,12,0x684056,Abyss);Bar(x+2,y+1,7,3,0xb36a44);
            Bar(x+1,y+8,9,2,fire);Bar(x+3,y+3,4,4,Abyss);
        }
        Oval(20,13,11,11,Abyss);Oval(20,12,10,9,Wood);Oval(18,10,7,7,Ochre);
        Box(9,12,23,8,0x221628,Abyss);Bar(13,14,5,2,fire);Bar(23,14,5,2,fire);
        Box(7,18,27,5,Wood,Abyss);Bar(8,19,25,1,Honey);
        Box(17,0,7,7,Ochre,Abyss);Bar(19,2,3,3,fire);
        for(int i=-3;i<=3;i++)
        {
            int r=3-Math.Abs(i);
            Bar(19-r,25+i,r*2+3,1,Abyss);Bar(20-r,25+i,r*2+1,1,fire);
        }
        Bar(20,24,1,3,Chalk);
        for(int s=-1;s<=1;s+=2)
        {
            int u=20+s*8;
            Ray(u,6,-s*3,-3,0xe69340,2);Bar(u,8,2,2,Gleam);
            Bar(u,19,1,2,Cream);Bar(u-s,15,2,2,fire);
            int v=raised?12:pose==4?27:21;
            Gauntlet(s<0?1:29,v-4,0x54283a,Wood,Ochre,fire);
        }
    }
}
