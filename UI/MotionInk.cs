using System.Windows;
using System.Windows.Media;

namespace LabyrinthOfAncients.UI;

// Short trails on the sprite's pixel grid. Only palette and stroke widths are
// cached, never animation time, positions or a particular viewport size.
internal readonly struct MotionInk(DrawingContext dc,double pixel)
{
    internal const int Gold=0xffcb65, Snow=0xfff9d1, Mint=0x8affbd, Frost=0x92eaff,
        Lava=0xff8046, Lilac=0xd9a3ff, Edge=0x231e37;
    private static readonly Dictionary<int,SolidColorBrush> palette=new();
    private static readonly Dictionary<(int,int),Pen> strokes=new();
    private static SolidColorBrush Paint(int rgb)
    {
        if(palette.TryGetValue(rgb,out var brush))return brush;
        brush=new SolidColorBrush(Color.FromRgb((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb));
        brush.Freeze();
        return palette[rgb]=brush;
    }
    private Pen Stroke(int rgb,double breadth)
    {
        int width=Math.Clamp((int)Math.Round(breadth*pixel),1,18);
        if(strokes.TryGetValue((rgb,width),out var pen))return pen;
        pen=new Pen(Paint(rgb),width);pen.Freeze();
        return strokes[(rgb,width)]=pen;
    }
    internal static Vector Direction(Point from,Point to)
    {
        var delta=to-from;
        return delta.LengthSquared<.001?new Vector(1,0):delta/delta.Length;
    }
    internal static Vector Polar(double theta)=>new(Math.Cos(theta),Math.Sin(theta));
    internal void Dot(Point p,int color,double size=1)
    {
        double n=Math.Max(1,Math.Round(pixel*size));
        dc.DrawRectangle(Paint(color),null,new Rect(Math.Round(p.X-n*.5),Math.Round(p.Y-n*.5),n,n));
    }
    internal void Line(Point p,Point q,int color,double size=1) =>
        dc.DrawLine(Stroke(color,size),p,q);
    internal void Glint(Point p,int color,double size=1)
    {
        var v=new Vector(0,pixel*2.7*size);var h=new Vector(pixel*2.1*size,0);
        Line(p-v,p+v,color,.8*size);Line(p-h,p+h,color,.8*size);Dot(p,Snow,1.5*size);
    }
    internal void Spark(Point p,double t,int color,int count=7,double radius=10)
    {
        if(t is <0 or >=1)return;
        double r=1-(1-t)*(1-t);
        for(int i=0;i<count;i++)
        {
            var ray=Polar(i*Math.Tau/count+.38);
            var head=p+ray*(pixel*(1.4+r*(i%2==0?radius:radius*.64)))+new Vector(0,t*t*pixel*2);
            if(t<.68)Line(head,head-ray*(pixel*3*(1-t)),color,1.1);
            Dot(head,i%3==0?Snow:color,t<.4?1.9:1);
        }
        if(t<.32)Glint(p,Snow,1.5-t*3);
    }
    internal void Ring(Point p,double radius,double aspect,int color,double width=.8)
    {
        if(radius>0)dc.DrawEllipse(null,Stroke(color,width),p,radius,radius*aspect);
    }
    internal void Disc(Point p,double radius,int color)=>
        dc.DrawEllipse(Paint(color),null,p,radius,radius);

    internal void Sweep(Point at,Vector dir,double t,int color,double range=13,bool reverse=false)
    {
        if(t is <0 or >=1)return;
        double aim=Math.Atan2(dir.Y,dir.X);
        double sign=(dir.X<0?-1:1)*(reverse?-1:1);
        double arc=aim+(-1.43+2.7*TurnMotion.Smooth(t))*sign;
        int n=(int)(14*Math.Min(1,Math.Min(t*3,(1-t)*4)));
        Point last=at+Polar(arc)*(pixel*range);
        for(int i=1;i<=n;i++)
        {
            Point next=at+Polar(arc-i*.126*sign)*(pixel*(range-.095*i));
            Line(last,next,i<=5?Snow:color,i<5?2.1:i<10?1.45:.7);
            last=next;
        }
    }

    internal void Rake(Point p,Vector dir,double t,int color)
    {
        if(t is <0 or >=1)return;
        var normal=new Vector(-dir.Y,dir.X);
        for(int i=-1;i<=1;i++)
        {
            Point a=p+dir*(pixel*i*2.2);
            Point b=a+normal*(pixel*(TurnMotion.Smooth(t)*13-6))+dir*(pixel*3*t);
            var tail=b-normal*(pixel*8*TurnMotion.Arc(t))-dir*(pixel*2);
            Line(tail,b,color,1.5);Dot(b,Snow,1);
        }
    }

    internal void Arrow(Point start,Point end,double t)
    {
        if(t is <0 or >1)return;
        var axis=Direction(start,end);
        var across=new Vector(-axis.Y,axis.X)*pixel;
        var head=start+(end-start)*t;
        var tail=head-axis*(pixel*9);
        Line(tail,head,Edge,2.4);
        Line(tail,head,Gold,1.1);
        for(int i=-1;i<=1;i+=2)
        {
            Line(head,head-axis*(pixel*2.7)+across*(i*1.6),Snow,1.2);
            Line(tail+axis*(pixel*2),tail+across*(i*1.5),Lava,1.2);
        }
    }

    internal void Dart(Point start,Point end,double t,int color,bool leaf=false)
    {
        if(t is <0 or >1)return;
        var v=Direction(start,end);
        var side=new Vector(-v.Y,v.X);
        var head=start+(end-start)*t;
        if(leaf)head+=side*(pixel*2.6*TurnMotion.Arc(t));
        double length=Math.Min(8*pixel,(head-start).Length);
        var tail=head-v*length;
        Line(tail,head,Edge,2.4);Line(tail,head,color,1.55);
        for(int s=-1;s<=1;s+=2)
        {
            var barb=head-v*pixel*3+side*(s*pixel*(leaf?2.6:1.55));
            Line(leaf?tail:head,barb,color,1.45);
            Dot(barb,Snow,.8);
        }
        Dot(head,Snow,1.8);
    }

    internal void Chain(Point origin,Point tip,double bend)
    {
        var v=Direction(origin,tip);
        var normal=new Vector(-v.Y,v.X);
        int n=Math.Max(1,(int)((tip-origin).Length/(pixel*2.75)));
        for(int i=0;i<n;i++)
        {
            double u=(i+.5)/n;
            var p=origin+(tip-origin)*u+new Vector(0,Math.Sin(u*Math.PI)*bend*pixel);
            Dot(p,Edge,3);Dot(p,i%2==0?Gold:Frost,1.65);
        }
        for(int i=-1;i<=1;i+=2)
        {
            Point corner=tip+normal*(i*pixel*3)-v*(pixel*2);
            Line(tip,corner,Edge,3);Line(corner,corner-v*pixel*2,Edge,3);
            Line(tip,corner,Frost,1.5);Line(corner,corner-v*pixel*2,Snow,1.25);
        }
        Dot(tip,Gold,2);
    }
}
