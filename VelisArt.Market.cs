namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    private const int Turquoise=0x248588, SeaLight=0x59c3af, SeaShade=0x235566, Ochre=0xc58147;

    // The trade hall has a copper dome and three recessed arches, not a row of cottages.
    internal void Exchange()
    {
        Box(2,44,77,51,0xefaf6a);
        for(int i=0;i<3;i++)
        {
            int x=16+i*24;
            Oval(x,69,11,13,Wood);Oval(x,69,9,11,Ink);
            Bar(x-9,69,19,21,Ink);
            if(i==1)
            {
                Oval(40,70,7,9,Oak);Bar(33,70,15,20,Oak);
                Box(34,68,13,9,Cream);Bar(39,68,2,22,Wood);Bar(34,72,12,1,Wood);
                Bar(41,81,2,2,Honey);
            }
            else
            {
                for(int j=0;j<3;j++)
                {
                    Box(x-8,66+j*7,18,6,Wood);
                    for(int k=0;k<4;k++) Bar(x-7+k*4,67+j*7,3,4,(k+j)%3==0?Honey:Cream);
                }
            }
        }
        foreach(int x in new[]{3,26,50,73})
        {
            Box(x,53,6,39,Honey);Bar(x+1,56,2,31,Cream);
            Box(x-2,86,10,7,Ochre);Box(x-2,55,10,5,Oak);
        }
        Box(0,89,81,7,Stone);Bar(1,90,79,2,0xf1c090);
        Box(26,91,29,6,Ochre);Bar(27,92,27,1,Cream);
        Box(5,32,71,20,Oak);
        for(int i=0;i<8;i++){Box(9+i*8,35,7,13,SeaShade);Bar(10+i*8,36,3,9,SeaLight);}
        Oval(40,34,32,25,Ink);Oval(40,34,30,23,SeaShade);
        Oval(39,33,28,21,Turquoise);Oval(34,28,18,14,SeaLight);
        for(int j=0;j<24;j++)
        {
            int r=(int)Math.Round(31*Math.Sqrt(1-Math.Pow((23-j)/24d,2)));
            Bar(40-r,11+j,2*r+1,1,j%6==0?SeaShade:j%6==1?SeaLight:j%6<4?Turquoise:0x287583);
            foreach(int x in new[]{40-r,40-r/2,40,40+r/2,40+r})
            { Bar(x,11+j,2,1,Ink);Bar(x,10+j,1,1,Honey); }
        }
        Box(5,33,71,5,Wood);Bar(6,34,69,1,Honey);
        Box(0,46,81,9,Wood);Bar(2,47,77,2,Honey);
        Box(38,3,5,10,Oak);Oval(40,4,4,4,Ink);Oval(40,4,3,3,Honey);Bar(38,2,2,2,Cream);
        Oval(40,46,13,13,Ink);Oval(40,46,11,11,Honey);Oval(40,46,9,9,Brick);
        // Scales of the merchants' guild.
        Bar(40,39,1,14,Cream);Bar(34,43,13,1,Cream);
        foreach(int x in new[]{35,45})
        { Ray(x,43,-3,6,Honey);Ray(x,43,3,6,Honey);Bar(x-3,49,7,1,Cream);Bar(x-2,50,5,1,Honey); }
        Bar(37,52,7,1,Honey);Bar(39,40,3,2,Cream);
    }

    internal void ShopFront(bool inn)
    {
        TownHouse(inn ? 1:0);
        if(inn)
        {
            Box(6,41,23,5,Wood);Bar(9,43,2,9,Ink);Bar(22,43,2,9,Ink);
            Box(5,49,24,17,Wood);Box(7,51,20,13,Brick,Honey);
            Bar(10,55,3,6,Cream);Bar(13,57,9,3,Cream);Bar(17,55,5,2,Honey);
            Bar(21,56,2,5,Cream);
            Ivy(70,50,14);
        }
        else
        {
            for(int i=0;i<10;i++)
            {
                int x=i*8;
                Box(x,45,9,11,i%2==0?SeaLight:Cream);
                Bar(x+1,49,7,4,i%2==0?Turquoise:Honey);
            }
            Ivy(6,52,18);
        }
    }

    internal void Stall(bool goods,bool open)
    {
        int fabric=goods?0xd34545:Turquoise, shade=goods?Brick:SeaShade;
        foreach(int x in new[]{3,41}) { Box(x,4,5,35,Wood);Bar(x+1,6,1,30,Honey); }
        Box(2,24,46,15,Oak);Bar(4,26,42,2,Honey);
        for(int i=0;i<7;i++) Bar(i*6+5,28,1,10,Wood);
        Box(0,34,50,5,Wood);Bar(1,35,48,1,Honey);
        if(open)
        {
            for(int i=0;i<3;i++)
            {
                int x=5+i*14;
                Box(x,22,13,9,Wood);Bar(x+1,28,11,2,Honey);
                if(goods) for(int j=0;j<5;j++)
                {
                    int u=x+2+j%3*4+(j/3)*2,v=25-j/3*3;
                    Oval(u,v,2,2,Ink);Oval(u,v-1,2,2,i==0?0xd54530:i==1?0x9ac73f:Sun);Bar(u-1,v-2,1,1,Cream);
                }
                else
                {
                    Box(x+1,18+i,11,10-i,i==1?Brick:Ochre);
                    Bar(x+2,21,9,2,Cream);Bar(x+5,19+i,2,8-i,Honey);
                }
            }
        }
        else
        {
            for(int i=0;i<5;i++) Box(6,10+4*i,38,5,Wood);
            Box(20,19,10,8,Honey);Bar(24,22,2,4,Ink);
        }
        for(int i=0;i<7;i++)
        {
            int x=i*7;
            Box(x,2,8,13,i%2==0?fabric:Cream);
            Bar(x+1,4,6,2,i%2==0?(goods?Sun:SeaLight):0xfff0b3);
            Box(x,11,8,5,i%2==0?shade:Ochre);
            Bar(x+1,12,6,2,i%2==0?fabric:Cream);
        }
        Box(3,0,44,4,Wood);Bar(4,1,42,1,Honey);
    }

    internal void Bunting(int phase)
    {
        int Height(int i)=>(int)(11*Math.Sin(Math.PI*i/(w-1)))+1;
        for(int x=0;x<w;x++) Bar(x,Height(x),1,1,Wood);
        for(int i=0;i<8;i++)
        {
            int x=i*12+4,y=Height(x)+1;
            int color=(i%3) switch {0=>Roof,1=>Cream,_=>Turquoise};
            for(int j=0;j<7;j++)
                Bar(x-3+j/2+(j>=4?(phase+i)%3-1:0),y+j,7-2*(j/2),1,color);
            Bar(x-3,y,7,1,Oak);
        }
    }

    internal void Compass()
    {
        Oval(48,34,47,33,Ochre);Oval(48,34,46,32,0xffdb91);
        Oval(48,34,43,30,0xcb8853);Oval(48,34,41,28,0x409691);
        Oval(48,34,38,26,0xffdc97);Oval(48,34,33,23,0xe7a55c);
        for(int i=0;i<24;i++)
        {
            double angle=i*Math.PI/12;
            int x=(int)Math.Round(36*Math.Cos(angle)),y=(int)Math.Round(25*Math.Sin(angle));
            Bar(47+x,33+y,3,2,Ochre);
        }
        for(int j=-22;j<=22;j++)
        {
            int dx=(int)Math.Round(Math.Abs(j)<7?31-3.4*Math.Abs(j):(22-Math.Abs(j))*.5);
            Bar(48-dx,34+j,dx*2+1,1,j<0?Cream:0xd27649);
            Bar(48,34+j,dx+1,1,j>=0?Cream:0xd27649);
        }
        Oval(48,34,8,6,Turquoise);Oval(48,34,5,4,Honey);Oval(48,34,3,2,Cream);
    }
}
