using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    internal void ThresholdTile(SealRoom room,int kind,bool bridge,int edges,bool blocked)
    {
        var g=Glaze(room);
        VaultTile(room,kind,false,false);
        if(bridge)
        {
            if(room==SealRoom.Foundry)
            {
                Bar(0,0,w,h,g.Edge);
                for(int j=0;j<4;j++)
                {
                    Bar(0,j*4,w,3,g.Dark);
                    Bar(0,j*4,w,1,g.Top);
                    Bar(2,j*4,2,2,g.Trim);Bar(w-4,j*4,2,2,g.Trim);
                    Bar(5+j*3%7,j*4+3,4,1,g.Accent);
                }
            }
            else
            {
                Bar(1,1,w-2,h-2,0xe9e1d4);
                for(int i=1;i<4;i++) Bar(i*4,1,1,h-2,0xb9b8cb);
                Bar(1,1,w-2,1,Chalk);
            }
        }
        if((edges&1)!=0){Bar(0,0,w,3,g.Edge);Bar(0,1,w,1,g.Accent);}
        if((edges&2)!=0){Bar(0,h-3,w,3,g.Edge);Bar(0,h-3,w,1,g.Trim);}
        if((edges&4)!=0){Bar(0,0,2,h,g.Edge);Bar(1,0,1,h,g.Trim);}
        if((edges&8)!=0){Bar(w-2,0,2,h,g.Edge);Bar(w-2,0,1,h,g.Trim);}
        if(blocked)
        {
            Bar(0,0,w,h,g.Dark);
            for(int i=0;i<4;i++) Bar(i*4,0,1,h,g.Trim);
            for(int i=0;i<2;i++) Ray(i*15,1,15-i*30,13,g.Edge,2);
            Box(5,5,7,7,g.Trim,g.Edge);Bar(7,7,3,3,g.Accent);
        }
    }

    internal void PortalPillar(SealRoom room,int phase)
    {
        var g=Glaze(room);
        Box(2,27,24,11,g.Dark,g.Edge);
        Box(5,10,18,22,g.Face,g.Edge);
        Bar(7,11,3,20,g.Top);
        Bar(18,11,3,20,g.Dark);
        Box(1,8,26,6,g.Trim,g.Edge);
        Box(2,29,24,5,g.Trim,g.Edge);
        Box(11,14,6,13,g.Accent,g.Edge);
        Bar(3,9,21,1,g.Top);
        PlaceSprite(6,-2,16,22,a=>a.VaultLamp(room,phase));
    }

    internal void ReturnLift(int phase)
    {
        Box(5,5,47,45,0x211c2c,Abyss);
        for(int i=0;i<5;i++)
        {
            int y=39+i*3;
            Box(10-i,y,37+2*i,4,0x844a3d,Abyss);
            Bar(12-i,y+1,33+2*i,1,0xc68242);
        }
        for(int j=0;j<2;j++)
        {
            int post=3+j*41;
            Box(post,5,10,42,0x563443,0x100d18);
            for(int k=0;k<4;k++) Box(post-2,9+10*k,14,4,Oak,Ink);
            for(int k=0;k<6;k++) Box(post+(j==0?12:-9),8+5*k,6,7,0x171421,0x966347);
            PlaceSprite(post-4,9,16,22,a=>a.FireVent(phase));
        }
        Box(0,6,56,8,0x6a3641,Abyss);
        Bar(1,7,54,1,Honey);
        for(int j=0;j<8;j++)
        {
            double a=phase*Math.PI/16+j*Math.PI/4;
            Box(26+(int)(8*Math.Cos(a)),8+(int)(8*Math.Sin(a)),5,5,Oak,Abyss);
        }
        Oval(28,10,8,8,Abyss);Oval(28,10,7,7,Honey);Oval(28,10,5,5,0x69313c);
        Box(26,8,5,5,0xffdb94,Ink);
        for(int k=0;k<3;k++) for(int j=-3;j<=3;j++)
            Bar(28+j,18+6*k+Math.Abs(j),1,2,k==phase%3?Cream:0xb76a48);
    }

    internal void BellTower(bool active,int phase)
    {
        for(int i=0;i<5;i++)
        {
            Box(1+i*3,45-i*4,49-6*i,5,SkyStone,SkyInk);Bar(3+i*3,46-i*4,44-6*i,1,Chalk);
        }
        Box(11,9,29,22,0x354968,SkyInk);
        if(active)
        {
            for(int k=0;k<8;k++)
            {
                Bar(14,28-2*k,23,2,0x64bfbb);
                Bar(14,28-2*k,23,1,(k+phase)%4==0?Chalk:0x9addd6);
            }
        }
        for(int i=0;i<2;i++)
        {
            int x=5+i*35;
            Box(x,9,6,33,SkyStone,SkyInk);
            Bar(x+1,12,2,27,Chalk);Box(x-1,31,8,5,Honey,SkyInk);
            Box(x-2,9,10,5,Honey,SkyInk);
        }
        for(int i=0;i<9;i++)
        {
            Bar(24-2*i,i,3+4*i,1,SkyInk);
            Bar(25-2*i,i+1,1+4*i,1,SkyGold);
        }
        Bar(4,8,43,3,SkyInk);Bar(5,8,41,1,Chalk);
        if(active) SkySeal(25,11,2);
        else
        {
            Oval(25,15,7,6,Oak);Box(18,15,15,8,Honey,Wood);Bar(20,14,3,7,Cream);
            Box(16,21,19,4,SkyGold,Ink);Box(23,24,5,4,Honey,Wood);
        }
    }

    internal void Mechanism(bool sky,bool open,int phase)
    {
        Box(2,26,77,13,sky?SkyStone:Mortar,Abyss);
        Box(0,35,81,6,sky?SkyStone:Slate,Abyss);
        Bar(2,36,77,1,sky?Chalk:Oak);
        if(sky)
        {
            for(int j=0;j<3;j++)
            {
                int x=14+j*26;
                Box(x-2,10,5,21,SkyGold,SkyInk);
                SkySeal(x,16-Math.Abs(j-1)*3,GateTrial.Frieze[j]);
                if(open) Bar(x-4,30,9,2,0x99ffe5);
            }
        }
        else
        {
            Box(6,15,70,10,0x6a3641,Abyss);Bar(8,16,65,2,Oak);
            for(int i=0;i<4;i++)
            {
                int x=12+i*19;
                Box(x-3,8,7,29,0x9b5337,Abyss);
                Oval(x,17,8,8,Abyss);Oval(x,17,7,7,Oak);Oval(x,17,5,5,Mortar);
                Bar(x-6,16,13,2,Honey);Bar(x-1,11,2,13,Honey);
                Box(x-2,15,5,5,0xa24e2d,Abyss);
                Bar(x-2,29,5,3,open?SeaLight:(phase+i)%3==0?Cream:Sun);
            }
        }
    }

    internal void CircleSeal(bool stone,bool light,bool fire,bool active,int phase)
    {
        for(int r=42;r>=30;r-=3)
            Oval(43,27,r,r*5/8,r==42?Abyss:r==39?0x926247:r==36?0x30293b:r==33?(active?0x8befd3:Oak):0x352c49);
        for(int i=0;i<16;i++)
        {
            double a=2*Math.PI*i/16;
            int x=43+(int)(37*Math.Cos(a)),y=27+(int)(23*Math.Sin(a));
            Bar(x-1,y-1,3,3,active && (i+phase)%4==0 ? Chalk:Honey);
        }
        foreach(var (x,y,lit,c) in new[]{(43,10,stone,Honey),(20,38,light,0x99f4ef),(66,38,fire,0xff7846)})
        {
            Ray(43,27,x-43,y-27,lit?c:Slate,2);
            Oval(x,y,7,7,Abyss);Oval(x,y,6,6,lit?c:Slate);Oval(x,y,4,4,lit?0x443446:Mortar);
            if(lit){Bar(x-1,y-4,3,9,c);Bar(x-3,y-1,7,3,c);}
        }
        Oval(43,27,9,9,0x170e28);
        for(int i=-6;i<=6;i++)
        {
            int r=(6-Math.Abs(i))*2/3;
            Bar(43-r,27+i,1+2*r,1,active?0x7affde:Slate);
        }
    }

    internal void EchoGate(SealRoom room,bool open,int phase)
    {
        var g=Glaze(room);
        PlaceSprite(8,16,33,34,a=>a.Gate(open));
        for(int j=0;j<2;j++)
        {
            int x=j*38;
            Box(x,17,11,31,g.Dark,g.Edge);Bar(x+2,18,3,28,g.Face);
            Box(x,24,11,5,g.Trim,g.Edge);Box(x,39,11,5,g.Trim,g.Edge);
            PlaceSprite(x-3,1,16,22,a=>a.VaultLamp(room,phase));
        }
        Box(7,11,35,9,g.Trim,g.Edge);Bar(8,12,33,2,g.Top);
        if(room==SealRoom.Ancient)
        {
            Halo(24,12,11,g.Accent);Halo(24,12,9,g.Trim);
            for(int i=-7;i<=7;i++){int r=(7-Math.Abs(i))*2/3;Bar(24-r,i+12,r*2+1,1,open?g.Accent:0xb24257);}
        }
        else if(room is SealRoom.Choir or SealRoom.Prism) SkySeal(24,12,room==SealRoom.Choir?1:0);
        else
        {
            Box(17,5,15,13,0x352432,Abyss);
            Bar(20,7,9,2,g.Trim);
            for(int i=0;i<3;i++) Bar(20+3*i,10,2,5,open?SeaLight:Sun);
        }
    }

    internal void HeartGarden(bool singing,int phase)
    {
        Oval(34,21,31,9,Ink);Oval(34,19,30,9,Stone);Oval(34,18,27,8,singing?0x1d5262:Deep);
        if(singing)
        {
            Oval(34,18,21,5,0x78d6cf);Oval(34,18,17,4,0x3c868f);
            for(int i=0;i<5;i++)
            {
                int x=16+i*9,y=13-((i*3+phase)%10);
                Bar(x-1,y,3,1,Chalk);Bar(x,y-2,1,5,SeaLight);
            }
        }
        else for(int i=0;i<11;i++)
        {
            int x=12+i*4,y=12+i%3*3-((i+phase)%4==1?1:0);
            Bar(x,y,2,6,Leaf);Bar(x-2,y+3,3,2,Lime);
            Oval(x,y,3,2,i%2==0?0xc287d7:0xff9d42);Bar(x-1,y,2,2,Cream);
        }
    }
}
