using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // At pixel centres the 16 spans are 2,6,...,30,30,...,6,2. A diamond
    // owns exactly 256 samples. Its decorations cannot write to its neighbours.
    internal void HallFloor(GridManager map, BiomeType biome, int ox, int oy)
    {
        Stonework stone=Palette(biome);
        var tile=new VelisArt(32,16);
        for(int x=0;x<map.Width;x++)
        for(int y=0;y<map.Height;y++)
        {
            if(!map.HasSurface(x,y)) continue;
            tile.CutStone(map,x,y,biome,stone);
            int cx=ox+(x-y)*16,cy=oy+(x+y)*8;
            for(int j=0;j<16;j++)
            {
                int py=cy-8+j;
                if(py<0||py>=h) continue;
                int half=16-Math.Abs(j*2-15);
                int start=Math.Max(0,cx-half),end=Math.Min(w,cx+half);
                if(start<end) Array.Copy(tile.pixels,j*32+16+start-cx,pixels,py*w+start,end-start);
            }
        }
    }

    private void CutStone(GridManager map,int x,int y,BiomeType biome,Stonework c)
    {
        int seed=31*x+59*y+3*x*y+5*x*x+4*y*y;
        int tone=seed%5 is 1 or 3 ? c.Alt:c.Base;
        Bar(0,0,32,16,tone);
        bool shadeLeft=!map.HasSurface(x-1,y)&&!map.Room.HasOpening(x,y,x-1,y);
        bool shadeRight=!map.HasSurface(x,y-1)&&!map.Room.HasOpening(x,y,x,y-1);
        for(int i=0;i<8;i++)
        {
            int side=15-2*i;
            // Keep a single joint on the lower faces. Worn bevels catch
            // the light, while the top faces next to real walls stay in shadow.
            Bar(side,15-i,2,1,c.Joint);
            Bar(30-side,15-i,2,1,c.Joint);
            if(shadeLeft) Bar(side,i,5,1,c.Joint);
            else if((seed+i)%9>1) Bar(side,i,2,1,c.Edge);
            if(shadeRight) Bar(27-side,i,5,1,c.Joint);
            else if((seed-i)%13==3) Bar(30-side,i,2,1,c.Edge);
        }
        switch(seed%11)
        {
            case 2 or 5:
                Ray(10,4,4,2,c.Joint); Bar(14,6,4,1,c.Joint);
                Ray(17,6,3,2,c.Joint); Bar(18,8,2,1,c.Edge);
                if(seed%2==0) Ray(17,6,3,-2,c.Joint);
                break;
            case 4 or 9:
                Bar(9,8,3,1,c.Edge);Bar(14,7,1,1,c.Edge);
                Bar(18,10,5,1,c.Joint);Bar(20,11,2,1,c.Edge);
                break;
            case 7:
                Ray(20,12,-5,-2,c.Joint); Bar(12,10,4,1,c.Joint);
                Bar(11,11,3,1,c.Edge);
                break;
        }
        if(biome==BiomeType.Training)
        {
            Ray(8,4,14,7,c.Joint);
            Ray(10,8,5,2,c.Edge);
            Bar(17,4,2,1,c.Joint);Bar(8,8,2,1,c.Joint);
        }
        else if(biome==BiomeType.HallOfTartarus && seed%8==3)
        {
            Ray(5,9,6,-3,c.Shadow); Ray(11,6,5,3,c.Shadow);
            Ray(7,8,4,-2,Sun); Bar(12,7,2,1,Honey);
        }
        else if(biome==BiomeType.SunkenTemple && (x+y)%4==0)
        {
            for(int s=-1;s<=1;s+=2)
            {
                Ray(9,8,7,3*s,c.Trim);Ray(23,8,-7,3*s,c.Trim);
            }
            Bar(14,8,5,1,c.Gem);Bar(16,7,1,3,c.Gem);
        }
        else if(biome==BiomeType.CrystalMine && seed%6==1)
        {
            Ray(13,11,4,-2,0x467688); Bar(14,10,2,1,0x8bcbd9);
            Bar(19,8,2,1,0x7f85b1);
        }
        if(map.IsPillar(x,y))
        {
            Oval(16,8,10,5,c.Shadow);
            Oval(16,7,8,4,c.Trim);
            Oval(16,7,7,3,c.Wall);
        }
    }
}
