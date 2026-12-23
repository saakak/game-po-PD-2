namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // Flagstones follow the roads; keep the outer verges sandy.
    private void Paving(int left,int top)
    {
        for(int row=(top-12)/8; row<=(top+h+12)/8; row++)
        for(int col=left/14-2; col<= (left+w)/14+1; col++)
        {
            int seed=Math.Abs(col*7117+row*3499+col*row*239);
            int x=col*14+(row&1)*7, y=row*8;
            double distance=Path(x,y);
            if(x<85 || distance>-5 || x<Engine.VelisQuarter.Bank(y/16d)*16+11) continue;
            bool square=Math.Pow((x-256)/66d,2)+Math.Pow((y-400)/50d,2)<1 ||
                        Math.Pow((x-704)/90d,2)+Math.Pow((y-400)/45d,2)<1 ||
                        Math.Pow((x-1600)/155d,2)+Math.Pow((y-400)/74d,2)<1 ||
                        Math.Pow((x-2688)/130d,2)+Math.Pow((y-400)/62d,2)<1;
            if(!square && (seed%11>3 || distance>-9)) continue;
            if(square && seed%17==0) continue;
            int a=x-left-6, b=y-top-3;
            int width=12-seed%3;
            int color=(seed%5) switch
            {
                0=>0xe9b16c, 1=>0xf2bd74, 2=>0xf7cb83, _=>0xf4c37b
            };
            if(x>2400)
            {
                Bar(a,b+1,width,5,0xbc8a80);
                Bar(a,b,width,5,seed%2==0?0xe8c5a0:0xe9b999);
                Bar(a+1,b,width-2,1,Chalk);
                continue;
            }
            Bar(a,b+1,width,5,0xdba162);Bar(a+2,b+6,width-4,1,0xdba162);
            Bar(a,b+1,width,4,color);Bar(a+1,b,width-2,6,color);
            Bar(a+2,b,width-4,1,0xffdb94);
            Bar(a,b+1,2,1,0xffdb94);
            if(seed%4==0) Bar(a+width-3,b+4,3,1,0xebb06a);
        }
    }

    private void Ivy(int x,int y,int length)
    {
        for(int i=0;i<length;i+=3)
        {
            int u=x+(int)Math.Round(Math.Sin(i*.39)*2),v=y+i;
            Ray(u,v,u-x,3,Deep);
            int d=(i%2==0?1:-1);
            Ray(u,v,d*3,1,Deep,3);Ray(u,v-1,d*3,1,Leaf,2);
            Bar(u+(d==1?3:-3),v-1,2,1,Lime);
            if(i%5==1) Bar(u,v,2,2,Cream);
        }
    }
    private void Branch(int x,int y,int color,int shadow)
    {
        Bar(x-3,y-1,3,2,shadow);Bar(x-1,y,4,2,shadow);
        Bar(x+2,y-2,2,2,shadow);Bar(x-3,y-2,3,2,color);
        Bar(x-1,y-1,2,2,color);Bar(x+1,y-2,2,2,color);
    }

    internal void Tree(int tone)
    {
        int lower=tone==0?0x37704a:0x275f4f;
        int mid=tone==0?0x629841:0x428650;
        int light=tone==0?0x94bb40:0x72ad49;
        int top=tone==0?0xc0d452:0x9aca55;
        Ray(20,39,-6,9,Ink,5);Ray(20,39,6,9,Ink,5);
        Box(18,30,10,21,Wood);Bar(20,35,3,13,Oak);Bar(20,42,1,4,Honey);
        Ray(21,46,-4,4,Oak,2);Ray(24,46,3,4,Wood,2);
        Ray(20,40,-9,-9,Ink,4);Ray(24,42,8,-10,Ink,4);
        Ray(21,40,-8,-8,Wood,2);Ray(24,41,7,-8,Wood,2);
        Branch(12,50,Lime,Deep);Branch(32,49,Leaf,Deep);
        (int x,int y,int r)[] bunches=tone==0 ?
            [(12,30,8),(32,30,9),(22,32,9),(9,22,8),(35,22,8),(22,23,11),
                (12,14,8),(32,13,8),(21,10,9)] :
            [(11,31,9),(32,31,10),(21,34,8),(9,25,8),(35,24,8),(24,25,10),
                (15,18,10),(29,15,8),(20,10,9)];
        foreach(var (x,y,r) in bunches) Oval(x,y,r+1,r,0x284e40);
        foreach(var (x,y,r) in bunches)
        {
            Oval(x,y,r,r-1,lower);
            Oval(x-1,y-2,r-1,r-3,mid);
            Oval(x-2,y-4,r-3,r-5,light);
            Branch(x-3,y-r+3,top,light);Branch(x+3,y-3,light,mid);
            Branch(x-3,y+1,light,mid);Branch(x+3,y+4,mid,lower);
            Bar(x-4,y+4,2,1,mid);Bar(x+5,y+2,2,1,mid);
        }
        if(tone==0)
            foreach(var (x,y) in new[]{(10,25),(25,32),(24,11)})
            {
                Bar(x,y-4,1,3,Deep);Bar(x+1,y-4,2,2,Lime);
                Oval(x,y,2,2,Brick);Bar(x-1,y-2,3,3,0xf4592b);Bar(x-1,y-2,1,1,Cream);
            }
        else if(tone==2)
            foreach(var (x,y) in new[]{(10,28),(25,18),(33,29),(14,12),(21,33),(28,10)})
                Flower(x,y,0xffcca2);
    }

    internal void Copse(int variant)
    {
        bool white=variant is 0 or 2;
        int wood=white?0xeed4a1:Oak;
        Ray(20,40,-4,9,Ink,5);Ray(20,40,6,9,Ink,5);
        Box(19,21,8,30,wood);Bar(24,22,2,27,white?0xab8878:Wood);
        for(int i=29;i<49;i+=5)Bar(20+i%3,i,3,1,white?Wood:Ink);
        foreach(int dir in new[]{-1,1})
        {
            Ray(22,39,dir*9,-13,Ink,4);Ray(23,39,dir*9,-13,wood,2);
        }
        var (dark,mid,top)=variant switch
        {
            0=>(0x47754f,0x82ab4e,0xc0d252),1=>(0x305b50,0x447f58,0x77ae58),
            2=>(0x715242,0xb06839,0xedab56),_=>(0x275f4f,0x407956,0x6ba44d)
        };
        (int x,int y,int rx,int ry)[] foliage=variant switch
        {
            0=>[(17,27,9,11),(28,24,9,11),(18,16,8,12),(24,9,7,9)],
            1=>[(10,26,10,9),(33,26,11,10),(21,21,13,12),(12,17,8,8),(29,13,10,9)],
            2=>[(13,27,9,11),(31,28,8,7),(28,17,10,9),(17,13,10,10)],
            _=>[(21,29,12,10),(25,20,11,10),(20,13,8,10),(23,7,6,6)]
        };
        foreach(var (x,y,rx,ry) in foliage)Oval(x,y,rx+1,ry+1,Deep);
        foreach(var (x,y,rx,ry) in foliage)
        {
            Oval(x,y,rx,ry,dark);Oval(x-1,y-2,rx-2,ry-2,mid);Oval(x-2,y-ry/2,rx-4,ry/3,top);
            Branch(x-4,y-2,top,mid);Branch(x+2,y+2,mid,dark);
            if(variant==1)
                for(int d=-6;d<6;d+=3)
                {
                    int size=6+(d+12+x)%6;
                    Bar(x+d,y+4,2,size,dark);Bar(x+d,y+2,1,size,mid);Bar(x+d,y+7,2,1,top);
                }
        }
        Branch(15,49,Lime,Deep);Branch(28,48,Leaf,Deep);
    }

    internal void Reeds(bool flowers)
    {
        Oval(10,16,9,2,0x407f65);
        foreach(var (x,y,r) in new[]{(6,14,4),(12,15,3),(16,14,2)})
        {
            Oval(x,y,r,r-1,0x536e65);Oval(x-1,y-1,r-1,r-2,0x9fa789);
            Bar(x-2,y-2,r,1,0xe6d198);
        }
        for(int i=0;i<6;i++)
        {
            int x=6+i,y=8+(i*3)%5;
            Ray(x,15,i*2-5,-y,Deep);
            Ray(x+1,14,i*2-5,-y+2,0x99b449);
            if(i is 1 or 3)
            {
                Bar(x+i*2-5,12-y,2,5,Wood);Bar(x+i*2-5,12-y,1,3,Honey);
            }
        }
        if(flowers) Flower(14,11,0xffb4a0);
    }
    internal void Lily()
    {
        Oval(6,6,6,3,0x227e7e);Oval(6,5,5,2,0x8dbb54);
        Bar(1,5,4,1,0x2ba6a4);Bar(4,3,4,1,Lime);
        Oval(14,10,4,2,0x227e7e);Oval(14,9,4,2,0x8dbb54);
        Bar(13,7,3,1,Lime);
        Bar(7,2,4,3,0xfa8998);Bar(6,1,2,3,0xffcbb5);Bar(9,1,2,3,0xffe6cc);
    }
    internal void Threshold()
    {
        for(int row=0;row<8;row++)
        for(int col=0;col<3;col++)
        {
            int x=col*7+row%2*4,y=row*6;
            int color=col switch {0=>0xd5a466,1=>0xae825b,_=>0x947259};
            Box(x,y,8,7,color,0x84604b);
            Bar(x+1,y+1,6,1,col==0?0xf9cf86:0xd9a679);
        }
    }

    internal void Lantern()
    {
        Box(5,8,6,31,Wood);Bar(6,10,1,25,Honey);Box(3,34,10,6,Stone);
        Ray(8,19,10,-10,Ink,3);Ray(8,19,10,-10,Oak);
        Box(2,7,23,5,Oak);Bar(3,8,21,1,Honey);
        Box(6,3,4,5,Wood);Box(4,2,8,4,Roof);
        Bar(19,11,2,5,Ink);Box(15,16,10,12,Wood);Bar(17,17,6,9,0xf8a137);
        Bar(18,18,4,6,Cream);Bar(19,19,2,4,0xfffee2);
        Box(14,14,12,4,Brick);Bar(16,15,8,1,Sun);Box(18,28,4,3,Honey);
        Ivy(5,10,14);
    }
}
