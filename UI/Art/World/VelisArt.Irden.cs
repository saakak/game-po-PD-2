namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    private const int Cornflower=0x6860a6, Lupine=0xa285ce, Granite=0x514766, Chalk=0xf5dfb6;
    internal void Spire(int kind,int phase)
    {
        bool high=kind==1;
        int roof=high?Cornflower:kind==0?SeaShade:0x9e473a;
        int rim=high?Lupine:kind==0?Turquoise:0xd67443;
        // Narrow upper lantern, broad workshop at street level.
        Box(5,59,71,55,0xd1b490,Granite);
        for(int i=0;i<6;i++)
        {
            int y=66+i*8;
            Bar(6,y,69,2,0xaa887d);Bar(6,y+2,69,1,Chalk);
            for(int j=0;j<4;j++) Bar(10+j*17+i%2*6,y+2,1,6,0xb38e7e);
        }
        foreach(int x in new[]{3,60})
        {
            Box(x,52,18,62,Granite,Ink);Bar(x+2,55,7,56,Stone);
            for(int row=0;row<5;row++)
            {
                int y=65+10*row;
                Bar(x+1,y,16,2,Granite);Bar(x+2,y+2,10,1,0xcca388);
            }
            Box(x-2,56,22,6,Oak);Bar(x-1,57,20,2,Honey);
            Box(x+3,72,12,22,Ink);Bar(x+5,74,8,17,roof);
            Ray(x+6,76,5,7,Cream);Ray(x+11,76,-5,7,Cream);Bar(x+8,78,2,10,0x8cfff3);
            Box(x-1,104,20,11,Stone);Bar(x,105,18,2,Chalk);
        }
        Oval(40,90,16,19,Granite);Bar(24,87,33,27,Granite);
        Oval(40,90,13,16,Ink);Bar(27,90,27,24,Ink);
        Oval(40,90,11,13,Wood);Bar(29,91,23,20,Wood);
        for(int j=0;j<4;j++) {Bar(31+j*5,87,3,23,Oak);Bar(32+j*5,89,1,19,Ochre);}
        Box(30,85,21,10,SeaShade);Bar(32,87,17,6,0x9ae6d5);
        for(int j=0;j<3;j++) Bar(35+j*5,86,2,8,Granite);
        Box(36,96,9,7,Honey);Box(23,110,35,7,Stone);Bar(24,111,33,2,Cream);
        Box(17,30,47,37,Granite);Bar(20,33,41,31,Stone);
        for(int i=0;i<4;i++)
        {
            int x=22+10*i;
            Box(x,43,7,15,Granite);Bar(x+2,45,3,10,phase%3==i ? 0xbaffef:Honey);
        }
        Box(14,59,53,8,Wood);Bar(15,60,51,2,Honey);
        for(int i=0;i<3;i++)
        {
            int x=i==0?40:i==1?12:68;
            int y=i==0 ? (high?4:16) : 33, n=i==0?(high?37:25):21;
            int size=i==0?28:12;
            Box(x-1,y-3,3,8,Honey);
            for(int j=0;j<n;j++)
            {
                int r=1+size*j/n;
                Bar(x-r-1,y+j,2*r+3,3,Granite);
                Bar(x-r,y+j,r*2+1,2,j%6==0?Granite:roof);
                Bar(x-r,y+j,r,1,j%6==0?Honey:rim);
                Bar(x,y+j,1,1,Granite);
            }
            Box(x-size,y+n-1,size*2+1,5,Wood);Bar(x-size+1,y+n,2*size-1,1,Honey);
        }
        Oval(40,64,10,10,Ink);Oval(40,64,9,9,Honey);Oval(40,64,7,7,Granite);
        int color=phase==2?Cream:0x77eddb;
        Ray(35,64,5,-5,color,2);Ray(40,59,4,5,color,2);
        Ray(35,64,5,5,color,2);Ray(40,69,4,-5,color,2);
        if(!high) Ivy(18,34,14);
    }

    internal void Observatory(int phase)
    {
        TownHouse(2);
        // Flat roof garden and brass rings of an armillary sphere.
        Box(5,2,71,49,0x806594);
        Bar(3,0,75,43,0x806594);
        for(int i=0;i<5;i++)
        {
            int y=4+i*8;
            Bar(4,y,73,3,Cornflower);
            for(int j=0;j<7;j++) Bar(7+10*j,y,2,2,Lupine);
        }
        foreach(int x in new[]{3,68}) {Box(x,0,10,49,Granite);Bar(x+2,1,3,47,Stone);}
        Box(0,0,81,8,Granite);Bar(1,1,79,2,Chalk);
        foreach(int x in new[]{17,53}) {Box(x,16,11,26,Granite);Bar(x+2,19,7,18,SeaLight);Bar(x+5,18,1,20,SeaShade);}
        Oval(40,24,14,18,Ink);Oval(40,24,12,16,SeaShade);
        Ray(29,31,20,-14,Honey,2);Ray(30,18,19,12,0xffdb94);
        Oval(40,24,6,6,Turquoise);Oval(40,24,4,4,SeaLight);
        Bar(36+phase,21,3,3,Cream);
        Box(0,43,81,7,Wood);Bar(1,44,79,2,Honey);
        Ivy(13,4,13);Ivy(66,4,22);
    }

    internal void Dome(int phase)
    {
        Box(3,26,76,45,Granite);Bar(5,29,71,36,Stone);
        foreach(int x in new[]{8,55})
        {
            Box(x,31,18,36,Granite);
            for(int n=0;n<3;n++) {Box(x+2,34+n*10,14,8,Wood);Bar(x+4,36+n*10,10,3,Honey);}
        }
        Box(30,38,21,31,Wood);Box(33,41,15,12,SeaLight);Bar(40,39,2,27,Granite);
        Box(24,66,33,7,Stone);Bar(25,67,31,2,Chalk);
        Box(1,25,79,7,Granite);Bar(2,26,77,2,Honey);
        Box(28,16,25,10,Stone);
        for(int i=0;i<3;i++)
        {
            int r=10-i*3;
            Oval(40,13,r,r,Granite);Oval(40,13,r-1,r-1,Honey);
            Oval(40,13,r-2,r-2,SeaShade);
        }
        Ray(24,18,32,-10,Ink,3);Ray(24,18,32,-10,Honey,2);
        Oval(32+phase*4,15-phase,3,3,Cream);Bar(39,1,2,23,Honey);
        foreach(int x in new[]{5,68}) { Box(x,12,8,14,Wood);Box(x-1,9,10,7,Turquoise);Bar(x+1,10,5,2,SeaLight); }
    }

    internal void Lens(int phase)
    {
        Oval(50,34,49,32,Stone);Oval(50,32,49,31,Chalk);
        Oval(50,32,46,29,Granite);Oval(50,32,43,27,Lupine);Oval(50,32,39,24,Cornflower);
        Oval(50,32,34,21,Granite);Oval(50,32,32,19,SeaShade);
        for(int j=0;j<12;j++)
        {
            double a=Math.PI*j/6;
            int x=(int)(43*Math.Cos(a)),y=(int)(27*Math.Sin(a));
            Ray(50+x,32+y,-x/4,-y/4,Honey,2);
            if(j%3==0) Oval(50+x,32+y,4,3,Chalk);
        }
        for(int i=0;i<4;i++)
        {
            int dx=i%2==0?1:-1,dy=i<2?1:-1;
            Ray(50,32+dy*17,dx*27,-dy*17,Honey);
            Ray(50,32+dy*13,dx*20,-dy*13,SeaLight,2);
        }
        Oval(50,32,9,7,Turquoise);Oval(50,32,7,5,SeaLight);
        Bar(46+phase,29,4,2,0xc0fff0);
    }

    internal void Lilac(int tone)
    {
        Ray(20,47,-5,4,Ink,3);Ray(24,46,7,6,Ink,2);
        Box(19,22,8,29,Wood);Bar(20,30,3,19,Oak);
        Ray(22,43,-9,-11,Ink,3);Ray(23,39,10,-10,Ink,3);
        int dark=tone==0?0x784171:0x4d527a, mid=tone==0?0xb75987:0x816cb4;
        foreach(var (x,y,r) in new[]{(13,31,10),(30,30,12),(21,34,8),(13,22,9),(31,20,9),(22,18,12),(23,11,9)})
        {
            Oval(x,y,r+1,r,Granite);Oval(x,y,r,r-1,dark);Oval(x-1,y-3,r-2,r-4,mid);
            Branch(x-3,y-6,tone==0?0xffab9b:0xc2a5ed,mid);
            Branch(x+2,y,tone==0?0xe58192:Lupine,dark);
            Bar(x+3,y-6,2,2,Chalk);
        }
    }
}
