namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // Five storeys of six windows each. Every lit window is a cleared floor.
    // The full base occupies three cells. Walkers can pass behind the shaft.
    internal void Watchfire(int lit,int phase)
    {
        const int edge=0x332637,rock=0x796175,shade=0x534559,cap=0xc59378,top=0xffd789;
        void Turret(int x,int y,int width,int height)
        {
            Box(x-width/2,y,width,height,rock,edge);
            Bar(x-width/2+1,y+1,3,height-2,cap);
            Bar(x+width/2-5,y+1,5,height-2,shade);
            for(int j=5;j<height-2;j+=5)
            {
                Bar(x-width/2+1,y+j,width-2,1,shade);
                for(int i=1+j%2*4;i<width-2;i+=8)Bar(x-width/2+i,y+j-4,1,4,shade);
            }
            Box(x-width/2-2,y-2,width+4,6,shade,edge);
            Bar(x-width/2-1,y-1,width+2,1,top);
            Bar(x-width/2,y,width,2,cap);
        }
        void RoofAt(int x,int y,int r)
        {
            for(int i=0;i<r;i++)
            {
                int s=i+1,v=y-r+i;
                Bar(x-s,v,s*2+1,1,edge);Bar(x-s+2,v,s*2-3,1,i%4==0?0x83373f:Roof);
                Bar(x+2,v,s-3,1,0x793047);Bar(x-s+3,v,3,1,Sun);
            }
            Box(x-2,y-r-3,5,6,Honey,edge);Bar(x-1,y-r-3,1,3,top);
        }
        foreach(int sign in new[]{-1,1})
        {
            int x=33+sign*23;
            Turret(x,55,13,31);RoofAt(x,53,9);
            Box(x-2,62,5,10,shade,edge);Bar(x-1,63,3,6,lit>=10?top:0x39314f);
            Box(x-7,79,15,7,cap,edge);Bar(x-5,80,11,1,top);
            Box(x-4,72,9,10,0x276d6e,edge);Bar(x-1,73,3,7,Honey);
        }
        Turret(33,24,37,61);
        RoofAt(33,23,19);
        for(int i=0;i<5;i++)
        {
            int y=66-i*9;
            for(int j=0;j<6;j++)
            {
                int x=18+j*5;
                bool active=lit>=i*6+j+1;
                Box(x,y,4,7,active?Sun:0x3c354c,edge);
                if(active)Bar(x+1,y+2,2,phase==j%4?4:3,top);
            }
            if(i%2==1){Bar(13,y+7,41,2,edge);Bar(14,y+7,39,1,cap);}
        }
        Turret(33,75,47,19);
        for(int i=0;i<5;i++)Box(10+10*i,70,7,7,cap,edge);
        Oval(33,84,12,12,edge);Oval(33,84,11,11,cap);Oval(33,85,9,10,shade);
        Oval(33,86,7,9,edge);Bar(26,86,15,9,edge);
        Box(30,70,7,8,Honey,edge);Bar(32,71,3,5,lit==30?0x6fffdb:top);
        for(int i=0;i<4;i++)
        {
            Box(26-i*2,90+i*3,15+i*4,4,rock,edge);Bar(27-i*2,91+i*3,13+i*4,1,i>0?cap:shade);
        }
        foreach(int x in new[]{16,50})
        {
            Box(x-3,82,7,7,shade,edge);Oval(x,82,4,3,Roof);
            Ray(x,83,1-(phase+x)%3,-4-phase,Sun,3);Bar(x-1,81,3,3,Honey);Bar(x,81,1,3,top);
        }
    }
}
