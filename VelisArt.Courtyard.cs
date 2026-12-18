namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    private void Courtyard(int ox,int mid)
    {
        Bar(0,0,w,h,0x779598);
        // Beyond the practice yard: a valley seen through the boughs.
        for(int j=0;j<3;j++)
        for(int i=-16;i<=16;i++)
        {
            int x=ox+i*35+(j%2)*16,y=mid-77+j*20+(int)Math.Round(11*Math.Sin(i*2.7+j));
            int paint=j switch {0=>0x588184,1=>0x446968,_=>0x315556};
            Oval(x,y,42,29,paint);Bar(x-37,y,75,60,paint);
        }
        Bar(0,mid-26,w,230,0x315556);
        for(int i=-12;i<=12;i++)
        {
            int x=ox+i*39,y=mid-54+(int)(6*Math.Cos(i*2.9));
            for(int n=0;n<3;n++) Bar(x-21,y+12*n,44,5,0x533f40);
            Box(x,y-7,7,38,0x634737);Bar(x+1,y-6,5,2,Ochre);
            Box(x-1,y-11,9,7,Wood);Bar(x,y-10,7,2,Honey);
            int k=mid+85+(int)(5*Math.Sin(i*3.4));
            Box(x-21,k,44,5,Wood);Box(x-21,k+9,44,5,Wood);
            Box(x,k-4,9,28,Wood);Box(x-1,k-6,11,7,Ochre);
            for(int a=0;a<3;a++)
            {
                Oval(x-14+a*12,k+29-a%2*5,12,17,0x254741);
                Oval(x-15+a*12,k+23-a%2*5,10,9,0x46654a);
                Branch(x-12+a*12,k+17-a%2*5,0x92a949,0x547841);
            }
        }
        for(int s=-1;s<=1;s+=2)
        {
            for(int i=0;i<4;i++)
            {
                int x=ox+s*(169+i*30),y=mid-12+22*i;
                Box(x-8,y-121,17,160,0x463436);
                Bar(x-5,y-109,8,133,0x744437);
                Ray(x,y-42,30*s,-29,0x42353b,6);
                for(int j=0;j<9;j++)
                {
                    int cx=x+(int)(Math.Sin(j*3.7)*31),cy=y-79+j%3*13;
                    Oval(cx,cy,20,19,0x203e43);Oval(cx,cy-5,19,16,0x316052);
                    Oval(cx-1,cy-9,16,11,0x49794b);Branch(cx-3,cy-12,0x99b753,0x5d9347);
                }
                Ivy(x+3,y-64,28);
            }
            int target=ox+s*166;
            Ray(target,mid+14,-11,32,Ink,5);Ray(target,mid+14,11,32,Ink,5);
            Box(target-2,mid+17,6,29,Oak);
            Oval(target,mid+11,16,18,Ink);
            foreach(int r in new[]{14,11,8,5,2}) Oval(target,mid+11,r,r+1,r%2==0?Ochre:0xf2c080);
            Oval(target,mid+11,4,5,Brick);
            for(int i=0;i<4;i++)
            {
                int x=target-12+i*9;
                Branch(x,mid+47-i%2*4,Lime,Deep);
                if(i%2==0) Flower(x,mid+44,Sun);
            }
        }
        Glow(ox,mid-119,95,0xffdb9b,.48);
    }
}
