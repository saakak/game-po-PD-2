using System.Windows;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients.UI;
using static LabyrinthOfAncients.UI.TurnMotion;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // One anchor for the floor, target buttons, projectiles and contact effects.
    internal const int YardWidth=224,YardHeight=116;
    internal static int YardX(GridPosition p)=>28+(p.X-EiraLesson.Left)*28;
    internal static int YardY(GridPosition p)=>36+(p.Y-EiraLesson.Top)*21;

    private void LessonGround()
    {
        Bar(0,0,w,h,0x83a948);
        for(int i=0;i<16;i++)
        {
            int x=i*15-3, y=4+i*3%5;
            Oval(x,y,13,9,Deep);Oval(x-2,y-2,11,8,Leaf);
            Oval(x-1,y-6,9,6,0x86b34a);
            Bar(x-5,y-6,4,1,Lime);
        }
        var rail=new VelisArt(w,17);rail.Fence(14);Blit(rail,0,6);
        for(int i=0;i<9;i++)
        {
            int x=4+i*27,y=110+i%3;
            Flower(x,y,i%3==0?0xff8750:Cream);
            Bar(x+5,y,3,1,Deep);Bar(x+4,y-1,2,1,Lime);
        }
        foreach(int x in new[]{6,217})
        {
            Box(x-2,0,5,32,Wood);Bar(x-1,0,1,30,Honey);
            Box(x-5,3,11,17,0x257469);Bar(x-4,4,9,2,0x46aa83);
            Ray(x-3,11,3,4,Cream);Ray(x,15,3,-4,Cream);
            Box(x-4,28,9,5,Honey);
            for(int y=44;y<108;y+=13)
            {
                Oval(x,y,6,7,Deep);Oval(x,y-2,6,6,Leaf);Oval(x-1,y-5,4,3,0x9aca59);
                if(y%2==0)Flower(x,y-2,Cream);
            }
        }
        Box(12,21,200,87,0x996340,0x5c5131);
        for(int y=0;y<EiraLesson.Rows;y++)
        for(int x=0;x<EiraLesson.Columns;x++)
        {
            int l=14+28*x,t=22+21*y;
            Bar(l,t,27,20,(x+y)%3==0?0xe2ad64:0xe9b86c);
            Bar(l,t,27,1,0xffd889);Bar(l,t+18,27,2,0xca8b52);
            int k=(x*13+y*7)%17;
            Bar(l+2+k,t+7,4,1,0xd29859);Bar(l+4+k,t+6,3,1,0xf7cd7a);
        }
    }

    private static readonly Lazy<int[]> YardBase=new(()=>
    {
        var ground=new VelisArt(YardWidth,YardHeight);
        ground.LessonGround();
        return ground.pixels;
    });

    internal void LessonFrame(WriteableBitmap board,EiraLesson lesson,int training,int stage,string weapon,TurnMotion? m,double ms)
    {
        YardBase.Value.CopyTo(pixels,0);
        var room=lesson.Room;
        static int X(Point p)=>(int)Math.Round(28+(p.X-EiraLesson.Left)*28);
        static int Y(Point p)=>(int)Math.Round(36+(p.Y-EiraLesson.Top)*21);
        var hero=m?.Hero.At(ms)??Cell(room.Player);
        var target=m?.Enemy.At(ms)??Cell(room.Enemy.Position);
        int x=X(hero),y=Y(hero),tx=X(target),ty=Y(target);
        var (act,frame)=m?.HeroPose(ms)??(HeroAct.Rest,0);
        const int teal=0x75fff1, scarlet=0xff4a34;
        bool swinging=m is {Result:StrikeResult.Block or StrikeResult.Hit};
        double collision=ms-(m?.ReturnHit??0);
        bool warning=lesson.Sword && !lesson.Retry &&
            (swinging?collision<0:room.Marked(room.Player) && (m==null || ms>=m.ThreatAt));
        int recoil=m==null?0:(int)Math.Round(m.Recoil(room.Enemy,ms)*3);
        void Spark(int cx,int cy,double age,int color)
        {
            if(age<0 || age>=145)return;
            double f=age/145;
            int len=1+(int)(4*(1-f));
            if(f<.25)Oval(cx,cy,4,3,Cream);
            for(int i=-2;i<=2;i++)
            {
                int dx=(int)Math.Round(i*(1.5+f*5)),dy=(int)Math.Round((4-Math.Abs(i))*(1+f*3));
                Ray(cx+dx,cy-dy,i*len/2,-len,i%2==0?Cream:color,f<.65?2:1);
            }
        }
        void Mark(GridPosition pos,int color,int edge)
        {
            int l=YardX(pos)-14,top=YardY(pos)-14;
            Box(l,top,27,20,color,edge);
            Box(l+2,top+2,23,16,color,edge);
        }
        void Dummy(int cx,int cy)
        {
            var tile=new VelisArt(32,32);tile.TargetTile(4);
            Oval(cx,cy,9,2,0x906239);Blit(tile,cx-14,cy-29);
        }
        if(lesson.Hook)
        {
            Dummy(YardX(EiraLesson.BehindWall),YardY(EiraLesson.BehindWall));
            Dummy(YardX(EiraLesson.Diagonal),YardY(EiraLesson.Diagonal));
            int wx=YardX(EiraLesson.Wall),wy=YardY(EiraLesson.Wall);
            for(int row=0;row<3;row++)
            {
                Box(wx-13,wy-16+row*6,26,7,0x846d72);
                Bar(wx-12,wy-15+row*6,24,1,0xc0a092);
                Bar(wx+(row%2==0?3:-4),wy-15+row*6,1,5,Ink);
            }
            if(room.Landing is {} landing && room.Aiming)
            {
                Mark(landing,0x207569,teal);
                for(int u=x+15;u<tx-8;u+=6)Bar(u,y-7,3,2,teal);
            }
            int sx=YardX(CaveEncounter.Trap),sy=YardY(CaveEncounter.Trap);
            Box(sx-11,sy-3,23,6,0x74423c);
            for(int u=sx-8;u<=sx+8;u+=8)
            {
                int high=7+(m is {TrapFired:true}?(int)Math.Round(6*Arc((ms-m.TrapAt)/185)):0);
                for(int k=0;k<high;k++)
                {
                    Bar(u-k/3,sy-high+k,1+2*(k/3),1,Ink);
                    if(k>1)Bar(u-k/4,sy-high+k,1+k/4,1,Cream);
                }
            }
        }
        if(lesson.Sword && !lesson.Second)
        {
            Mark(EiraLesson.Step,0x408e61,0xd8ff95);
            for(int side=-1;side<=1;side+=2)
            {
                int u=YardX(EiraLesson.Step)+side*4,v=y-6+side*2;
                Oval(u,v,2,3,Cream);Bar(u-1,v+4,3,2,Cream);
            }
        }
        if(warning)
        {
            Mark(room.Player,0xb04732,0xffb03f);
            Bar(x-8,y+2,16,2,scarlet);
        }
        if(m is {Act:HeroAct.Pull} && ms>=m.Release && ms<m.Enemy.End+130)
        {
            double length=ms<m.Contact?Smooth((ms-m.Release)/(m.Contact-m.Release)):1-Smooth((ms-m.Enemy.End)/130);
            int tip=x+9+(int)Math.Round((tx-x-10)*length);
            Ray(x+8,y-10,tip-x-8,-2,Ink,2);
            Ray(x+8,y-10,tip-x-8,-2,teal);
            Ray(tip,ty-12,-4,-4,Ink,2);Ray(tip,ty-12,-4,4,Cream,2);
        }
        if(lesson.Sword)
        {
            double lift=m is {Act:HeroAct.Walk}?Smooth((ms-m.Hero.End)/112):warning?1:0;
            double reach=0;
            if(swinging)
            {
                // Start at the raised fist from the preceding turn. Turn around
                // the shoulder until the fist meets the shield, then fold back.
                lift=1-Smooth(ms/m!.ReturnHit);
                reach=(1-lift)*(1-Smooth(collision/150));
            }
            Oval(tx,ty,10,2,0x825c40);
            tx+=recoil;
            Box(tx-3,ty-27,7,28,Oak);
            Box(tx-10,ty-18,21,15,Brick);Bar(tx-8,ty-16,17,3,Honey);
            Box(tx-7,ty-28,15,11,Honey);Box(tx-9,ty-31,19,6,Wood);
            Bar(tx-4,ty-23,2,2,Ink);Bar(tx+2,ty-23,2,2,Ink);
            int ax=tx-6-(int)Math.Round((lesson.Retry?17:11)*reach+5*Math.Sin(lift*Math.PI));
            int ay=ty-15-(int)Math.Round(lift*15-5*reach);
            Ray(tx-6,ty-14,ax-tx+6,ay-ty+14,Ink,5);Ray(tx-5,ty-13,ax-tx+6,ay-ty+14,Oak,3);
            Box(ax-3,ay-3,8,8,Wood);Bar(ax-2,ay-2,6,2,Honey);
            if(warning && !swinging)
            {
                Oval(tx,ty-40,5,6,Brick);Bar(tx-1,ty-44,3,5,Cream);Bar(tx-1,ty-38,3,2,Cream);
            }
        }
        else Dummy(tx+recoil,ty);

        if(room.Bear is {} bear && lesson.Second)
        {
            var p=m?.Bear.At(ms)??Cell(bear.Position);
            int bx=X(p),by=Y(p);
            int pose=0,rise=0;
            if(m!=null)
            {
                double paw=ms-m.BearHit;
                if(m.Act==HeroAct.Rise)
                {
                    double call=Smooth(ms/m.Bear.Start);
                    bx+=(int)Math.Round((x-bx)*(1-call));by+=(int)Math.Round((y-by)*(1-call));
                    rise=(int)Math.Round(6*Arc(ms/m.BearHit));
                    pose=VelisArt.BearStep(m.Bear.Footfall(ms));
                }
                if(m.BearAttacks && paw is >=-84 and <165)
                {
                    pose=paw<0?3:4;
                    bx+=(int)Math.Round(Math.Max(2,18-BearSize(stage).Width/2)*Arc((paw+62)/156));
                    rise+=(int)Math.Round(4*Arc((paw+55)/127));
                }
            }
            var size=BearSize(stage);
            var pet=new VelisArt(size.Width,size.Height);
            pet.Morosh(stage,pose);
            Oval(bx,by,size.Width/2,2,0x865535);
            Blit(pet,bx-size.Width/2,by-size.Height-rise);
        }
        var actor=new VelisArt(PoseWidth,PoseHeight);
        actor.JointPose(lesson.Role,training,act,frame,false,weapon);
        int shift=act==HeroAct.Hurt?-(int)Math.Round(4*Arc(collision/176)):
            act==HeroAct.Slash?(int)Math.Round(3*Arc((ms-m!.Contact+26)/150)):0;
        Oval(x,y,10,2,0x8c5f3b);Blit(actor,x-FootX+shift,y-FootY);
        if(m!=null)
        {
            if(m.Act==HeroAct.Thorn && ms>=m.Release && ms<m.Contact)
            {
                double flight=(ms-m.Release)/(m.Contact-m.Release);
                int px=x+9+(int)Math.Round((tx-x-9)*flight),py=y-14+(int)Math.Round((ty-y)*flight);
                Ray(px,py,-7,4,Deep,3);Oval(px,py,4,3,Lime);Bar(px,py-2,3,1,Cream);
            }
            if(swinging)Spark(x+(lesson.Retry?4:13),y-10,collision,lesson.Retry?scarlet:teal);
            if(m.Counter>0)Spark(tx-6,ty-12,ms-m.CounterAt(0),Sun);
            if(m.TrapFired)Spark(tx,ty-4,ms-m.TrapAt,scarlet);
            if(m.BearAttacks)Spark(tx-9,ty-10,ms-m.BearHit,Lime);
            if(m.Act is HeroAct.Thorn or HeroAct.Slash or HeroAct.Pull)
                Spark(YardX(lesson.Target)-3,ty-14,ms-m.Contact,m.Act==HeroAct.Pull?teal:Sun);
        }
        board.WritePixels(new Int32Rect(0,0,w,h),pixels,w*4,0);
    }
}
