namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    private void FireVent(int phase)
    {
        Box(1,16,14,6,0x453340,Abyss);
        Bar(3,18,10,2,0xa74730);
        Box(2,8,12,10,0x9a4334,Abyss);
        Bar(4,9,8,6,Sun);
        for(int i=0;i<3;i++)
        {
            int height=6+(i+phase*3)%4;
            int x=4+i*3;
            Oval(x+1,13-height/2,1,height/2,Honey);
            Bar(x+1,12-height,1,height/2,Sun);
            Bar(x+1,10,1,3,Cream);
        }
        Bar(1,14,14,2,Abyss);
        Bar(2,14,12,1,0xc16447);
        for(int x=2;x<=14;x+=4) Bar(x,8,1,6,0x321d31);
        Bar(3+phase*2,2,1,2,Honey);
    }

    private void TartarusBeyond(int ox,int mid)
    {
        const int cinder=0x211827, rock=0x332332, rim=0x6a3641, furnace=0xb53f2a;
        Bar(0,0,w,h,0x3e1a2c);
        Glow(ox,mid-96,125,0xee6230,.73);
        for(int i=-24;i<=24;i++)
        {
            int x=ox+23*i, top=mid-84-Math.Abs((31*i+9)%43);
            Bar(x-11,top,23,140,0x321a2a);
            for(int j=0;j<12;j++) Bar(x-11+j,top-j*2,23-j*2,3,0x321a2a);
            Bar(x-5,top+7,2,9,0xc4482f);
            Bar(x+1,top+7,2,9,0xc4482f);
        }
        int molten=mid+19;
        Bar(0,molten,w,h,0x702633);
        for(int i=0;i<70;i++)
        {
            int v=molten+i*3;
            for(int x=ox-600+(i*17)%47;x<ox+600;x+=47)
            {
                Bar(x,v,9+i%9,2,0x983229);
                Bar(x+30,v+1,5,1,0xb64c2e);
            }
        }
        for(int i=-10;i<=10;i++)
        {
            int x=ox+67*i, y=mid-70-Math.Abs(i*21%31);
            Bar(x-33,y,67,molten-y+2,cinder);
            Oval(x,mid-38,22,26,rim);
            Oval(x,mid-37,20,24,0x170f20);
            Bar(x-20,mid-38,41,57,0x170f20);
            if(i%3!=0)
            {
                Bar(x-6,mid-33,13,53,furnace);
                Bar(x-3,mid-29,3,46,Sun);
                Bar(x+3,mid-18,2,39,0xfb7028);
                Glow(x,mid+11,24,0xe85216,.47);
            }
            Box(x-33,y-4,67,8,rock,cinder);
            Bar(x-33,y-4,67,2,rim);
            for(int j=0;j<6;j++) Bar(x-31+j*12,y-11,6,9,cinder);
        }
        for(int s=-1;s<=1;s+=2)
        {
            int x=ox+173*s;
            // Each wheel sits on a pipe feeding a pair of lava falls.
            for(int i=0;i<2;i++)
            {
                int px=x+(i*2-1)*21;
                Box(px-6,mid-48,13,99,0x963824,cinder);
                Bar(px-5,mid-36,10,88,0xe34e22);
                Bar(px-4,mid-26,3,77,0xf6862b);
                Bar(px+1,mid+25,2,24,0xffbe47);
                Oval(px,mid+50,16,3,Sun);
                Glow(px,mid+47,27,0xff8430,.66);
            }
            Box(x-13,mid-88,27,143,rock,cinder);
            for(int k=0;k<8;k++)
            {
                int y=mid-82+k*18;
                Box(x-16,y,33,19,k%2==0?rock:0x412739,cinder);
                Bar(x-15,y+1,31,2,rim);
            }
            Box(x-31,mid-56,63,15,0x5e3341,cinder);
            Bar(x-30,mid-54,61,3,0xa64c38);
            for(int j=0;j<3;j++)
            {
                int px=x-26+26*j;
                Box(px-4,mid-58,9,19,rock,cinder);
                Bar(px-2,mid-56,5,2,0x944534);
            }
            Oval(x,mid-21,20,20,cinder);
            Oval(x,mid-21,17,17,0xad4834);
            Oval(x,mid-21,13,13,0x301b2c);
            for(int j=-1;j<=1;j+=2)
            {
                Ray(x-1,mid-22,j*16,0,0x934032,3);
                Ray(x-1,mid-22,0,j*15,0x934032,3);
            }
            Oval(x,mid-21,6,6,0xdd6337);
            Oval(x,mid-21,3,3,Honey);
            Glow(x,mid-21,18,0xff8334,.41);
            for(int j=0;j<9;j++)
            {
                int v=mid-65-j*9;
                Box(x-(j%2==0?4:2),v,j%2==0?9:5,12,0x624051,0x1d1525);
                Bar(x+1,v+2,1,8,0x976064);
            }
        }
        // Foreground basalt ledges, outside the playable floor.
        for(int i=-22;i<=22;i++)
        {
            int x=ox+i*26, y=mid+112-Math.Min(38,Math.Abs(i)*3)+i%3*3;
            Bar(x-12,y,26,h,cinder);
            Bar(x-9,y,13,h,rock);
            Oval(x,y,13,5,0x914033);
            Oval(x,y+2,12,4,0x503042);
            Bar(x-6,y-2,10,1,0xc45731);
            if(i%4==0) Bar(x+11,y+9,1,13,0xf37635);
        }
    }
}
