using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // One room tile is 32 × 16 native pixels. All edge points are shared by both
    // adjacent tiles. Props and mouse input use the same GridToScreen projection.
    private readonly record struct Stonework(int Base,int Alt,int Joint,int Edge,int Wall,int Shadow,int Trim,int Gem);
    private static Stonework Palette(BiomeType biome) => biome switch
    {
        BiomeType.Training => new(0xa67250,0xb48253,0x774838,0xd1a665,0x774b45,0x482e3a,0xd59a5b,0x62c8a9),
        BiomeType.CrystalMine => new(0x514967,0x554f74,0x302a49,0x80779e,0x44385e,0x211c38,0x9376aa,0x73ebec),
        BiomeType.HallOfTartarus => new(0x4c3540,0x5c3c40,0x291f2c,0x80504b,0x392834,0x1b1524,0xa25039,0xff982f),
        BiomeType.SunkenTemple => new(0x739598,0x82a8aa,0x446776,0xc8dbce,0x536889,0x353853,0xf2bb6d,0x87f4ef),
        _=>new(0x655145,0x705a4c,0x412f30,0x92755b,0x473742,0x211b29,0x9d7157,0xffb54d)
    };

    internal void Hall(GridManager map,BiomeType biome,int ox,int oy)
    {
        var colors=Palette(biome);
        bool floor(int x,int y)=>map.HasSurface(x,y);
        int X(int x,int y)=>ox+(x-y)*16;
        int Y(int x,int y)=>oy+(x+y)*8;
        int mid=oy+8*(map.Width+map.Height-2)/2;
        if(biome==BiomeType.SunkenTemple) TerracesBeyond(ox,mid,map.Room.Trial is { IsSky:true });
        else HallBeyond(biome,ox,mid);
        // Keep the surroundings behind the room. Falloff is in world pixels,
        // so recentering the terrain cache never moves the edge of the light.
        CavernDepth(ox,mid,biome);

        // Dark skirts are painted below the entire connected floor.
        for(int x=0;x<map.Width;x++)
        for(int y=0;y<map.Height;y++)
        {
            if(!floor(x,y)) continue;
            for(int sign=-1;sign<=1;sign+=2)
            {
                if(sign==1 ? floor(x+1,y):floor(x,y+1)) continue;
                bool open=map.Room.HasOpening(x,y,x+(sign>0 ? 1:0),y+(sign<0 ? 1:0));
                for(int d=0;d<16;d++)
                {
                    int u=X(x,y)+(sign<0 ? -1-d:d),v=Y(x,y)+8-(d+1)/2;
                    Bar(u,v,1,16,colors.Shadow);
                    if(!open) Bar(u,v,1,1,colors.Trim);
                    Bar(u,v+2,1,9,sign<0?colors.Wall:colors.Joint);
                    Bar(u,v+8,1,2,colors.Shadow);
                    if(d%8==0) Bar(u,v+3,1,6,colors.Shadow);
                    if(biome==BiomeType.HallOfTartarus && d%8==4)
                        Bar(u,v+10,1,3+(x+y)%3,0xba492a);
                }
            }
        }
        HallFloor(map,biome,ox,oy);

        // Front edges remain low, back walls rise from the same boundary. Never
        // close the entrance/exit over the door sprite.
        for(int d=0;d<map.Width+map.Height-1;d++)
        for(int x=0;x<map.Width;x++)
        {
            int y=d-x;
            if(!floor(x,y)) continue;
            int u=X(x,y),v=Y(x,y);
            for(int s=-1;s<=1;s+=2)
            {
                int nx=x-(s<0?1:0),ny=y-(s>0?1:0);
                if(!floor(nx,ny) && !map.Room.HasOpening(x,y,nx,ny))
                {
                    for(int i=0;i<16;i++)
                    {
                        int px=u+(s<0 ? -1-i:i),py=v-8+(i+1)/2;
                        Bar(px,py-16,1,16,colors.Shadow);
                        Bar(px,py-12,1,11,colors.Wall);
                        Bar(px,py-6,1,1,colors.Shadow);
                        Bar(px,py-5,1,1,colors.Joint);
                        if(i is 0 or 8) Bar(px,py-5,1,4,colors.Shadow);
                        if(i is 4 or 12) Bar(px,py-12,1,6,colors.Shadow);
                        Bar(px,py-15,1,2,colors.Trim);
                        if(i%8!=0) Bar(px,py-15,1,1,colors.Edge);
                        if(biome==BiomeType.HallOfTartarus && i==6) Bar(px,py-10,1,5,colors.Gem);
                        if(biome==BiomeType.SunkenTemple && i%8==3) Bar(px,py-12,1,10,Chalk);
                    }
                    if((x+y)%3==1)
                    {
                        Box(u+s*8-2,v-14,5,7,colors.Shadow);
                        Bar(u+s*8-1,v-13,3,3,colors.Gem);Bar(u+s*8,v-13,1,2,Cream);
                        Glow(u+s*8,v-12,16,colors.Gem,.38);
                    }
                }
            }
        }
        for(int x=0;x<map.Width;x++)
        for(int y=0;y<map.Height;y++)
            if(map.IsPillar(x,y)) Glow(X(x,y),Y(x,y)-5,43,colors.Gem,.48);
    }

    private void CavernDepth(int ox,int mid,BiomeType biome)
    {
        int baseShade=biome switch
        {
            BiomeType.Training=>8, BiomeType.SunkenTemple=>15,
            BiomeType.HallOfTartarus=>28, _=>24
        };
        for(int y=0;y<h;y++)
        for(int x=0;x<w;x++)
        {
            double dx=(x-ox)/235d,dy=(y-mid)/146d;
            double depth=Math.Clamp(dx*dx+dy*dy-.50,0,1.8);
            int amount=(int)(baseShade+depth*83);
            int color=pixels[y*w+x],lit=256-amount;
            int r=(((color>>16)&255)*lit+13*amount)>>8;
            int g=(((color>>8)&255)*lit+10*amount)>>8;
            int b=((color&255)*lit+23*amount)>>8;
            pixels[y*w+x]=unchecked((int)0xff000000)|(r<<16)|(g<<8)|b;
        }
    }

    private void Glow(int cx,int cy,int r,int tint,double strength)
    {
        for(int y=Math.Max(0,cy-r);y<Math.Min(h,cy+r+1);y++)
        for(int x=Math.Max(0,cx-r);x<Math.Min(w,cx+r+1);x++)
        {
            double dist=Math.Sqrt((x-cx)*(x-cx)+(y-cy)*(y-cy))/r;
            if(dist>=1) continue;
            int k=(int)(strength*256*(1-dist)*(1-dist));
            int rgb=pixels[y*w+x],value=unchecked((int)0xff000000);
            for(int i=0;i<24;i+=8)
                value|=((((rgb>>i)&255)*(256-k)+((tint>>i)&255)*k)>>8)<<i;
            pixels[y*w+x]=value;
        }
    }

    private void HallBeyond(BiomeType biome,int ox,int mid)
    {
        if(biome==BiomeType.Training) { Courtyard(ox,mid);return; }
        if(biome==BiomeType.CrystalMine) { MineBeyond(ox,mid);return; }
        if(biome==BiomeType.HallOfTartarus) { TartarusBeyond(ox,mid);return; }
        Bar(0,0,w,h,0x1d192c);
        // Distant arches follow the origin on camera pan.
        for(int i=-10;i<=10;i++)
        {
            int x=ox+57*i;
            int offset=4*Math.Abs(i%3);
            int color=0x332c48;
            Box(x-28,mid-158+offset,57,195,color,0x28213d);
            Oval(x,mid-104+offset,21,27,0x1d192c);
            Bar(x-21,mid-105+offset,43,143,0x1d192c);
            {
                for(int j=0;j<4;j++) Bar(x-16+j*9,mid-114,2,152,0x2b243f);
                Bar(x-26,mid-104,53,4,0x493655);
                if(i%2==0) { Bar(x-5,mid-101,11,26,0x844043);Bar(x-4,mid-100,1,23,Ochre); }
            }
        }
        for(int j=0;j<9;j++)
        {
            int y=mid+26+11*j;
            Bar(0,y,w,12,0x241d37);
            Bar(0,y,w,2,0x372d48);
            for(int i=0;i<20;i++) Bar(ox-410+i*45+(j%2)*18,y,2,11,Abyss);
        }
        for(int s=-1;s<=1;s+=2)
        {
            int x=ox+s*170;
            for(int i=0;i<8;i++)
            {
                int y=mid-85+i*19;
                Box(x-11,y,23,20,0x493c56,Abyss);
                Bar(x-9,y+1,5,17,Slate);
                Bar(x-11,y+2,23,3,Granite);
            }
            Box(x-16,mid-88,33,12,Slate);
            Bar(x-15,mid-87,31,2,Rim);
            for(int k=0;k<12;k++) Bar(x-8+k/2,mid+4+k,17-k,2,0xa04249);
            Box(x-10,mid-65,21,70,0x9c414b);
            Bar(x-7,mid-64,1,70,Honey);Bar(x+7,mid-64,1,70,Honey);
            for(int i=-1;i<=1;i+=2)
            {
                Ray(x,mid-52,i*6,10,Cream);Ray(x,mid-32,i*6,-10,Cream);
            }
            foreach(int i in new[]{-1,1})
            {
                Ray(x+i*7,mid+23,-i*6,7,0x765060);
                Box(x-10,mid+29,21,6,0x7d5665);
            }
            Box(x-11,mid+35,23,5,0xa56045);
            for(int j=0;j<4;j++) {Oval(x+j*5-7,mid+32-j%2*4,4,5,Sun);Oval(x+j*5-7,mid+33-j%2*4,2,4,Cream);}
            Glow(x,mid+29,33,Sun,.52);
            Box(x-14,mid+63,29,6,Slate);Bar(x-13,mid+64,27,1,Rim);
        }
    }
}
