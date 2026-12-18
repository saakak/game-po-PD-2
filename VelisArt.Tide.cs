namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    private const int Ocean=0x218fa1, Lagoon=0x35b9b8, Shallows=0x6edacf, Foam=0xd4ffec,
        Dune=0xf2d790, Strand=0xffebae, Shell=0xfff3d0, HarbourStone=0xac7762, SailBlue=0x275b80,
        SailDeep=0x2d3d60, SailLight=0x3688aa, Awning=0x238f91, Vane=0xdc4447;

    internal void SeaSurface(int variant,int phase)
    {
        Bar(0,0,16,16,Ocean);
        if(variant>3) return;
        int x=1+(phase>1?3-phase:phase);
        Bar(variant==1?4:x,4+variant,6,1,0x259fae);
        Bar(8,3+variant,4,1,0x259fae);
        if(variant!=0 && variant!=3) return;
        Bar(x,10,6,1,phase==1?Shallows:Lagoon);
        Bar(x+5,9,3,1,Lagoon);
        if(phase<2) Bar(x+10,9,2,1,phase==0?Lagoon:Shallows);
        if(variant==3)Bar(x+4,11,6,1,0x1e819a);
    }

    // Adjacent faces of this tile are actual water. The shallow shelf and
    // white edge stay inside the walkable tile, even at re-entrant corners.
    internal void Beach(int edges,bool track,int seed,int phase)
    {
        Bar(0,0,16,16,track?0xe7be79:Dune);
        if(track)
        {
            for(int j=0;j<2;j++)
            for(int i=-1;i<2;i++)
            {
                int x=8*i+4*j,y=8*j;
                Bar(x,y,7,7,0xf3d18c);Bar(x+1,y,5,1,Strand);
                Bar(x+6,y+5,1,2,Dune);
            }
        }
        else
        {
            if(seed%3==0){Bar(2+seed,9,4,1,Strand);Bar(seed,10,2,1,0xe8c57d);}
            if(seed==1){Bar(10,3,3,2,HarbourStone);Bar(10,2,2,2,Shell);Bar(9,3,1,1,0xd18d70);}
            if(seed==4){Ray(4,5,2,2,0xf3b080);Ray(4,7,2,-2,0xf3b080);Bar(5,5,1,3,0xe38a61);}
        }
        if(edges==0) return;
        for(int i=0;i<16;i++)
        {
            int curve=i is <2 or >13 ? 1:0;
            int wash=phase==1 && i is >=4 and <=11?1:0;
            void Edge(int d,int c)
            {
                if((edges&1)>0) Bar(i,d,1,1,c);
                if((edges&2)>0) Bar(15-d,i,1,1,c);
                if((edges&4)>0) Bar(i,15-d,1,1,c);
                if((edges&8)>0) Bar(d,i,1,1,c);
            }
            Edge(5+curve,Strand);Edge(4+curve,0xe7b777);
            Edge(3+curve,0xdba16a);Edge(2+curve,0xa76f55);
            Edge(1+curve+wash,Foam);Edge(0,Shallows);
            if(curve+wash>0)Edge(1,Shallows);
        }
    }

    internal void Jetty(int rails,bool vertical,int seed)
    {
        Bar(0,0,16,16,0x854639);
        void Paint(int x,int y,int width,int height,int c)
        {
            if(vertical)Bar(x,y,width,height,c);
            else Bar(y,x,height,width,c);
        }
        for(int row=0;row<4;row++)
        {
            int y=row*4;
            Paint(0,y,16,3,(row+seed)%3==0?0xc57946:0xdc9255);
            Paint(0,y,15,1,(row+seed)%3==0?0xeca762:0xf0af6c);
            Paint((row*7+seed)%10,y+2,4,1,0xb96a43);
            Paint(1,y+1,1,1,Wood);Paint(13,y+1,1,1,Wood);
        }
        foreach(int side in new[]{0,1})
        {
            if((rails&(1<<side))==0)continue;
            int u=side*12;
            Paint(u+1,0,2,16,Wood);
            Paint(u+1,0,1,16,Honey);
            if(seed%2==0)
            {
                Paint(u,5,4,6,Ink);Paint(u+1,6,2,4,Oak);
                Paint(u,5,4,2,Honey);Paint(u+1,5,2,1,Cream);
            }
        }
    }

    internal void DatePalm(int frame)
    {
        // The narrow trunk meets exactly the centre of the one solid tile.
        int sway=frame==1?1:frame==3?-1:0;
        Ray(20,46,-5,-19,Ink,6);Ray(15,27,4,-10,Ink,6);
        for(int i=0;i<10;i++)
        {
            int x=i<7?21-i:14+(i-6),y=45-i*3;
            Bar(x,y,4,3,i%2==0?Oak:Wood); Bar(x+2,y,2,1,Honey);
        }
        for(int side=-1;side<=1;side+=2)
        foreach(var (dx,dy,rise,tint) in new[]{(13,-11,6,0x247557),(20,1,7,0x248762),(14,12,5,0x359956),(6,15,3,0x238054)})
        {
            for(int i=0;i<=dx;i++)
            {
                double s=i/(double)dx;
                int x=22+side*i+sway,y=18+(int)Math.Round(dy*s-rise*Math.Sin(Math.PI*s))-sway;
                int depth=(int)(3.5*Math.Sin(Math.PI*s))+(i%5==1?0:1);
                Bar(x,y,1,depth+2,Deep);Bar(x,y,1,depth,tint);Bar(x,y,1,1,dy==1?Lime:0x79bd59);
            }
        }
        Box(17+sway,19,4,5,Oak);Box(21+sway,18,5,5,Honey);
        Ray(21,46,-6,4,Ink,2);Ray(25,47,5,3,Ink,2);
    }

    private void SailFlag(int x,int y,int phase)
    {
        Bar(x,y,2,17,SailDeep);Bar(x,y,1,15,Honey);
        for(int i=0;i<14;i++)
        {
            int d=(i+phase*3)%12 is >=3 and <=8?1:0;
            Bar(x+2+i,y+d,1,7-i/3,SailDeep);
            Bar(x+2+i,y+d,1,6-i/3,Vane);
            if(i<6)Bar(x+2+i,y+d+1,1,2,Shell);
        }
    }
    internal void PacketBoat(int phase)
    {
        int lift=phase==1?1:0;
        Oval(54,73,43,5,0x1b8194);
        for(int i=0;i<7;i++)
        {
            int x=5+i*14+phase;
            Bar(x,70+(i%3)*3,8+(i%3),1,phase==i%4?Foam:Shallows);
        }
        int deck=55+lift;
        Ray(4,deck-3,93,0,Ink,3);Ray(50,13+lift,43,42,Ink);
        Ray(18,deck-2,32,-40,SailDeep);
        Ray(51,9+lift,0,48,Wood,3);
        Bar(52,10+lift,1,45,Honey);
        SailFlag(51,2+lift,phase);
        for(int j=0;j<34;j++)
        {
            int y=15+j+lift;
            int left=46-j*4/5+(j<16?-1:0);
            Bar(left,y,49-left,1,SailDeep);
            Bar(left+1,y,47-left,1,j<4 || j is >24 and <29?Vane:Shell);
            if(j>10)Bar(45-j/3,y,2,1,j is >24 and <29?Brick:0xe6cc94);
            int width=j*9/10+1;
            Bar(55,y,width+1,1,SailDeep);
            Bar(55,y,width,1,j<4 || j is >24 and <29?Roof:0xffe6a1);
            if(j>9)Bar(58,y,2,1,j is >24 and <29?Vane:Shell);
        }
        Ray(15,47+lift,74,0,Ink,2);Ray(16,47+lift,72,0,Oak);
        Box(21,deck-11,19,13,SailBlue);
        for(int x=23;x<38;x+=5)Box(x,deck-9,5,6,Honey);
        Bar(18,deck-12,24,3,Brick);Bar(19,deck-12,22,1,Sun);
        for(int j=0;j<17;j++)
        {
            int u=10+j/2,ww=88-2*j;
            Bar(u,deck+j,ww,1,Ink);Bar(u+2,deck+j,ww-4,1,j<3?Honey:j<7?SailDeep:j<9?Vane:j<13?Wood:0x643a37);
        }
        for(int x=26;x<=77;x+=13){Box(x,deck+4,5,5,SailDeep,Honey);Bar(x+1,deck+5,2,1,SeaLight);}
        for(int x=18;x<87;x+=8) Bar(x,deck-4,2,5,Wood);
        Bar(15,deck-4,77,2,Wood);Bar(15,deck-4,77,1,Honey);
        Box(84,deck-10,5,6,Sun);Bar(85,deck-9,2,3,Cream);
        Ray(84,deck+1,15,-9,Ink,2);Ray(85,deck,14,-9,Honey);
    }

    internal void Marker(int phase,bool lit)
    {
        Box(3,41,20,7,HarbourStone);Box(6,37,14,6,Shell);
        Box(9,13,8,26,Shell);Bar(10,20,6,4,Vane);Bar(10,31,6,3,SailBlue);
        Bar(10,15,2,22,0xcebba2);Box(4,14,18,4,Oak);
        Box(6,4,14,11,lit?Sun:SailDeep);
        Bar(8,5,2,9,lit?Honey:SeaShade);Bar(16,5,2,9,lit?Honey:SeaShade);
        if(lit){Oval(13,10,2+phase%2,3, Cream);Bar(12,7,2,5,Shell);}
        Bar(4,3,18,3,SailDeep);Bar(6,2,14,2,Vane);Bar(10,0,6,2,Roof);
        for(int i=0;i<4;i++)Bar(15,25+i*3,3,1,Wood);
    }

    internal void CoastStore()
    {
        Box(3,12,45,24,Wood);
        for(int i=0;i<7;i++)Box(5+i*6,14,7,21,i%2==0?Oak:0xa3613c,Wood);
        Box(18,18,15,19,SailDeep);Bar(16,18,19,2,Honey);
        for(int j=0;j<13;j++)
        {
            Bar(7-j/2,1+j,37+j,1,Ink); Bar(8-j/2,1+j,35+j,1,j%4==0?Sun:Roof);
        }
        Box(0,14,51,4,Brick);Box(1,26,13,11,Honey);Ray(2,27,10,8,Wood);Ray(2,35,10,-8,Wood);
        Box(37,23,10,12,Awning);Bar(40,25,3,7,Sun);Bar(41,25,1,5,Cream);
    }
}
