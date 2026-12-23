using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    internal static int BridgeButton(bool sky,int i)=>sky?48+i*60:58+i*100;

    internal void BridgePanel(BridgeTrial trial,int active,double progress,int previous)
    {
        const int edge=0x291e34;
        bool sky=trial.Sky;
        int rim=sky?0x9d8cb4:0xd68145;
        Box(0,0,w,h,sky?0x4c4874:0x532c36,edge);
        for(int i=1;i<6;i++)Bar(1,h-i*9,w-2,8,sky?0x514d7a+i*0x040505:0x422534+i*0x050302);
        foreach(int x in new[]{3,w-10})
        {
            Box(x,3,7,h-6,rim,edge);
            for(int y=8;y<h-5;y+=12)Box(x+1,y,5,5,sky?Cream:Honey,edge);
        }
        double bounce=active<0?0:Math.Sin(progress*Math.PI);
        if(sky)
        {
            for(int i=0;i<BridgeTrial.Melody.Length;i++)
            {
                int x=69+i*26;
                Box(x-10,4,21,21,i<trial.Value?0x197e7e:edge,i==trial.Value?Cream:rim);
                HarpStone(x,14,BridgeTrial.Melody[i],6,i==trial.Value);
                if(i<trial.Value){Ray(x-3,23,2,2,Cream);Ray(x-1,25,5,-4,Cream);}
            }
            Box(15,28,w-30,5,Honey,edge);Bar(17,29,w-34,1,Cream);
            for(int i=0;i<3;i++)
            {
                int x=BridgeButton(true,i);
                int swing=i==active?(int)Math.Round(4*bounce*Math.Cos(4*progress*Math.PI)):0;
                for(int d=-1;d<=1;d++)
                {
                    int u=x+d*7;
                    Ray(u,33,swing,18,Cream);Ray(u+swing,51,-swing,17,Cream);
                    Box(u-2,27,5,7,Honey,edge);
                }
                Oval(x+swing,51,14,14,edge);Oval(x+swing,51,13,13,i==active && progress<1?Cream:Honey);
                Oval(x+swing,51,11,11,0x353363);HarpStone(x+swing,51,i,8,i==active && progress<1);
            }
            Box(15,68,w-30,5,Honey,edge);Bar(17,69,w-34,1,Cream);
        }
        else
        {
            int raised=(int)Math.Round(previous+(trial.Value-previous)*progress);
            Box(21,9,174,20,0x281a2c,edge);
            for(int i=0;i<BridgeTrial.Capacity;i++)
            {
                int x=28+i*18;
                bool goal=i+1==BridgeTrial.Target;
                Box(x,11,16,16,i<raised?0xd96128:0x4d384b,goal?0x8cfff0:0xa36147);
                if(i<raised){Bar(x+2,13,12,3,0xffd477);Bar(x+2,22,12,2,0xf38f47);}
                if(goal)for(int j=0;j<5;j++)Bar(x+3+j,4+j,10-2*j,1,0x8cfff0);
            }
            for(int j=0;j<2;j++)
            {
                int x=BridgeButton(false,j),d=j==0?-1:1;
                Box(x-23,60,46,8,0x925141,edge);
                for(int k=-1;k<=1;k++)Box(x+k*16-1,62,3,4,Honey,edge);
                int dx=d*(11-(int)(bounce*(j==active?22:0)));
                Ray(x-2,56,dx,-16,edge,5);Ray(x-1,56,dx,-16,0xd18c63,3);
                Box(x+dx-7,35,15,9,j==0?0xf08b36:0x61bac2,edge);
                Bar(x+dx-5,37,11,1,Cream);
                Oval(x,57,6,6,edge);Oval(x,57,4,4,Honey);
            }
            ChainWheel(108,50,(previous+(trial.Value-previous)*progress)*.52,true);
            for(int i=0;i<4;i++)Bar(94+i*8,70,5,1,Honey);
        }
    }

    internal void SpanMark(bool sky,bool vertical,int phase)
    {
        if(sky)
        {
            Oval(8,8,7,6,0xe9e1d4);
            for(int j=0;j<2;j++)
            {
                int x=4+j*5;
                Ray(x,8,3,-3,0x679bc4,2);Ray(x,8,3,3,0x679bc4,2);
                if(phase==j)Ray(x,8,3,-3,0xf5ffff);
            }
            return;
        }
        Oval(8,8,7,7,0x231828);
        int metal=phase==0?0xffbe66:0xcc7134;
        if(vertical)
        {
            Ray(4,6,4,4,metal,2);Ray(12,6,-4,4,metal,2);
        }
        else
        {
            Ray(6,4,4,4,metal,2);Ray(6,12,4,-4,metal,2);
        }
    }

    private void HarpStone(int x,int y,int note,int r,bool lit)
    {
        int c=note switch {0=>0x46d5df,1=>0xffb543,_=>0xde8ce5};
        if(lit)c=note switch {0=>0xa2ffff,1=>0xffea92,_=>0xffbef8};
        if(note==0)
        {
            for(int i=-r;i<=r;i++)
            {
                int n=r-Math.Abs(i);
                Bar(x-n,y+i,n*2+1,1,c);
            }
        }
        else if(note==1)Oval(x,y,r-1,r-1,c);
        else
        {
            Bar(x-r+1,y-1,2*r-1,3,c);Bar(x-1,y-r+1,3,2*r-1,c);
            Ray(x-r/2,y-r/2,r,r,c);Ray(x+r/2,y-r/2,-r,r,c);
        }
        Bar(x-1,y-r/2,2,2,0xfffaea);
    }

    private void ChainWheel(int x,int y,double angle,bool hot)
    {
        for(int i=0;i<8;i++)
        {
            double t=angle+i*Math.PI/4;
            int u=(int)Math.Round(11*Math.Cos(t)),v=(int)Math.Round(11*Math.Sin(t));
            Box(x+u-2,y+v-2,5,5,0xa35d48,0x261728);
        }
        Oval(x,y,11,11,0x231828);Oval(x,y,10,10,0xa85a3b);Oval(x,y,8,8,0x432940);
        for(int i=0;i<6;i++)
        {
            double t=angle+i*Math.PI/3;
            Ray(x-1,y-1,(int)(9*Math.Cos(t)),(int)(9*Math.Sin(t)),0xc57750,2);
        }
        Oval(x,y,4,4,0x271a2a);Oval(x,y,3,3,hot?0xffbb52:0xa17061);
        Bar(x-1,y-2,2,2,hot?Cream:0xe9a666);
    }

    internal void SpanPost(bool sky,bool extended,int phase)
    {
        int edge=sky?0x3e3962:0x211727,baseTone=sky?0x838fb6:0x543248;
        Oval(20,36,19,4,edge);
        Box(3,31,35,7,baseTone,edge);
        Box(6,28,29,6,sky?0xdfd5c6:0xae5e3d,edge);
        if(sky)
        {
            for(int i=0;i<3;i++)
            {
                int x=13+7*i;
                Bar(x,10-i*2,1,19+i*2,extended?0xfeffcf:0x71547c);
                HarpStone(x,18+(1-i)*3+(phase==i?1:0),i,3,extended);
            }
            Ray(6,7,4,19,edge,5);Ray(7,8,4,19,0xfaaa4a,3);
            Ray(31,4,-4,23,edge,5);Ray(32,5,-4,23,Honey,3);
            Ray(6,7,11,3,edge,5);Ray(17,10,14,-6,edge,5);
            Ray(6,8,11,3,Honey,3);Ray(17,11,14,-6,Honey,3);
            Ray(5,7,11,3,Cream,1);Ray(16,10,15,-6,Cream,1);
            for(int j=0;j<2;j++)
            {
                int x=j==0?6:34,y=j==0?8:5;
                Oval(x,y,4,4,edge);Oval(x,y,3,3,Honey);HarpStone(x,y,0,2,true);
            }
            Bar(8,29,25,1,Cream);
        }
        else
        {
            foreach(int x in new[]{6,30})
            {
                Box(x,6,5,24,baseTone,edge);
                Box(x-2,4,9,5,0x9b563e,edge);
                for(int y=10;y<=27;y+=4)Box(x+1,y,3,4,extended?Honey:0x7d6670,edge);
            }
            Box(7,6,27,6,0xc47649,edge);
            ChainWheel(20,18,0,extended);
            Ray(20,18,extended?10:-10,-9,edge,3);
            Box(extended?29:9,6,5,7,Sun,edge);
        }
        Bar(11,33,19,3,edge);
        for(int i=0;i<4;i++)Bar(12+i*5,34,2,1,extended || phase==i?sky?0xaffffe:Honey:baseTone);
    }
}
