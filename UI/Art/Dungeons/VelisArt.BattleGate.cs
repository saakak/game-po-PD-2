using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // One header plus the two jambs replace exactly three border cells.
    // Local Y runs from the outside of the wall to the walkable threshold.
    internal void BattleGate(SealRoom stone,bool timber,int direction,int lift)
    {
        if(direction!=-1)
        {
            var top=new VelisArt(60,20);
            top.BattleGate(stone,timber,-1,lift);
            for(int y=0;y<20;y++)
            for(int x=0;x<60;x++)
                pixels[direction==0?x*20+19-y:(19-y)*60+x]=top.pixels[y*60+x];
            return;
        }

        var g=timber?new Inlay(0x291e32,0x513543,0x976048,0xe1ad69,0xb87742,0xffdb76):PassageStone(stone);
        const int recess=0x130f23;
        bool open=lift==4;
        int signal=open?0x8cffe1:g.Accent;
        Bar(0,0,60,20,g.Edge);
        for(int row=0;row<4;row++)
        for(int col=-1;col<6;col++)
        {
            int u=col*12+(row%2)*6,v=row*5;
            Bar(u,v,11,4,g.Dark);Bar(u,v,10,1,g.Face);
        }
        Bar(0,0,60,2,g.Trim);Bar(0,0,60,1,g.Top);

        // Dark recess, three worn steps, and the light seen in the tunnel.
        Bar(19,3,22,17,recess);
        if(lift>0)
        {
            Bar(20,6,20,14,0x295662);Bar(22,5,16,13,0x4ca79d);
            Bar(24,5,12,10,0x8de4c8);Bar(26,5,8,7,0xffefa8);
            for(int i=0;i<3;i++)
            {
                int x=22-i,y=11+3*i;
                Bar(x,y,60-2*x,3,g.Dark);Bar(x,y,60-2*x,1,i==0?signal:g.Top);
                Bar(x+2,y+1,56-2*x,1,g.Face);
            }
        }
        // The grate retracts into the lintel. No second gate under the first.
        int bottom=19-4*lift;
        if(lift<4)
        {
            for(int x=21;x<40;x+=4)
            {
                Bar(x,3,2,bottom-3,g.Face);Bar(x,3,1,bottom-3,g.Top);
                Bar(x,bottom,1,1,g.Trim);
            }
            if(bottom>8)
            {
                Bar(20,bottom-5,20,3,g.Edge);Bar(20,bottom-5,20,1,g.Trim);
                Box(27,bottom-7,6,6,g.Accent,recess);Bar(29,bottom-5,2,2,g.Dark);
            }
        }

        for(int side=0;side<2;side++)
        {
            int x=side==0?11:40;
            for(int j=0;j<3;j++)
            {
                int y=3+j*5;
                Box(x+1,y,7,6,g.Face,g.Edge);Bar(x+2,y+1,5,1,g.Trim);
                Bar(x+(side==0?6:2),y+1,1,3,g.Top);
            }
            Box(x,15,9,5,g.Trim,g.Edge);Bar(x+1,16,7,1,g.Top);
            Box(x,3,9,4,g.Trim,g.Edge);Bar(x+1,4,7,1,g.Top);
            int k=side==0?3:51;
            Box(k,6,6,10,g.Face,g.Edge);Bar(k+1,7,4,1,g.Top);
            Bar(k+2,9,2,5,signal);
            Bar(k+2,9,2,2,open?0xfff8b8:g.Top);
        }
        for(int i=0;i<6;i++)
        {
            int x=15+5*i,y=i is 0 or 5?2:i is 1 or 4?1:0;
            Box(x,y,6,5,g.Trim,g.Edge);Bar(x+1,y+1,4,1,g.Top);
        }
        Box(26,0,8,6,g.Face,recess);
        Ray(28,3,1,-1,signal);Ray(30,2,1,1,signal);
    }
}
