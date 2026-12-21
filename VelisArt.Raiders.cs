namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    internal void BanditTent(bool cleared,int frame)
    {
        // The camp is still recognisable after the fight. A white pennant
        // and a cold fire replace the two red scarves above the stakes.
        for(int i=0;i<24;i++)
        {
            int left=18-i*2/3,y=12+i;
            Bar(left,y,21+i,2,Ink);
            Bar(left+2,y,18+i,1,0x68423a);
            Bar(left+2,y,9+i*2/3,1,cleared?0x827c60:0x9b4435);
            Bar(left+2,y,4,1,cleared?0xb7af84:0xd15236);
            if(i%6==0)Bar(left+6,y,10+i,1,Oak);
        }
        for(int i=0;i<18;i++)
        {
            int a=19-i/3;
            Bar(a,18+i,3+2*(i/3),1,Abyss);
            Bar(a-2,18+i,2,1,Honey);
            Bar(22+i/3,18+i,2,1,Wood);
        }
        Box(16,10,26,4,Wood);Bar(17,11,23,1,Honey);
        Box(37,3,3,34,Oak);
        int color=cleared?Cream:Roof;
        for(int i=0;i<14;i++)
        {
            int y=3+(int)(1.5*Math.Sin(i*.39+frame*1.57));
            Bar(39+i,y,1,8-i/5,Ink);Bar(39+i,y+1,1,6-i/5,color);
        }
        if(!cleared){Ray(42,5,4,3,Cream);Ray(42,8,4,-3,Cream);}
        Box(4,29,12,10,Oak);Ray(5,30,9,7,Honey);Ray(14,30,-9,7,Honey);
        for(int i=0;i<4;i++){Oval(43+i*4,37-i%2,3,2,Ink);Bar(42+i*4,35-i%2,3,2,Stone);}
        if(!cleared)
        {
            Oval(49,33,5,4,Brick);Ray(45,33,frame,frame-8,Roof,3);
            Ray(50,34,2, -6-frame,Sun,3);Oval(50,33,3,3,Honey);Bar(49,31,2,4,Cream);
        }
        else {Bar(45,33,9,2,Stone);Bar(46,34,6,2,Granite);}
    }

    private void Outlaw(bool bow,int pose)
    {
        int lift=pose==3?1:0,dx=pose==4?2:0;
        int coat=bow?0x467469:0x805046;
        int light=bow?0x88aa6b:0xc98652;
        Box(9,19,6,7-(pose==2?2:0),Wood);
        Box(17,19,6,7-(pose==1?2:0),Wood);
        Bar(10,21,4,1,Oak);Bar(18,21,4,1,Oak);
        Box(9,18,14,6,0x51304a,Abyss);
        Box(9+dx,11-lift,13,11,coat);
        if(!bow)
        {
            Ray(18,16,5,pose==3?-6:1,Ink,4);Ray(19,17,5,pose==3?-6:1,Oak,2);
        }
        Bar(11+dx,15-lift,2,5,light);Bar(9+dx,19,13,2,Ink);
        Box(14+dx,18,4,4,Honey);Bar(15+dx,19,2,2,Ink);
        // Hoods, kerchiefs and skin distinguish the thieves from the undead.
        int x=15+dx,y=8-lift;
        Oval(x,y,9,7,Ink);Oval(x,y-1,8,5,coat);
        Bar(x-4,y-5,8,2,light);Bar(x-6,y-3,3,2,light);
        Box(x-6,y-1,14,9,0xc57850);Bar(x-4,y,11,4,0xffc288);
        Bar(x-2,y+1,2,2,Ink);Bar(x+4,y+1,2,2,Ink);
        Ray(x-5,y+5,-6,-3,Brick,3);Ray(x-5,y+6,-7,4,Roof,2);
        Box(x-7,y+4,15,5,Brick);Bar(x-5,y+5,10,1,Roof);
        Bar(x-3,y+6,3,1,Sun);
        Bar(x-5,y+7,5,1,0xc34039);
        Bar(x-6,y-2,3,2,Brass);Bar(x-5,y-2,1,1,Gleam);
        Ray(x-5,y-4,4,-2,light);Bar(x+3,y-3,3,1,light);
        Bar(x-5,y,2,2,Wood);Bar(x-1,y,2,1,Ink);Bar(x+4,y,2,1,Ink);
        if(bow)
        {
            Quiver(1,6-lift,Ruby);
            Longbow(pose,Brass,0xa7c86b);
        }
        else
        {
            Crest(x-11,1,Wine,Ruby);
            Bar(x+1,y+1,5,1,Ink);Bar(x+4,y+1,3,3,Abyss);
            Bar(x+4,y+2,1,1,Honey);
            Box(6,15,6,5,Wood);Bar(7,16,3,2,Honey);
            int hand=pose==3?11:17;
            int rise=pose==3?-8:pose==4?0:-9;
            Ray(21,hand,6,rise,Ink,4);Ray(22,hand,6,rise,0x95afb9,2);
            Ray(23,hand,6,rise,SteelFlash);Ray(27,hand+rise,3,-2,SteelFlash,2);
            Ray(26,hand+rise+3,4,-3,SteelRim);Ray(20,hand,3,2,Gleam);
            Ray(20,hand-1,5,3,Honey,2);Box(18,hand,5,5,Wood);Bar(19,hand+1,2,1,Oak);
        }
    }
}
