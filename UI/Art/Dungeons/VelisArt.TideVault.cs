namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // At low tide the nave is exposed. Windows below the old water line,
    // shell-stone ribs and a tide gauge connect these rooms to the port above.
    private const int AbyssBlue=0x101d32,Reef=0x17324a,Marine=0x235365,Patina=0x348b8b,
        Phosphor=0x90f4d9,Coralite=0xe2865a;

    internal void TideNave(int depth)
    {
        int cx=w/2, level=150+depth*7;
        Bar(0,0,w,h,AbyssBlue);
        foreach(int sign in new[]{-1,1})
        {
            for(int i=1;i<=3;i++)
            {
                int x=cx+sign*(76+i*60),top=52+i*7;
                // The bright portions of the windows stay behind the outer buttresses.
                Oval(x,top,27,29,Reef);Bar(x-27,top,55,level-top,Reef);
                Oval(x,top,23,24,Marine);Bar(x-23,top,47,level-top,Marine);
                Oval(x,top+3,19,21,0x327884);Bar(x-19,top+3,39,level-top-3,0x235c71);
                for(int y=top+3;y<level;y+=4)
                {
                    int drift=(y-top)/4;
                    Bar(x-18+drift%9,y,6,4,0x2c727e);
                    Bar(x+1+drift%6,y,3,4,0x2a6878);
                }
                for(int j=-1;j<=1;j++)
                {
                    Bar(x+j*12-1,top+2,3,level-top-2,Reef);
                    Ray(x,top-12,j*12,14,Reef,3);
                }
                Halo(x,top,10,Reef);Bar(x-21,top+15,43,3,Reef);
                for(int j=0;j<4;j++)
                {
                    int a=x-22+j*11;
                    Bar(a,top+54+(a%6),8,2,0x488b92);
                    Bar(a+3,top+59+(a%6),9,1,Patina);
                }
                for(int j=0;j<6;j++)
                {
                    int a=x-25+j*9;
                    Bar(a,0,8,7+(a*7)%29,Reef);
                    Bar(a+3,0,3,17+(a*7)%34,Reef);
                }
            }
        }
        Bar(0,level-4,w,4,Marine);
        Bar(0,level,w,h-level,Reef);
        for(int i=0;i<190;i++)
        {
            int x=(37*i+17*i*i)%w,y=level+(17*i+5*(i%9))%(h-level);
            Bar(x,y,5+i%14,i%3==0?2:1,i%10==0?Patina:Marine);
        }
        foreach(int sign in new[]{-1,1})
        {
            int x=cx+sign*166;
            Oval(x,level+36,36,7,AbyssBlue);
            for(int j=0;j<10;j++)
            {
                int y=level+21-j*17;
                Box(x-15,y,31,18,Reef,AbyssBlue);
                Bar(x-14,y+1,28,2,Marine);
                Bar(x-sign*13,y+1,2,15,Patina);
                Bar(x-sign*8,y+1,2,15,Marine);
                Bar(x+sign*10,y+3,3,12,AbyssBlue);
            }
            foreach(int y in new[]{level+23,level+29,45,50})
            {
                Box(x-20,y,41,7,Marine,AbyssBlue);
                Bar(x-16,y+1,33,1,Patina);
                Bar(x-6,y+1,13,2,Oak);
            }
            // Brass compass, with an increasingly open pupil on each level.
            Oval(x,86,21,21,AbyssBlue);
            Halo(x,86,19,Oak);Halo(x,86,16,Marine);
            for(int i=0;i<4;i++)
            {
                int dx=i%2==0?1:-1,dy=i<2?1:-1;
                Ray(x,86+dy*15,dx*7,-dy*15,Patina,2);
                Ray(x,86+dy*5,dx*15,-dy*5,Patina,2);
            }
            Oval(x,86,4+depth,7,Patina);
            Oval(x,86,depth,5,Phosphor);
            Bar(x,82,1,8,AbyssBlue);
            for(int i=0;i<7;i++)
            {
                int y=116+i*6;
                Bar(x-4,y,i%3==0?10:5,2,i%3==0?Coralite:Oak);
            }
            Bar(x-21,level+38,23,2,Patina);Bar(x+9,level+37,16,1,Phosphor);
            // Branching coral at the base, clear of the board.
            for(int i=0;i<4;i++)
            {
                int a=x+sign*(22+12*i),b=level+39+i*8;
                int color=i==0?Coralite:0x9d5153;
                Ray(a,b,0,-15,color,3);
                Ray(a,b-8,6,-5,color,3);Ray(a+6,b-13,0,-4,color,3);
                Ray(a,b-3,-6,-5,color,3);Ray(a-6,b-8,0,-5,color,3);
                Oval(a,b,8,3,Reef);
            }
        }
        for(int i=0;i<25;i++)
        {
            int x=i*24,y=h-(i*11)%24-12;
            Oval(x,y,19,9,Marine);Bar(x-17,y,35,h-y,Reef);Oval(x,y+5,16,5,Reef);
        }
    }

    internal void TideMasonry(int kind,bool wall,bool column)
    {
        if(wall)
        {
            Bar(0,0,w,h,AbyssBlue);
            for(int j=0;j<3;j++)
            for(int i=-1;i<2;i++)
            {
                int u=i*12+(j%2)*5,v=j*6+2;
                Bar(u,v,11,5,Reef);Bar(u,v,10,2,Marine);
                if((kind+j+i)%4==0)Bar(u+3,v,5,1,Patina);
            }
            Bar(0,0,w-1,3,Patina);Bar(0,0,w-1,1,0x89b89e);
            if(column)
            {
                Box(3,3,14,15,Marine,AbyssBlue);
                Bar(4,4,2,13,Patina);Bar(13,4,3,13,Reef);
                Box(1,0,18,5,Patina,AbyssBlue);Bar(3,1,14,1,0x9ad1bc);
                Box(1,15,18,5,Marine,AbyssBlue);Bar(3,16,13,1,Oak);
                Oval(9,9,3,4,Reef);Bar(8,7,3,5,Phosphor);
            }
            return;
        }
        Bar(0,0,w,h,Reef);
        Bar(0,0,w-1,h-1,0x436575);
        Bar(1,0,w-2,1,0x6d9298);Bar(0,1,1,h-3,0x699393);
        Bar(1,h-2,w-2,1,Marine);Bar(w-2,1,1,h-3,Marine);
        if(kind is 1 or 7)
        {
            for(int j=0;j<3;j++)
            {
                int middle=w/2-1,span=w/4,y=h/2-4+j*3;
                Ray(middle-span,y,span,2,0x799994);
                Ray(middle,y+2,span+1,-2,0x799994);
            }
        }
        if(kind%3==0)
        {
            int start=Math.Min(kind+4,w-7);
            Bar(start,h-5,5,1,0x5c8791);Bar(start-3,h-6,3,1,0x72a2a3);
            Bar(2,2,3,3,Marine);Bar(3,2,4,1,0x618b8e);
        }
    }

    internal void TideBubbles(int phase)
    {
        for(int i=0;i<4;i++)
        {
            int v=(phase*3+i*13)%48,x=6+(i*3+phase/2)%9;
            Halo(x,48-v,1+i%2,Patina);Bar(x-1,47-v,1,1,Phosphor);
        }
        Bar(0,52,10,1,Patina);Bar(5+phase%3,51,6,1,Phosphor);
    }
}
