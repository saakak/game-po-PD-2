using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    internal void TarvaBench(WorkshopPuzzle puzzle,int previous=0,int input=-1,double phase=1)
    {
        const int dark=0x171C2E;
        Bar(0,0,w,h,dark);
        for(int i=0;i<14;i++)
        {
            Bar(i*16+1,0,15,54,puzzle.Liquid?0x20424B:0x493640);
            Bar(i*16+2,0,2,54,puzzle.Liquid?0x285460:0x67404A);
        }
        Box(-2,0,w+4,7,0x714139,dark);Bar(0,1,w,1,Oak);
        Bar(0,54,w,14,Wood);Bar(0,54,w,2,Honey);
        Bar(0,60,w,2,0x452837);Bar(0,62,w,1,Oak);
        foreach(int x in new[]{3,w-12})
        {
            Box(x,4,9,50,0x613239,dark);
            Bar(x+1,6,2,47,Oak);
            foreach(int y in new[]{9,44}){Box(x-1,y,11,6,0x96714C,dark);Bar(x+3,y+1,2,2,Cream);}
        }
        if(puzzle.Liquid)
        {
            // The liquid level, divisions and target all use the same height per measure.
            void Flask(int x,int capacity,int fill,int start,int color,int gleam)
            {
                int top=53-7*capacity;
                Oval(x,56,22,3,Ink);
                Box(x-10,top-9,21,10,0x327586,dark);
                Box(x-13,top-11,27,5,0x88BCB6,dark);
                Bar(x-10,top-10,16,1,Cream);
                Box(x-18,top-2,37,59-top,0x90C4B9,dark);
                Bar(x-15,top,31,54-top,0x225362);
                Bar(x-8,top-5,17,6,0x225362);
                int height=(int)Math.Round(7*(start+(fill-start)*phase));
                if(height>0)
                {
                    int level=53-height;
                    Bar(x-15,level,31,height+1,color);
                    for(int i=-15;i<=15;i++)
                    {
                        double wave=Math.Sin(Math.PI*phase)*Math.Sin(i*.24+phase*5);
                        Bar(x+i,level+(int)Math.Round(wave*1.7),1,2,gleam);
                    }
                    for(int i=0;i<height/3;i++)
                        Bar(x-10+i*7%22,53-((i*3+2+(int)(phase*7))%height),2,1,gleam);
                    if(start!=fill && phase<1)
                        for(int i=0;i<3;i++)
                            Oval(x-6+i*7,level+2+(int)(i*2*Math.Sin(phase*Math.PI)),1,1,Cream);
                }
                for(int i=0;i<=capacity;i++)
                {
                    int cy=53-i*7;
                    Bar(x+8,cy,9,1,0xBDE9D7);
                    Bar(x+12,cy-1,4,1,0xE2FFE7);
                    if(i==puzzle.Goal && capacity==5)
                    {
                        Bar(x-24,cy-1,8,3,Honey);
                        for(int j=0;j<5;j++)Bar(x-17+j,cy-4+j,1,9-2*j,Cream);
                        Bar(x+19,cy-1,6,3,Honey);
                    }
                }
                Bar(x-14,top+2,2,7,Cream);Bar(x-14,top+12,2,2,Cream);
            }
            Flask(68,5,puzzle.Left,previous/4,0x198D8B,0x66F4D6);
            Flask(148,3,puzzle.Right,previous%4,0x198D8B,0x66F4D6);
            for(int i=0;i<3;i++)
            {
                int x=20+i*7;
                Ray(x,7,1,16,0x997850);Ray(x,20,-3,9,Leaf,3);Ray(x,18,3,6,Lime,2);
                Oval(x,31-i*3,2,3,0xD67465);
            }
            Box(177,38,23,5,Oak);
            for(int i=0;i<2;i++)
            {
                int x=182+11*i;
                Box(x-3,23,7,10,Honey);
                Box(x-5,28,11,10,i==0?0xBC465F:0x735094);
                Bar(x-3,29,2,4,0xFBDCC1);
            }
            Oval(108,56,10,2,Ink);
            Box(101,41,15,15,0xADF2DB,dark);Box(104,35,9,7,0x76B6BA,dark);
            Bar(103,46,11,8,puzzle.Complete?0x54E2A8:0x726288);
            Bar(104,44,2,5,Cream);Box(103,32,11,5,Oak);
            if(phase<1)
            {
                if(input is 2 or 3)
                {
                    // Show individual drops moving in the actual transfer direction.
                    for(int i=0;i<8;i++)
                    {
                        double t=phase*1.6-.09*i;
                        if(t is <0 or >1)continue;
                        int x=(int)Math.Round(input==2?68+80*t:148-80*t);
                        int y=12+(int)Math.Round((input==2?14*t:14*(1-t))-15*Math.Sin(Math.PI*t));
                        Oval(x,y,2,2,0x198D8B);
                        Bar(x-1,y-1,2,2,0xACFFF3);
                    }
                }
                else
                {
                    int x=input%2==0?68:148;
                    for(int i=0;i<4;i++)
                    {
                        double t=(phase+.25*i)%1;
                        int y=input<2?(int)(t*(x==68?16:30)):54+(int)(t*13);
                        Bar(x-1,y,3,3,0x198D8B);
                        Bar(x,y,1,2,0xACFFF3);
                    }
                }
            }
            if(puzzle.Complete)Glow(108,46,17,0x7DF3A4,.5*phase);
            return;
        }
        // Three meshing wheels. A permanent notch at noon is distinct from
        // the bright moving hand and the round fastener in each hub.
        for(int i=0;i<3;i++)
        {
            int x=54+i*54,y=37,k=puzzle.Gear(i);
            int delta=Math.Abs(input-i) switch {0=>1,1=>-1,_=>0};
            double change=(phase-1)*delta*Math.PI/2;
            Oval(x,y+3,26,25,dark);
            for(int j=0;j<12;j++)
            {
                double a=(j+(i==1?.5:0))*Math.PI/6+change;
                int u=x+(int)Math.Round(24*Math.Cos(a)),v=y+(int)Math.Round(24*Math.Sin(a));
                Box(u-4,v-4,9,9,0xB77741,dark);Bar(u-3,v-3,6,2,0xF2B761);
            }
            Oval(x,y,24,24,dark);Oval(x,y,23,23,0x95513A);
            Oval(x,y-1,22,22,Honey);Oval(x,y-1,19,19,Ink);
            Oval(x,y,17,17,0x212B3B);
            for(int j=0;j<6;j++)
            {
                double a=(j+(i==1?.5:0))*Math.PI/3+change;
                int u=(int)Math.Round(17*Math.Cos(a)),v=(int)Math.Round(17*Math.Sin(a));
                Ray(x-2,y-2,u,v,0xBD7443,5);Ray(x-1,y-2,u,v,Honey,2);
            }
            double angle=k*Math.PI/2+change;
            int dx=(int)Math.Round(Math.Sin(angle)*18),dy=-(int)Math.Round(Math.Cos(angle)*18);
            bool aligned=k==0 && Math.Abs(change)<.12;
            int tint=aligned?0x76F0B4:0xFFD676;
            Ray(x-3,y-3,dx,dy,dark,7);
            Ray(x-1,y-1,dx,dy,tint,3);
            Oval(x,y,8,8,Ink);Oval(x,y,6,6,Honey);Oval(x,y,4,4,0x387070);
            Bar(x-2,y-3,3,2,0xAAFFDA);
            Oval(x+dx,y+dy,4,4,dark);Oval(x+dx,y+dy,3,3,tint);
            for(int j=0;j<6;j++)Bar(x-5+j,3+j,11-2*j,1,aligned?0x73F7AC:0xFFDEAA);
            if(aligned)Glow(x,17,14,0x7AEEA4,.4);
        }
    }

    internal void TradeProduct(string name)
    {
        const int edge=0x181A28;
        if(name is Chronicle.Flask or Chronicle.Balm or Chronicle.Tonic)
        {
            int tint=name==Chronicle.Tonic?0xA43257:name==Chronicle.Balm?0x218376:0xC67729;
            int light=name==Chronicle.Tonic?0xFA7B7B:name==Chronicle.Balm?0x76E199:Cream;
            Box(10,4,12,11,0x95C9CD,edge);
            Oval(16,19,11,11,edge);Oval(16,19,10,10,0xC3D7C8);Oval(16,19,9,9,tint);
            Bar(9,12,15,3,light);Bar(12,9,8,3,0x8ABBB4);
            Box(10,1,12,6,Oak,edge);Bar(12,2,5,2,Honey);
            Bar(9,15,2,4,Cream);Bar(11,14,2,2,0xFFFFFF);
            Ray(17,17,-2,7,light,2);Ray(17,19,3,-2,light,2);Bar(9,6,14,2,Honey);
        }
        else if(name==Chronicle.RepairKit)
        {
            Box(10,4,13,9,Oak,edge);Bar(12,6,9,4,edge);
            Box(2,10,28,18,0x94472F,edge);Box(1,9,30,9,Oak,edge);
            Bar(3,10,26,2,0xFCB165);Box(13,15,7,7,Honey,edge);
            Bar(5,18,3,9,0xDE9A4D);Bar(24,18,3,9,0xDE9A4D);
        }
        else if(name==Chronicle.Spring)
        {
            for(int i=0;i<5;i++)
            {
                int y=5+5*i;
                Ray(5,y+2,20,-3,edge,5);Ray(6,y+3,20,-3,0x70A3B4,3);
                Ray(6,y+3,20,-3,0xEFFBC2);
            }
        }
        else
        {
            Oval(16,17,12,13,edge);Oval(16,17,11,12,Honey);Oval(16,17,8,9,edge);
            Box(4,23,25,6,Oak,edge);Bar(6,23,20,2,Cream);Box(12,1,9,10,Wood,edge);
        }
    }
}
