namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // One silhouette supplies the workpiece, the catalogue, and the item in
    // the bag. The small icon is sampled on a diagonal so the blade reads.
    internal void ToolIcon(string hero,string id)
    {
        var tool=new VelisArt(140,46);
        tool.Workpiece(42,23,hero,id,3);
        for(int y=0;y<h;y++)
        for(int x=0;x<w;x++)
        {
            int u=(int)Math.Round(69+(x-w/2d-y+h/2d)*1.38);
            int v=(int)Math.Round(23+(x-w/2d+y-h/2d)*1.38);
            if(u>=0 && u<140 && v>=0 && v<46) pixels[y*w+x]=tool.pixels[v*140+u];
        }
    }

    private static (int Light,int Metal,int Shade,int Gold,int Jewel) WeaponTones(string id)=>id switch
        {
            "vigil"=>(0xFFFFCD,0xF5C064,0x974737,0xFFEE9B,0x45FFCC),
            "abysmal"=>(0xE2FFE7,0x37EDDC,0x1A5F94,0xFFF9C2,0xEA75DE),
            "brand"=>(0xFFFFB8,0xFF7541,0xAB223B,0xF4C14C,0xF3453D),
            "watchfire"=>(0xFFFEDF,0xE3A65B,0x9E493A,0xF6DB89,0xFF8A14),
            "moonbow"=>(0xE5FFFF,0x87B2FF,0x385EB9,0xFFCC68,0x31FFE5),
            "redsky"=>(0xFFEBDE,0xFF5968,0x931C51,0xFCC28C,0xFFBD37),
            "zenith"=>(0xFFFFFF,0xFFE880,0xD07924,0xFFBE51,0xAB50D3),
            "starter"=>(0xFFECB3,0xBBAC92,0x7C6757,0x9E7442,0x413D47),
            "leta"=>(0xFFFFDF,0xF5D797,0xB17041,0xF3AE54,0xF26054),
            "ore"=>(0xDBE9EB,0x7886A2,0x393955,0xC58042,0xF6833E),
            "steel"=>(0xFFFFFF,0x9FE5F3,0x4275A0,0xA8CADA,0x239FBC),
            "dawn"=>(0xFFF9B2,0xF99E58,0xA94735,0xFBCC68,0xA9273D),
            "twin"=>(0xFFF2BE,0xEFAD7F,0x804466,0xF6934A,0xFA5340),
            "echo"=>(0xF0FFEF,0x73EDDB,0x24649C,0xFFCA64,0x1DB2C7),
            _=>(0xFFF9DD,0xB5CBDA,0x617292,0xECB356,0x429690)
        };

    private void Workpiece(int x,int y,string hero,string id,int stage)
    {
        const int edge=0x1C1727;
        bool cold=stage==3;
        var (light,metal,shade,gold,jewel)=WeaponTones(id);
        if(!cold)(light,metal,shade)=stage==1?(0xFFF699,0xFFBC3A,0xDB4621):(0xFFE99B,0xFA6930,0xAD2C32);
        if(stage==0)
        {
            Box(x+8,y-5,56,12,0xA83829,edge);
            Bar(x+9,y-4,53,6,0xFC6E27);Bar(x+11,y-4,49,2,0xFFD356);
            Bar(x+15,y+2,43,1,0xEE4B24);
            Ray(x+52,y-4,4,8,0x9D3022);Ray(x+20,y-4,-3,8,0x9D3022);
            return;
        }
        // Handle, leather wraps, pommel and tang.
        int grip=hero=="Мечник"?29:35;
        Box(x-grip,y-3,grip+4,7,cold?Wood:0x893735,edge);
        Bar(x-grip+1,y-2,grip-1,2,cold?Oak:0xAF4825);
        if(cold)
        {
            for(int i=4;i<grip;i+=5)Ray(x-i,y-2,-2,4,0x542B37);
            Oval(x-grip,y,5,5,edge);Oval(x-grip,y,4,4,gold);
            Oval(x-grip,y,2,2,jewel);Bar(x-grip-1,y-2,2,1,light);
            for(int i=0;i<2;i++)Box(x-grip+4+i*(grip-11),y-4,4,9,gold,edge);
        }
        bool sword=hero=="Мечник" || id=="leta";
        int reach=id switch {"starter"=>60,"ore"=>75,"steel"=>90,"twin"=>84,"zenith" or "redsky" or "moonbow"=>92,"echo"=>89,"leta"=>72,_=>80};
        if(stage==1)reach-=15;
        if(!sword && stage>=2)
        {
            // Different head geometry for the arcing sickle and the hooked
            // grapnel. Concentric bands describe a single hooked blade.
            bool crescent=hero=="Друид";
            int span=reach-9;
            Box(x-2,y-3,span-5,7,cold?gold:shade,edge);
            Bar(x-1,y-2,span-7,1,light);
            for(int i=1;i<6;i++)Box(x+8*i,y-4,4,9,metal,edge);
            int lobes=crescent?1:2;
            for(int side=0;side<lobes;side++)
            {
                int sign=side==0?-1:1;
                for(int pass=0;pass<4;pass++)
                for(int i=0;i<=68;i++)
                {
                    double t=i/68d;
                    int dx=(int)Math.Round(span-12+16*Math.Sin(Math.PI*t)-t*t*(crescent?31:18));
                    int dy=(int)Math.Round(sign*(crescent?17:15)*Math.Sin(t*2.15));
                    int r=(int)Math.Round((crescent?6:5)*(1-t*.94));
                    int thick=r-(pass==0?-1:pass==1?0:pass==2?1:2);
                    if(thick<0)continue;
                    int col=pass==0?edge:pass==1?shade:pass==2?metal:light;
                    Oval(x+dx,y+dy+(pass>1?sign:0),thick,thick,col);
                }
            }
            if(!crescent || id is "echo" or "twin")
                Ray(x+span-7,y-1,16,0,metal,3);
            Oval(x+span-10,y,6,6,edge);Oval(x+span-10,y,5,5,cold?gold:shade);
            Oval(x+span-10,y,3,3,cold?jewel:light);
        }
        else
        {
            for(int i=0;i<=reach;i++)
            {
                int radius=id switch
                {
                    "ore"=>i<14?9:i<51?7:Math.Max(1,9-(i-51)/3),
                    "steel"=>i<12?6-i/3:3,
                    "echo" or "moonbow" or "abysmal"=>5+(int)Math.Round(1.7*Math.Sin(i*.21)),
                    "twin"=>i<15?9:7,
                    "dawn" or "redsky" or "brand"=>i%13<3 && i is >20 and <62?7:5,
                    "leta"=>i<12 || i is >47 and <56?6:4,
                    _=>4
                };
                if(stage==1)radius=4;
                int r=Math.Min(radius,(reach-i+1)/2);
                int lift=id=="dawn"?-(int)Math.Round(Math.Pow(i/(double)reach,3)*8):0;
                int mid=y+lift;
                Bar(x+i,mid-r-1,1,2*r+3,edge);
                Bar(x+i,mid-r,1,2*r+1,shade);
                Bar(x+i,mid-r,1,r+1,metal);
                Bar(x+i,mid-r,1,1,light);
                if(cold && i%33 is >=10 and <=14 && r>=3)Bar(x+i,mid-r+1,1,r-1,light);
                if(i>9 && i<reach-12 && r>2)Bar(x+i,mid,1,1,cold?jewel:light);
                if(id=="twin" && i>18 && r>=2)
                {
                    Bar(x+i,mid+1,1,1,light);
                    Bar(x+i,mid-1,1,2,edge);
                }
            }
        }
        if(!cold)return;
        int arm=id=="steel"?11:id=="ore"?16:14;
        foreach(int sign in new[]{1,-1})
        {
            int bend=id switch{"dawn" or "echo"=>10,"ore"=>-6,"twin"=>7,_=>3};
            Ray(x-2,y,0,sign*8,edge,5);
            Ray(x-2,y+sign*7-2,bend,sign*(arm-7),edge,6);
            Ray(x-1,y+sign*7-1,bend,sign*(arm-7),gold,4);
            Bar(x-1,y+sign*5-3,4,7,gold);
            Bar(x+bend,y+sign*arm,3,1,light);
            if(id is "echo" or "twin" or "zenith" or "redsky" or "moonbow")Ray(x+1,y+sign*6,12,sign*3,gold,2);
        }
        Oval(x+1,y,7,7,edge);Oval(x+1,y,6,6,gold);
        Oval(x+1,y,4,4,edge);Oval(x+1,y,3,3,jewel);
        Bar(x,y-2,2,2,light);
        if(sword && id is "leta" or "echo" or "vigil" or "watchfire" or "zenith")
            for(int i=14;i<45;i+=9)
            {
                Ray(x+i,y,-3,-2,gold);Ray(x+i,y,3,-2,gold);
                Ray(x+i,y,-3,2,gold);Ray(x+i,y,3,2,gold);
            }
    }

    internal void ForgePlaque(string role,string id)
    {
        Box(0,0,w,h,0x191B2F,0x916549);
        Box(3,3,w-6,h-6,0x172636,0x583D37);
        for(int i=0;i<2;i++)
        {
            int x=i==0?7:w-8;
            Ray(x,5,0,h-11,0x996949);Ray(x,9,i==0?7:-7,-3,Honey);
            Ray(x,h-10,i==0?7:-7,3,Honey);
            Oval(x,h/2,2,2,Honey);Bar(x,h/2,1,1,Cream);
        }
        Workpiece(w/2-24,h/2,role,id,3);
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
        Workpiece(78,34,role,id,stage);
        int hx=102+stage*8,hy=hit==1?24:hit==2?18:8+Math.Abs(frame-3);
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
                int dx=(i-4)*(hit+2),dy=(i*5)%11;
                Ray(hx+dx,31-dy,dx/3,-4,(i&1)==0?Cream:Sun,2);
            }
        }
        Glow(19,37,28,0xFF7023,.35);
        if(stage<3)Glow(111,33,23,0xFF6B11,.24);
    }
}
