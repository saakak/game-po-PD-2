using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // One small native sprite per tile. The same palette is used for the
    // walkable terraces (16 px) and the close-up tactical board (20 px).
    private readonly record struct Inlay(int Edge,int Dark,int Face,int Top,int Trim,int Accent);
    private static Inlay Glaze(SealRoom room) => room switch
    {
        SealRoom.Choir=>new(0x394564,0x59628b,0x9eaacc,0xe3e5e1,0x698aa5,0xffd989),
        SealRoom.Prism=>new(0x393855,0x605883,0xb7afca,0xf5ebdf,0x7284a5,0x72eff0),
        SealRoom.Foundry=>new(0x170f20,0x2d2330,0x513438,0x775046,0xbb5c34,0xff9a47),
        SealRoom.Ember=>new(0x190f21,0x30212e,0x47343e,0x745051,0x994330,0xff6435),
        SealRoom.Ancient=>new(0x100f21,0x28213c,0x423753,0x60536a,0x907051,0x68f9d5),
        _=>new(0x191521,0x37293a,0x594247,0x876052,0xb97949,0xffc762)
    };

    internal void VaultTile(SealRoom room,int kind,bool solid,bool pillar)
    {
        var g=Glaze(room);
        int n=w/2;
        if(!solid)
        {
            Bar(0,0,w,h,g.Dark);
            Bar(0,0,w-1,h-1,g.Face);
            Bar(1,0,w-3,1,g.Top);
            Bar(0,1,1,h-3,g.Top);
            Bar(w-2,h-2,2,2,g.Dark);
            if(kind is 2 or 5 or 8)
            {
                Bar(2,1,3+kind/2,1,g.Top);
                Bar(n+1,h-4,2,1,g.Dark);
                Bar(n+3,h-5,1,1,g.Dark);
            }
            if(kind is 1 or 7)
            {
                if(room is SealRoom.Foundry or SealRoom.Ember)
                {
                    Box(3,n-3,w-6,7,g.Edge,g.Dark);
                    for(int i=4;i<w-4;i+=3) Bar(i,n-2,1,5,kind==1?g.Trim:g.Top);
                }
                else
                {
                    for(int i=0;i<4;i++)
                    {
                        int dx=i%2==0?1:-1,dy=i<2?1:-1;
                        Ray(n-1,n-1-5*dy,dx*5,dy*5,g.Top);
                    }
                    Bar(n-2,n-2,3,3,g.Trim);
                    Bar(n-1,n-1,1,1,g.Top);
                }
            }
            if(kind==9 && room==SealRoom.Ancient)
            {
                Bar(3,n-1,w-7,1,g.Trim);
                Bar(n-2,n-3,3,5,g.Trim);
                Bar(n-1,n-2,1,3,g.Accent);
            }
            return;
        }
        Bar(0,0,w,h,g.Edge);
        for(int i=0;i<3;i++)
        {
            int v=i*6;
            for(int j=-1;j<3;j++)
            {
                int x=j*11+((i+kind)%2)*5;
                Bar(x,v,10,5,g.Dark);Bar(x,v,10,1,g.Trim);Bar(x+1,v+1,3,1,g.Face);
            }
        }
        if(!pillar)
        {
            Bar(0,0,w-1,2,g.Top);Bar(0,2,w-1,2,g.Trim);
            if(room==SealRoom.Foundry || room==SealRoom.Ember)
                for(int i=0;i<3;i++) Bar(w/6+i*(w/3),h/2,1,h/3,g.Accent);
            return;
        }
        Box(n-6,4,13,h-5,g.Face,g.Edge);
        Bar(n-4,4,2,h-6,g.Top);Bar(n+3,4,2,h-5,g.Dark);
        Box(1,0,w-2,6,g.Trim,g.Edge);Bar(3,1,w-6,2,g.Top);
        Box(1,h-5,w-2,5,g.Trim,g.Edge);
        Box(n-2,n-3,5,6,g.Accent,g.Edge);
    }

    internal void VaultLamp(SealRoom room,int phase)
    {
        if(room is SealRoom.Choir or SealRoom.Prism) CelestialLamp(phase);
        else if(room is SealRoom.Foundry or SealRoom.Ember) FireVent(phase);
        else if(room==SealRoom.Ancient) CrystalLight(phase);
        else Torch(phase);
    }

    private void Halo(int x,int y,int r,int color)
    {
        for(int i=0;i<400;i++)
        {
            double a=2*Math.PI*i/400;
            Bar(x+(int)Math.Round(r*Math.Cos(a)),y+(int)Math.Round(r*Math.Sin(a)),1,1,color);
        }
    }

    internal void VaultVista(SealRoom room)
    {
        int cx=w/2,cy=h/2;
        if(room is SealRoom.Choir or SealRoom.Prism)
        {
            TerracesBeyond(cx,cy,false);
            if(room==SealRoom.Choir)
            {
                foreach(int sign in new[]{-1,1})
                for(int j=0;j<4;j++)
                {
                    int x=cx+sign*(153+15*j);
                    int length=34+(j%3)*15;
                    Box(x-3,cy-124,7,length,SkyStone,SkyInk);Bar(x-1,cy-122,2,length-4,Chalk);
                    Box(x-5,cy-126+length,11,5,SkyGold,SkyInk);
                    Bar(x,cy-121+length,1,18,SkyGold);
                    Oval(x,cy-103+length,3,4,SeaLight);
                }
            }
            else
            {
                for(int i=0;i<3;i++) SkySeal(cx+(i-1)*25,cy-107,GateTrial.Frieze[i]);
                for(int side=-1;side<=1;side+=2)
                for(int i=0;i<5;i++)
                {
                    int x=cx+side*(143+i*12),y=cy+64+i%3*8;
                    Box(x-2,y,4,24,SeaShade,SkyInk);
                    for(int j=-3;j<=3;j++) Oval(x+j,y-Math.Abs(j*2),3,3,i%2==0?0xffba9b:0xec87a6);
                    Glow(x,y,21,0xffc188,.46);
                }
            }
            return;
        }
        if(room is SealRoom.Foundry or SealRoom.Ember)
        {
            TartarusBeyond(cx,cy);
            if(room==SealRoom.Foundry)
            {
                for(int s=-1;s<=1;s+=2)
                for(int j=0;j<3;j++)
                {
                    int x=cx+s*(147+j*24),y=cy-88+j*18;
                    for(int k=0;k<11;k++) Box(x-3,y-k*9,8,12,0x311a2c,0x9b4838);
                    Box(x-9,y,20,19,0x5d2d30,Abyss);
                    Box(x-12,y+15,26,6,0xb36338,Abyss);
                    Bar(x-7,y+7,15,2,0xff913c);
                    Glow(x,y+15,29,Sun,.35);
                }
            }
            else
            {
                for(int s=-1;s<=1;s+=2)
                for(int j=0;j<4;j++)
                {
                    int x=cx+s*(137+16*j);
                    int top=cy-108+j*16;
                    Ray(x,top,0,164,0x932933,6);
                    Ray(x+1,top+2,0,155,0xfc5420,4);
                    Ray(x+1,top+12,0,133,Honey);
                    Glow(x,cy,32,Sun,.31);
                }
            }
            return;
        }
        if(room==SealRoom.Stone)
        {
            Belfry();
            for(int s=-1;s<=1;s+=2)
            for(int j=0;j<3;j++)
                PlaceSprite(cx+s*(146+j*18)-8,cy-99+(j%2)*12,16,40,a=>a.Banner());
            return;
        }
        // The two circles on the door repeat the two bells in the city.
        Bar(0,0,w,h,0x0b0c1a);
        for(int i=0;i<120;i++)
        {
            int u=(i*293+i*i*3)%w,v=(i*57+i*i*7)%h;
            Bar(u,v,1,1,i%4==0?0x976f69:0x45406b);
        }
        for(int s=-1;s<=1;s+=2)
        {
            int u=cx+s*169;
            for(int i=-3;i<=3;i++)
            {
                int x=u+i*15,v=cy+52+3*i*i;
                Box(x-7,v,15,h,0x231b38,0x0e0e22);
                Bar(x-5,v+2,11,3,0x544366);Bar(x-4,v+5,3,h,0x372752);
                Ray(x-5,v+11,4,24,0x875744);
                Ray(x-1,v+35,-3,19,0x61b8aa);
                Bar(x,0,1,cy-56-i*i*3,0x674161);
            }
            Glow(u,cy-7,68,0x006d7e,.48);
            foreach(int r in new[]{32,34,41,44}) Halo(u,cy-7,r,r==34?0x77edcc:0x906337);
            for(int k=0;k<12;k++)
            {
                double a=k*Math.PI/6;
                int x=u+(int)(38*Math.Cos(a)),y=cy-7+(int)(38*Math.Sin(a));
                Box(x-2,y-2,5,5,k%3==0?Honey:0x75b9bc,Abyss);
            }
            for(int i=-21;i<=21;i++)
            {
                int v=21-Math.Abs(i);
                int r=v*2/3;
                Bar(u-r,cy-7+i,2*r+1,1,0x227985);
                Bar(u-r,cy-7+i,r,1,0x55ddc5);
                Bar(u-r,cy-7+i,1,1,Chalk);
                Bar(u,cy-7+i,1,1,0xbffff1);
            }
            Glow(u,cy-7,36,0x50ffd2,.3);
        }
    }

    internal void VaultFoe(SealRoom room,bool raised,bool enraged)=>VaultFoe(room,raised?3:0,enraged);
    internal void VaultFoe(SealRoom room,int pose,bool enraged)
    {
        bool raised=pose==3;
        if(room==SealRoom.Ancient)
        {
            // A hollow crown, a robe of strips, and a stolen bell in place of a face.
            int light=enraged?0xff875c:0x6ffbdc;
            Halo(20,14,13,0xa27b4f);
            for(int i=-3;i<=3;i++)
            {
                int x=18+i*3;
                Box(x,15,5,20-Math.Abs(i)*2,0x332448,Abyss);
                Bar(x+1,21,1,10-Math.Abs(i)*2,0x745081);
                Bar(x+2,27-i*i/2,1,3,light);
            }
            for(int s=-1;s<=1;s+=2)
            {
                int x=20+14*s,y=raised?9:pose==4?28:22;
                Ray(20+8*s,18,6*s,y-18,0x120e1c,5);
                Box(x-4,y-3,8,8,0x4f4167,Ink);
                Box(x-4,y-3,8,4,Honey,Abyss);
                for(int j=-1;j<=1;j++) Bar(x+j*3-1,y-(raised?8:5)+Math.Abs(j),2,5,light);
                Ray(20+8*s,9,s*4,-8,Oak,2);
            }
            Box(10,6,21,14,0x18152b,Abyss);
            Box(9,8,23,9,0x18152b,Abyss);
            Box(10,6,21,5,Oak,Abyss);Bar(12,7,17,1,Honey);
            Box(17,2,7,8,light,Abyss);
            for(int s=-1;s<=1;s+=2){Bar(20+4*s-2,12,5,2,light);Bar(20+4*s,13,1,4,light);}
            Box(13,18,15,4,Oak,Abyss);Bar(15,19,11,1,Honey);
            Box(17,20,7,7,light,Abyss);Bar(19,22,2,2,Chalk);
            for(int s=-1;s<=1;s+=2)
            {
                Ray(20+7*s,10,2*s,6,0x69446c,2);
                Ray(20+8*s,18,-3*s,5,Honey);
                Bar(20+s*9,8,2,2,Gleam);
                for(int j=0;j<3;j++)Bar(20+s*(3+j),27+j,1,2,Brass);
            }
            Bar(19,26,3,2,BrassDark);Bar(19,25,3,2,light);
            Bar(19,4,2,2,Gleam);
            return;
        }
        if(room is SealRoom.Choir or SealRoom.Foundry)
            PlaceSprite(4,8,32,28,a=>a.Denizen(room==SealRoom.Choir?EnemyType.HaloArcher:EnemyType.IronReaver,pose));
        else Overlord(room switch {SealRoom.Stone=>BossType.AbyssMinotaur,SealRoom.Prism=>BossType.GorgonEuryale,_=>BossType.Cerberus},pose);
        if(enraged)
            for(int i=0;i<4;i++) Bar(9+i*7,4-2*(i%2),2,3,0xff9253);
    }
}
