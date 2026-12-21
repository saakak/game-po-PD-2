namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // Fit the turned silhouette, including curved tips, into the icon. Keep
    // extra width across the flat so the bevel survives the small HUD sizes.
    internal void ToolIcon(string hero,string id)
    {
        var tool=new VelisArt(140,46);
        tool.Workpiece(42,23,hero,id,3);
        const double across=1.36;
        double left=double.MaxValue,top=left,right=double.MinValue,bottom=right;
        for(int v=0;v<tool.h;v++)
        for(int u=0;u<tool.w;u++)
        {
            if(tool.pixels[v*tool.w+u]==0)continue;
            double a=u+v*across,b=v*across-u;
            left=Math.Min(left,a);right=Math.Max(right,a);
            top=Math.Min(top,b);bottom=Math.Max(bottom,b);
        }
        double step=Math.Max((right-left)/(w-6),(bottom-top)/(h-6));
        for(int pass=0;pass<2;pass++)
        for(int y=1;y<h-1;y++)
        for(int x=1;x<w-1;x++)
        {
            double a=(left+right+(2*x-w+1)*step)*.5;
            double b=(top+bottom+(2*y-h+1)*step)*.5;
            int u=(int)Math.Round((a-b)*.5),v=(int)Math.Round((a+b)*.5/across);
            if((uint)u>=tool.w || (uint)v>=tool.h)continue;
            int pixel=tool.pixels[v*tool.w+u];
            if(pixel==0)continue;
            if(pass==1)pixels[y*w+x]=pixel;
            else if((pixel&0xffffff)!=WeaponInk)
            {
                Bar(x-1,y,3,1,WeaponInk);Bar(x,y-1,1,3,WeaponInk);
            }
        }
    }

    private static WeaponMetal WeaponTones(string id)=>id switch
        {
            "vigil"=>new(0xFFFFCD,0xF5C064,0x974737,0xFFEE9B,0x45FFCC),
            "abysmal"=>new(0xE2FFE7,0x37EDDC,0x1A5F94,0xFFF9C2,0xEA75DE),
            "brand"=>new(0xFFFFB8,0xFF7541,0xAB223B,0xF4C14C,0xF3453D),
            "watchfire"=>new(0xFFFEDF,0xE3A65B,0x9E493A,0xF6DB89,0xFF8A14),
            "moonbow"=>new(0xE5FFFF,0x87B2FF,0x385EB9,0xFFCC68,0x31FFE5),
            "redsky"=>new(0xFFEBDE,0xFF5968,0x931C51,0xFCC28C,0xFFBD37),
            "zenith"=>new(0xFFFFFF,0xFFE880,0xD07924,0xFFBE51,0xAB50D3),
            "practice"=>new(0xEBFFFF,0x97B3CC,0x486087,0xEDAB56,0xA3F8FF),
            "starter"=>new(0xFFF3CF,0xB7BAB2,0x6E686B,0xC68A46,0x684338),
            "leta"=>new(0xFFFFDF,0xF5D797,0xB17041,0xF3AE54,0xF26054),
            "ore"=>new(0xDBE9EB,0x7886A2,0x393955,0xC58042,0xF6833E),
            "steel"=>new(0xFFFFFF,0x9FE5F3,0x4275A0,0xA8CADA,0x239FBC),
            "dawn"=>new(0xFFF9B2,0xF99E58,0xA94735,0xFBCC68,0xA9273D),
            "twin"=>new(0xFFF2BE,0xEFAD7F,0x804466,0xF6934A,0xFA5340),
            "echo"=>new(0xF0FFEF,0x73EDDB,0x24649C,0xFFCA64,0x1DB2C7),
            _=>new(0xFFF9DD,0xB5CBDA,0x617292,0xECB356,0x429690)
        };

    private void Workpiece(int x,int y,string hero,string id,int stage)
    {
        bool sword=hero=="Мечник" || id=="leta";
        var design=PatternFor(id);
        var m=stage switch
        {
            1=>new WeaponMetal(0xFFF9B2,0xFFBD3B,0xDB4621,0xF57B2B,0xFFE95F),
            2=>new WeaponMetal(0xFFE99B,0xFA6930,0xAD2C32,0xFFAA42,0xFFDC64),
            _=>WeaponTones(id)
        };
        bool cold=stage==3;
        int grip=!sword?34:id=="starter"?24:29;
        if(cold)WrappedHandle(x,y,grip,id,m);
        else
        {
            // The unmounted tang stays darker than the hot stock.
            Box(x-grip,y-2,grip+4,5,0x812D35,WeaponInk);
            Bar(x-grip+1,y-1,grip,1,0xDC5632);
            Bar(x-10,y-2,12,4,m.Shade);Bar(x-7,y-2,8,2,m.Metal);
        }
        if(sword || stage==1)ForgedBlade(x,y,id,design,m,stage);
        else ForgedHook(x,y,hero=="Друид",design,m,cold);
        if(cold)Crossguard(x,y,id,design,m);
    }

    private void WrappedHandle(int x,int y,int length,string id,WeaponMetal m)
    {
        int start=x-length;
        Box(start,y-4,length+2,9,0x55293A,WeaponInk);
        Bar(start,y-3,length,5,Wood);Bar(start,y-3,length,2,Oak);
        for(int i=start+6;i<x-4;i+=5)
        {
            Ray(i,y-3,-3,6,0x421F32);
            Ray(i+1,y-3,-2,4,0xDA874B);
            Ray(i+2,y-2,-2,5,0xA45236);
        }
        foreach(int ring in new[]{start+4,x-8})
        {
            Box(ring,y-5,4,11,m.Rim,WeaponInk);
            Bar(ring+1,y-4,2,5,m.Gold);
            Bar(ring+1,y-3,2,1,m.Light);Bar(ring+1,y+2,1,2,m.Gold);
        }
        if(id=="starter")
        {
            Box(start-4,y-5,8,11,m.Rim,WeaponInk);
            Bar(start-3,y-4,6,4,m.Gold);Bar(start-3,y-4,5,1,m.Light);
            Oval(start,y,2,2,m.Dark);Bar(start-1,y-1,2,2,m.Metal);
        }
        else Setting(start,y,5,m,id is "ore" or "twin" or "zenith" or "vigil");
    }

    // Concentric facets stand in for a stamped socket, bezel and cut stone.
    private void Setting(int x,int y,int r,WeaponMetal m,bool pointed)
    {
        int gem=r-3;
        for(int j=-r;j<=r;j++)
        {
            int a=Math.Abs(j);
            int half=pointed?r-a:r-Math.Max(0,a-r/2);
            Bar(x-half,y+j,2*half+1,1,WeaponInk);
            if(a==r)continue;
            Bar(x-half+1,y+j,2*half-1,1,j<0?m.Gold:m.Rim);
            Bar(x-half+1,y+j,1,1,j<0?m.Light:m.Gold);
            if(a>gem+1 || half<2)continue;
            int k=gem+1-a;
            Bar(x-k,y+j,k*2+1,1,m.Dark);
            Bar(x-k+1,y+j,k*2-1,1,j>0?Alloy(m.Jewel,m.Shade):m.Jewel);
            if(k>1)Bar(x-k+1,y+j,1,1,Alloy(m.Light,m.Jewel));
        }
        Bar(x-1,y-1,2,1,m.Light);Bar(x,y+r-1,2,1,m.Gold);
    }

    private void Crossguard(int x,int y,string id,WeaponPattern design,WeaponMetal m)
    {
        int arm=design.Guard;
        for(int pass=0;pass<2;pass++)
        for(int s=-1;s<=1;s+=2)
        {
            if(design.Winged)
            {
                Ray(x+1,y+s*4,12,s*5,pass==0?WeaponInk:m.Rim,pass==0?4:2);
                Ray(x+2,y+s*4,12,s*5,m.Gold);
            }
            for(int j=2;j<=arm;j++)
            {
                double t=(j-2d)/(arm-2);
                int u=x+(int)Math.Round(design.Sweep*t*t),v=y+j*s;
                int r=j<6?4:j==arm?1:j>=arm-3?3:2;
                if(pass==0){Bar(u-r-1,v-1,2*r+3,3,WeaponInk);continue;}
                Bar(u-r,v,2*r+1,1,m.Rim);
                Bar(u-r,v,r+1,1,m.Gold);
                Bar(u-r+1,v,1,1,j%7<3?m.Light:m.Gold);
                if(j==arm-3)Bar(u-r,v,2*r+1,1,m.Dark);
                if(j==arm-2)Bar(u-r,v,2*r,1,m.Light);
                if(j==arm-1 && design.Winged)Bar(u,v,2,1,m.Jewel);
            }
        }
        if(id=="starter")
        {
            Box(x-3,y-4,8,9,m.Rim,WeaponInk);Bar(x-2,y-3,6,3,m.Gold);
            Oval(x+1,y,2,2,m.Dark);Bar(x,y-1,2,2,m.Metal);Bar(x,y-1,1,1,m.Light);
        }
        else Setting(x+1,y,design.Winged?8:7,m,id is "ore" or "twin" or "vigil" or "brand" or "zenith");
    }

    private void ForgedBlade(int x,int y,string id,WeaponPattern design,WeaponMetal m,int stage)
    {
        bool rough=stage==1,cold=stage==3;
        int length=design.Reach-(rough?15:0);
        // Keep a connected outline where a bevel steps in or the spine curves.
        for(int pass=0;pass<2;pass++)
        for(int i=0;i<=length;i++)
        {
            double t=i/(double)length;
            int width=BladeRadius(id,i);
            int r=rough?Math.Min(4+width/4,(length-i+2)/3):Math.Min(width,(length-i+1)/2);
            int u=x+i,mid=y+design.Offset(t)/(rough?3:1);
            if(pass==0){Bar(u-1,mid-r-1,3,2*r+3,WeaponInk);continue;}
            for(int j=-r;j<=r;j++)
            {
                // Reflections cut across both bevels, but break at the fuller.
                int band=i+j/2;
                bool flash=band is >=21 and <25 or 27 or >=53 and <59 or 73;
                int color=j<0?m.Metal:m.Shade;
                if(j==-r)color=m.Light;
                else if(j==r)color=m.Metal;
                else if(j<-r/2 || flash && j<0)color=flash?m.Light:m.Glint;
                else if(j>r/2 || flash)color=Alloy(m.Shade,m.Metal);
                if(cold && id=="starter" && band is 23 or 24 or 41 && j<0)color=m.Shade;
                if(rough && j>0 && (i+2*j)%13<2)color=m.Dark;
                Bar(u,mid+j,1,1,color);
            }
            if(r<3 || i<5 || t>.8)continue;
            if(!cold)
            {
                if(!rough)Bar(u,mid,1,1,m.Jewel);
                continue;
            }
            if(id=="starter" && i>34)continue;
            int groove=r>=6?1:0;
            Bar(u,mid-groove,1,2*groove+1,m.Dark);
            if(id=="twin")
            {
                Bar(u,mid-2,1,1,m.Light);Bar(u,mid+2,1,1,m.Gold);
            }
            else if(design.Winged || id is "steel" or "dawn" or "leta")
                Bar(u,mid,1,1,i%12<2?m.Light:m.Jewel);
        }
        if(!cold)return;
        // A short gold collar separates the polished edge from the ricasso.
        if(id!="starter")
        {
            for(int s=-1;s<=1;s+=2)
            {
                int side=BladeRadius(id,9)-1;
                Ray(x+6,y+s*side,8,-s*side,m.Dark,2);
                Ray(x+6,y+s*side,8,-s*side,m.Gold);
            }
        }
        if(id=="ore")
        {
            for(int i=19;i<48;i+=9)
            {
                Oval(x+i,y,2,2,m.Dark);
                Bar(x+i-1,y-1,3,3,m.Rim);Bar(x+i-1,y-1,2,2,m.Gold);
            }
        }
        else if(id is "brand" or "redsky" or "dawn")
        {
            for(int i=20;i<52;i+=9)
            {
                int mid=y+design.Offset(i/(double)length);
                Ray(x+i,mid-2,4,2,m.Gold);Ray(x+i,mid+2,4,-2,m.Gold);
                Bar(x+i+4,mid,1,1,m.Light);
            }
        }
        else if(design.Winged || id=="leta")
        {
            int count=id is "zenith" or "watchfire"?4:id=="twin"?2:3;
            for(int k=0;k<count;k++)
            {
                int i=21+10*k,mid=y+design.Offset(i/(double)length);
                for(int j=-3;j<=3;j++)
                {
                    int r=3-Math.Abs(j);
                    Bar(x+i+j,mid-r,1,2*r+1,m.Dark);
                    Bar(x+i+j,mid-r,1,1,m.Gold);Bar(x+i+j,mid+r,1,1,m.Gold);
                }
                Bar(x+i-1,mid,3,1,m.Jewel);Bar(x+i,mid-1,1,1,m.Light);
            }
        }
    }

    private void ForgedHook(int x,int y,bool crescent,WeaponPattern design,WeaponMetal m,bool cold)
    {
        int hub=x+design.Reach-20;
        Box(x-2,y-3,hub-x+3,7,m.Dark,WeaponInk);
        Bar(x,y-2,hub-x,4,cold?m.Rim:m.Shade);
        Bar(x,y-2,hub-x,1,cold?m.Gold:m.Light);
        Bar(x,y,hub-x,1,m.Metal);
        for(int i=x+12;i<hub-9;i+=9)
        {
            Box(i,y-4,5,9,m.Shade,WeaponInk);
            Bar(i+1,y-3,3,4,m.Metal);Bar(i+1,y-2,3,1,m.Light);
            Bar(i+1,y+2,3,1,cold?m.Gold:m.Metal);
        }
        // Taper the inside of each tine more quickly than the outside ridge.
        for(int s=-1;s<=(crescent?-1:1);s+=2)
        for(int pass=0;pass<4;pass++)
        for(int i=0;i<=64;i++)
        {
            double t=i/64d;
            int u=hub+(int)Math.Round(16*Math.Sin(Math.PI*t)-t*t*(crescent?31:18));
            int v=y+s*(int)Math.Round((crescent?17:15)*Math.Sin(t*2.15));
            int r=(int)Math.Round((crescent?6:5)*(1-t*.94));
            int thick=r+1-pass;
            if(thick<0)continue;
            int col=pass switch {0=>WeaponInk,1=>m.Shade,2=>m.Metal,_=>i%23<6?m.Light:m.Glint};
            Oval(u,v+(pass>1?s:0),thick,thick,col);
        }
        if(!crescent || design.Winged)
        {
            for(int i=0;i<20;i++)
            {
                int r=Math.Min(3,(20-i)/2);
                Bar(hub+i,y-r-1,1,2*r+3,WeaponInk);
                Bar(hub+i,y-r,1,2*r+1,m.Shade);
                Bar(hub+i,y-r,1,r+1,m.Metal);Bar(hub+i,y-r,1,1,m.Light);
            }
        }
        if(cold)Setting(hub,y,7,m,!crescent);
        else
        {
            Oval(hub,y,6,6,m.Shade);Oval(hub,y,4,4,m.Metal);
            Oval(hub,y,2,2,m.Light);
        }
    }

    internal void ForgePlaque(string role,string id)
    {
        Box(0,0,w,h,0x37212D,0xC68A59);
        Box(3,3,w-6,h-6,0x492931,0x825342);
        for(int i=0;i<2;i++)
        {
            int x=i==0?7:w-8;
            Ray(x,5,0,h-11,0x996949);Ray(x,9,i==0?7:-7,-3,Honey);
            Ray(x,h-10,i==0?7:-7,3,Honey);
            Oval(x,h/2,2,2,Honey);Bar(x,h/2,1,1,Cream);
        }
        Workpiece(w/2-24,h/2,role,id,3);
    }

    private void Quench(string role,string id,int frame)
    {
        // Lift the actual design off the anvil, its tip held in the bath.
        // Sample back into the sprite so the diagonal leaves no pixel holes.
        var tool=new VelisArt(140,46);
        tool.Workpiece(42,23,role,id,3);
        int tip=tool.w-1,tipY=0;
        // A sabre ends above the tang. Pivot about the last column of the
        // actual point, otherwise the arched edge floats above the water.
        for(;tip>0;tip--)
        {
            int n=0;
            for(int v=0;v<tool.h;v++)
                if(tool.pixels[v*tool.w+tip]!=0){tipY+=v;n++;}
            if(n!=0){tipY/=n;break;}
        }
        double tilt=.235+(23-tipY)*.009+.012*Math.Sin(frame*Math.PI/3);
        double cos=Math.Cos(tilt),sin=Math.Sin(tilt);
        int level=45+(frame is 2 or 3?2:frame is 0 or 5?0:1);
        for(int y=0;y<52;y++)
        for(int x=44;x<213;x++)
        {
            int u=(int)Math.Round(tip+(x-198)*cos+(y-level)*sin);
            int v=(int)Math.Round(tipY+(y-level)*cos-(x-198)*sin);
            if((uint)u>=tool.w || (uint)v>=tool.h || x>=178 && y>45)continue;
            int pixel=tool.pixels[v*tool.w+u];
            if(pixel!=0)pixels[y*w+x]=pixel;
        }
        Bar(179,46,31,1,0x78E5E8);Bar(185+frame,47,10,1,0xCBFFEC);
        for(int i=0;i<6;i++)
        {
            int rise=(i*5+frame*5)%30;
            int x=191+i*3-rise/4;
            int r=1+(30-rise)/8;
            Oval(x,44-rise,r,r,0xB9D8D6);
            if(r>1)Oval(x-1,43-rise,r-1,r-1,0xE0EBDD);
        }
        Glow(193,40,19,0x6CEBF4,.20);
    }

    internal void SmithStation(string role,string id,int stage,int frame,int hit)
    {
        Bar(0,0,w,h,0x251A2C);
        // Arch, hearth and shelves.
        for(int j=0;j<7;j++)
        for(int x=-10+(j%2)*8;x<w;x+=17)
        {
            Bar(x,j*8,16,7,(j+x)%3==0?0x4C2B33:0x422935);
            Bar(x+1,j*8,13,1,0x5C3540);
        }
        for(int i=0;i<2;i++)
        {
            int x=i==0?44:169;
            Box(x,-1,9,56,0x593039);Bar(x+1,0,2,51,0x914431);
            for(int y=6;y<45;y+=28){Box(x-1,y,11,6,0x4D4452);Bar(x+2,y+1,2,2,Honey);}
        }
        Oval(18,30,22,25,0x251927);Oval(18,30,19,22,0xA55837);Oval(18,30,15,19,0x421F2A);
        Bar(3,28,30,15,0x401B20);
        for(int i=0;i<7;i++)
        {
            int x=5+i*4,length=7+(i*3+frame*7)%10;
            Ray(x,39,(i+frame)%4-2,-length,0xC63B1A,5);
            Ray(x,40,1,-length+4,0xFF8F26,4);
            Ray(x+1,42,0,-length/2,Cream,3);
        }
        for(int i=0;i<7;i++)Bar(6+(i*7+frame)%24,37-(frame*3+i*5)%27,1,2,Honey);
        Box(-2,44,42,9,0x70342D);Bar(0,44,39,2,Sun);
        Box(181,9,35,5,Wood);
        for(int i=0;i<3;i++)
        {
            int x=186+i*10;
            Ray(x,11,-1,13+i*3,0xBD8650,2);Box(x-4,22+i*3,9,7,0x626071);
            Bar(x-3,23+i*3,6,1,0xCAB099);
        }
        Bar(0,53,w,h-53,0x4D2830);Bar(0,53,w,2,0xB3643B);
        for(int x=0;x<w;x+=33)Ray(x,55,-5,9,0x311C27);
        Box(177,45,36,17,0x593539);Bar(178,49,34,2,0x87909B);Bar(178,56,34,2,0x6E6573);
        Oval(195,45,18,4,0xCAB398);Oval(195,45,16,3,0x1C4853);
        Bar(185+frame,44,11,1,0x77CDBA);
        // Anvil, hot workpiece and pivoting hammer.
        Oval(105,60,65,3,0x2F1723);
        Box(67,50,78,13,0x4B4555,0x1F1A2A);
        for(int i=0;i<13;i++)
        {
            Bar(49+i*3,42+i,114-i*6,1,0x292335);
            Bar(52+i*3,42+i,109-i*6,1,i<3?0x7C7480:0x474758);
        }
        Box(46,38,119,8,0x827484,0x21182B);Bar(47,39,117,2,0xD9B18F);
        for(int i=0;i<5;i++){Ray(60+i*20,42,-3,2,0x605265);Bar(74+i*15,57,3,2,0xBA875C);}
        if(stage==0)
        {
            // The blank is still inside the furnace. Tongs reach out to the anvil.
            Ray(18,34,51,-8,0x231A2A,4);Ray(20,33,49,-8,0xB4A5A4,2);
            Box(9,31,33,6,0xE94A1E,0x75251B);Bar(10,32,31,2,0xFFE18B);
            Glow(19,34,24+frame,0xFF732A,.46);
            return;
        }
        if(stage==3)Quench(role,id,frame);
        else Workpiece(78,34,role,id,stage);
        int hx=102+stage*8,hy=hit switch {1=>24,2=>21,3=>15,4=>10,_=>8+Math.Abs(frame-3)};
        if(stage<3)
        {
            Ray(hx+4,hy-2,39,hit==1?-18:0,0x241828,6);
            Ray(hx+5,hy-1,37,hit==1?-18:0,Oak,4);
            Ray(hx+6,hy-1,35,hit==1?-18:0,Honey);
            Box(hx-9,hy-7,19,15,0x464251,0x1A1725);
            Bar(hx-8,hy-6,16,4,0x968B8D);Bar(hx-8,hy+3,16,2,0xE2B07B);
            Box(hx-11,hy-5,4,10,Stone,0x171421);Box(hx-2,hy-3,6,6,Wood,0xB88858);
            if(hit>0)for(int i=0;i<9;i++)
            {
                int dx=(i-4)*(hit+2),dy=(i*5)%11+hit*2;
                Ray(hx+dx,31-dy,dx/3,-5+hit,(i&1)==0?Cream:Sun,hit<3?2:1);
            }
        }
        Glow(19,37,28,0xFF7023,.35);
        if(stage<3)Glow(111,33,23,0xFF6B11,.24);
    }
}
