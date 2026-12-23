namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    internal void Lighthouse(int phase)
    {
        SailFlag(26,0,phase);
        for(int row=0;row<14;row++)
        {
            Bar(25-row,13+row,3+row*2,1,SailDeep);
            Bar(26-row,13+row,1+row*2,1,row%4==0?Sun:Vane);
        }
        Box(11,25,31,4,Roof);Box(14,29,25,16,SailBlue);
        for(int x=16;x<=34;x+=6){Box(x,29,5,15,Honey,Wood);Bar(x+1,30,3,7,Sun);}
        Oval(26,36,5+phase%2,5,Cream);Oval(26,36,2,4,Shell);
        Box(6,43,41,6,Awning,SailDeep);
        for(int i=6;i<48;i+=5)Bar(i,39,2,6,SailDeep);
        Bar(5,38,43,2,SailDeep);Bar(6,38,41,1,Honey);
        for(int j=0;j<52;j++)
        {
            int left=13-j/9,right=53-left*2;
            bool red=j is >=8 and <19 or >=31 and <42;
            Bar(left,49+j,right,1,Ink);Bar(left+1,49+j,right-2,1,red?Vane:Shell);
            Bar(left+1,49+j,6,1,red?Brick:0xbba79b);Bar(left+7,49+j,2,1,red?Roof:0xe9cead);
            Bar(left+right-4,49+j,2,1,red?Sun:Strand);
        }
        foreach(int y in new[]{53,73}){Box(23,y,7,10,SailBlue);Bar(24,y+1,3,5,SeaLight);}
        Box(3,98,47,9,HarbourStone);Bar(5,99,43,2,Shell);
        Oval(26,93,7,7,Ink);Bar(19,93,15,12,Ink);Bar(21,93,11,12,SailBlue);
        Box(17,104,19,4,HarbourStone);Bar(18,105,17,1,Strand);
    }

    private void Porthole(int cx,int cy,int r)
    {
        Oval(cx,cy,r,r,Ink);Oval(cx,cy,r-1,r-1,Honey);
        Oval(cx,cy,r-2,r-2,SailBlue);Bar(cx-1,cy-r+3,2,r*2-5,SeaLight);
        Bar(cx-r+3,cy-1,r*2-5,2,SeaLight);
        Bar(cx-2,cy-2,2,2,Foam);
    }
    internal void QuayHouse(bool charts)
    {
        Box(2,34,77,51,0xe5bd93);
        Bar(7,38,70,37,Shell);
        for(int x=5;x<77;x+=13)
        {
            Box(x,75,12,8,HarbourStone,Wood);
            Bar(x+1,76,10,2,0xe6a66f);
        }
        int tint=charts?SailBlue:Roof,bright=charts?SailLight:Sun,shadow=charts?SailDeep:Brick;
        if(!charts)
        {
            Box(57,6,12,20,Shell);Box(55,4,16,5,Brick);Bar(57,6,12,1,Sun);
        }
        for(int row=0;row<34;row++)
        {
            int edge=charts?2+(int)(31-Math.Sqrt(1024-Math.Pow(32-row,2))):17-row/2;
            Bar(edge,row+8,81-2*edge,1,Ink);
            Bar(edge+1,row+8,79-2*edge,1,row%6==0?shadow:row%6==1?bright:tint);
            if(row%6 is 2 or 3) for(int x=edge+6;x<77-edge;x+=13)Bar(x,row+8,2,1,bright);
        }
        Box(0,39,81,6,shadow);Bar(2,40,77,1,bright);
        for(int x=5;x<=75;x+=10)Bar(x,45,2,3,Wood);
        if(charts)
        {
            Box(37,3,7,8,Honey);Box(39,0,3,6,Honey);
            Oval(40,29,12,12,SailDeep);Oval(40,29,10,10,Honey);Oval(40,29,8,8,SailBlue);
            Ray(34,35,12,-12,Shell,2);Ray(36,33,8,-8,Vane,2);Oval(40,29,2,2,Shell);
        }
        else
        {
            Box(27,18,27,17,Shell);Bar(28,20,25,13,SailBlue);
            Bar(32,23,2,9,Cream);Bar(33,28,15,3,Shell);Bar(46,27,2,5,Cream);
            Bar(35,25,5,2,Shell);Bar(40,26,6,2,Vane);
        }
        foreach(int x in new[]{16,64})
        {
            Porthole(x,58,8);
            Box(x-10,67,21,4,Oak);
            if(!charts) for(int i=-1;i<=1;i++){Oval(x+i*5,65,4,2,Leaf);Bar(x+i*5,63,2,2,i==0?Honey:Vane);}
        }
        Oval(40,60,11,10,tint);Oval(40,60,8,8,Ink);
        Bar(29,60,23,24,tint);Bar(32,60,17,24,Ink);Bar(34,61,13,22,Wood);
        for(int x=34;x<=46;x+=4) Bar(x,62,2,20,Oak);
        Bar(33,64,15,2,SailDeep);Bar(33,78,15,2,SailDeep);Box(43,70,4,4,Honey);
        Box(25,82,31,5,HarbourStone);Bar(26,83,29,1,Shell);
        if(charts)
        {
            Box(56,68,17,14,SailBlue);Box(57,67,14,12,Cream,Wood);
            Ray(59,76,9,-7,Awning);Bar(61,70,2,2,Roof);Bar(65,75,3,1,Oak);
        }
    }

    internal void SaltPans()
    {
        Box(2,30,77,40,Oak);
        for(int j=0;j<2;j++)
        for(int i=0;i<3;i++)
        {
            int x=4+i*25,y=32+j*18;
            Box(x,y,23,17,Shallows,Wood);
            Bar(x+1,y+1,21,2,Lagoon);Bar(x+5,y+5,9,1,Foam);
            for(int n=0;n<9;n++)Bar(x+11-n,y+6+n,2*n+1,1,n>6?0xb7e6dc:Shell);
            Bar(x+8,y+12,5,2,Foam);
        }
        foreach(int x in new[]{4,27,50,73}){Box(x,13,4,51,Oak);Bar(x+1,14,1,48,Honey);}
        for(int j=0;j<24;j++)
        {
            int pad=11-j/2;
            Bar(pad,j+2,81-pad*2,1,Wood);
            for(int x=pad+1;x<80-pad;x++)Bar(x,2+j,1,1,(x/10%2==0?j<20?Awning:SeaShade:j<20?Shell:Strand));
        }
        Bar(0,26,81,2,Wood);
        Box(28,17,25,16,SailBlue);Ray(39,21,0,8,Shell,2);Ray(35,25,8,0,Shell,2);
        Ray(37,23,4,4,Shell,2);Ray(37,27,4,-4,Shell,2);
        Box(23,60,35,12,Wood);for(int i=0;i<4;i++)Bar(24,61+i*3,33,2,Oak);
        Box(7,55,14,14,HarbourStone);Oval(14,56,6,2,Shell);Bar(8,63,12,2,SailBlue);
    }
}
