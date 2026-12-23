using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // Transparent strips meet on the same global coordinates as Ground().
    // The shallow band straddles the collision shoreline by at most half a tile.
    internal void LakeShore(int left)
    {
        for(int i=0;i<w;i++)
        {
            int u=left+i;
            double col=u/16.0;
            int k=(int)Math.Floor(col);
            double f=col-k;
            f=f*f*(3-2*f);
            double a=NorthBank.FirstGrass(k),b=NorthBank.FirstGrass(k+1);
            int y=(int)Math.Round((a+(b-a)*f-5)*16+Math.Sin(u*.17)+.75*Math.Cos(u*.35))+17;
            int wet=3+(int)(Math.Sin(u*.31)+Math.Sin(u*.09));
            Bar(i,0,1,y,0x2BA6A4);
            Bar(i,y-9+wet,1,7,0x41BCB1);
            Bar(i,y-6+wet,1,3,0x74D7B5);
            Bar(i,y-4+wet/2,1,3,0xBDEED2);
            Bar(i,y-2,1,4,0x397A72);
            Bar(i,y-1,1,4,Wood);
            Bar(i,y,1,2,0xCE884D);
            Bar(i,y-1,1,1,Honey);
            Bar(i,y+2,1,2,Leaf);
            Bar(i,y+3,1,4,0xA8CA58);
            if(u%7<3)Bar(i,y+2,1,1,0xD4DB71);
        }
    }

    internal void OrchardSeat()
    {
        Oval(16,16,15,2,Deep);
        foreach(int x in new[]{3,25})Box(x,1,5,16,Wood);
        for(int n=0;n<3;n++)
        {
            int top=n*5+1;
            Box(1,top,30,5,Oak);Bar(2,top+1,28,1,Honey);
            Bar(5,top+2,1,1,Ink);Bar(26,top+2,1,1,Ink);
        }
        foreach(int x in new[]{0,26}) {Box(x,8,6,6,Wood);Bar(x+1,9,4,1,Honey);}
    }

    internal void Oats(int wind,int row)
    {
        Bar(0,12,16,8,0x87513B);
        Bar(0,16,16,3,0xC38442);
        for(int n=0;n<8;n++)
        {
            int u=n*2+(n+row)%2,y=(n*7+row)%5+n%2*4;
            int dx=(int)Math.Round(Math.Sin(wind*Math.PI/3+n*.32+row*.2)*1.4);
            Ray(u,17,dx,y-14,0x7F571C);
            Ray(u,16,dx,y-13,0xEDB330);
            Ray(u,15,3,-4,0xDA771B);Ray(u,13,-2,-3,0xFFF174);
            u+=dx;
            Bar(u-1,y,3,6,0xAD5B1D);
            Bar(u-1,y+1,2,4,0xFFB32A);Bar(u,y,1,3,0xFFE668);
            Bar(u,y,1,1,Cream);
        }
    }

    internal void LakePie(bool fish)
    {
        Oval(21,19,19,9,SeaShade);Oval(21,17,19,9,SeaLight);Oval(21,17,16,7,Cream);
        int rx=fish?16:12;
        Oval(21,15,rx,9,Ink);Oval(21,14,rx-1,8,Wood);Oval(21,12,rx-1,8,Oak);
        Oval(21,11,rx-2,7,Honey);Oval(21,10,rx-4,5,0xF9CA71);
        Oval(21,11,rx/2,4,0x9C4027);
        if(fish)
        {
            for(int i=0;i<4;i++){Ray(14+i*4,11,-1,2,Sun,2);Bar(14+i*4,10,2,1,Cream);}
            Ray(18,9,5,1,Deep);Bar(23,8,3,2,Leaf);
        }
        else
        {
            foreach(int x in new[]{17,21,25}){Oval(x,x==21?10:12,2,2,0xC13153);Bar(x-1,x==21?9:11,2,1,0xFF8381);}
        }
        for(int i=0;i<6;i++)Bar(12+i*3,6+Math.Abs(i-3),2,1,Cream);
    }

    internal void CastLake(int n)
    {
        bool bite=n is >=21 and <29,landed=n==32;
        Bar(0,0,w,h,SeaShade);Bar(1,1,w-2,h-2,0x207E8B);
        for(int row=0;row<8;row++)
        {
            int y=row*8+1;
            Bar(1,y,w-2,7,row<2?0x348C93:row<6?0x2BA6A4:0x42B5AB);
            for(int j=0;j<5;j++)
            {
                int x=(j*49+row*23+1+(int)(3*Math.Sin(n*Math.PI/16+row)))%200;
                Bar(x,y+3,7,1,SeaLight);
                if((row+j)%3==0)Bar(x+4,y+2,6,1,0xA7E6C7);
            }
        }
        for(int i=0;i<4;i++)PlaceSprite(i*13-6,43+i%2*4,21,20,a=>a.Reeds(i%2==0));
        PlaceSprite(166,5,20,14,a=>a.Lily());
        PlaceSprite(172,15,20,14,a=>a.Lily());
        for(int j=0;j<6;j++)
        {
            int y=7+j*10;
            Box(189,y,22,10,Wood);Bar(190,y+1,19,6,Oak);Bar(190,y+1,19,2,Honey);
            Bar(196,y+4,2,1,Ink);
        }
        int tail=landed?95:n<21?31+n*3:94-(n-21)*5;
        int b=landed?29:44+(int)Math.Round(3*Math.Sin(n*.6));
        for(int dy=-5;dy<=5;dy++)Bar(tail+Math.Abs(dy)/2,b+dy,6-Math.Abs(dy)/2,1,SeaShade);
        Oval(tail+14,b,11,5,SeaShade);
        if(landed)
        {
            Oval(tail+14,b-1,11,5,0x48677A);Oval(tail+14,b,10,4,0x77BEA0);
            Bar(tail+8,b+2,13,2,Cream);Bar(tail+21,b-2,2,2,Ink);
            Bar(tail,b-4,4,8,Sun);Bar(tail+10,b-6,6,2,Sun);
            for(int i=0;i<4;i++)Bar(tail+7+i*3,b-4,1,4,SeaShade);
            Ray(tail+11,b+4,-3,3,Sun,2);
        }
        int dip=bite?6:1+(int)Math.Round(1.3*Math.Sin(n*.9));
        int xFloat=landed?119:108+(int)Math.Round(1.8*Math.Cos(n*.6));
        int yFloat=landed?12:29+dip;
        Ray(202,40, -30,-25,Ink,3);Ray(203,40,-30,-25,Honey);
        Ray(173,15,-26,-10,Ink,2);Ray(173,15,-26,-10,Oak);
        Ray(147,5,xFloat-147,yFloat-10,Cream);
        if(!landed)
        {
            int radius=8+n%6;
            Oval(xFloat,35,radius,3,bite?Cream:0x97ECD5);
            Oval(xFloat,35,radius-1,2,0x229897);
        }
        Box(xFloat-1,yFloat-6,3,6,Cream);
        Oval(xFloat,yFloat,4,5,Ink);Oval(xFloat,yFloat,3,4,Roof);
        Bar(xFloat-2,yFloat-2,5,2,Cream);Bar(xFloat-2,yFloat+1,5,2,Sun);
        if(bite)
        {
            Bar(xFloat-5,yFloat,11,6,0x2BA6A4);
            Bar(xFloat-6,yFloat,13,1,0xD5F9D8);
            Box(xFloat-4,5,9,14,Ink);Bar(xFloat-2,7,5,6,Honey);Bar(xFloat-1,15,3,2,Cream);
            Ray(xFloat-13,28,-4,-5,Cream,2);Ray(xFloat+13,28,4,-5,Cream,2);
        }
        if(landed)Ray(xFloat,yFloat+4,0,9,Cream);
    }

    internal void LakePier()
    {
        for(int j=0;j<16;j++)
        {
            int y=3+j*5;
            Box(2,y,48,6,Wood);
            Bar(3,y+1,46,3,j%3==1?Oak:0xB96235);
            Bar(3,y+1,45,1,0xEEA453);
            Bar(9+j*13%25,y+3,7,1,0x954630);
            Bar(7,y+2,1,1,Ink);Bar(45,y+2,1,1,Ink);
        }
        foreach(int x in new[]{4,47})
        foreach(int y in new[]{4,31,57,79})
        {
            Box(x-4,y,9,9,Wood);
            Bar(x-3,y+3,2,5,Oak);
            Oval(x,y,5,4,Ink);Oval(x,y,4,3,Honey);Oval(x,y,2,1,Oak);
        }
        // Coiled rope, a red float and the fishing rod on the railing.
        for(int n=0;n<3;n++)
        {
            Oval(11,14-n*2,7,4,Wood);Oval(11,13-n*2,6,3,0xE2B36A);Oval(11,13-n*2,4,2,Wood);
        }
        Ray(44,34,-8,-24,Ink,2);Ray(44,34,-8,-24,Honey);
        Ray(36,10,-8,-6,Cream);Bar(27,3,3,5,Roof);Bar(27,3,3,2,Cream);
        Box(8,28,9,9,Slate);Bar(9,30,7,2,SeaLight);Bar(9,29,6,1,Cream);
    }

    internal void LakeBoat()
    {
        // A tied clinker boat with its lateen sail partly furled.
        Oval(27,32,25,5,0x247F80);
        Bar(30,0,2,28,Ink);Bar(30,1,1,26,Honey);
        for(int j=0;j<6;j++)Bar(32,j,12-j,1,j<2?Sun:Roof);
        for(int j=0;j<19;j++)
        {
            int span=1+j;
            Bar(29-span,j+4,span,1,Wood);
            if(j>2)Bar(30-span,j+4,span-2,1,j%7<2?0xF5C47C:Cream);
        }
        for(int j=0;j<10;j++)
        {
            int l=2+j,r=51-2*j;
            Bar(l,23+j,r-l,1,Ink);
            if(j>0 && j<9)Bar(l+2,23+j,r-l-4,1,j<3?Honey:j<6?Oak:Wood);
        }
        for(int n=0;n<3;n++)Bar(12+n*11,25,3,4,Ink);
        Ray(34,28,12,8,Ink,2);Ray(34,28,12,8,Oak);Ray(43,34,4,2,Honey,2);
        Bar(3,34,9,1,0x88E1CE);Bar(26,35,13,1,0x88E1CE);
    }

    // The cellar and loading porch share the mill's five-tile foundation.
    internal void OrchardMill()
    {
        for(int y=16;y<84;y++)
        {
            int r=17+(y-16)/8;
            Bar(42-r,y,r*2+1,1,Ink);
            Bar(44-r,y,r*2-3,1,0xE8B772);
            Bar(46-r,y,r*2-13,1,0xFFE0A1);
            if(y%8==0)Bar(44-r,y,r*2-3,1,0xCF965A);
        }
        for(int j=0;j<25;j++)
        {
            int l=41-j,r=43+j;
            Bar(l,j+4,r-l+1,2,Ink);
            if(j>2)Bar(l+2,j+4,r-l-3,1,j%6<2?Brick:j%6==2?Sun:Roof);
        }
        Box(14,28,57,6,Wood);Bar(15,29,55,2,Honey);
        Box(39,0,7,7,Honey);
        // Small timber lean-tos on both sides.
        foreach(int x in new[]{2,57})
        {
            Box(x,62,26,22,Oak);Bar(x+2,64,22,16,0xEEBC75);
            for(int y=0;y<13;y++)
            {
                int dx=(12-y)/3;
                Bar(x-2+dx,52+y,30-dx*2,1,Ink);
                if(y>0 && y<12)Bar(x+dx,52+y,26-dx*2,1,y%5==1?0xF98446:y%5==0?Brick:Roof);
            }
            Box(x+5,67,13,12,Wood);Bar(x+6,68,11,8,0xFFB33A);
            Bar(x+7,68,9,5,Cream);Bar(x+11,67,1,10,Wood);Bar(x+6,72,11,1,Wood);
        }
        Box(18,55,49,6,Wood);Bar(19,56,47,1,Honey);
        for(int i=0;i<6;i++)Box(19+i*8,49,4,10,Oak);
        Box(17,48,51,4,Oak);Bar(18,49,49,1,Honey);
        Box(28,60,29,24,Wood);
        Oval(42,69,10,9,Ink);Bar(32,69,21,15,Ink);
        for(int i=0;i<5;i++)
        {
            int y=62+Math.Abs(i-2)*2;
            Bar(33+i*4,y,3,84-y,Oak);Bar(33+i*4,y,1,84-y,Honey);
        }
        Box(31,70,23,4,Wood);Box(45,76,5,4,Honey);
        Box(28,83,29,5,Stone);Bar(29,84,27,1,0xEAC394);
        foreach(int x in new[]{4,16,61,72})
        {
            Box(x+4,72,6,6,Wood);Oval(x+6,80,6,6,Ink);Oval(x+6,80,5,5,0xE6BC88);
            Bar(x+3,76,6,2,Cream);Bar(x+4,80,3,3,Oak);
        }
        Ivy(61,56,10);Ivy(26,56,8);
    }

    internal void MillWheel(int phase)
    {
        // Quarter turn repeats once every 24 frames.
        for(int wing=0;wing<4;wing++)
        {
            double a=Math.PI*.5*(wing+phase/24d)+.1,dx=Math.Cos(a),dy=Math.Sin(a);
            for(int u=5;u<=36;u++)
            for(int v=0;v<=8;v++)
            {
                int x=39+(int)Math.Round(dx*u-dy*(v-2)),y=39+(int)Math.Round(dy*u+dx*(v-2));
                int c=v==0 || u==5 || u==36 || v==8?Ink:v==1?Wood:v==2?Honey:
                    u is 32 or 33?Roof:u%7==0?0xD29258:v<7?0xFFE9B4:0xF7CE80;
                Bar(x,y,2,2,c);
            }
            Ray(39,39,(int)(dx*36),(int)(dy*36),Wood,2);
        }
        Oval(40,40,7,7,Ink);Oval(40,40,5,5,Oak);
        Oval(40,40,3,3,Honey);Bar(39,38,2,2,Cream);
    }
}
