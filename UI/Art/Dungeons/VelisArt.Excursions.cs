using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    internal void WildWarning()
    {
        Oval(21,8,21,8,0x924639);
        Oval(21,8,19,7,0xf4a148);
        Oval(21,8,17,5,0xab653a);
        for(int x=5;x<40;x+=8)Bar(x,12,2,2,Cream);
    }

    internal void ExcursionSite(EncounterId kind,int phase,bool done)
    {
        if(kind==EncounterId.Postern)
        {
            Oval(20,21,19,11,Ink);Oval(20,20,17,10,HarbourStone);Oval(20,21,13,8,Abyss);
            if(done)
            {
                for(int i=0;i<4;i++){Bar(12+i*2,16+i*3,15-i*2,2,i%2==0?Stone:Slate);}
            }
            else
            {
                Box(9,15,23,11,Wood);
                for(int x=11;x<31;x+=5)Bar(x,16,3,9,Oak);
                Box(16,18,8,6,Honey);Bar(19,20,2,3,Ink);
            }
            Box(1,6,6,19,Oak);Box(0,4,9,10,Honey);Bar(2,6,5,6,phase%3==0?Sun:Cream);
            return;
        }
        if(kind is EncounterId.Festival or EncounterId.Challenge)
        {
            int color=kind==EncounterId.Festival?Brick:SailBlue;
            Box(2,23,37,8,Wood);Bar(4,24,33,2,Honey);
            foreach(int x in new[]{3,33}){Box(x,2,5,23,Wood);Box(x-1,0,7,5,Honey);}
            Box(4,4,34,4,Honey);Bar(7,8,27,6,color);
            for(int i=0;i<3;i++){Bar(8+i*9,13,6,3,color);Bar(9+i*9,16,4,2,color);}
            Oval(20,17,10,10,Ink);Oval(20,17,9,9,Honey);Oval(20,17,7,7,color);
            if(done){Ray(15,17,3,3,Lime,2);Ray(18,20,6,-7,Lime,2);}
            else
            {
                Ray(15,12,9,9,Shell,2);Ray(15,21,9,-9,Shell,2);Box(18,15,5,5,SeaLight);
            }
            return;
        }
        if(done)
        {
            Ray(11,28,18,-6,Wood,4);Ray(11,22,18,6,Oak,3);
            Oval(20,23,5,6,Sun);Oval(20,24,3,3,Honey);Bar(20,13+phase,2,4,Sun);
        }
        else
        {
            if(kind==EncounterId.Hound)Hound(15,16,phase/2);
            else {Denizen(Models.EnemyType.ChthonicArcher,phase/2);Bar(2,6,6,1,Sun);}
        }
        Box(30,14,4,18,Wood);Box(25,6,14,15,done?Deep:Brick);
        if(done){Bar(27,10,10,2,Cream);Ray(32,8,3,3,Cream);}
        else {Bar(31,8,2,7,Cream);Bar(31,16,2,2,Shell);}
    }

    internal void RoadOpponent(Excursion e,bool aim,bool half)=>RoadOpponent(e,aim?3:0,half);
    internal void RoadOpponent(Excursion e,int pose,bool half)
    {
        if(e.Id==EncounterId.Festival)
        {
            // Lann wears the guild colours and carries a padded practice sabre.
            bool aim=pose==3,hit=pose==4;
            int y=aim?3:hit?6:5;
            March(14,pose);
            Jerkin(14,14,SteelDeep,SteelMid,SteelRim);
            Crest(3,y-3,Wine,Ruby);
            Stamp(5,y,[
                "...0000000000.....",
                "..0123343332210...",
                ".012344332221210..",
                "01222332322212210.",
                "013335555555553210",
                "000006666666660000",
                ".011065066660560..",
                ".012065066660560..",
                "..0110666656660...",
                "...010555555550...",
                "....01115445110...",
                ".....001111100...."],[Abyss,SteelDeep,SteelMid,SteelRim,SteelFlash,0xb35b39,0xffcb87]);
            int hand=aim?10:18;
            Ray(18,17,4,hand-17,Abyss,5);Ray(19,18,4,hand-17,SteelMid,3);
            int rise=hit?0:aim?-9:-7;
            Ray(22,hand,6,rise,Abyss,4);Ray(23,hand+1,6,rise,Honey,2);
            Ray(24,hand,6,rise,Gleam);
            Box(20,hand,6,5,Wood,Abyss);Bar(21,hand,5,1,Brass);
            int shield=aim?10:13;
            Box(2,shield,11,11,Wine,Abyss);Bar(3,shield+1,9,2,Brass);
            Emblem(7,shield+5,Roof);Bar(6,shield+5,3,1,Gleam);
        }
        else
        {
            Denizen(e.Kind,pose);
            if(e.Id==EncounterId.Postern)
            {
                Box(2,19,10,7,0xf2da9c,Abyss);
                Ray(3,20,3,3,Wood);Ray(10,20,-3,3,Wood);Bar(6,22,2,2,Ruby);
            }
            if(e.Id==EncounterId.Challenge)
            {
                // Ayra's two orbiting runes match the safe-tile effect.
                for(int s=-1;s<=1;s+=2)
                {
                    int u=15+11*s,v=pose==3?5:pose==4?16:21;
                    Ray(u-2,v,2,-3,MailFoam);Ray(u+2,v,-2,-3,MailFoam);
                    Ray(u-2,v,2,3,MailFoam);Ray(u+2,v,-2,3,MailFoam);
                    Bar(u,v-1,1,2,SteelFlash);
                }
            }
        }
        if(half)
        {
            for(int i=0;i<3;i++){Bar(4+i*10,3+i%2,3,2,Honey);Bar(5+i*10,1+i%2,1,5,Cream);}
        }
    }

    internal void OutingTile(EncounterId kind,int pattern,bool wall,bool column)
    {
        if(kind==EncounterId.Windwatch)
        {
            if(wall)
            {
                Box(0,0,20,20,column?0x314047:0x31454a,0x19282b);
                for(int i=0;i<2;i++)
                    for(int j=0;j<2;j++)
                    {
                        int x=i*10+1,y=j*10+1;
                        Box(x,y,9,9,0x455b60,0x25383d);Bar(x+1,y+1,7,2,0x667779);
                    }
                if(column)
                {
                    Box(4,2,12,16,0x344452);Box(3,1,14,4,0x778588);
                    Ray(6,10,4,-4,SeaLight);Ray(10,6,3,4,SeaLight);
                    Ray(6,10,4,4,SeaLight);Ray(10,14,3,-4,SeaLight);
                }
            }
            else
            {
                Box(0,0,20,20,pattern%2==0?0x687d7a:0x6a807c,0x42585b);
                Bar(1,1,18,1,0x92a294);Bar(2+pattern%5,15,4,2,0x566967);
                if(pattern%3==0){Ray(17,2,-5,4,0x516568);Bar(12,6,1,3,0x516568);}
            }
            return;
        }
        if(kind==EncounterId.Postern)
        {
            if(!wall)
            {
                for(int row=0;row<4;row++)
                {
                    Bar(0,row*5,20,5,0x45323b);Bar(0,row*5,19,4,(row+pattern)%3==0?0x76504b:0x68444a);
                    Bar(0,row*5,18,1,0x88564a);
                    if(row==pattern%4)Bar(4+row*2,row*5+2,4,1,0x513742);
                }
            }
            else
            {
                Box(0,0,20,20,Wood,Abyss);
                for(int j=0;j<2;j++)
                {
                    Box(1,1+j*9,18,9,0x352633);
                    for(int i=0;i<4;i++)Bar(3+i*4,4+j*9-i%3,3,5+i%3,(pattern+i+j)%3==0?HarbourStone:Slate);
                }
                if(column){Box(5,1,10,17,Oak);Bar(8,3,3,13,Honey);}
            }
            return;
        }
        if(kind==EncounterId.Challenge)
        {
            if(wall){Box(0,0,20,20,0x283653,SailDeep);Box(2,1,16,15,0x485376);Box(4,3,12,9,SailDeep);Bar(8,5,4,5,SeaLight);}
            else
            {
                Box(0,0,20,20,pattern%2==0?0x5a5770:0x58526b,0x393e58);
                Bar(2,2,3,1,0x79849b);Bar(15,17,3,1,0x48435a);
            }
            return;
        }
        if(wall)
        {
            if(column)
            {
                Box(1,4,18,15,0x56434a);Box(3,0,14,15,0x806454);Bar(5,1,10,4,0xa08564);
                if(kind==EncounterId.Festival)Box(5,3,10,11,Brick);
                else {Oval(6,5,5,4,Deep);Bar(4,3,5,2,Lime);}
            }
            else if(kind==EncounterId.Festival)
            {
                Bar(0,0,20,20,0x4a3530);
                for(int x=0;x<20;x+=5){Box(x,0,5,19,Wood);Bar(x+1,2,2,10,Oak);}
                Box(0,10,20,6,Wood);Bar(1,11,18,2,Honey);
            }
            else
            {
                Bar(0,0,20,20,0x284237);
                for(int i=0;i<4;i++)
                {
                    int x=i%2*10+4,y=i/2*9+4;
                    Oval(x,y+2,6,6,0x293d32);Oval(x,y,6,5,0x365842);
                    Bar(x-3,y-3,6,2,0x56834b);
                    if(pattern==i)Bar(x+1,y,2,2,Honey);
                }
            }
            return;
        }
        int floor=kind switch{EncounterId.Festival=>0xab754e,EncounterId.Hound=>0x8c7449,_=>0x757358};
        Box(0,0,20,20,floor,kind==EncounterId.Festival?0x91603d:0x695a41);
        Bar(1,1,18,1,kind==EncounterId.Festival?0xbc8954:0x9d8a5b);
        if(pattern%3==0){Bar(2,12,4,2,0x705540);Bar(8,5,2,1,0xd39860);}
        if(pattern==6 && kind!=EncounterId.Festival){Ray(13,16,-3,-5,Deep);Ray(13,16,4,-3,Leaf);}
    }

    internal void OutingBackdrop(EncounterId kind)
    {
        int baseColor=kind switch
        {
            EncounterId.Festival=>0x392631,EncounterId.Challenge=>0x151b33,EncounterId.Postern=>0x201c2b,
            EncounterId.Lookout or EncounterId.Windwatch=>0x182b38,_=>0x20332e
        };
        Bar(0,0,576,288,baseColor);
        for(int side=0;side<2;side++)
        {
            int start=side==0?6:420;
            if(kind==EncounterId.Festival)
            {
                for(int j=0;j<3;j++)
                {
                    int top=69+j*42;
                    Box(start,top+14,150,18,0x2c2028);Bar(start+1,top+14,148,3,0x825342);
                    for(int i=0;i<6;i++)
                    {
                        int x=start+i*24+12;
                        Oval(x,top,9,10,0x231e27);Oval(x,top-2,8,8,(i+j+side)%3==0?0x754942:0x46465a);
                        Bar(x-6,top,12,6,0xa57555);Bar(x-4,top+1,2,2,Abyss);Bar(x+2,top+1,2,2,Abyss);
                        Box(x-8,top+6,17,10,(i+j)%3==0?0x603342:0x2b494d,Abyss);
                    }
                }
                Ray(start,28,74,13,Honey);Ray(start+74,41,74,-13,Honey);
                for(int i=0;i<10;i++)
                {
                    int x=start+5+i*14,y=39-Math.Abs(5-i)*2;
                    for(int j=0;j<9;j++)Bar(x+j/2,y+j,11-j,1,(i+side)%2==0?Brick:0xa37e4b);
                }
            }
            else if(kind==EncounterId.Postern || kind==EncounterId.Challenge)
            {
                for(int j=0;j<4;j++)
                for(int i=0;i<3;i++)
                {
                    int x=start+i*48,y=16+j*65;
                    Box(x,y,42,61,kind==EncounterId.Postern?0x39212c:0x242d47,Abyss);
                    for(int k=0;k<4;k++)
                    {
                        Bar(x+2,y+12+k*14,38,3,kind==EncounterId.Postern?0x61413b:0x384766);
                        if(kind==EncounterId.Postern)
                            for(int a=0;a<5;a++)Bar(x+5+a*6,y+5+k*14,4,7,(i+j+k+a)%3==0?0x84584a:0x524052);
                    }
                    if(kind==EncounterId.Challenge)
                    {
                        Ray(x+21,y+9,13,22,0x427589,2);Ray(x+21,y+9,-13,22,0x427589,2);
                        Ray(x+21,y+51,13,-21,0x427589,2);Ray(x+21,y+51,-13,-21,0x427589,2);
                        Bar(x+19,y+26,6,10,0x60b1b0);
                    }
                }
            }
            else for(int j=0;j<6;j++)
            for(int i=0;i<4;i++)
            {
                int x=start+i*41+(j*19+i)%21,y=15+j*49;
                bool pine=kind is EncounterId.Lookout or EncounterId.Windwatch;
                Bar(x-4,y,8,38,0x392b2c);
                if(pine)
                {
                    for(int k=0;k<3;k++)for(int n=0;n<27;n++)
                        Bar(x-n/2-k*3,y+k*13-29+n,n+k*6+1,1,n<4?0x508078:k%2==0?0x254344:0x203a3f);
                }
                else
                {
                    Oval(x,y+3,24,22,0x162826);Oval(x-5,y-3,17,15,0x254733);
                    Oval(x+6,y-8,13,12,0x33583c);Bar(x+3,y-18,8,3,0x4e7742);
                }
            }
        }
    }
}
