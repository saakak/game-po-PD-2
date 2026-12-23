namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    internal void CottageFloor(int index)
    {
        for(int i=0;i<2;i++)
        {
            int y=i*8;
            Bar(0,y,16,8,0x854633);
            Bar(0,y,16,7,(i+index)%2==0?0xc47847:0xbc6c40);
            Bar(0,y,16,1,0xdd9550);
            Bar((index*5+i*7)%12,y+4,4,1,0xad5d3b);
            if((index+i)%3==0) {Bar(0,y,1,7,Wood);Bar(2,y+2,1,1,Wood);}
        }
    }
    internal void Lintel(bool window)
    {
        Box(0,0,49,42,0xd78b56);
        Bar(1,6,47,24,0xf6c783);
        for(int x=0;x<48;x+=8) Box(x,32,9,10,Wood);
        Box(0,0,49,7,Wood);Bar(1,1,47,2,Honey);
        Box(0,3,6,39,Wood);Bar(1,6,1,32,Oak);
        if(window) Window(16,9);
        else
        {
            Box(15,13,22,12,Wood);Box(12,24,28,5,Oak);
            for(int i=0;i<6;i++) Bar(17+i*3,15+i%3,2,8-i%3,i%2==0?Honey:0x54968a);
        }
    }
    internal void Carpet()
    {
        for(int i=0;i<76;i+=4) Bar(i+3,0,2,48,Honey);
        Box(0,2,80,44,Brick);
        Box(3,5,74,38,Roof,Honey);
        Box(6,8,68,32,0xad4140,Brick);
        for(int i=0;i<4;i++)
        {
            int dx=i%2==0?1:-1, dy=i<2?1:-1;
            Ray(40,24+dy*12,dx*15,-dy*12,Honey,2);
            Ray(40,24+dy*7,dx*9,-dy*7,Sun);
        }
        foreach(int x in new[]{15,65}) Oval(x,24,3,3,Honey);
    }
    internal void Bed()
    {
        Box(0,1,36,43,Wood);Box(2,5,32,34,0xffd69a);
        Box(8,7,20,10,Cream,Oak);
        Box(2,16,32,22,0x38878b);Bar(4,17,28,4,0x86d2b6);
        Bar(4,29,28,2,0x57b8a6);
        Box(0,35,36,6,Oak);Bar(1,36,34,1,Honey);
        foreach(int x in new[]{0,30}) {Box(x,2,6,12,Oak);Box(x,33,6,12,Oak);}
    }
    internal void Desk()
    {
        foreach(int x in new[]{4,30}) Box(x,14,6,18,Wood);
        Box(0,9,40,16,Oak);Bar(1,10,38,2,Honey);
        Box(5,11,17,9,Cream);Bar(8,13,9,1,Oak);Bar(8,15,7,1,Oak);
        Box(29,6,6,10,Cream);Oval(32,3,2,3,Sun);Bar(31,2,2,3,Cream);
        Box(25,15,14,4,Wood);
    }
    internal void ThresholdDoor()
    {
        Box(0,0,48,30,Wood);
        for(int i=0;i<6;i++) {Bar(5,2+i*5,38,4,0x8e5039);Bar(5,i*5+2,38,1,Honey);}
        foreach(int x in new[]{0,40}) {Box(x,0,8,29,Oak);Bar(x+1,1,6,2,Honey);}
        for(int i=0;i<5;i++) Bar(16+i*2,9+i*2,16-i*4,2,Cream);
    }

    internal void TownHouse(int variant)
    {
        int baseRoof=variant switch {0=>0x33797e,1=>0xb34732,_=>0x874362};
        int shine=variant switch {0=>0x5ca994,1=>0xf4853f,_=>0xc56863};
        Box(3,37,74,49,0xffcc88);Bar(4,43,72,12,0xc17a54);
        for(int x=3;x<75;x+=9){Box(x,78,11,8,Stone);Bar(x+1,79,9,1,0xdeac8a);}
        foreach(int x in new[]{4,70}) {Box(x,50,6,34,Wood);Bar(x+1,51,2,30,Oak);}
        Chimney(variant==1?11:57,7,10);
        for(int j=0;j<6;j++)
        {
            int x=16-3*j,y=12+j*6;
            Bar(x-1,y,82-2*x,8,Ink);
            for(int n=x;n<80-x;n+=8)
            {
                int width=Math.Min(7,80-x-n);
                Bar(n,y+1,width,6,baseRoof);Bar(n,y+1,2,4,shine);
                Bar(n+1,y+5,width-2,1,shine);
            }
        }
        Box(13,9,54,5,baseRoof);Bar(14,10,52,1,shine);
        Box(0,48,80,6,Wood);Bar(1,49,78,1,Honey);
        Window(10,55);Window(49,55);
        Box(30,52,20,33,Wood);Box(33,54,14,28,Oak);
        for(int i=0;i<3;i++) Bar(35+i*4,56,1,24,Wood);
        Box(35,58,10,8,Cream);Bar(39,59,1,6,Ink);Box(42,72,4,4,Honey);
        Box(27,83,26,5,Stone);Bar(28,84,24,1,Cream);
        if(variant==0)
        {
            for(int j=0;j<15;j++) Bar(40-j,26+j,2*j+1,3,Wood);
            Box(24,41,32,7,Oak);Oval(40,38,6,6,Ink);Oval(40,38,4,4,Cream);
            Bar(40,34,1,5,Wood);Bar(40,38,3,1,Wood);
        }
        else if(variant==1)
        {
            for(int x=3;x<76;x+=8) {Box(x,46,9,11,x%16<8?Sun:Cream);Bar(x+1,47,7,2,Honey);}
        }
        else { Ivy(9,43,18);Ivy(15,43,10);Ivy(69,45,19); }
    }

    internal void Outcrop()
    {
        Oval(12,13,11,6,Deep);
        foreach(var (x,y,r) in new[]{(13,9,8),(6,12,5),(18,13,4)})
        {
            Oval(x,y,r,r-1,Ink);Oval(x,y,r-1,r-2,Mortar);
            Oval(x-1,y-1,r-2,r-3,Stone);
            Bar(x-r+3,y-r+2,r-1,1,0xd3b78d);
        }
        Bar(5,15,4,2,Leaf);Bar(7,14,2,2,Lime);Bar(14,16,5,1,Leaf);
    }

    internal void Fissure()
    {
        for(int i=0;i<6;i++)
        {
            int x=2+i*4,y=6+(i*5)%9;
            Ray(x,y,4,(i%2==0?5:-4),Ink);
            Ray(x,y+1,4,(i%2==0?5:-4),Abyss);
            Ray(x,y+2,4,(i%2==0?5:-4),0xff7846);
            if(i%2==1) Ray(x,y+1,-3,4,Ink);
        }
    }

    internal void Vigil(bool sealedGrate,int phase)
    {
        Oval(26,18,16,6,Ink);Oval(26,18,15,5,Granite);Oval(26,18,13,4,Abyss);
        for(int i=-2;i<=2;i++)
        {
            int height=Math.Abs(i)==2?4:6;
            Bar(25+5*i,18-height/2,2,height,0x966347);
            Bar(25+5*i,18-height/2,1,height,0xcd9360);
        }
        if(sealedGrate)
        {
            Bar(22,16,9,3,Ink);Bar(23,17,7,1,SeaLight);
            Glow(26,17,10,SeaLight,.42);
            return;
        }
        foreach(int i in new[]{-1,0,1})
        {
            int x=26+i*19,y=16+Math.Abs(i)*6;
            Box(x-4,y-5,9,6,Oak,Ink);Box(x-3,y-13,7,10,Honey,Ink);
            Box(x-4,y-13,9,3,Brick,Ink);Bar(x-1,y-14,3,1,Ink);
            Bar(x-1,y-9,3,4,(i+phase)%2==0?Cream:Sun);
            Glow(x,y-8,8,Sun,.42+.09*((phase+i+1)%3));
        }
    }

    internal void Knot(int phase)
    {
        int x=phase==3?6:5;
        Oval(5,5,5,4,Ink);Oval(5,5,4,3,SeaShade);
        Ray(3,4,5,2,SeaLight,2);
        Ray(5,8,x-5,7,Ink,5);Ray(x,14,4,4+phase%2,Ink,5);
        Ray(5,8,x-5,7,Turquoise,3);Ray(x,14,4,4+phase%2,Turquoise,3);
        Ray(2,7,-1,8,SeaLight,2);Bar(4,4,3,3,Honey);
    }

    internal void River(int shore)
    {
        Bar(0,0,16,16,0x2ba6a4);
        if(shore==2) return;
        for(int i=0;i<16;i++)
        {
            int n=i is >=3 and <=9 ? 1 : 0;
            void Edge(int width,int color)=>Bar(shore==0?0:16-width,i,width,1,color);
            Edge(10+n,0x43bfb2);Edge(6+n,0x64d3b8);Edge(4+n,0xb5eed0);
            Edge(2+n,Wood);Edge(1+n,Honey);
        }
    }

    internal void RiverMouth(int shore,int col,int row)
    {
        River(shore);
        // Follow the pixel shoreline instead of ending each strip of river
        // at the last rectangular tile. The sea beneath is animated separately.
        for(int i=0;i<16;i++)
        {
            int edge=Engine.Byways.Edge(col*16+i-8)-row*16+8;
            for(int j=Math.Max(0,edge);j<16;j++)pixels[j*16+i]=0;
            for(int j=Math.Max(0,edge-10);j<Math.Min(16,edge);j++)
            {
                int bank=shore==0?i:shore==1?15-i:16;
                if(bank>10)continue;
                int taper=(10+j-edge)*2;
                if(bank+taper<3)continue;
                Bar(i,j,1,1,bank+taper<6?0xB5EED0:bank+taper<10?0x43BFB2:0x2BA6A4);
            }
        }
    }

    internal void Rampart()
    {
        Bar(0,0,16,16,Ink);
        for(int i=0;i<2;i++)
        {
            Bar(1,i*8,14,7,Mortar);
            Bar(3,i*8,10,7,Stone);
            Bar(4,i*8,9,2,0xd6b28b);
            Bar(11,i*8+3,1,2,Slate);
        }
        Bar(1,10,2,5,Leaf);Bar(2,9,3,2,Lime);
    }

    internal void Chest()
    {
        Box(0,2,22,16,Wood);
        Box(0,1,22,8,Oak);Bar(2,2,18,2,Honey);
        foreach(int x in new[]{3,16}) Bar(x,2,2,15,Honey);
        Box(8,6,6,7,Honey);Bar(10,8,2,3,Ink);
    }
    internal void Board()
    {
        foreach(int x in new[]{4,28}) Box(x,10,5,25,Wood);
        Box(1,6,35,21,Oak);Box(3,8,31,16,Wood);
        for(int i=0;i<3;i++)
        {
            int x=5+i*9,y=9+i%2*3;
            Box(x,y,9,11,Cream);Bar(x+2,y+3,5,1,Oak);Bar(x+2,y+5,4,1,Oak);Bar(x+3,y+8,3,2,Roof);
        }
        for(int i=0;i<6;i++) Bar(6-i,i,25+2*i,2,i%3==0?Brick:Roof);
        Box(0,6,37,4,Wood);Bar(1,7,35,1,Honey);
    }
    internal void Mouth()
    {
        for(int i=0;i<3;i++)
        {
            int width=14+6*i;
            Oval(30,18+6*i,width,16,Ink);
            Oval(30,18+6*i,width-2,14,Slate);
        }
        Oval(30,29,18,16,Abyss);Bar(12,26,37,21,Abyss);
        for(int i=0;i<3;i++)
        for(int j=0;j<2;j++)
        {
            int x=j==0?4:45;
            Box(x,20+i*9,13,11,Stone);Bar(x+1,21+i*9,11,2,0xc6ac8a);
        }
        for(int i=0;i<5;i++)
        {
            int y=5+Math.Abs(i-2)*3;
            Box(8+i*9,y,10,10,Stone);Bar(9+i*9,y+1,8,2,0xd3b78d);
        }
        for(int i=0;i<4;i++) {Bar(16,34+i*4,29,4,Mortar);Bar(16,34+i*4,29,1,Slate);}
        Ivy(7,14,19);Ivy(51,11,13);
    }
}
