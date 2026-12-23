namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // The broken bell from the belfry, drawn on a 32 px grid. Also used for
    // the Windows taskbar and executable icon (Tools/SceneBench --icon).
    internal void BellBadge()
    {
        const int midnight=0x14142a, azure=0x195462, patina=0x67ece0, gold=0xffc15d;
        Oval(15,15,15,15,midnight);
        Oval(15,15,14,14,0xb4713c);
        Oval(15,15,13,13,0x29304c);
        Oval(15,17,12,10,azure);
        Oval(15,17,10,9,midnight);
        Oval(15,6,3,3,Oak);
        Oval(15,5,2,2,Cream);
        Oval(15,6,1,1,midnight);
        Oval(15,24,3,3,Oak);
        Oval(14,24,2,2,gold);
        for(int y=7;y<=22;y++)
        {
            int r=y switch { 7=>3,8=>5,9=>6,<15=>7,<18=>8,18=>9,_=>10 };
            Bar(15-r,y,2*r+1,1,y==22?Wood:Oak);
            if(y==22) continue;
            Bar(15-r,y,2*r-2,1,y==15?Honey:gold);
            Bar(16,y,Math.Max(1,r-3),1,y<9?gold:0xe98c36);
            Bar(15-r+1,y,2,1,Cream);
        }
        Bar(9,15,14,1,Wood);
        Bar(6,19,19,1,Ink);
        Bar(5,20,19,1,Cream);
        Bar(12,7,6,1,0xffefb5);
        Bar(11,10,2,3,0xfff0b5);
        Ray(20,10,-4,4,midnight,2);
        Ray(16,14,2,2,midnight,2);
        Ray(18,16,-4,6,midnight,2);
        Ray(19,10,-4,4,patina);
        Ray(15,14,2,2,patina);
        Ray(17,16,-4,6,patina);
        foreach(var (x,y) in new[]{(5,11),(25,7),(26,16)})
        {
            Bar(x-1,y,3,1,patina); Bar(x,y-2,1,5,patina); Bar(x,y,1,1,Cream);
        }
    }

    // Composite the same hand-drawn actor frames as the two playable views.
    private void PlaceSprite(int x,int y,int width,int height,Action<VelisArt> render)
    {
        var sprite=new VelisArt(width,height);
        render(sprite);
        for(int j=0;j<height;j++)
        for(int i=0;i<width;i++)
        {
            int color=sprite.pixels[j*width+i];
            if(color!=0 && x+i>=0 && y+j>=0 && x+i<w && y+j<h)
                pixels[(y+j)*w+x+i]=color;
        }
    }

    internal void ClassCard(int role)
    {
        int sky=role switch {0=>0x74484a,1=>0x265554,_=>0x453766};
        int light=role switch {0=>0xffb452,1=>0xa2e599,_=>0x9be2fc};
        Bar(0,0,w,h,sky);
        Glow(42,21,36,light,.52);
        for(int i=0;i<8;i++)
        {
            int x=i*13-5;
            if(role==0)
            {
                int y=19+i*7%5;
                Box(x,y,15,20,0x563339,Ink);
                Bar(x,y,14,2,Oak);
                Box(x+2,y-3,6,5,0xa6583d);
            }
            else if(role==1)
            {
                Bar(x,10,5,25,0x293939);
                Oval(x,10+i*7%11,9,10,0x1f4742);
                Oval(x,7+i*7%11,9,8,0x497b4c);
                Branch(x,4+i*7%11,Lime,Leaf);
            }
            else
            {
                int y=6+(i*19)%23;
                Ray(x-2,y,4,0,light);
                Ray(x,y-2,0,4,light);
            }
        }
        Bar(0,35,w,h,Abyss);
        Oval(43,38,33,6,Ink);
        Oval(43,37,33,5,light);
        Oval(43,37,31,4,sky);
        if(role==0)
        {
            PlaceSprite(5,14,16,22,a=>a.Torch(2));
            PlaceSprite(65,14,16,22,a=>a.Torch(3));
        }
        if(role==2)
        {
            PlaceSprite(5,14,16,22,a=>a.CelestialLamp(1));
            PlaceSprite(65,14,16,22,a=>a.CelestialLamp(2));
        }
        int cx=role==1?34:43;
        Oval(cx,38,10,2,Abyss);
        PlaceSprite(cx-16,13,32,25,a=>a.Traveller("party-"+role,0));
        if(role==1)
        {
            Oval(56,38,9,2,Abyss);
            PlaceSprite(44,20,24,18,a=>a.Bear(0));
        }
    }

    private void TitleBough(int x,int y,int r)
    {
        Oval(x,y,r+3,r,0x162632);
        Oval(x-1,y-4,r,r-2,0x24413f);
        Oval(x-2,y-7,r-2,r-5,0x316455);
        for(int j=0;j<4;j++) Branch(x-r/2+j*r/3,y-9+(j*13)%6,0x829e54,0x477851);
    }

    internal void TitleValley()
    {
        const int gate=320, joint=0x342738, shade=0x504051, lit=0xb87858;
        // Sunset and Velis across the river.
        Bar(0,0,w,h,0x43486f);
        for(int i=0;i<6;i++) Bar(0,12+i*13,w,h,new[]{0x625781,0x986788,0xc9797b,0xf59670,0xffbd76,0xffcf84}[i]);
        Glow(228,63,75,0xffde9d,.7);
        Oval(228,63,19,19,0xffecb5);
        for(int i=0;i<21;i++)
        {
            int x=13+i*53%430,y=11+i*29%57;
            Bar(x,y,18+i%16,2,0xf9af83);
            Bar(x+5,y-2,10,2,0xffce97);
        }
        for(int k=0;k<3;k++)
        for(int n=0;n<28;n++)
        {
            int x=n*18+(k%2)*9, y=86+k*23+(int)(11*Math.Sin(n*.95+k*1.6));
            int tone=k switch {0=>0x9d6472,1=>0x6a4e69,_=>0x413b58};
            for(int dy=0;dy<34;dy++) Bar(x-dy,y+dy,dy*2+1,36,tone);
        }
        for(int i=0;i<20;i++)
        {
            int x=117+i*9, y=114+(i*19%13);
            if(i%5==1) y-=20;
            Bar(x-5,y,11,45,0x513a50);
            for(int j=0;j<8;j++) Bar(x-j,y-15+j*2,2*j+1,2,0x713747);
            Bar(x-2,y+2,1,3,Honey);Bar(x+2,y+2,1,3,Honey);
        }
        Bar(0,140,w,h,0x466471);
        for(int i=0;i<40;i++)
        {
            int u=228+(i*43%84)-44,v=140+i*17%43;
            Bar(u,v,10,1,0x7d8383);
            Bar(226+i*53%12,v,7,1,0xda9477);
        }
        for(int j=0;j<4;j++)
        {
            int x=188+j*12,y=48-j*4+j%2*4;
            Ray(x,y,3,2,Ink);Ray(x+3,y+2,3,-2,Ink);
        }
        // Paired towers and an old arch on the near bank.
        for(int s=-1;s<=1;s+=2)
        {
            int x=gate+58*s;
            for(int row=0;row<8;row++)
            {
                int y=43+row*16;
                Box(x-15,y,31,17,shade,joint);
                Bar(x-14,y+1,29,2,0x87616a);
                Bar(x-12*s-1,y+1,3,15,lit);
                Bar(x+10*s-1,y+1,4,15,0x41354b);
                Bar(x-7+row%2*12,y+4,1,13,joint);
            }
            Box(x-19,34,39,13,0x905966,joint);
            Bar(x-17,35,35,3,lit);
            for(int i=-1;i<=1;i++) Box(x+i*13-5,23,11,13,shade,joint);
            Box(x-9,57,19,54,0x84323e,joint);
            for(int k=-1;k<=1;k+=2)
            {
                Bar(x+6*k,58,1,52,Honey);
                Ray(x,67,k*5,8,Honey);
                Ray(x,83,k*5,-8,Honey);
            }
            Bar(x-1,74,3,3,Cream);
        }
        Oval(gate,106,52,55,joint);
        Bar(gate-52,106,105,66,joint);
        Oval(gate,106,50,53,shade);
        Bar(gate-50,106,101,64,shade);
        for(int r=0;r<3;r++)
        {
            int radius=46-r*6;
            int color=r==0?lit:r==1?0x624552:0x201e34;
            Oval(gate,106,radius,radius+4,color);
            Bar(gate-radius,106,radius*2+1,63,color);
        }
        for(int j=0;j<13;j++)
        {
            double a=Math.PI*j/12;
            int x=(int)Math.Round(Math.Cos(a)*36),y=-(int)Math.Round(Math.Sin(a)*38);
            Ray(gate+x,106+y,x/3,y/3,joint,2);
        }
        for(int j=0;j<6;j++)
        {
            int r=31-3*j;
            int c=j switch {0=>0x213246,1=>0x224557,2=>0x225d6a,3=>0x318084,4=>0x51b5a4,_=>0x89e6bc};
            Oval(gate,122,r,r+12,c);Bar(gate-r,122,2*r+1,48,c);
        }
        for(int j=0;j<8;j++)
        {
            int x=gate-24+7*j,y=113+13*j%37;
            Bar(x,y,1,5,0xa4ebc8);Bar(x-1,y+2,3,1,0xd4ffda);
        }
        Glow(gate,143,54,0x58ffdc,.47);
        for(int s=-1;s<=1;s+=2)
        {
            int x=gate+42*s;
            for(int row=0;row<5;row++)
            {
                Box(x-8,105+row*13,17,14,shade,joint);
                Bar(x-7,106+row*13,15,2,lit);
                Bar(x-5*s,106+row*13,2,11,Honey);
            }
            Box(x-12,96,25,11,0x754858,joint);
            Bar(x-11,97,23,2,0xcc865e);
            Box(x-12,155,25,14,0x744454,joint);
            Bar(x-11,156,23,3,lit);
            Ivy(x+s*4,42,38);
            Ivy(x+s*7,46,22);
        }
        Box(gate-11,45,23,25,0x724653,joint);
        SkySeal(gate,57,0);
        // Worn stair and the camp outside the door.
        Bar(0,171,w,h,0x284344);
        for(int i=0;i<13;i++)
        {
            int y=168+i*6,r=50+i*3;
            Box(gate-r,y,2*r+1,7,0x603e4a,joint);
            Bar(gate-r+1,y+1,2*r-1,3,i%2==0?0xab6d5d:0x96605b);
            Bar(gate-r+3,y+1,r-3,1,0xe29d6a);
            for(int j=-2;j<=2;j++) Bar(gate+j*22+i%2*11,y,1,6,joint);
        }
        for(int s=-1;s<=1;s+=2)
        {
            int x=gate+57*s;
            for(int i=0;i<5;i++) TitleBough(x+s*(13+i*11),164+i*3,14+i%3*3);
            Box(x-10,153,21,27,shade,joint);
            Box(x-12,150,25,7,lit,joint);
            PlaceSprite(x-8,129,16,22,a=>a.Torch(s<0?2:1));
            Glow(x,139,32,0xff994a,.66);
            for(int n=0;n<7;n++) TitleBough(x+s*(29+9*n),205-5*(n%2),17);
        }
        for(int i=0;i<4;i++)
        {
            int x=gate-41+i*26,y=202-4*(i%2);
            Oval(x,y,11,3,0x362535);
            if(i==2) PlaceSprite(x-12,y-17,24,18,a=>a.Bear(0));
            else PlaceSprite(x-16,y-24,32,25,a=>a.Actor(i switch {0=>"Крюкарь",1=>"Мечник",_=>"Друид"},0));
        }
        Bar(0,239,w,17,0x132d35);
        for(int i=0;i<17;i++)
        {
            int x=158+i*18,y=240+(int)(7*Math.Sin(i*1.72));
            TitleBough(x,y,13+(i*7%12));
            if(i%3==0) Flower(x-3,y-11,Sun);
            if(i%5==1) Flower(x+5,y-9,Cream);
        }
        for(int i=0;i<11;i++) TitleBough(182+i*26,260+(int)(5*Math.Cos(i*2.35)),19+i%3);
        // Shade under the forest canopy frames the menu without obscuring it.
        Bar(0,0,164,h,0x142832);
        for(int j=0;j<10;j++)
        {
            int x=j*19,y=(int)(12*Math.Cos(j*2.3));
            TitleBough(x+4,y+4,18+(j*5%9));
            TitleBough(x+5,246+y,19+(j*3%10));
        }
        for(int i=0;i<10;i++)
        {
            int x=169+12*(i%2);
            TitleBough(x,16+i*25,22-i%3*3);
        }
        for(int j=0;j<8;j++) TitleBough(392+9*j,13+j*11+j%2*4,17+11*j%9);
        for(int i=0;i<67;i++)
        {
            int x=193+i*143%250,y=35+i*31%200;
            if(x>244 && x<394 && y>45 && y<210) continue;
            Bar(x,y,2,2,Honey);
            Glow(x,y,6,0xffca70,.44);
        }
    }
}
