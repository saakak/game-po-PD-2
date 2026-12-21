namespace LabyrinthOfAncients;

internal enum NightDetail { None, Crown, Citizen, Home, Smith, Gable, Shop, Exchange, Port, Spire, Academy, Observatory }

internal sealed partial class VelisArt
{
    // Accent only the cached night copy. The door, canopy and porch remain
    // anchored to the same day sprite, including the occlusion masks.
    private VelisArt(int width,int height,int[] buffer)
    {
        w=width;h=height;pixels=buffer;
    }

    internal static void PaintNight(int[] data,int width,int height,NightDetail kind)
    {
        var art=new VelisArt(width,height,data);
        art.MoonEdges(kind==NightDetail.Crown);
        art.NightFront(kind);
    }

    private void MoonEdges(bool leaves)
    {
        // Blue rim on the upward, west-facing contours only. Leave the
        // underside of eaves and branches in their normal shadow.
        int max=leaves?h*2/3:h/2;
        for(int x=1;x<w-1;x++)
        {
            for(int y=1;y<max;y++)
            {
                int i=y*w+x;
                if(pixels[i]==0 || pixels[i-w]!=0 || pixels[i+w]==0)continue;
                if(pixels[i-w-1]==0 && x<w*3/4)
                {
                    Bar(x,y+1,1,1,leaves?0x5da59d:0x9389ac);
                    if(x<w/2 && pixels[i+w*2]!=0 && (x+y)%7<4)
                        Bar(x,y+2,1,1,leaves?0x367677:0x65577c);
                }
                break;
            }
        }
    }

    private void NightPane(int x,int y,bool curtain,bool cat=false)
    {
        const int frame=0x42263a;
        Box(x,y,21,21,0x844445,0x231e36);
        for(int j=0;j<2;j++)
        for(int k=0;k<2;k++)
        {
            int u=x+3+k*8,v=y+3+j*8;
            Bar(u,v,7,7,j==0?0xffbd63:0xffe399);
            Bar(u,v,7,2,j==0?0xdf7047:0xffb550);
            Bar(u+1,v+2,1,4,0xffefb5);
        }
        if(curtain)
        {
            for(int j=0;j<15;j++)
            {
                int n=2+Math.Abs(j-9)/3;
                Bar(x+3,y+3+j,n,1,0x99374a);Bar(x+18-n,y+3+j,n,1,0x99374a);
                Bar(x+2+n,y+3+j,1,1,0xe27551);Bar(x+18-n,y+3+j,1,1,0xe27551);
            }
            Bar(x+3,y+11,3,1,0xffcc66);Bar(x+15,y+11,3,1,0xffcc66);
        }
        Bar(x+10,y+2,1,17,frame);Bar(x+2,y+10,17,1,frame);
        Bar(x,y+19,21,1,0xe59357);
        if(cat)
        {
            Oval(x+12,y+17,4,2,frame);Oval(x+13,y+13,3,3,frame);
            Bar(x+10,y+9,1,4,frame);Bar(x+11,y+10,1,3,frame);
            Bar(x+16,y+9,1,4,frame);Bar(x+15,y+10,1,3,frame);
            Bar(x+5,y+18,7,2,frame);Bar(x+4,y+15,2,4,frame);
            Bar(x+4,y+14,3,1,frame);Bar(x+9,y+13,1,1,0xffc674);
        }
    }

    private void NightFront(NightDetail kind)
    {
        const int gold=0xffd686,blue=0x8ce5f0,violet=0x726290,shadow=0x232038;
        switch(kind)
        {
            case NightDetail.Home:
                Bar(17,19,40,1,violet);Bar(75,19,34,1,violet);
                Ray(32,47,30,-30,0x9b85a8);
                Ray(66,17,10,10,0x936980);
                NightPane(20,62,true);NightPane(87,62,false,true);
                Bar(54,88,21,1,gold);Bar(57,90,16,1,0xffcf83);Bar(60,94,12,1,0xcf8267);
                Bar(41,63,4,5,0xffd57a);Bar(42,64,2,4,0xffefb8);
                break;
            case NightDetail.Smith:
                Bar(17,21,92,1,violet);
                for(int i=0;i<5;i++)
                {
                    int y=55+i*6;
                    Bar(86-i*2,y,2,4,0xb86140);Bar(95+i*2,y,2,4,0x95413b);
                }
                Bar(80,82,23,1,0xffb553);Bar(84,84,16,1,0xe75e35);
                Bar(92,88,7,1,0xf29747);
                Bar(63,55,1,9,shadow);Box(59,63,9,11,0xd36534,shadow);
                Bar(61,65,5,6,gold);Bar(62,66,2,4,0xffedb5);
                break;
            case NightDetail.Gable:
            case NightDetail.Shop:
                Bar(14,10,52,1,0x8688ac);
                if(kind==NightDetail.Gable)NightPane(10,55,false);
                NightPane(49,55,true);
                Bar(34,81,12,1,0xf3a659);
                break;
            case NightDetail.Exchange:
                for(int i=0;i<8;i++)
                {
                    int x=9+i*8;
                    Bar(x+1,37,4,7,i%3==0?0x90d2da:0x577997);
                    Bar(x+1,42,4,1,0x343055);
                }
                foreach(int x in new[]{9,57})
                {
                    for(int i=0;i<4;i++)
                    {
                        Bar(x+i*4,68,3,4,i%2==0?gold:0xe98e51);
                        Bar(x+i*4,76,3,3,i%2==1?gold:0xffaa4d);
                    }
                }
                break;
            case NightDetail.Port:
                foreach(int x in new[]{16,64})
                {
                    Oval(x,58,6,6,0xb85e3b);Oval(x,58,5,5,gold);
                    Bar(x,53,1,11,shadow);Bar(x-5,58,11,1,shadow);Bar(x-3,60,2,1,0xfff1c0);
                }
                Bar(3,40,74,1,0x6381a1);
                break;
            case NightDetail.Spire:
                for(int i=0;i<4;i++)
                {
                    Bar(24+i*10,45,3,10,i%2==1?0x5ac1cb:blue);
                    Bar(24+i*10,49,3,1,0x303255);
                }
                foreach(int x in new[]{11,68})Bar(x,78,2,10,blue);
                break;
            case NightDetail.Academy:
                foreach(int x in new[]{8,55})
                    for(int i=0;i<3;i++)Bar(x+4,36+i*10,10,3,i==1?0x66c6e5:blue);
                break;
            case NightDetail.Observatory:
                foreach(int x in new[]{19,55})
                {
                    Bar(x,19,3,17,blue);Bar(x+4,19,3,17,0x6ab8e2);
                    Bar(x,26,7,1,shadow);
                }
                NightPane(10,55,true);NightPane(49,55,false);
                break;
        }
    }

    internal void NightClock()
    {
        for(int x=0;x<w;x++)
        for(int y=0;y<h;y++)
            if((x-7)*(x-7)+(y-7)*(y-7)<=36 && (x-10)*(x-10)+(y-4)*(y-4)>26)
                Bar(x,y,1,1,y<10?0xffefb4:0xffba57);
        Bar(11,1,1,5,0xb2e6ff);Bar(9,3,5,1,0xb2e6ff);Bar(8,7,1,1,0xfffcde);
    }

    internal void MoonPath(int phase)
    {
        // The narrowest part of the west channel is 53 art pixels wide.
        // Leave the banks clear even at the crest of a ripple.
        for(int i=0;i<19;i++)
        {
            int y=i*3;
            int shift=(int)Math.Round(2*Math.Sin(phase*Math.PI/3+i*1.7));
            int x=16+shift+(i%3-1)*3;
            int span=4+(i*5+phase)%7;
            Bar(x-span,y,span*2,1,0x43bfb2);
            if(i%3==1)Bar(x-2,y+2,6,1,0x64d3b8);
        }
        for(int i=-9;i<=9;i++)
        {
            int radius=(int)Math.Sqrt(81-i*i);
            int glare=(int)Math.Round(Math.Sin(phase*Math.PI/3+i*.65)*2);
            int end=16+radius;
            if(i<=5 && i>=-9)end=Math.Min(end,20-(int)Math.Sqrt(Math.Max(0,64-(i+3)*(i+3))));
            if((phase+i+12)%6!=1)Bar(16-radius+glare,18+i,end-16+radius,1,0xb5eed0);
        }
    }
}
