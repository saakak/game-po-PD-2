namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // One tile of the fixed stockade. The timber coping continues across the
    // individual stone footings. Keep both edges inside the blocked column.
    internal void WatchFence(int variant)
    {
        Bar(1,0,14,16,Ink);
        for(int i=0;i<2;i++)
        {
            int y=i*8;
            Bar(2,y+1,12,7,0x80626A);Bar(3,y+1,10,5,0xAB8B78);
            Bar(3,y+1,10,2,0xE2B78F);Bar(4,y+1,2,1,Cream);
        }
        Bar(4,0,8,16,0x5E3530);Bar(5,0,5,16,Oak);Bar(5,0,2,16,0xEB984E);
        Bar(9,0,1,16,Wood);
        if(variant%3==0)
        {
            Box(1,1,14,10,Wood);Bar(2,2,12,2,Honey);
            Box(3,0,10,8,Oak);Bar(4,1,8,2,0xF5C779);
            Bar(5,4,6,2,Wood);Bar(7,4,2,1,Honey);
        }
        else
        {
            int y=variant%2==0?4:9;
            Box(3,y,10,5,Slate);Bar(4,y+1,8,1,Stone);Bar(6,y+1,2,2,Cream);
        }
        if(variant is 2 or 5 or 8)
        {
            int x=variant==5?12:2;
            Oval(x,10,3,3,Deep);Oval(x,9,3,2,Leaf);
            Bar(x-1,7,2,2,Lime);Box(x-1,11,3,4,Leaf,Deep);Bar(x-1,11,2,1,Lime);
        }
    }

    // Each half retracts behind its own lantern. The two leaves stay visible
    // against the outer wall, including their straps, runners and brass catch.
    internal void WatchLeaf(bool upper)
    {
        Box(1,0,14,24,Wood);
        for(int i=0;i<3;i++)
        {
            int x=2+i*4;
            Bar(x,1,3,22,i==1?0xC16A38:Oak);Bar(x,1,1,20,Honey);
        }
        for(int i=0;i<2;i++)
        {
            int y=3+i*13;
            Box(0,y,16,5,0x394251);Bar(1,y+1,14,1,0x839796);
            Bar(2,y+1,2,2,Cream);Bar(12,y+1,2,2,Cream);
        }
        int end=upper?19:0;
        Box(1,end,14,5,Wood);Bar(3,end+1,10,2,Honey);
        Box(5,end-1,6,7,0x99512A);Bar(6,end,4,4,0xFADC86);
        Bar(7,end+1,2,2,0x8B4628);
    }

    internal void WatchLantern(int frame)
    {
        Box(1,19,20,10,0x725665);Box(2,12,18,14,Stone);
        Bar(3,15,12,8,0xC4A088);Bar(4,16,2,7,0xEDC797);
        Bar(3,19,16,1,0x715360);Bar(11,19,1,6,0x634A53);
        Box(0,10,22,6,Wood);Bar(1,11,20,2,Honey);
        Box(4,1,14,12,Oak);Box(6,2,10,10,Sun);
        Bar(7,3,8,7,0xFFD259);Bar(9,4+frame%2,4,5,Cream);
        Bar(9,6,3,3,0xFFFFDD);
        Bar(3,0,16,3,Ink);Bar(4,0,14,2,Roof);Bar(5,0,9,1,Sun);
    }
}
