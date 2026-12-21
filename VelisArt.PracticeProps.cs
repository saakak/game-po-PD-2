namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    internal void TargetTile(int kind)
    {
        const int edge=0x191521;
        if(kind==1)
        {
            var trainee=new VelisArt(PoseWidth,PoseHeight);
            trainee.JointPose("Крюкарь",0,HeroAct.Rest,0,false);
            Blit(trainee,w/2-FootX,h-4-FootY);
        }
        else if(kind==2)
        {
            for(int y=0;y<3;y++)
            {
                int offset=y==1?4:1;
                Box(offset,7+y*7,19,8,0x897580,edge);
                Box(offset+18,7+y*7,12,8,0x705D76,edge);
                Bar(offset+1,8+y*7,15,2,0xC6AAAA);
                Bar(offset+19,8+y*7,10,2,0xB59796);
            }
        }
        else if(kind==3)
        {
            for(int s=-1;s<=1;s+=2)
            {
                Ray(16,6,s*10,10,0x91FFE8,2);Ray(16,26,s*10,-10,0x91FFE8,2);
                Ray(16,12,s*4,4,Honey,2);Ray(16,20,s*4,-4,Honey,2);
            }
        }
        else if(kind==4)
        {
            Ray(14,17,5,12,Wood,3);Ray(14,17,-6,12,Oak,3);
            foreach(var (r,c) in new[]{(11,edge),(10,Honey),(9,Brick),(7,Cream),(5,Roof),(3,Cream),(1,Brick)})
                Oval(14,13,r,r,c);
        }
        else
        {
            Bar(15,15,3,3,0x48677A);
            Bar(15,15,2,1,0x83A2AF);
        }
    }

    internal void BalanceBeam(int current,int target,bool rune,int? angle=null)
    {
        const int dark=0x151925;
        Bar(0,0,w,h,0x1B2737);Box(1,1,w-2,h-2,0x182233,0x4C4451);
        for(int i=0;i<6;i++)Box(6+i*35,3,31,h-6,0x222C3C,0x212B3A);
        Bar(0,47,w,5,Wood);Bar(0,47,w,1,Honey);
        int tilt=angle??Math.Clamp(target-current,-6,6);
        for(int y=8;y<48;y++)
        {
            int side=3+y/10;
            Bar(108-side,y,2*side,1,0x513039);
            Bar(110-side,y,side,1,Oak);
        }
        Box(90,43,36,6,0x86513D,dark);Bar(92,43,32,1,Honey);
        Ray(52,12-tilt,112,tilt*2,dark,5);Ray(53,13-tilt,112,tilt*2,Honey,3);
        Ray(54,13-tilt,112,tilt*2,Cream);
        Overlay(108,14,7);
        if(tilt==0 && current==target)
        {
            Ray(104,14,3,3,Cream,2);Ray(107,17,5,-6,Cream,2);
            foreach(int x in new[]{72,142})
            {
                Bar(x-4,9,9,1,Sun);Bar(x,5,1,9,Cream);Bar(x-1,8,3,3,Cream);
            }
        }
        void Overlay(int x,int y,int r)
        {
            Oval(x,y,r+1,r+1,dark);Oval(x,y,r,r,Honey);Oval(x,y,r-2,r-2,0x347D7D);
            Bar(x-1,y-2,2,3,0xA6FFF1);
        }
        foreach(int s in new[]{-1,1})
        {
            int x=108+s*56,y=14+s*tilt;
            int units=s<0?current:target;
            foreach(int d in new[]{-1,1})Ray(x,y,d*20,22,0xC88253,2);
            Box(x-23,y+21,47,5,0xB1663D,dark);Bar(x-21,y+21,43,2,Cream);
            Overlay(x,y,3);
            if(units==0)continue;
            int span=6+units/2;
            if(rune)
            {
                for(int j=0;j<span;j++)
                {
                    int r=Math.Min(j+1,span-j);
                    Bar(x-r,y+8+j,2*r,1,0x6E98D6);Bar(x-r,y+8+j,r,1,0xACF1E9);
                }
            }
            else
            {
                Oval(x,y+13,5,5,dark);Oval(x,y+13,4,4,0xAF8554);Oval(x,y+13,2,2,0x243144);
                Box(x-span,y+13,2*span,8,0xB37946,dark);
                Bar(x-span+2,y+14,span,2,0xFFD680);
            }
        }
    }

    internal void BerryBranch(int kind,bool picked)
    {
        const int deep=0x1A3D38;
        Oval(18,21,15,12,deep);
        for(int i=0;i<5;i++)
        {
            int x=6+i*6,tip=6+(i*7+kind*3)%10;
            Ray(18,30,x-18,tip-30,0x81AB56);
            Oval(x,tip,5,4,0x264C43);Oval(x,tip-1,4,3,Leaf);Ray(x-3,tip,x<17?2:5,-2,Lime);
        }
        if(picked){Ray(9,20,6,5,Cream,2);Ray(15,25,11,-12,Cream,2);return;}
        foreach(var (x,y) in new[]{(13,17),(24,17),(18,24)})
        {
            Oval(x,y,6,6,0x242335);Oval(x,y,5,5,kind==0?0xBA323E:kind==1?0x839638:0x6A488A);
            Oval(x,y-1,4,3,kind==0?0xFD5553:kind==1?Lime:0x9D82C7);
            Bar(x-2,y-3,2,2,Cream);
            if(kind==0){Ray(x-1,y+1,0,2,0xFFE6A5);Bar(x-2,y+2,3,1,Cream);}
            else if(kind==1)Bar(x-1,y+2,4,1,0xCADD7E);
            else Bar(x+1,y+2,2,2,0xD6B2F3);
        }
    }
}
