namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // One die per denomination: sun, diamond and square hole. Their
    // silhouettes still differ with saturation turned all the way down.
    internal void Coin(int value)
    {
        const int edge=0x291e34;
        var (shade,metal,lip,shine)=value switch
        {
            300=>(0x96511b,0xe19324,0xffcf3c,0xfff9ad),
            30=>(0x40547c,0x829cc4,0xc3e6ee,0xffffff),
            _=>(0x873828,0xcd6142,0xf5a166,0xffdda1)
        };
        for(int i=0;i<15;i++)
        {
            int r=Math.Abs(7-i);
            int cut=r switch {7=>5,6=>3,5=>2,4=>1,3=>1,_=>0};
            Bar(cut,i+1,16-2*cut,1,edge);
            if(i<14 && i>0)Bar(cut+1,i+1,14-2*cut,1,shade);
        }
        for(int i=0;i<12;i++)
        {
            int cut= Math.Min(i,11-i) switch {0=>4,1=>2,2=>1,_=>0};
            Bar(1+cut,i+1,14-2*cut,1,lip);
            if(i is >1 and <10)Bar(3+cut,i+1,10-2*cut,1,shade);
            if(i is >2 and <10)Bar(4+cut,i+1,8-2*cut,1,metal);
        }
        Bar(5,1,5,1,shine);Bar(3,2,3,1,shine);Bar(2,3,2,2,shine);
        Bar(5,13,6,1,metal);
        if(value==300)
        {
            Bar(7,3,2,8,lip);Bar(4,6,8,2,lip);Bar(6,5,4,4,lip);
            Bar(7,5,2,3,shine);Bar(6,6,4,1,shine);
        }
        else if(value==30)
        {
            for(int j=0;j<7;j++)
            {
                int x=Math.Abs(j-3);
                Bar(4+x,j+4,8-2*x,1,shine);Bar(8,j+4,4-x,1,lip);
            }
            Bar(7,6,2,3,shade);
        }
        else
        {
            Box(5,4,6,6,edge,lip);
            Bar(6,5,4,1,shade);Bar(6,10,5,1,shine);
        }
    }
}
