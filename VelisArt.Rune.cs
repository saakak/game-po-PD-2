namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    internal void RuneTile(int mask,bool lit)
    {
        int baseColor=lit ? 0x184961 : 0x29304c;
        int channel=lit ? 0x33cfc9 : 0xa47446;
        int light=lit ? 0xc3ffda : 0xf6c776;
        Box(0,0,25,25,baseColor,0x14162c);
        Bar(1,1,23,1,lit?0x479793:0x505479);
        Bar(1,23,23,1,0x171d36);
        for(int x=3;x<=21;x+=18)
        for(int y=3;y<=21;y+=18)
        {
            Box(x-1,y-1,3,3,0x59607c,0x14162c);
            Bar(x,y,1,1,0xb18757);
        }
        foreach(var (bit,x,y) in new[]{(1,0,-1),(2,1,0),(4,0,1),(8,-1,0)})
        {
            if((mask&bit)==0) continue;
            for(int i=0;i<13;i++)
            {
                int px=12+i*x,py=12+i*y;
                Bar(px-3*Math.Abs(y),py-3*Math.Abs(x),1+6*Math.Abs(y),1+6*Math.Abs(x),0x11192d);
                Bar(px-2*Math.Abs(y),py-2*Math.Abs(x),1+4*Math.Abs(y),1+4*Math.Abs(x),channel);
                Bar(px,py,1,1,light);
            }
        }
        for(int y=-5;y<=5;y++)
        {
            int radius=5-Math.Abs(y);
            Bar(12-radius,12+y,2*radius+1,1,0x151d36);
            if(radius>=1) Bar(13-radius,12+y,2*radius-1,1,0xe5ac61);
            if(radius>=2) Bar(14-radius,12+y,2*radius-3,1,lit?0x0db6b4:0x544161);
        }
        Bar(11,11,2,2,lit?0xeeffff:0x877088);
    }
}
