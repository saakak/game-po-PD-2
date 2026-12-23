namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // Five tiles across on the same foot line as the stone piers and the yard.
    internal void RiverCottage(int style)
    {
        var (tile,top,shade,plaster)=style switch
        {
            0=>(0xb64c35,0xf38748,0x783338,0xf7cb84),
            1=>(0x267875,0x55b99b,0x334451,0xf0cd91),
            2=>(0x964856,0xe37556,0x5c3046,0xe5b076),
            _=>(0x556a83,0x779ab3,0x3f3d54,0xffdb94)
        };
        bool gable=style is 0 or 2;
        int vent=gable?62:17;
        Box(vent,5,10,19,Brick);
        Bar(vent+1,7,3,14,Oak);
        Box(vent-2,3,14,5,Wood);Bar(vent-1,4,11,1,Honey);
        for(int i=0;i<4;i++)Bar(vent+1,8+i*4,7,1,Wood);
        Box(5,29,78,38,Wood);
        Bar(7,33,74,27,plaster);
        for(int i=0;i<8;i++)
        {
            Box(5+i*10,60,8+(i<7?2:0),7,0x77606a);
            Bar(6+i*10,61,6,2,0xa88e82);
        }
        foreach(int x in new[]{6,30,53,77})
        {
            Box(x,29,5,32,Oak);Bar(x+1,33,1,25,Honey);
        }
        Bar(10,33,68,5,0xb87746);
        for(int i=0;i<6;i++)
        {
            int y=9+i*4,l=11-2*i;
            Bar(l,y,88-2*l,7,Ink);Bar(l+1,y+1,86-2*l,5,shade);
            for(int x=l+2;x<86-l;x+=7)
            {
                int width=Math.Min(6,86-l-x);
                Bar(x,y+1,width,4,tile);Bar(x,y+1,width,1,top);Bar(x,y+2,1,2,top);
            }
        }
        Box(9,8,70,4,shade);Bar(10,9,67,1,top);
        Box(0,34,88,4,Wood);Bar(1,35,86,1,Honey);
        foreach(int x in new[]{14,59})
        {
            Box(x,40,15,14,Wood);
            Bar(x+2,42,11,10,0x345065);
            Bar(x+2,44,11,8,0xf59444);
            Bar(x+2,46,8,6,0xffda73);
            Bar(x+7,41,2,12,Wood);Bar(x+1,46,13,1,Wood);
            Bar(x-1,53,17,3,Wood);Bar(x,53,15,1,Honey);
            if(style==1 || style==3)
            {
                Box(x-2,53,19,6,Brick);
                Bar(x-1,54,17,2,Oak);
                for(int i=0;i<3;i++){Oval(x+2+i*5,52,3,2,Leaf);Flower(x+1+i*5,50,i%2==0?Cream:Sun);}
            }
        }
        Box(35,38,18,29,Wood);
        Box(37,39,14,26,Oak);
        for(int x=39;x<50;x+=3)Bar(x,40,1,24,Wood);
        Box(40,42,8,8,0xf7bf58);Bar(41,43,6,1,Cream);
        Bar(43,43,2,6,Wood);Bar(41,45,6,1,Wood);
        Bar(38,51,5,2,Wood);Bar(38,60,5,2,Wood);
        Box(46,53,4,4,Honey);Bar(47,54,2,1,Cream);
        Box(32,64,24,4,0xa98570);Box(30,67,28,4,0x805a53);
        Bar(33,65,21,1,0xf9d48f);Bar(31,68,26,1,0xe5ae79);
        if(gable)
        {
            for(int i=0;i<16;i++)
            {
                int x=44-i,y=20+i;
                Bar(x,y,1+2*i,4,Ink);Bar(x+1,y+1,Math.Max(0,2*i-1),3,Wood);
                Bar(x,y+1,2,2,top);Bar(43+i,y+1,2,2,tile);
            }
            Box(40,28,9,8,shade);Bar(42,30,5,4,Honey);Bar(44,30,1,4,Wood);
        }
        else
        {
            Ray(6,35,16,5,Ink);Ray(22,40,10,-4,Ink);
            for(int x=9;x<31;x+=5)
            {
                int y=x<22?36+(x-7)/3:40-(x-22)/3;
                Ray(x,y,1,4,x%2==0?Sun:Leaf,2);
            }
        }
        if(style<=1)
        {
            Box(0,57,11,10,Oak);Bar(1,59,9,1,Ink);Bar(1,64,9,1,Ink);
            Ray(66,63,12,-14,Wood,2);Ray(67,63,12,-14,Honey);
            Oval(66,62,3,5,Wood);Oval(66,62,2,4,Oak);
        }
        else
        {
            Bar(3,56,5,10,Deep);Oval(6,54,5,5,Leaf);Oval(4,51,3,4,Lime);
            Box(1,60,10,7,Oak);Bar(1,61,9,1,Honey);
            Box(75,58,12,9,Wood);Ray(76,59,8,5,Honey);Ray(84,59,-8,5,Oak);
        }
    }

    // Bent knees, boots in front and folded hands distinguish a seated
    // person from a walking trader. One cycle lifts a cup or turns a page.
    internal void RiversideReader(int style,int phase)
    {
        int coat=style switch{0=>0x378981,1=>0xbd4d38,2=>0x677340,_=>0x6a528b};
        int hair=style switch{0=>Wood,1=>0x894435,2=>0x93746b,_=>0x713b3a};
        int y=phase==2?1:0;
        Box(6,18,20,5,Wood);Bar(8,19,16,1,Honey);
        Box(9,11+y,14,9,coat);
        Box(9,3+y,14,11,0xf5ae72);
        Bar(11,7+y,10,5,0xffc98d);
        Bar(12,9+y,2,2-y,Ink);Bar(18,9+y,2,2-y,Ink);
        Bar(15,12+y,2,1,Brick);
        Bar(8,5+y,3,6,hair);Bar(21,5+y,3,6,hair);
        Box(10,1+y,12,5,hair);Bar(11,2+y,8,1,Oak);
        if(style is 1 or 3)
        {
            Box(9,y,14,5,coat);Bar(10,y+1,9,1,Cream);
            Box(5,4+y,22,3,Wood);Bar(6,5+y,20,1,Honey);
        }
        else
        {
            Box(6,5+y,4,5,hair);
            Ray(17,2+y,4,3,hair,2);Bar(7,7+y,2,2,Sun);
        }
        Box(10,14+y,12,3,style==1?Honey:0xe9bf7c);
        foreach(int x in new[]{10,17})
        {
            Box(x,18,5,5,0x545365);Box(x-1,20,6,4,0x643a32);
            Bar(x,21,3,1,Oak);
        }
        if(style%2==0)
        {
            Box(10,16+y,12,5,0x864533);
            Bar(11,16+y,4,3,Cream);Bar(17,16+y,4,3,Cream);
            Bar(12,17+y,3,1,Oak);Bar(17,17+y,3,1,Oak);
        }
        else
        {
            int rise=phase==1?2:phase==2?4:0;
            Box(17,15-rise,6,5,0xd18d56);Bar(18,15-rise,4,1,Cream);
            Bar(20,17-rise,3,2,0xffba7f);
        }
        Bar(9,16+y,3,3,0xffbf89);
    }

    internal void RiverStone(int kind)
    {
        if(kind==0){Outcrop();return;}
        Oval(12,15,11,4,Deep);
        void Slab(int x,int y,int span,int rise,int body,int light)
        {
            for(int i=0;i<rise;i++)
            {
                int left=x+Math.Max(0,(rise-i)*2/3-2),right=x+span-Math.Max(0,(rise-i)/2-1);
                int width=right-left;
                Bar(left,y+i,width,2,Ink);
                if(i==0)continue;
                Bar(left+1,y+i,width-2,1,body);Bar(left+1,y+i,Math.Max(1,(width*2/3)-i/3),1,light);
                if(i==1)Bar(left+2,y+i,width-4,1,0xe5c7a1);
            }
        }
        var (baseColor,face)=kind switch {
            1=>(0x676978,0x9b9ba0),2=>(0x87635b,0xba8d73),
            3=>(0x6b7274,0x8e998a),4=>(0x625e76,0x9589a0),_=>(0x736059,0xa38369)};
        if(kind==4)
        {
            Slab(4,10,17,6,baseColor,face);Slab(5,6,13,5,baseColor,face);
            Slab(9,2,10,5,baseColor,face);
        }
        else
        {
            Slab(kind%2==0?8:3,kind==1?5:3,13,kind==1?9:12,baseColor,face);
            Slab(kind%2==0?2:13,10,10,6,baseColor,face);
            if(kind%2==0)Slab(13,13,9,4,baseColor,face);
        }
        if(kind==3 || kind==5)
        {
            Oval(10,5,4,2,Leaf);Bar(7,4,4,1,Lime);
            Ray(7,6,-3,6,Leaf,2);Bar(8,6,1,3,Lime);
            if(kind==5)Flower(12,4,Cream);
        }
        else if(kind==2){Ray(16,6,-3,3,Ink);Ray(13,9,2,3,Ink);}
        Bar(4,15,4,1,Lime);Bar(3,14,2,2,Leaf);
    }
}
