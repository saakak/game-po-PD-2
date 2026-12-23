namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    private const int WeaponInk=0x241A30;

    // Draw the thumb and curled fingers last. The shaft continues through
    // the fist, with the pommel and the guard on opposite sides of it.
    private void Grip(int x,int y,bool upright)
    {
        Bar(x-2,y-1,5,3,WeaponInk);
        Bar(x-1,y-2,3,5,WeaponInk);
        Bar(x-1,y-1,3,3,0xAB5544);
        Bar(x-1,y-1,3,1,0xF5A465);
        Bar(x-1,y,2,2,0xE98B59);
        Bar(x-1,y-1,upright?2:1,2,0xFFCE8C);
        Bar(x-1,y-1,1,1,0xFFE5AD);
        Bar(x+1,y,1,1,0xFFCE8C);
    }

    // Local axes run along the grip and across the flat. Sample the blade
    // in screen pixels so a rotating edge never breaks into isolated dots.
    private void HeldSword(int x,int y,int dx,int dy,string id)
    {
        var metal=WeaponTones(id);
        var design=PatternFor(id);
        double length=Math.Sqrt(dx*dx+dy*dy);
        double ax=dx/length,ay=dy/length;
        int X(double u,double v=0)=>x+(int)Math.Round(ax*u-ay*v);
        int Y(double u,double v=0)=>y+(int)Math.Round(ay*u+ax*v);
        const int guard=5;
        double tip=length*(1+(design.Reach-80)/175d);
        // Keep the tip inside the cel at full extension and on the downswing.
        double curve=design.Curve*.27;
        if(ax>0)tip=Math.Min(tip,(w-2.7-x-Math.Max(0,-ay*curve))/ax);
        if(ay>0)tip=Math.Min(tip,(h-2.7-y-Math.Max(0,ax*curve))/ay);
        int endX=X(tip),endY=Y(tip);
        int left=Math.Min(x,endX)-5,right=Math.Max(x,endX)+5;
        int top=Math.Min(y,endY)-5,bottom=Math.Max(y,endY)+5;
        for(int j=top;j<=bottom;j++)
        for(int i=left;i<=right;i++)
        {
            double u=(i-x)*ax+(j-y)*ay;
            if(u<guard-1 || u>tip+1)continue;
            double t=Math.Clamp((u-guard)/(tip-guard),0,1);
            double v=(j-y)*ax-(i-x)*ay-curve*t*t*t;
            int station=(int)Math.Round(t*design.Reach);
            double half=Math.Min(.39+.25*BladeRadius(id,station),.24+(tip-u)*.51);
            double d=Math.Abs(v);
            if(d>half+.96)continue;
            int color=WeaponInk;
            if(d<=half && u<=tip)
            {
                bool shine=station is >=16 and <24 or >=54 and <58;
                color=v<.85-half || half<.85?metal.Light:
                    v<0?shine?metal.Light:metal.Metal:
                    v<half-.85?metal.Metal:metal.Shade;
                if(half>1.8 && d<.54 && t is >.08 and <.7)
                    color=id=="twin"?WeaponInk:design.Winged?metal.Jewel:metal.Dark;
                if(id=="starter" && station is >=23 and <30 && v<0)color=metal.Shade;
            }
            Bar(i,j,1,1,color);
        }

        int px=X(-4.5),py=Y(-4.5);
        Ray(px-1,py-1,X(guard)-px,Y(guard)-py,WeaponInk,3);
        Ray(px,py,X(guard)-px,Y(guard)-py,Wood,2);
        Oval(px,py,2,2,WeaponInk);Oval(px,py,1,1,metal.Rim);
        Bar(px-1,py-1,2,1,metal.Gold);
        Bar(px,py,1,1,design.Winged?metal.Jewel:metal.Light);

        // A curved guard has a dark underside and independently capped arms.
        int span=(design.Guard+1)/4;
        for(int pass=0;pass<2;pass++)
        for(int s=-1;s<=1;s+=2)
        {
            // The far quillon recedes towards the shoulder.
            int steps=2*(s<0 && ay<-.5 && design.Sweep<0?span-1:span);
            for(int k=0;k<=steps;k++)
            {
                double t=k/(double)steps;
                double u=guard+design.Sweep*.2*t*t;
                int gx=X(u,s*k*.5),gy=Y(u,s*k*.5);
                if(pass==0)Bar(gx-1,gy-1,3,3,WeaponInk);
                else
                {
                    Bar(gx,gy,1,2,metal.Rim);
                    Bar(gx,gy,1,1,k==steps?metal.Light:metal.Gold);
                }
            }
            if(design.Winged)Bar(X(guard+1,2*s),Y(guard+1,2*s),1,1,pass==0?WeaponInk:metal.Gold);
        }
        int cx=X(guard),cy=Y(guard);
        Oval(cx,cy,1,1,metal.Gold);
        if(design.Winged)
        {
            Oval(cx,cy,1,1,metal.Dark);
            Bar(cx,cy,1,2,metal.Jewel);
        }
        if(id!="starter")Bar(cx,cy,1,1,metal.Jewel);
        Bar(cx,cy-1,1,1,metal.Light);
        Grip(x,y,Math.Abs(dy)>Math.Abs(dx));
        for(int s=-1;s<=1;s+=2)
            Bar(X(s*2.7),Y(s*2.7),1,1,s>0?Oak:Wood);
    }

    private void HeldHook(int x,int y,string id,int tilt,bool loaded)
    {
        var m=WeaponTones(id);
        var design=PatternFor(id);
        int nose=x+(design.Reach<70?7:9),height=design.Guard/3+1;
        int end=y-1+tilt;
        // Iron rail over the fist, with the two barbs either side of the bolt.
        Ray(x-3,y-3,nose-x-3,tilt,WeaponInk,5);
        Ray(x-2,y-2,nose-x-3,tilt,m.Shade,3);
        Ray(x-2,y-2,nose-x-3,tilt,m.Metal);
        for(int s=-1;s<=1;s+=2)
        {
            int barb=end+height*s;
            int bend=design.Sweep<0?-1:1;
            Ray(nose-5,end+s-1,3,s*(height-1),WeaponInk,3);
            Ray(nose-2,barb-1,bend,-2*s,WeaponInk,3);
            Ray(nose-4,end+s,3,s*(height-1),m.Metal);
            Ray(nose-1,barb,bend,-2*s,m.Gold);
            Bar(nose-2,barb-s,2,1,m.Light);
            if(design.Winged)Bar(nose-4,barb-s,2,1,m.Jewel);
        }
        if(loaded)
        {
            Ray(x+1,y-2,nose-x,tilt,WeaponInk,3);
            Ray(x+1,y-1,nose-x,tilt,m.Light);
            Bar(nose,end-1,1,3,m.Metal);
            Bar(nose+1,end,1,1,m.Light);
        }
        Box(x+2,y-3+tilt/2,4,5,m.Gold,WeaponInk);
        Bar(x+3,y-2+tilt/2,2,2,m.Jewel);
        Bar(x+3,y-2+tilt/2,1,1,m.Light);
        Grip(x,y+1,false);
    }

    private void HeldSickle(int x,int y,int dx,int dy,string id)
    {
        var m=WeaponTones(id);
        var design=PatternFor(id);
        int bx=x+dx,by=y+dy;
        int px=x-dx/3,py=y-dy/3;
        Ray(px-1,py-1,bx-px,by-py,WeaponInk,3);
        Ray(px,py,bx-px,by-py,Oak);
        Ray(x+dx/2,y+dy/2,dx-dx/2,dy-dy/2,m.Gold);
        Oval(px,py,1,1,WeaponInk);
        Bar(px,py,1,1,m.Gold);
        bool swing=dx>5;
        void Tip(int a,int b,int color)
        {
            if(swing)(a,b)=(-b,a);
            Bar(bx+a,by+b,1,1,color);
        }
        for(int v=0;v<SickleTip.Length;v++)
        for(int u=0;u<SickleTip[v].Length;u++)
        {
            int c=SickleTip[v][u] switch
            {
                '#'=>WeaponInk,'S'=>m.Shade,'M'=>m.Metal,'L'=>m.Light,
                'J'=>m.Jewel,'G'=>m.Gold,_=>0
            };
            if(c!=0)Tip(u-2,v-6,c);
        }
        if(design.Winged)
        {
            for(int i=0;i<4;i++)Tip(1+i,-4,m.Jewel);
            Tip(2,-3,m.Light);Tip(3,-3,m.Shade);
            Tip(0,-2,m.Gold);Tip(-1,-3,m.Gold);
        }
        if(design.Sweep<0 || id=="twin")
        {
            Tip(5,1,m.Metal);Tip(4,2,m.Light);Tip(3,3,m.Shade);
        }
        Grip(x,y,true);
    }
}
