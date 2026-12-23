using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // 51x56. Row 40 is the front of the solid stone base. The last 15 pixels
    // are shallow approach steps in the walkable tile immediately south.
    internal void DescentDoor(SealRoom family,int frame,bool done)
    {
        bool salt=family==SealRoom.Prism,kiln=family==SealRoom.Foundry;
        int edge=salt?0x263957:0x282133,dark=salt?0x416782:kiln?0x48303b:0x4e4143;
        int brick=salt?0x8db8bf:kiln?0x7d4942:0x91807a,cap=salt?0xe1e7ce:kiln?0xc16543:0xd9b481;
        int light=done?0x78edba:salt?0x96fff4:kiln?0xff8440:0xffcd6a;
        int trim=salt?0x258a95:kiln?Brick:Deep;
        // Stepped cheeks, an arch of wedge stones and a recessed black stair.
        for(int i=0;i<5;i++)
        {
            int inset=i<3?i:2*i-2;
            Box(inset+1,34-i*6,49-inset*2,8,brick,edge);
            Bar(inset+2,35-i*6,47-inset*2,1,cap);
            for(int j=10+i%2*4;j<49-inset;j+=10)Bar(j,36-i*6,1,5,dark);
        }
        Oval(25,26,17,17,edge);
        Oval(25,26,16,16,brick);
        Oval(25,27,13,14,dark);
        Box(11,26,29,17,dark,edge);
        Oval(25,26,11,11,edge);
        Bar(14,26,23,17,edge);
        Bar(16,25,19,16,0x151526);
        for(int i=-3;i<=3;i++)
        {
            double a=i*.39;
            int x=25+(int)Math.Round(Math.Sin(a)*15),y=26-(int)Math.Round(Math.Cos(a)*15);
            Box(x-3,y-3,7,7,brick,dark);
            Bar(x-2,y-2,5,1,cap);
        }
        for(int i=0;i<7;i++)
        {
            int x=17-i,y=35+i*3;
            Box(x,y,17+2*i,4,i<3?dark:brick,edge);
            Bar(x+1,y+1,15+2*i,1,i<3?brick:cap);
        }
        for(int side=-1;side<=1;side+=2)
        {
            int x=25+side*16;
            Box(x-4,24,9,18,brick,edge);
            Bar(x-3,25,2,15,cap);Bar(x+2,25,2,15,dark);
            Box(x-5,21,11,5,brick,edge);Bar(x-4,22,9,1,cap);
            Box(x-5,37,11,6,dark,edge);Bar(x-4,38,9,2,brick);
            int wing=25+side*20;
            if(kiln)
            {
                Box(wing-3,3,7,17,dark,edge);Box(wing-4,2,9,4,brick,edge);
                Bar(wing-1,9,2,7,light);
                Ray(x,21,side*5,-3,edge,2);
            }
            else if(salt)
            {
                Ray(wing,22,side*3,-12,edge,3);Ray(wing+1,20,side*3,-10,cap,2);
                for(int j=0;j<3;j++)Ray(wing,j*4+10,-side*(4-j),-4,trim,2);
            }
            else
            {
                for(int j=0;j<5;j++)
                {
                    int u=wing+side*(j%3),v=9+j*3;
                    Oval(u,v,3,2,Deep);Bar(u-2,v-1,3,1,j%2==0?Lime:Leaf);
                }
            }
            int pulse=(frame+(side+1))%4;
            Box(x-3,30,7,4,Honey,edge);
            Oval(x,28,2,3,trim);Oval(x,28,2,2,light);
            Bar(x-1+pulse%2,24-pulse%3,2,5,Cream);
            Bar(x+side*2,21+pulse,1,1,light);
        }
        // The same arrow is used on the map. A green check remains after clearing.
        Box(20,5,11,13,trim,edge);Bar(21,6,9,1,Honey);
        if(done)
        {
            Ray(22,11,2,2,light,2);Ray(24,13,4,-5,light,2);
        }
        else
        {
            Bar(24,8,3,6,light);
            for(int k=0;k<4;k++)Bar(21+k,11+k,9-2*k,1,light);
            if(!salt&&!kiln)Bar(20,18,11,1,Lime);
        }
    }

    internal void VaultChest(bool open)
    {
        if(!open){Chest();return;}
        Box(0,0,22,8,Wood);Box(2,1,18,5,Ink,Oak);
        Box(0,7,22,11,Wood);Box(1,7,20,6,Abyss,Honey);
        Bar(3,13,2,4,Oak);Bar(17,13,2,4,Oak);
    }
}
