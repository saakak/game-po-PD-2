namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    internal static (int Width, int Height) BearSize(int stage) => stage switch
    {
        0 => (12,9), 1 => (24,18), 2 => (31,27), _ => (39,35)
    };

    internal static int BearStep(int frame)=>(frame%8) switch {1 or 2 or 3=>1,5 or 6 or 7=>2,_=>0};

    internal void Morosh(int stage,int pose)
    {
        if(stage==0)
        {
            Cub();
            if(pose is 1 or 2)
            {
                int foot=pose==1?2:7;
                Array.Clear(pixels,8*w+foot,3); // Restore transparency below the raised paw.
                Bar(foot,7,3,1,Ink);Bar(foot,6,2,1,Oak);
            }
            if(pose==3)
            {
                Bar(8,5,4,3,Ink);Bar(9,5,2,2,Oak);Bar(9,5,2,1,Cream);
                Bar(3,3,2,1,Wood);
            }
            if(pose==4)
            {
                Bar(7,6,5,3,Ink);Bar(8,6,3,2,Oak);Bar(10,6,2,1,Cream);
                Bar(11,7,1,1,Cream);
            }
            if(pose==5)
            {
                Bar(3,4,2,1,Wood);Bar(7,4,2,1,Wood);
            }
            return;
        }
        if(stage==1) { Bear(pose);return; }

        const int midnight=0x221c29,fur=0x513039,warm=0x854535,light=0xb7663b,
            tips=0xe5964d,bark=0x392434,mint=0x88ffcf,jade=0x218879;
        bool elder=stage>=3;
        bool rise=pose==3, swipe=pose==4;
        int cx=w/2,neck=h-(elder?17:13)+(rise?-1:swipe?1:0);
        int rx=elder?17:14;
        Oval(cx,neck+2,rx,elder?12:9,midnight);
        Oval(cx,neck+1,rx-1,elder?11:8,fur);
        for(int s=-1;s<=1;s+=2)
        {
            int side=cx+s*(rx-5);
            // A stepped ruff around the shoulders. The outer tips frame the ears.
            if(elder)
            {
                for(int k=0;k<4;k++)
                {
                    int px=cx+s*(10+2*k),py=neck-5+k*4;
                    Ray(px-3,py+4,s*2,-9,midnight,6);
                    Ray(px-2,py+3,s*2,-7,fur,4);
                    Ray(px-1,py,s,-4,warm,2);
                    Bar(px+2*s,py-4,2,1,tips);
                }
                Ray(side,neck-4,s*3,-6,jade,2);
                Bar(side+3*s,neck-10,2,2,mint);
            }
            // Hind foot and forearm stay on their own side in every pose.
            Box(side-4,h-9,9,7,bark,midnight);
            int lift=swipe && s==1 ? 7 : rise?1 :
                (pose==1&&s<0 || pose==2&&s>0) ? 2:0;
            int x=cx+s*(elder?10:8)+(lift>4?2:0),y=h-1-lift;
            Oval(x,y-7,elder?6:5,7,midnight);
            Oval(x,y-8,elder?5:4,6,fur);
            Ray(x-s*2,y-11,s*3,4,warm,2);
            if(elder)
            {
                Box(x-5,y-9,11,5,0x23544f,midnight);
                Bar(x-4,y-8,9,1,0xe29b45);
                Bar(x-1,y-8,3,3,0xfac25c);Bar(x,y-7,1,1,jade);
            }
            Oval(x,y-3,5,3,midnight);
            Oval(x,y-4,4,2,warm);
            for(int j=-1;j<=1;j++)
            {
                Bar(x+3*j-1,y-3,3,3,midnight);
                Bar(x+3*j,y-2,1,2,0xfce6b4);
            }
        }
        // Chest and a leaf-shaped stone held in a bronze collar.
        for(int y=0;y<(elder?12:9);y++)
        {
            int r=(elder?6:5)-y/2;
            Bar(cx-r,neck+y,2*r+1,1,y<4?warm:bark);
        }
        for(int s=-1;s<=1;s+=2)
        {
            Ray(cx-1,neck+6,s*8,-4,midnight,3);
            Ray(cx,neck+6,s*8,-4,Honey);
        }
        for(int y=-3;y<=3;y++)
        {
            int r=3-Math.Abs(y);
            Bar(cx-r-1,neck+7+y,2*r+3,1,midnight);
            Bar(cx-r,neck+7+y,2*r+1,1,elder?jade:Honey);
            if(y<=0) Bar(cx-r,neck+7+y,1,1,elder?mint:Cream);
        }
        Bar(cx,neck+6,1,3,elder?mint:Sun);

        int top=neck-(elder?16:13)+(pose==5?1:0);
        if(elder)
        {
            for(int side=-1;side<=1;side+=2)
            {
                int x=cx+side*9;
                Oval(x,top+5,5,5,midnight);
                Oval(x,top+4,4,4,light);
                Oval(x,top+5,3,3,bark);
                Bar(x,top+4,2,1,warm);
                for(int k=0;k<3;k++)
                {
                    Ray(cx+side*(4+k*3),top+7,2*side,-5+k*2,midnight,3);
                    Ray(cx+side*(4+k*3)+1,top+8,side,-5+k*2,warm,2);
                }
            }
        }
        Stamp(cx-11,top,[
            "...0000.........0000...",
            "..0233300.....0033320..",
            ".023111230000032111320.",
            ".031001233444332100130.",
            ".031023344353443320130.",
            "..0023433225223343200..",
            "..0233221112111223320..",
            ".023321100121001123320.",
            ".022100000111000001220.",
            ".012106680232086601210.",
            ".012210002343200012210.",
            "00122223355555332222100",
            ".012333550000055333210.",
            "..0112355001005532110..",
            "...00125530003552100...",
            ".....0157000007510.....",
            "......01701110710......",
            ".......001111100.......",
            ".........00000........."
        ],[midnight,bark,fur,warm,light,tips,0xff8934,0xffefd0,0xffed79]);
        if(elder)
        {
            Bar(cx,top+3,1,4,mint);Bar(cx-1,top+4,3,1,jade);Bar(cx,top+4,1,1,0xe9fff4);
            Bar(cx-4,top+17,1,2,Cream);Bar(cx+4,top+17,1,2,Cream);
        }
        if(swipe)
        {
            Bar(cx-3,top+16,7,3,midnight);
            Bar(cx-2,top+18,5,1,0xd5594b);
            Bar(cx-4,top+16,1,3,0xffefd0);Bar(cx+4,top+16,1,3,0xffefd0);
        }
    }
}
