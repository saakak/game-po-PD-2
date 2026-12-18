namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    internal void GardenBox(int phase)
    {
        Box(1,11,46,13,Oak);Bar(3,12,42,6,Wood);
        Bar(1,18,46,2,Honey);
        for(int i=0;i<5;i++)Bar(4+i*9,21,2,1,Ink);
        for(int i=0;i<4;i++)
        {
            int x=7+i*11;
            Bar(x-3,13,6,3,phase>1?0x4f3635:0x8c4c32);
            if(phase==0)continue;
            Bar(x,12,2,2,Cream);
            if(phase==1)continue;
            int y=phase==3?5:10;
            Bar(x,y,2,14-y,Deep);Ray(x,y+5,-4,-3,Leaf,2);Ray(x,y+3,4,-3,Lime,2);
            if(phase==3)
            {
                Oval(x,y,4,3,Leaf);Ray(x-3,y-3,6,6,Chalk);Ray(x-3,y+3,6,-6,SeaLight,2);
                Box(x-1,y-1,4,4,Honey);Bar(x,y,1,1,Cream);
            }
        }
    }

    internal void Archery()
    {
        foreach(int x in new[]{7,23,39})
        {
            Bar(x-2,0,4,18,Wood);Oval(x,9,7,7,Ink);Oval(x,9,6,6,Roof);
            Oval(x,9,4,4,Cream);Oval(x,9,2,2,Roof);
        }
        Ray(23,9,9,-7,Ink,2);Ray(23,9,9,-7,Honey);
    }

    internal void Bramble(int quality,bool picked)
    {
        for(int i=0;i<4;i++)
        {
            int x=i*6+5,y=10-i%2*4;
            Oval(x,y,5,6,Deep);Oval(x,y-1,4,4,i%2==0?Leaf:0x468858);
            Bar(x-3,y-3,4,2,Lime);
            if(!picked)
            {
                Box(x-1,y,4,4,quality>0?0xd54748:0x795393,Deep);
                Bar(x,y+1,1,1,Shell);
            }
        }
        if(!picked && quality==2){Ray(8,3,4,4,Shell,2);Ray(8,7,4,-4,SeaLight,2);Bar(10,4,1,3,Honey);}
    }

    internal void RopeWay()
    {
        for(int i=0;i<13;i++)
        {
            int y=5+(int)Math.Round(2.5*Math.Sin(i*Math.PI/12));
            Box(i*6+1,y,6,12,i%3==0?Oak:0xbd7044,Wood);
            Bar(i*6+2,y,4,1,Honey);
            Bar(i*6+3,y+9,1,1,Ink);
            if(i%2==0)Bar(i*6+3,y-4,2,7,Wood);
        }
        for(int x=0;x<80;x++)
        {
            int offset=(int)Math.Round(2.5*Math.Sin(x*Math.PI/80));
            Bar(x,2+offset,1,2,Wood);Bar(x,2+offset,1,1,Strand);
            Bar(x,15+offset,1,2,Wood);Bar(x,15+offset,1,1,Honey);
        }
    }
    internal void RopePost()
    {
        Box(1,15,12,5,Slate);Box(3,4,8,14,Wood);Bar(4,4,3,12,Oak);
        Box(1,0,12,10,SailDeep);Box(4,2,6,6,Honey);
        Bar(6,4,2,2,SailDeep);Bar(2,10,10,2,Cream);Bar(2,13,10,2,Honey);
    }

    internal void Hearth(int frame)
    {
        Box(5,0,9,16,Brick);
        for(int i=1;i<=10;i+=4)Bar(6,i,7,1,Oak);
        Box(4,8,24,28,Brick);
        Box(1,11,30,6,Roof);Bar(2,12,28,1,Sun);
        for(int x=5;x<27;x+=5)Bar(x,16,3,2,Oak);
        Oval(16,25,10,9,Oak);Oval(16,25,8,8,Ink);
        Bar(8,24,17,10,Ink);
        for(int i=0;i<5;i++)
        {
            int rise=3+(i*3+frame)%5;
            Bar(10+i*3,32-rise,2,rise,Sun);Bar(10+i*3,34-rise,2,rise-1,Honey);
        }
        Bar(10,32,14,1,Cream);Box(1,34,30,6,Stone);
        Bar(2,35,28,1,Shell);Box(25,17,5,10,Wood);
    }
    internal void TableAnvil()
    {
        Box(3,10,14,8,Wood);Bar(4,11,12,1,Oak);
        Bar(6,12,2,5,Oak);Bar(12,12,1,4,Oak);
        Box(7,4,7,8,Slate);Box(4,8,13,4,Slate);
        Box(3,0,16,6,Stone);Bar(0,0,6,3,Ink);Bar(1,1,17,2,Chalk);Bar(2,3,4,1,Slate);
        Bar(9,4,2,4,Stone);
    }
}
