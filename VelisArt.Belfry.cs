namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // Behind the sealed rooms of the bell cave. There is deliberately no
    // floor texture here. Only the encounter's walkable cells receive slabs.
    internal void Belfry()
    {
        const int deep=0x100d18,rock=0x241d2c,cut=0x352938,lip=0x493643;
        int cx=w/2,cy=h/2;
        Bar(0,0,w,h,deep);
        for(int s=-1;s<=1;s+=2)
        {
            for(int i=0;i<32;i++)
            {
                int x=cx+s*(82+i*7),v=(i*17+i*i*3+(s>0?7:2))%27;
                int y=cy-87+v;
                Bar(x-5,0,13,y,rock);
                Bar(x-2,0,5,y-9,cut);
                for(int j=0;j<7;j++)
                    Bar(x-6+j,y+j*3,13-2*j,3,rock);
                int foot=cy+64+v;
                Bar(x-5,foot,14,h,rock);
                Bar(x-5,foot,5,h,cut);
                Bar(x-5,foot,12,2,lip);
                Bar(x-2,foot+2,12,2,cut);
            }

            // Recesses cut into the rock and two bronze bells above the chasm.
            int bx=cx+s*164;
            Oval(bx,cy-38,39,43,cut);
            Oval(bx,cy-39,34,37,rock);
            Oval(bx,cy-39,30,34,deep);
            Bar(bx-30,cy-39,61,97,deep);
            for(int i=-2;i<=2;i++)
            {
                int at=bx+i*12;
                Bar(at-1,cy-63,3,128,rock);
                Bar(at,cy-61,1,53,cut);
            }
            for(int i=0;i<5;i++)
            {
                int at=bx-16+8*i;
                int v=cy-71+i*i-4*i;
                Box(at-4,v,8,7,lip,deep); Bar(at-3,v+1,6,1,0x76505a);
            }
            for(int sign=-1;sign<=1;sign+=2)
            {
                int x=bx+sign*35;
                Bar(x-8,cy-40,17,173,deep);
                for(int j=0;j<12;j++)
                {
                    int y=cy-38+j*13;
                    Box(x-8,y,17,14,cut,deep);
                    Bar(x-6,y+1,13,1,lip);
                    Bar(x-5,y+2,3,10,rock);
                }
                Box(x-11,cy-45,23,10,lip,deep);
                Bar(x-10,cy-43,21,2,0x845956);
                Box(x-10,cy+21,21,9,lip,deep);
                Box(x-8,cy+28,17,5,cut,deep);
                if(sign==s)
                {
                    for(int i=0;i<10;i++)
                        Box(x+(i%2==0?-2:-1),cy-116+i*7,i%2==0?6:4,9,rock,0x67505a);
                }
            }
            Box(bx-26,cy-51,53,6,0x66383a,deep);
            Bar(bx-25,cy-50,51,1,0x9b5b40);
            for(int i=0;i<4;i++)
                Box(bx-2,cy-48+i*6,5,8,deep,0x8b6150);
            Oval(bx,cy+2,5,6,0x94513a);
            Oval(bx,cy+2,3,4,0xcb7941);
            Oval(bx,cy-18,11,11,deep);
            Oval(bx,cy-17,10,10,0x90503a);
            for(int j=0;j<18;j++)
            {
                int r=10+j*j/43;
                Bar(bx-r-1,cy-18+j,r*2+3,1,deep);
                Bar(bx-r,cy-18+j,2*r+1,1,0x593139);
                Bar(bx-r,cy-18+j,r+3,1,0x985139);
                Bar(bx-r+2,cy-18+j,3,1,0xc8834d);
            }
            Box(bx-18,cy-3,37,6,0xa3593c,deep);
            Bar(bx-16,cy-2,33,1,0xe69449);
            Bar(bx-10,cy-16,21,1,0xd28a54);
            Glow(bx,cy+3,41,0xe96119,.35);
            for(int j=0;j<7;j++)
            {
                int x=bx+(j-3)*7;
                int y=cy+62+j*j-5*j;
                Bar(x-4,y,9,h,rock);
                Bar(x-4,y,8,2,lip);Bar(x-3,y+2,5,18,cut);
                Bar(x-3,y-3,2,4,cut);
            }
            // Small votive lights in the two side niches.
            for(int j=-1;j<=1;j++)
            {
                int x=bx+j*7;
                int y=cy+52+(j+2)%3*3;
                Bar(x-1,y,3,9,0x825342);Bar(x-1,y,2,5,0xb47c50);
                Bar(x-1,y-4,2,4,Sun);Bar(x,y-2,1,2,Cream);
                Glow(x,y-3,14,Sun,.46);
            }
        }
        CavernDepth(cx,cy,Models.BiomeType.ForgottenCatacombs);
    }
}
