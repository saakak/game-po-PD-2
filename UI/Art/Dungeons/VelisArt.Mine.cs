namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // Mineral veins, props and track are in the same 32 × 16 projection as the mine floor.
    private void Quartz(int x, int y, int height, int tilt, bool cyan)
    {
        int lit=cyan?0x84f4eb:0xd9a7ff, face=cyan?0x43b9c9:0x9a76df, shade=cyan?0x386f99:0x654ea1;
        int r=Math.Max(2,height/5);
        for(int i=0;i<height;i++)
        {
            int u=x+tilt*i/height, v=y-i, width=Math.Min(r,(height-i+1)/2);
            Bar(u-width-1,v,2*width+3,1,0x211c38);
            Bar(u-width,v,2*width+1,1,shade);
            Bar(u-width,v,width+1,1,face);
            if(i>=height-r) Bar(u-width,v,2*width,1,lit);
            else Bar(u-width,v,1,1,lit);
        }
        Bar(x+tilt-1,y-height+1,2,2,0xe8ffff);
    }

    internal void CrystalLight(int phase)
    {
        Box(2,17,13,5,0x514669,Abyss);
        Bar(3,18,11,1,0xc0adcc);
        Quartz(8,17,15,0,true);
        Quartz(6,17,8,-3,false);
        Quartz(11,17,9,2,true);
        int y=6+phase*2;
        Bar(7,y,3,1,Chalk);
        Bar(8,y-1,1,3,Chalk);
    }

    private void MineBeyond(int ox,int mid)
    {
        Bar(0,0,w,h,0x14182f);
        // Recesses cut into the distant rock face.
        for(int n=-16;n<=16;n++)
        {
            int x=ox+35*n, offset=Math.Abs(23*n+9)%31;
            int y=mid-52-offset;
            Bar(x,0,35,y+40,0x232442);
            Bar(x+2,0,21,y+30,0x2d3054);
            Bar(x+19,y-46,14,80,0x39365b);
            for(int z=0;z<12;z++)
                Bar(x+z,y+30+z*2,24-z*2,2,0x232442);
            Box(x-8,mid+4+offset,56,22,0x241d3c,0x1b1933);
            Bar(x-8,mid+5+offset,55,2,0x39325d);
            if(n%2==0)
            {
                Quartz(x+8,y+7,27,-4,false);
                Quartz(x+14,y+7,17,4,true);
                Glow(x+11,y-11,23,0x9268d9,.44);
            }
        }
        int cross=mid-94;
        for(int j=0;j<4;j++)
        {
            int y=cross+j*4;
            Box(-1,y,w+2,5,j==0?0x9c5e45:0x5d3940,Abyss);
        }
        for(int i=-3;i<=3;i++)
        {
            int x=ox+92*i;
            Ray(x-47,cross,47,10,0x161429,2);
            Ray(x,cross+10,45,-10,0x161429,2);
            Box(x-4,cross-3,9,23,0x424461,Abyss);
            Bar(x-2,cross,3,3,0x94859a);
            Bar(x-2,cross+15,3,2,0x94859a);
        }
        for(int sign=-1;sign<=1;sign+=2)
        {
            int post=ox+sign*184;
            Box(post-9,cross-7,19,193,0x603741,Abyss);
            Bar(post-7,cross-6,5,190,0x9b5942);
            Bar(post+5,cross-5,3,186,0x442d40);
            for(int i=0;i<4;i++)
            {
                Box(post-11,cross+17+44*i,23,7,0x474057,Abyss);
                Bar(post-7,cross+19+44*i,2,2,0xa18ca9);
            }
            Ray(post-5,cross+52,-sign*41,-39,Abyss,10);
            Ray(post-4,cross+53,-sign*41,-39,0x9b5942,7);
            Ray(post-2,cross+53,-sign*41,-39,0x603741,4);
            int hang=post-sign*21;
            Bar(hang,cross+33,2,20,0x29203a);
            Box(hang-6,cross+50,14,20,0x432e41,Abyss);
            Bar(hang-4,cross+54,10,12,Sun);
            Bar(hang-2,cross+55,4,10,Cream);
            Bar(hang+2,cross+54,1,12,Wood);
            Glow(hang,cross+58,30,0xff9838,.55);
            int x=post-sign*13;
            Quartz(x,mid+58,48,4*sign,true);
            Quartz(x+11*sign,mid+61,34,11*sign,false);
            Quartz(x-12*sign,mid+62,25,-5*sign,false);
            Glow(x,mid+30,39,0x54f4e3,.31);
            for(int i=0;i<8;i++)
            {
                int rx=post-38+i*12;
                Oval(rx,mid+60+(i%3)*3,10,5,0x29233f);
                Bar(rx-6,mid+56+(i%3)*3,12,2,0x56517b);
            }
        }
        int rail=mid+101;
        Bar(0,rail-8,w,h,0x26223e);
        for(int i=-44;i<44;i++) Box(ox+i*13,rail-8,7,26,0x733e40,Abyss);
        for(int i=0;i<2;i++)
        {
            Box(-1,rail+i*10,w+2,5,0x6d6277,Abyss);
            Bar(0,rail+i*10+1,w,1,0xaa99a8);
        }
        int car=ox+114;
        Quartz(car-8,rail-13,17,-4,true);
        Quartz(car-2,rail-14,21,3,false);
        Quartz(car+8,rail-14,14,6,true);
        for(int s=-1;s<=1;s+=2)
        {
            Oval(car+s*12,rail+2,5,5,Abyss);
            Oval(car+s*12,rail+2,2,2,Stone);
        }
        Box(car-17,rail-18,35,18,0x423e62,Abyss);
        Box(car-20,rail-20,41,5,0xa18da2,Abyss);
        for(int s=-1;s<=1;s+=2)
        {
            Bar(car+s*11,rail-15,4,14,0x786783);
            Bar(car+s*11+1,rail-13,2,2,Honey);
        }
    }
}
