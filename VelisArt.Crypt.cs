namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    private const int Abyss=0x201c30, Mortar=0x393246, Slate=0x61556a, Rim=0x94819a;
    internal void Slab(int pattern)
    {
        int baseColor=pattern switch {1=>0x604e47,2=>0x594a44,3=>0x72594d,_=>0x675346};
        Bar(0,0,20,20,0x392c32);
        Bar(0,0,19,19,baseColor);
        Bar(1,0,17,1,0x8a6c58);
        Bar(0,1,1,16,0x806454);
        Bar(1,18,17,1,0x4c3a3b);
        Bar(18,1,1,17,0x52413e);
        foreach(int i in new[]{0,18}) foreach(int j in new[]{0,18}) Bar(i,j,1,1,0x403133);
        if(pattern==2)
        {
            Ray(18,4,-4,3,0x433338);Ray(14,7,0,3,0x433338);Ray(14,10,-3,2,0x433338);
            Bar(15,8,2,1,0x876b56);
        }
        if(pattern==1) {Bar(4,4,4,1,0x846650);Bar(3,5,2,1,0x846650);Bar(10,14,4,1,0x57403e);}
        if(pattern==3)
        {
            for(int i=0;i<4;i++){Bar(3+i,6-i,1,1,0x53413c);Bar(12+i,15-i,1,1,0x8a6c58);}
        }
    }

    internal void Masonry(int style)
    {
        Bar(0,0,20,20,Abyss);
        for(int i=0;i<3;i++)
        for(int j=-1;j<2;j++)
        {
            int x=j*13+((i+style)%2)*6,y=i*6;
            Bar(x,y,12,5,i==2?0x2d2332:0x473b4b);
            Bar(x+1,y,10,1,0x625060);
            Bar(x+1,y+4,11,1,Mortar);
        }
        Box(0,0,20,7,0x473b4b,Abyss);Bar(1,1,18,2,0x6e5861);
        Bar(2,1,12,1,0x92716b);Bar(1,5,18,1,Mortar);
        if(style==1)
        {
            Bar(1,1,11,2,Deep);Bar(1,2,4,4,Deep);Bar(3,1,6,1,Leaf);
            Bar(2,4,2,4,0x487358);Bar(7,3,1,3,Leaf);
        }
    }
    internal void Column()
    {
        Box(2,4,16,16,Mortar,Abyss);Bar(4,6,12,11,0x473b4b);
        Bar(5,6,2,11,0x6e5861);Bar(12,6,2,11,0x4c4158);
        Box(0,0,20,8,0x473b4b,Abyss);Bar(1,1,18,4,0x6e5861);
        Bar(3,1,14,1,0xa88374);
        Box(0,16,20,4,0x473b4b,Abyss);Bar(1,17,18,1,0x6e5861);
        Ray(9,8,3,3,Wood);Ray(9,8,-3,3,Wood);Ray(9,14,3,-3,Wood);Ray(9,14,-3,-3,Wood);
        Bar(8,10,3,3,Honey);Bar(9,11,1,1,Cream);
    }
    internal void Torch(int frame)
    {
        Box(5,12,6,9,Wood,Abyss);Bar(6,14,2,5,Honey);
        Box(2,11,12,5,Brick,Abyss);Bar(3,12,10,1,Honey);
        Oval(8,9,5,4,Roof);Oval(8,8,4,4,Sun);
        Ray(7,7,frame-2,-6,Sun,3);Ray(4,9,-1,-3-frame%2,Sun,2);
        Oval(8,9,3,3,0xffcb37);Ray(8,9,1-frame%3,-4,Honey,2);
        Oval(8,10,1,2,0xfffaca);Bar(12,5-frame,1,1,Cream);
    }
    internal void Banner()
    {
        Box(4,1,26,38,Brick,Abyss);
        for(int i=0;i<11;i++) Bar(5+i,36+i,24-2*i,4,Brick);
        Bar(7,4,20,33,Roof);Bar(8,4,1,32,Honey);Bar(25,4,1,32,Honey);
        Box(0,0,34,5,Oak,Abyss);Bar(2,1,30,1,Honey);
        foreach(int side in new[]{-1,1})
        {
            Ray(16,12,side*7,8,Cream,2);Ray(16,28,side*7,-8,Cream,2);
            Ray(16,38,side*8,-7,Honey);
        }
        Oval(17,21,3,3,Honey);Bar(16,18,2,5,Cream);
    }
    internal void Gate(bool open)
    {
        Oval(16,15,15,14,Abyss);
        Bar(1,15,31,16,Abyss);
        Oval(16,15,13,12,Rim);
        Oval(16,16,10,11,Mortar);
        Bar(6,15,21,15,Mortar);
        for(int x=1;x<29;x+=25)
        {
            for(int y=13;y<=25;y+=6)
            {
                Box(x,y,6,7,Slate,Abyss);
                Bar(x+1,y+1,4,1,Rim);
                Bar(x+1,y+2,1,3,Rim);
            }
            Box(x-1,28,8,5,Rim,Abyss);
        }
        for(int i=0;i<5;i++)
        {
            int y=9+Math.Abs(2-i)*2;
            Box(7+i*4,y-2,3,31-y,open ? 0x3c8475:0x301f35,Abyss);
        }
        if(open)
        {
            Bar(7,12,19,16,0x3d8472);
            Bar(9,10,15,15,0x82d2a3);Bar(11,10,11,15,0xffe69b);
            for(int i=0;i<3;i++) {Bar(7,24+i*3,19,3,0x665473);Bar(7,24+i*3,19,1,Cream);}
        }
        else
        {
            Box(6,18,21,4,Stone,Abyss);Box(13,17,7,8,Honey,Abyss);
            Bar(16,20,1,3,Wood);
        }
        Box(13,1,7,6,Wood,Abyss);Bar(14,2,5,3,open ? 0x95ffe0:Sun);
    }
    internal void Spikes()
    {
        Box(1,3,18,11,0x553749,Abyss);
        for(int x=4;x<18;x+=5)
        {
            for(int i=0;i<6;i++) Bar(x-i/3,5+i,1+2*(i/3),1,0xff8a54);
            Bar(x,5,1,4,Cream);
        }
        Bar(3,12,14,1,Sun);
    }
    internal void Walker(bool raised)=>Walker(raised?3:0);
    internal void Walker(int pose)
    {
        bool raised=pose==3;
        int[] colors=[Abyss,0x52405d,0x806480,0xaea0a4,0xe5d6b4,0xff7346,0xffed84,0x79353f,0xcd4937,0x67d3b3];
        int y=raised?0:1;
        Stamp(6,y,[
            "....00......00....",
            "...020.....020....",
            "..022000000220....",
            "..0122222222100...",
            "...013333332220...",
            "..01234444333210..",
            ".0123444444333210.",
            ".0123000030003210.",
            ".0123056030653210.",
            ".0123000030003210.",
            "..01233333333310..",
            "...0130303030310..",
            "..077111111117770.",
            ".0788877777788870.",
            ".0770188888811770.",
            ".0712033113302270.",
            ".0712200330022170.",
            ".0711200000021170.",
            ".0701111771111070.",
            ".0000122222210000.",
            "....0100000010....",
            "...01220..01220...",
            "...00000..00000..."],colors);
        // The cracked mask stays still while the right claw rises and lunges.
        Bar(17,12+y,1,1,Abyss);
        Ray(10,y+3,2,2,0x52405d);Bar(12,y+5,1,2,0x806480);
        Bar(11,14+y,5,1,Sun);
        Ray(9,14+y,-6,pose==4?-4:-1,Abyss,3);
        Ray(9,14+y,-6,pose==4?-4:-1,Ruby,2);
        Bar(14,19+y,3,2,BrassDark);Bar(14,19+y,2,1,Gleam);
        // Tarnished manacles with two broken links on the trailing arm.
        Stamp(2,15,[
            "...000000.",
            "..03222340",
            ".032111120",
            ".023334320",
            "..0555550.",
            "..0212120.",
            ".0.00000..",
            "030.......",
            ".030......",
            "..0......."],[Abyss,SteelDeep,0x806480,0xaea0a4,Cream,BrassDark]);
        int ax=raised?22:pose==4?24:21,ay=raised?8:pose==4?14:17;
        Ray(18,15,ax-20,ay-15,Abyss,5);
        Ray(19,16,ax-20,ay-15,SteelMid,3);
        Stamp(ax-3,ay-2,[
            "..00000.",
            ".0344430",
            "03221220",
            "02212210",
            "05555550",
            ".021210.",
            "..0000.."],[Abyss,SteelDeep,0x806480,0xaea0a4,raised?Sun:Cream,BrassDark]);
        for(int i=0;i<3;i++)
        {
            if(raised)Ray(ax-2+2*i,ay-1,1,-4,Gleam);
            else if(pose==4)Ray(ax+2,ay-1+2*i,3,1,Gleam);
            else Bar(ax-1+2*i,ay+3,1,2,Cream);
        }
        if(pose is 1 or 2)
        {
            int u=pose==1?7:16;
            Bar(u,22,6,3,Abyss);Bar(u+1,23,4,1,SteelRim);
        }
    }
    internal void Guard()
    {
        for(int i=0;i<14;i++)
        {
            int d=Math.Max(0,i-8);
            Bar(d,i,13-2*d,1,Abyss);
            if(i==0||i==13)continue;
            Bar(d+1,i,11-2*d,1,i<3?Cream:Honey);
            if(i<2||i>11)continue;
            Bar(d+2,i,9-2*d,1,0x265079);
            Bar(d+2,i,Math.Max(1,4-d),1,0x387da2);
        }
        Bar(6,3,1,8,Cream);Bar(3,6,7,1,Cream);
    }
}
