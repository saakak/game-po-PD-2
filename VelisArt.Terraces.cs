using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    private const int SkyInk=0x505586, SkyStone=0xa6a7c7, SkyGold=0xffc66d;

    private void SkySeal(int x,int y,int glyph)
    {
        int glass=glyph switch {0=>0xa94e61,1=>0x464590,_=>0x177295};
        Oval(x,y,11,11,SkyInk);
        Oval(x,y,10,10,SkyGold);
        Oval(x,y,9,9,glass);
        if(glyph==1)
        {
            Oval(x-1,y,6,6,0xc0f4ff);
            Oval(x+2,y-2,5,5,glass);
            Bar(x+4,y-3,1,3,Chalk);Bar(x+3,y-2,3,1,Chalk);
        }
        else if(glyph==2)
        {
            for(int i=-7;i<=7;i++)
            {
                int r=7-Math.Abs(i);
                r=r*r/7;
                Bar(x-r,y+i,2*r+1,1,0x68eceb);
            }
            Bar(x-4,y,9,1,Chalk);Bar(x,y-4,1,9,Chalk);
        }
        else
        {
            for(int i=-1;i<=1;i++)
            for(int j=-1;j<=1;j++)
                if(i!=0||j!=0) Ray(x+i*5,y+j*5,i,j,SkyGold);
            Oval(x,y,4,4,Honey);Oval(x,y,3,3,0xfff4bd);
        }
    }

    internal static System.Windows.Media.Imaging.BitmapSource SealIcon(int glyph)
    {
        var a=new VelisArt(23,23);
        a.SkySeal(11,11,glyph);
        return a.Image();
    }

    private void CelestialLamp(int phase)
    {
        int rise=phase==3?1:phase;
        Box(1,17,14,5,0xe3c082,SkyInk);
        Box(4,13,8,5,0xfff3d9,SkyInk);
        Ray(1,9,5,5,SkyInk,2);
        Ray(13,9,-5,5,SkyInk,2);
        Bar(1,8,2,3,Honey);Bar(13,8,2,3,Honey);
        for(int i=-5;i<=5;i++)
        {
            int r=(5-Math.Abs(i))*3/4;
            int y=7-rise+i;
            Bar(7-r,y,2*r+2,1,0x345892);
            Bar(8-r,y,r,1,0x83ffeb);
            Bar(8,y,r,1,0x37adcd);
        }
        Bar(7,6-rise,1,2,Chalk);
    }

    private void Wisps(int x,int y,int tone,int light,int k)
    {
        for(int n=-2;n<=2;n++)
        {
            int r=10+Math.Abs((3*k+7*n)%13);
            int cloud=x+16*n;
            Oval(cloud,y,r+3,r*3/4,tone);
            Oval(cloud-r/5,y-r/4,r,r/2,light);
        }
        Bar(x-53,y+6,107,6,tone);
        Bar(x-32,y+16,41,2,tone);
        Bar(x+14,y+16,9,2,light);
    }

    private void TerracesBeyond(int ox,int mid,bool inscription)
    {
        Bar(0,0,w,h,0x303c69);
        for(int j=0;j<4;j++)
        {
            int y=mid-112+24*j;
            int sky=j switch {0=>0x485888,1=>0x666d95,2=>0x9b86a4,_=>0xd79c9e};
            Bar(0,y,w,27,sky);
        }
        Glow(ox+88,mid-100,71,0xffe6bc,.57);
        Oval(ox+88,mid-100,15,15,0xffefb8);
        for(int i=-6;i<=6;i++)
        {
            int x=ox+i*94;
            Wisps(x,mid-67+14*(i%3),0x7679a1,0xffcfb9,i);
            Wisps(x-47,mid+28-7*(i%2),0x515e8a,0xa693b3,i+4);
            Wisps(x+15,mid+59+8*(i%3),0x766c94,0xe2b7c1,i+2);
        }
        // Aqueduct and distant city spires below the playable terrace.
        for(int i=-10;i<=10;i++)
        {
            int x=ox+57*i;
            int y=mid-36+8*(i%3);
            Box(x-10,y-27,21,64,0x76719b,0x564f7e);
            for(int k=0;k<12;k++) Bar(x-k,y-47+k*2,2*k+1,2,0x494678);
            Bar(x-2,y-46,2,20,0xffd69a);
            Bar(x-6,y-19,4,16,0x4c4678);
            Bar(x+3,y-19,4,16,0x4c4678);
            Bar(x-8,mid-6,16,105,0x484477);
            Bar(x-7,mid-6,6,105,0x6a6696);
            for(int j=0;j<10;j++) Bar(x-23+j,mid-3+j*2,46-2*j,2,0x484477);
        }
        Bar(0,mid-12,w,9,0x87819c);Bar(0,mid-9,w,3,0xd29b96);
        for(int s=-1;s<=1;s+=2)
        {
            int x=ox+170*s, bottom=mid+56;
            for(int j=0;j<4;j++)
            {
                int r=46-j*5;
                Box(x-r,bottom-j*7,2*r+1,9,SkyStone,SkyInk);
                Bar(x-r+1,bottom-j*7+1,2*r-1,3,0xffeed5);
                Bar(x-r+1,bottom-j*7+4,2*r-1,1,0xe1a873);
            }
            for(int i=-1;i<=1;i+=2)
            {
                int u=x+18*i;
                Box(u-8,mid-76,17,109,0xdeddec,SkyInk);
                Bar(u-5,mid-75,4,107,0xfff5dc);
                Bar(u+4,mid-75,3,107,SkyStone);
                for(int j=0;j<3;j++)
                {
                    Box(u-10,mid+17+5*j,21,6,0xe3d7c8,SkyInk);
                    Bar(u-9,mid+18+5*j,19,1,0xfff6dc);
                }
                Box(u-9,mid-68,19,6,SkyGold,SkyInk);
            }
            // Stained glass in a pointed arch.
            int glass=s<0?0xaf78bc:0x42c6d6;
            for(int k=0;k<=32;k++)
            {
                int r=Math.Min(30,k*2/3);
                Bar(x-r,mid-108+k,2*r+1,2,SkyInk);
                if(r>2) Bar(x-r+2,mid-108+k,2*r-3,1,0xffedcd);
                if(r>6) Bar(x-r+6,mid-108+k,2*r-11,1,glass);
            }
            Box(x-30,mid-78,61,9,0xffedcd,SkyInk);
            Bar(x-29,mid-77,59,2,SkyGold);
            Box(x-11,mid-69,23,71,glass,SkyInk);
            for(int j=0;j<4;j++)
            {
                int y=mid-68+j*17;
                for(int i=-1;i<=1;i+=2)
                {
                    Ray(x,y,10*i,8,0xffe6a1);
                    Ray(x,y+16,10*i,-8,0xffe6a1);
                }
                Oval(x,y+8,4,4,s>0?0x70eddf:0xf9a8b1);
                Bar(x-1,y+7,2,3,Chalk);
            }
            Glow(x,mid-32,59,s<0?0xff93cc:0x84f6ff,.42);
            for(int i=0;i<5;i++)
            {
                int u=x-17+8*i;
                Bar(u,mid+1,4,14+i%3*3,i%2==0?glass:0xe4ddf5);
            }
            Wisps(x,mid+69,0x696895,0xedbcba,s+6);
        }
        for(int i=-7;i<=7;i++)
        {
            Wisps(ox+95*i,mid+116-6*Math.Abs(i),0x565888,0x9388b2,i+3);
            Wisps(ox+95*i+37,mid+145-8*Math.Abs(i),0x494877,0x75709b,i+2);
        }
        if(inscription)
        {
            int y=mid-102;
            Box(ox-46,y-4,93,9,SkyGold,SkyInk);
            for(int j=0;j<3;j++) SkySeal(ox+(j-1)*26,y,GateTrial.Frieze[j]);
        }
    }
}
