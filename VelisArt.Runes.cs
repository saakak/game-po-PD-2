namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    internal void Pine(int tone)
    {
        Box(19,31,8,19,Wood);
        Bar(21,32,2,16,Ochre);Ray(21,46,-7,4,Wood,2);Ray(25,46,5,4,Wood,2);
        for(int i=0;i<3;i++)
        {
            int strip=22-9*i, radius=18-3*i;
            for(int y=0;y<21;y++)
            {
                int r=Math.Min(radius,1+y*radius/18);
                int pos=strip+y;
                Bar(22-r,pos,r*2+3,4,0x243f45);
                Bar(23-r,pos,r*2+1,2,tone==0?0x31695f:0x355867);
                Bar(23-r,pos,r+1,1,tone==0?0x59986b:0x478384);
                Bar(24-r,pos,2,1,tone==0?0x9db951:0x80b794);
                if(y%5==1) Ray(23,pos,r/2,2,Deep,2);
            }
            for(int j=0;j<4;j++) Branch(24-radius+4*j,strip+15+j%2*4,0x8dbf82,0x356961);
        }
    }

    internal void RuneBridge(bool main)
    {
        int depth=main?48:16,y=main?10:4;
        Bar(0,y+3,98,depth+4,SeaShade);
        for(int i=0;i<8;i++)
        {
            int x=1+i*12;
            Box(x,y,13,depth,0x978894);
            Bar(x+1,y+1,11,depth-3,0xbaabb1);
            Bar(x+1,y+1,2,depth-2,0xe5c6ae);
            for(int j=1;j<depth/12;j++)
            {
                Bar(x+1,y+12*j,11,2,0x807381);
                Bar(x+1,y+12*j+2,9,1,0xe6c6ab);
            }
            if(main) for(int j=0;j<2;j++)
            {
                int a=y+6+30*j;
                Ray(x+1,a,5,4,SeaShade,2);Ray(x+6,a+4,5,-4,SeaShade,2);
                Ray(x+1,a-1,5,4,SeaLight);Ray(x+6,a+3,5,-4,SeaLight);
            }
        }
        if(!main) return;
        foreach(int b in new[]{3,50})
        {
            Box(0,b,98,8,Slate);
            Bar(1,b+1,96,2,0xe7d0ac);
            for(int i=0;i<8;i++) {Bar(3+i*12,b+3,8,1,Stone);Bar(i*12,b+1,1,6,Ink);}
            for(int i=0;i<4;i++){Box(i*30,b-3,9,12,Mortar);Box(i*30,b-4,9,5,Honey);Bar(2+i*30,b-3,5,1,Cream);}
        }
    }

    internal void Beacon(int phase,bool red=false)
    {
        int glow=red ? Sun:0x71e9de, shade=red ? Brick:Turquoise;
        Box(4,9,16,29,Slate);Box(2,31,20,7,Mortar);
        Bar(3,32,18,2,Stone);Bar(6,11,4,19,Stone);
        Box(2,11,20,6,Mortar);Bar(4,12,16,2,Honey);
        Box(7,17,10,14,Abyss);
        Ray(8,24,4,-5,glow);Ray(12,19,3,5,glow);Ray(8,24,4,5,glow);Ray(12,29,3,-5,glow);
        Bar(11,22,2,4,glow);
        int h=6+(phase==2?1:0);
        for(int i=-5;i<=5;i++)
        {
            int r=5-Math.Abs(i);
            Bar(11-r,h+i,r*2+3,1,Ink);Bar(12-r,h+i,r*2+1,1,shade);
            Bar(12-r,h+i,r+1,1,glow);
        }
        Bar(10,h-2,2,3,Cream);
        if(phase%2==0) {Bar(18,h-4,3,1,Cream);Bar(19,h-5,1,3,Cream);}
    }

    internal void Seal(int phase)
    {
        Bar(2,0,12,16,Brick);
        Bar(4,0,8,16,0xba5333);
        for(int j=0;j<16;j++)
        {
            int r=Math.Abs((j+phase*2)%16-8)/2;
            Bar(7-r,j,2,1,Honey);Bar(7+r,j,2,1,Cream);
        }
    }
}
