using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    private static (int Dark,int Mid,int Light,int Border,int Track) TrailColours(bool copper,int part)
    {
        if(copper && part is 8 or 9)return (0xc3ac6f,0xdec480,0xf2da99,0xb4965f,0xf2c57a);
        if(!copper && part is 3 or 4 or 8 or 11 or 12 or 14)return (0x637b78,0x819890,0x9bad94,0x627f78,0xd4b68c);
        if(copper?part is 2 or 6 or 10 or 11:part is 1 or 7 or 10 or 15)
            return (0x609450,0x78ae55,0x90ba59,0xabc864,copper?0xf2c57a:0xdfbf89);
        return copper?(0x76ad58,0x90bf57,0xa7cb62,0xc0cf68,0xf2c57a):(0x4c9571,0x6daa75,0x8dbd77,0xacca79,0xdfbf89);
    }

    private static int TrailTint(int a,int b,int strength)
    {
        if(strength==0 || a==b)return a;
        int Blend(int shift)=>(((a>>shift)&255)*(16-strength)+((b>>shift)&255)*strength)/16;
        return Blend(16)<<16 | Blend(8)<<8 | Blend(0);
    }

    // Ground only. Every block samples the same centreline and coast as the
    // feet. Trees, people, moving sails and water highlights are separate.
    internal void TrailGround(Highway road,int left,int top,bool ropeOpen=false)
    {
        bool copper=road==Highway.Copper;
        const int unit=16;
        int Water(int x,int y)=>x<road.First || x>road.Last || road.Tile(x,y) is '~' or 'b' or 'r'?1:0;
        for(int col=0;col<8;col++)
        {
            int x=left+col;
            int edge=Math.Min(x-road.First,road.Last-x);
            var (prev,p)=road.LineAt(x-1);
            var (lane,branch)=road.LineAt(x);
            var (next,n)=road.LineAt(x+1);
            int part=road.Part(x);
            var house=RiverHouse.At(road,x);
            bool sand=copper && part is 8 or 9;
            bool high=!copper && part is 3 or 4 or 8 or 11 or 12 or 14;
            // Transition over sixteen columns even when the colours change
            // exactly at a cache boundary. Use world coordinates on both sides.
            int within=(x-road.First)%Highway.Stage;
            int neighbour=within<8?part-1:part+1;
            int fade=Math.Max(0,8-Math.Min(within,Highway.Stage-within));
            var (dark,mid,bright,rim,track)=TrailColours(copper,part);
            if(fade>0 && neighbour is >=0 and <16)
            {
                var other=TrailColours(copper,neighbour);
                dark=TrailTint(dark,other.Dark,fade);
                mid=TrailTint(mid,other.Mid,fade);
                bright=TrailTint(bright,other.Light,fade);
                rim=TrailTint(rim,other.Border,fade);
                track=TrailTint(track,other.Track,fade);
            }
            for(int row=0;row<8;row++)
            {
                int y=top+row, u=16*col,v=16*row;
                int hash=Highway.Noise(x,y);
                char tile=road.Tile(x,y,ropeOpen);
                bool water=tile is '~' or 'b' or 'r';
                int north=Water(x,y-1),south=Water(x,y+1),west=Water(x-1,y),east=Water(x+1,y);
                int sea=copper?0x2ba6a4:TrailTint(0x2ba6a4,0x288e9c,Math.Clamp(edge-5,0,16));
                // Interpolate dry/wet centres, including the diagonals. A bank is
                // one continuous contour, also where it spans two cached images.
                void Shore()
                {
                    int nw=Water(x-1,y-1),ne=Water(x+1,y-1),sw=Water(x-1,y+1),se=Water(x+1,y+1);
                    int wet=north+south+west+east+nw+ne+sw+se;
                    if(wet==(water?8:0))return;
                    for(int i=0;i<unit;i++)
                    {
                        double a=Math.Abs(i-7.5)/unit;
                        double m=(water?1-a:0)+a*(i<8?west:east);
                        double high=north*(1-a)+a*(i<8?nw:ne);
                        double low=south*(1-a)+a*(i<8?sw:se);
                        for(int j=0;j<unit;j++)
                        {
                            double b=Math.Abs(j-7.5)/unit;
                            double distance=(.5-(m*(1-b)+(j<8?high:low)*b))*unit;
                            int wx=x*unit+i,wy=y*unit+j;
                            distance+=.95*Math.Sin(wx*.18+wy*.29)+.5*Math.Sin(wy*.48-wx*.28);
                            if(distance>=5.2 || distance<=-6.7)continue;
                            bool landing=tile=='=' || tile=='~' && Highway.BridgeLane(y) && edge<4;
                            int pigment=distance switch {
                                < -5.3=>0x35afa6, < -3.2=>0x4bc4b3, < -1.6=>0x76d7bf,
                                < -.6=>0xc0f4d0, < .6=>0x956049, <2=>0xd99254,
                                <3.2=>0xffdf96, _=>landing?track:rim};
                            pixels[(v+j)*w+u+i]=pigment|unchecked((int)0xff000000);
                        }
                    }
                }
                if(water)
                {
                    Bar(u,v,16,16,sea);
                    if(hash%3==0)Bar(u+hash%6,v+hash%10+3,4+hash%5,1,0x54c4bd);
                    if(tile=='~')Shore();
                    if(tile=='b' && edge>=road.BridgeDepth(x))
                    {
                        bool first=road.Tile(x,y-1)!='b',last=road.Tile(x,y+1)!='b';
                        for(int i=0;i<16;i+=4)
                        {
                            Bar(u+i,v,4,16,Wood);
                            Bar(u+i+1,v,3,16,(x*4+i/4)%3==0?0xc88955:0xd9a064);
                            Bar(u+i+1,v,1,16,0xeeb876);
                        }
                        foreach(int j in new[]{first?0:-1,last?13:-1})if(j>=0)
                        {
                            Bar(u,v+j,16,3,Ink);Bar(u,v+j,16,1,0xffcb85);
                            Bar(u+2,v+j+1,2,1,Stone);Bar(u+11,v+j+1,2,1,Stone);
                        }
                    }
                    continue;
                }
                for(int i=0;i<unit;i++)
                {
                    int wx=x*unit+i-8;
                    double f=(i-8)/16d;
                    double centre=lane*16+(i<8?lane-prev:next-lane)*f*16;
                    double other=branch*16+(i<8?branch-p:n-branch)*f*16;
                    for(int j=0;j<unit;j++)
                    {
                        int wy=y*unit+j-8;
                        double patch=Math.Sin(wx*.047+wy*.027)+Math.Cos(wy*.085-wx*.021)+.4*Math.Sin(wy*.19+wx*.093);
                        double depth=Math.Abs(wy-centre)-20;
                        depth=Math.Min(depth,Math.Abs(wy-other)-12);
                        if(edge<=11)
                        {
                            double near=edge*unit+(x<road.First+30?i-8:8-i);
                            double arm=Math.Min(Math.Abs(wy-14*unit),Math.Min(Math.Abs(wy-36*unit),Math.Abs(wy-55*unit)));
                            if(copper && ropeOpen)arm=Math.Min(arm,Math.Abs(wy-20*unit));
                            depth=Math.Min(depth,Math.Max(arm-8,near-9*unit));
                            double loop=(wy-14*unit)/(41d*unit);
                            double meander=5*Math.Sin(loop*Math.PI*4)+3*Math.Sin(loop*Math.PI*6);
                            double dx=near-9*unit-meander;
                            double dy=Math.Max(0,Math.Max(14*unit-wy,wy-55*unit));
                            depth=Math.Min(depth,Math.Sqrt(dx*dx+dy*dy)-12);
                        }
                        if(house!=null && Math.Abs(house.Home.X-x)<=1)
                        {
                            double rise=Math.Min(centre,other)-wy;
                            double porch=Math.Max(Math.Abs(wx-house.Home.X*16)-9,house.Home.Front*16-wy);
                            depth=Math.Min(depth,Math.Max(porch,-rise));
                        }
                        depth+=1.2*Math.Sin(wx*.17+wy*.28)+.7*Math.Cos(wy*.53-wx*.35);
                        int color=depth switch {<-3=>track,< -1=>0xe3aa5e,<0=>0xc79354,<3=>rim,
                            _=>patch switch {<-1.35=>dark,>1.3=>bright,_=>mid}};
                        pixels[(v+j)*w+u+i]=color|unchecked((int)0xff000000);
                    }
                }
                Shore();
                int px=u+3+hash%8,py=v+5+hash/8%8;
                if(tile=='=')
                {
                    if(hash%3==0){Bar(px-2,py,7,2,0xd7a467);Bar(px-2,py-1,6,2,sand?0xffdb96:0xf6d697);}
                    Bar(px-3,py+3,2,1,0xd4965a);
                }
                else if(tile=='.' && hash%3!=0 && north+south+west+east==0)
                {
                    if(high || sand){Bar(px,py,5,2,dark);Bar(px,py-1,4,2,bright);}
                    else
                    {
                        Ray(px,py,-2,-2,Leaf);Ray(px+1,py,1,-3,Leaf);Ray(px+3,py,2,-1,Lime);
                        if(hash%4==0)Flower(px+1,py-3,hash%7==0?0xf9a3a2:Cream);
                    }
                }
            }
        }
    }

    internal void TrailCart(int phase,bool blue)
    {
        int fabric=blue?0x24767b:Brick,bright=blue?0x5bc5ae:0xe16842;
        for(int i=0;i<2;i++)
        {
            int x=10+i*24;
            Oval(x,32,6,6,Ink);Oval(x,32,4,4,Honey);Oval(x,32,3,3,Wood);
            Bar(x-1,31,3,3,Cream);
        }
        Box(4,21,37,11,Oak);Bar(5,22,34,2,Honey);
        for(int x=7;x<39;x+=6)Bar(x,24,1,6,Wood);
        Box(6,11,4,14,Wood);Box(35,11,4,14,Wood);
        for(int i=0;i<8;i++)
        {
            Bar(8-i,5+i,29+i*2,2,Ink);
            Bar(9-i,6+i,27+i*2,1,fabric);
            for(int k=0;k<3;k++)Bar(10+k*10-i/2+k*i/2,6+i,4+i/3,1,Cream);
        }
        for(int i=0;i<7;i++)
        {
            int x=4+i*6;
            Oval(x,14,3,3,Ink);Oval(x,13,3,3,i%2==0?bright:0xfde5b7);
        }
        for(int i=0;i<4;i++){Box(11+i*6,20-i%2,5,5,i%2==0?0x78c98b:Sun);Bar(13+i*6,18-i%2,1,2,Cream);}
        Box(21,24,8,7,Wood);Oval(25,27,2,2,0xffcc46);Bar(24,25+phase%3,2,1,Cream);
    }

    internal void RoadWatch(bool cart,int phase,bool cleared)
    {
        if(cart)
        {
            // A split wheel and tilted cargo bed, with the old watch colours.
            Ray(4,17,38,12,Ink,5);Ray(4,16,38,12,Oak,3);
            for(int j=0;j<4;j++)Ray(4,13+2*j,29,8, j%2==0?Honey:Wood,2);
            Oval(13,28,8,8,Ink);Oval(13,28,7,7,Honey);Oval(13,28,5,5,Wood);
            Ray(8,28,10,0,Oak,2);Ray(13,23,0,10,Oak,2);
            Box(11,26,5,5,Shell);
            Box(20,8,14,13,Oak);Box(21,9,12,2,Honey);
            Ray(23,12,8,7,Wood,2);
            Ray(32,12,-8,7,Honey);
            Box(1,11,4,10,Wood);
        }
        else
        {
            for(int k=0;k<2;k++)
            {
                int x=k==0?4:31,top=k==0?7:16;
                Box(x,top,13,33-top,Slate);
                for(int y=top+2;y<31;y+=6)
                {
                    Bar(x+1,y,11,1,Stone);Bar(x+2,y+2,2,3,Mortar);
                }
                Box(x-2,top-3,17,6,Mortar);Bar(x,top-2,12,1,Shell);
                Ray(x+3,top+6,3,-4,SeaLight);Ray(x+6,top+2,3,4,SeaLight);
            }
            Box(2,31,44,5,Slate);Bar(3,32,41,1,Stone);
        }
        int ink=cleared?0x55bb78:0xc43e38;
        Box(41,1,4,30,Wood);Bar(42,1,1,28,Honey);
        for(int i=0;i<14;i++)
        {
            int dx=(int)Math.Round(Math.Sin((phase+i)*1.25));
            Bar(35+dx,4+i,14,1,Ink);Bar(36+dx,4+i,12,1,ink);
        }
        if(cleared){Ray(39,10,3,3,Cream,2);Ray(42,13,4,-6,Cream,2);}
        else{Bar(41,6,3,6,Cream);Bar(41,14,3,2,Cream);}
    }

    internal void TrailFire(int frame,bool spent)
    {
        Box(3,15,22,4,Oak);Ray(4,21,18,-6,Wood,3);
        foreach(var (x,y) in new[]{(4,17),(8,20),(14,21),(20,19),(23,16)})
        {Oval(x,y,3,2,Ink);Oval(x,y-1,2,1,Stone);}
        if(spent){Bar(10,16,8,1,Brick);return;}
        for(int i=0;i<3;i++)
        {
            int x=8+i*5,dy=(frame+i*3)%4;
            Oval(x,14,4,4,0xb64128);Oval(x,13-dy,3,4,0xff7937);
            Ray(x,12-dy,1-i,-4,0xff9f40,2);Oval(x,14,2,3,0xffda49);
        }
        Oval(13,15,3,2,0xfff9a2);Bar(10+frame*2%9,4-frame%3,2,2,0xffcb67);
    }

    internal void Milestone(bool rune,int phase)
    {
        Box(3,20,19,6,0x66505b);Bar(4,21,16,2,0xb3a99b);
        if(rune)
        {
            Box(7,4,11,17,0x736886);
            for(int i=0;i<5;i++)Bar(7+i,4-i,11-2*i,1,0xc1b3ac);
            Bar(8,5,2,14,0xb2a5ab);
            int c=phase%3==0?0xfff1a6:0x65ece3;
            Ray(12,7,3,4,c);Ray(12,7,-2,4,c);Ray(12,15,3,-4,c);Ray(12,15,-2,-4,c);
            Bar(5,18,14,2,0x384556);
        }
        else
        {
            Box(10,1,5,21,Oak);Bar(11,2,1,16,Honey);
            Box(3,4,17,7,Oak);Box(5,12,17,6,Wood);
            for(int i=0;i<4;i++){Bar(20+i,4+i,1,7-2*i,Ink);Bar(5-i,12+i,1,6-2*i,Ink);}
            Bar(6,6,14,2,Cream);Bar(5,14,13,2,Honey);
        }
    }
}
