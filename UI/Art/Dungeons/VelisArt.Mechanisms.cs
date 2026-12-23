using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    internal static int DialX(bool sky,int slot)=>sky?48+slot*60:36+slot*48;

    internal void Mechanism(GateTrial gate,int moving,double progress,int hint)
    {
        bool sky=gate.IsSky;
        int line=sky?0x232949:0x201c2b;
        int edge=sky?0x6979ac:0x683733;
        int face=sky?0xa9d2d7:0xaf6339;
        int back=sky?0x343b75:0x3a2834;
        Box(0,0,w,h,back,line);
        if(sky)
        {
            // Light through a rose window, framed by the stone tracery.
            for(int i=1;i<h;i++)
            {
                int span=i*3/4;
                for(int x=20;x<w;x+=60)
                    Bar(x+span,i,14,1,0x414d8c);
                if(i%11==0)Bar(1+i*31%212,i,2,1,0x9bc8de);
            }
            for(int i=18;i<w;i+=60)
            {
                for(int j=0;j<20;j++)
                {
                    Bar(i+j,j*2,2,2,edge);Bar(i-j,j*2,2,2,edge);
                    Bar(i+j,h-j*2,2,2,edge);Bar(i-j,h-j*2,2,2,edge);
                }
                Box(i-3,0,7,h,edge,line);Bar(i-2,0,2,h,face);
                Box(i-5,21,11,5,SkyGold,line);Box(i-6,64,13,7,SkyStone,line);
            }
            Bar(1,14,w-2,3,SkyGold);
        }
        else
        {
            for(int y=0;y<h;y+=10)
                for(int x=-((y/10)%2)*11;x<w;x+=22)
                {
                    Bar(x,y,21,9,0x472b32);Bar(x+1,y,18,1,edge);
                }
            foreach(int y in new[]{18,49})
            {
                Box(0,y-4,w,10,edge,line);Bar(0,y-3,w,2,face);
                Bar(0,y-1,w,1,0xe89b56);
                for(int j=9;j<w;j+=48){Box(j,y-6,7,14,edge,line);Bar(j+1,y-4,2,9,face);}
            }
        }
        foreach(int y in new[]{0,h-4})
        {
            Box(-1,y,w+2,5,edge,line);Bar(1,y+1,w-2,1,face);
            for(int i=9;i<w;i+=17)Bar(i,y+2,2,1,Cream);
        }
        for(int i=0;i<gate.Count;i++)
        {
            int x=DialX(sky,i),y=50;
            double swing=i==moving?1-progress:0;
            bool matched=gate.Matched(i);
            int glow=i==hint?0xffdc62:matched?0x73e8c1:sky?0x909ddb:0xfd7a33;
            Box(x-5,17,11,29,edge,line);Bar(x-3,18,7,25,face);
            Bar(x-1,18,3,22,glow);
            if(sky)
            {
                Oval(x,16,14,14,line);
                SkySeal(x,16,GateTrial.Frieze[i]);
            }
            else
            {
                Box(x-9,6,19,23,edge,line);Box(x-7,8,15,19,line);
                Bar(x-5,22,11,3,glow);
                if(!matched)
                {
                    for(int j=0;j<12;j++)
                    {
                        int r=1+(11-j)*4/11;
                        int dx=(int)Math.Round(j*.2*Math.Sin(i+j*.3+progress*6));
                        Bar(x+dx-r,21-j,r*2+1,1,j<3?Cream:j<8?Sun:0xc43e28);
                        if(j<5)Bar(x+dx-1,21-j,3,1,Cream);
                    }
                    Glow(x,17,17,Sun,.46);
                }
                else for(int j=0;j<3;j++)
                {
                    int py=21-(j*5+i*3)%11;
                    Bar(x-5+j*4,py,2,2,0x75b1ba);
                }
            }
            Oval(x,y+1,20,20,line);
            Oval(x,y,19,19,i==hint?Honey:edge);
            Oval(x,y,17,17,line);
            Oval(x,y,15,15,sky?SkyInk:0x392737);
            for(int j=0;j<8;j++)
            {
                double a=(j+swing*2)*Math.PI/4;
                int u=(int)Math.Round(14*Math.Cos(a));
                int v=(int)Math.Round(14*Math.Sin(a));
                if(!sky && j%2==0)Ray(x-1,y-1,u,v,face,3);
                Bar(x+u-1,y+v-1,3,3,glow);
            }
            if(sky)
            {
                int jump=(int)Math.Round(4*Math.Sin(swing*Math.PI));
                SkySeal(x,y-jump,swing>.5?(gate.Glyph(i)+2)%3:gate.Glyph(i));
            }
            else
            {
                Oval(x,y,6,6,line);Oval(x,y,5,5,face);
                Box(x-3,y-3,7,7,glow,line);Bar(x-2,y-2,3,1,Cream);
            }
            if(i==hint)
            {
                for(int j=0;j<6;j++)
                {
                    Bar(x-25+j,y-5+j,1,11-2*j,Cream);
                    Bar(x+25-j,y-5+j,1,11-2*j,Cream);
                }
                Glow(x,y,23,Honey,.21);
            }
            else if(matched)Glow(x,y,19,glow,.19);
        }
    }
}
