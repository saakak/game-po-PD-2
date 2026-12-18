namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // Transparent strips over the global ground chunks. The first shallow
    // pixel stays within three art pixels of the last dry cell.
    internal void MeadowEdge(int left,bool north)
    {
        for(int i=0;i<w;i++)
        {
            int u=left+i;
            int edge=12+(int)(1.8*Math.Sin(u*.11)+1.2*Math.Cos(u*.23));
            for(int j=0;j<h;j++)
            {
                int dist=north ? j-edge:edge-j;
                if(dist>5)continue;
                int color=dist switch
                {
                    <-9=>0x2ba6a4, <-6=>0x35b9ae, <-4=>0x62d3bc, <-2=>0xb5eed0, <-1=>SeaShade,
                    0=>Wood, 1=>Oak, 2=>Honey, 3=>Leaf, _=>0xb6cf62
                };
                Bar(i,j,1,1,color);
            }
        }
    }

    internal void LightCourt(int style)
    {
        int baseColor=style switch{3=>0xbc9189,1=>0xba8c69,2=>0xd79c59,_=>0xde9f55};
        int top=style switch{3=>0xf2d1af,1=>0xeed4a1,_=>0xffdc90};
        int accent=style switch{3=>Lupine,1=>Deep,2=>Turquoise,_=>Sun};
        for(int i=0;i<32;i++)
        {
            double theta=i*Math.PI/16;
            int x=62+(int)Math.Round(54*Math.Cos(theta));
            int y=24+(int)Math.Round(23*Math.Sin(theta));
            if(i%8==0 || i is 7 or 9)continue;
            int span=4+(int)Math.Round(4*Math.Abs(Math.Sin(theta)));
            Bar(x,y+1,span,4,baseColor);
            Bar(x,y,span,3,top);
            Bar(x+1,y+1,span-2,2,i%4==0?accent:style==3?0xebbc9d:0xf4c47d);
        }
        foreach(int side in new[]{-1,1})
        {
            for(int i=0;i<4;i++)
            {
                int x=66+side*(35+i*6),y=55-i*3;
                Oval(x,y,5,2,Leaf);
                Bar(x-4,y-2,8,2,Lime);
                Flower(x,y-4,i%2==0?Cream:style==3?Cornflower:Sun);
            }
        }
    }

    private void Hive(int x,int y,int roof)
    {
        for(int p=0;p<2;p++)Box(x+2+p*10,y+13,4,7,Wood);
        Box(x,y+13,18,4,Oak);
        for(int i=0;i<3;i++)
        {
            Box(x+1,y+i*4+1,16,5,i==1?Honey:Ochre);
            Bar(x+2,y+i*4+2,12,1,Cream);
        }
        Bar(x+7,y+11,5,2,Ink);
        Bar(x+6,y+13,7,1,Honey);
        Box(x-2,y-2,22,5,roof);
        for(int i=0;i<5;i++)
        {
            Bar(x-1+i*2,y-3-i,20-i*4,2,Ink);
            Bar(x+i*2,y-2-i,18-i*4,2,roof);
        }
        Bar(x+6,y-6,5,1,Cream);
    }

    private void StoneName(int x,int y,int stone)
    {
        Box(x-8,y+13,17,5,Granite);
        Box(x-6,y-1,13,16,stone);
        Box(x-4,y-5,9,7,stone);
        Bar(x-5,y,11,6,stone);
        Bar(x-3,y-4,7,1,Chalk);
        Bar(x-5,y,1,12,Chalk);
        Bar(x+4,y,1,13,Slate);
        Bar(x-3,y+1,6,2,Granite);
        Bar(x-2,y+5,4,1,Granite);
        Bar(x-3,y+7,6,1,Granite);
        Bar(x-2,y+9,4,1,Granite);
        Bar(x-7,y+14,15,1,Chalk);
        for(int i=0;i<3;i++)
        {
            Oval(x+4+i*2,y+16-i,3,2,Deep);
            Flower(x+5+i*2,y+14-i,i%2==0?Cream:Lupine);
        }
    }

    internal void SideGarden(string id,int side,int frame)
    {
        if(id=="hives")Hive(17,19,side<0?Roof:Turquoise);
        if(id=="names")StoneName(25,20,0xb7a196);
        if(id!="dyeworks")return;
        foreach(int x in new[]{3,45})
        {
            Box(x,7,5,32,Wood);Bar(x+1,9,1,27,Honey);
            Box(x-1,4,7,5,Oak);
        }
        Ray(6,10,19,3,Ink,2);Ray(25,13,21,-3,Ink,2);
        for(int i=0;i<3;i++)
        {
            int x=8+i*12,y=11+(i==1?2:0);
            int color=((i+side+3)%3) switch{0=>0xd95c41,1=>SeaLight,_=>Lupine};
            int shadow=color==SeaLight?Turquoise:color==Lupine?Cornflower:Brick;
            for(int n=0;n<16;n++)
            {
                int drift=(int)Math.Round(n*.12*Math.Sin(frame*Math.PI/2+n*.26));
                Bar(x+drift,y+n,11,1,Ink);
                Bar(x+drift+1,y+n,9,1,n is 2 or 12?Chalk:color);
                Bar(x+drift+7,y+n,2,1,shadow);
            }
            Bar(x+1,y-2,2,4,Honey);Bar(x+7,y-2,2,4,Honey);
        }
    }

    internal void PrismGarden(int frame)
    {
        int rise=new[]{0,1,2,1}[frame];
        Box(5,34,20,5,Granite);Bar(6,35,18,1,Chalk);
        Box(8,29,14,6,Cornflower);
        Box(10,26,10,6,Granite);Bar(11,28,8,2,Honey);
        for(int i=-10;i<=10;i++)
        {
            int a=1+(10-Math.Abs(i))*6/10;
            Bar(15-a,13+i-rise,2*a+1,1,Granite);
            Bar(16-a,13+i-rise,a,1,SeaLight);
            Bar(16,13+i-rise,a-1,1,Turquoise);
            if(a>3)Bar(14,13+i-rise,1,1,Chalk);
        }
        Bar(14,33,3,2,SeaLight);
    }

    private void WatchLantern(int x,int y,bool on,int frame)
    {
        Box(x-4,y-5,9,12,Wood);
        Box(x-5,y-6,11,4,Ochre);
        Bar(x-3,y-2,7,6,on?Sun:Slate);
        if(on)
        {
            Bar(x-2,y-2,5,5,Honey);
            Bar(x-1,y-1+frame%2,3,4,Cream);
            Bar(x,y,1,3,0xffffff);
            Bar(x-5+frame*3,y-10-frame%3,1,2,Cream);
        }
        else Bar(x-1,y-1,2,3,Stone);
        Bar(x-3,y+5,7,1,Honey);
    }

    internal void WayLight(string id,bool lit,int frame)
    {
        int pulse=frame is 1 or 3?1:0;
        switch(id)
        {
            case "hives":
                Hive(8,31,Turquoise);Hive(32,31,Roof);
                Box(25,12,6,39,Wood);Bar(26,12,1,38,Honey);
                Box(20,18,16,6,Oak);Bar(21,19,14,1,Cream);
                WatchLantern(28,12,lit,frame);
                for(int i=0;i<3;i++)
                {
                    int x=7+i*19+(int)(Math.Cos((i+frame)*1.57)*3),y=17+i%2*13+pulse*3;
                    Bar(x,y,4,2,Ink);Bar(x+1,y,2,2,Sun);Bar(x+1,y-2,3,2,Chalk);
                }
                break;
            case "names":
                Box(6,47,46,6,Slate);Box(10,42,38,7,Stone);Bar(11,43,35,1,Chalk);
                Box(15,35,28,8,Granite);Bar(16,36,26,1,Chalk);
                Box(19,15,20,22,Stone);Bar(20,16,3,20,Chalk);Bar(35,16,3,20,Slate);
                Box(16,11,26,6,Granite);Bar(17,12,24,1,Chalk);
                Box(23,19,12,14,SeaShade);
                for(int i=0;i<4;i++)Bar(25,22+i*2,i==2?5:8,1,Honey);
                WatchLantern(29,6,lit,frame);
                for(int i=0;i<7;i++)
                {
                    int x=10+i*6;
                    Box(x,43,4,5,Brick);Bar(x+1,43,2,2,Chalk);
                    if(lit)Bar(x+1,41-(i+pulse)%2,2,3,Honey);
                }
                break;
            case "coalpan":
                Box(21,46,16,6,Granite);Box(24,33,10,14,Stone);
                Box(22,39,14,4,Wood);Bar(26,35,2,4,Chalk);
                if(lit)for(int i=0;i<5;i++)
                {
                    int x=21+i*4,len=7+(i*7+frame*5)%11;
                    Bar(x,31-len,4,len,Roof);
                    Bar(x+1,32-len,3,len,Sun);Bar(x,23+pulse,3,9,Honey);
                    Bar(x,7+len/2,1,2,Honey);
                }
                Box(16,27,26,6,Granite);Box(19,32,20,5,Slate);Bar(17,28,24,1,lit?Honey:Stone);
                for(int x=18;x<42;x+=5)Bar(x,30,2,2,lit?Sun:Wood);
                break;
            case "dyeworks":
                foreach(int u in new[]{7,46})
                {
                    Box(u,13,6,38,Wood);Bar(u+1,16,2,31,Honey);
                    Box(u-1,10,8,6,Oak);
                }
                Box(4,14,51,5,Oak);Bar(5,15,48,1,Honey);
                for(int i=0;i<(lit?24:7);i++)
                {
                    int x=17+(int)Math.Round(Math.Sin(i*.24+frame*1.57)*i/14);
                    Bar(x,18+i,25,1,SeaShade);
                    Bar(x+1,18+i,22,1,i%12 is 2 or 10?Chalk:Turquoise);
                    Bar(x+4,18+i,3,1,SeaLight);
                    if(lit && i is >=5 and <=19)
                    {
                        int half=7-Math.Abs(12-i);
                        Bar(x+12-half,18+i,half*2+1,1,Chalk);
                        if(half>2)Bar(x+15-half,18+i,half*2-5,1,Roof);
                    }
                }
                foreach(int x in new[]{5,36})
                {
                    Box(x,41,17,11,Wood);Box(x-1,39,19,5,Oak);
                    Bar(x+1,40,15,2,x<10?Lupine:SeaLight);Bar(x+2,46,13,2,Honey);
                }
                WatchLantern(29,9,lit,frame);
                break;
            case "windpost":
                Box(22,46,14,7,Granite);Box(26,12,6,36,Wood);Bar(27,14,2,30,Honey);
                Box(18,33,22,6,Oak);Bar(20,34,17,1,Cream);
                int dir=lit?-1:1;
                Ray(29-dir*13,18,dir*26,0,Ink,3);Ray(29-dir*12,19,dir*24,0,Honey);
                for(int i=-6;i<=6;i++)
                {
                    int length=7-Math.Abs(i);
                    Bar(dir>0?39:19-length,19+i,length,1,Sun);
                    Bar(dir>0?15:38,19+i,5,1,i%3==0?Cream:Turquoise);
                }
                WatchLantern(29,27,lit,frame);
                break;
            case "spyglass":
                Box(6,47,46,6,Granite);Bar(8,48,42,2,Lupine);
                foreach(int side in new[]{-1,1})
                {
                    Ray(27,22,side*14,22,Ink,5);Ray(28,22,side*14,22,Oak,3);Ray(29,22,side*14,22,Honey);
                }
                for(int i=0;i<43;i++)
                {
                    int x=6+i,y=lit?30-i/2:24-i/5,r=3+i/8;
                    Bar(x,y-r,1,2*r+1,Ink);
                    Bar(x,y-r+1,1,2*r-1,i%12<3?Honey:SeaShade);
                    Bar(x,y-r+1,1,2,i%12<3?Chalk:Turquoise);
                }
                int centre=lit?9:16;
                Oval(49,centre,6,9,Ink);Oval(49,centre,5,8,Honey);
                Oval(50,centre,4,7,SeaShade);Oval(50,centre,3,6,lit?SeaLight:Cornflower);
                Bar(49,centre-4,2,4,Chalk);
                Oval(28,25,7,7,Ink);Oval(28,25,6,6,Oak);
                WatchLantern(28,25,lit,frame);
                break;
            case "windharp":
                Box(5,47,48,6,Granite);Box(9,43,40,6,Cornflower);Bar(10,44,37,2,Chalk);
                for(int i=0;i<7;i++)
                {
                    int x=16+i*4,top=13+i*2;
                    Bar(x,top,1,43-top,lit?Cream:Stone);
                    if(lit)Bar(x-1,top+3+(i*5+frame*3)%13,3,3,SeaLight);
                }
                if(!lit)Box(13,28,32,5,Roof);
                Box(9,8,7,36,Granite);Bar(10,10,2,32,Chalk);
                Box(41,20,7,24,Granite);Bar(42,21,2,21,Lupine);
                Ray(9,6,34,14,Ink,6);Ray(9,7,34,14,Oak,4);Ray(9,7,34,14,Honey,2);
                WatchLantern(12,9,lit,frame);
                break;
        }
    }
}
