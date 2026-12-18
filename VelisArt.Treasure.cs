namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // All icons use a 24 x 24 canvas, just like fresh materials.
    private void Trophy(int index)
    {
        var (baseColor,mid,glint,gem)= (index/6) switch
        {
            0=>(0x844333,0xd58444,0xffd883,0xb63b36),
            1=>(0x205d84,0x45b2bb,0xb8fcf0,0x8c60b3),
            2=>(0x683040,0xcc4742,0xff9951,0xffdd66),
            3=>(0x513a73,0x9069bd,0xdecfff,0x5de6cd),
            _=>(0x9d5524,0xf5b437,0xfff2ae,0xde4261)
        };
        switch(index%6)
        {
            case 0:
                Ray(5,19,11,-11,Ink,5);Ray(5,19,11,-11,mid,3);Ray(4,18,11,-11,glint);
                Oval(16,7,6,6,Ink);Oval(16,7,5,5,mid);Oval(16,7,3,3,baseColor);
                Oval(16,7,2,2,gem);Bar(12,4,3,1,Cream);Bar(15,6,1,1,Cream);
                Ray(7,18,2,2,Ink,4);Ray(7,18,2,2,mid,2);Ray(11,14,2,2,Ink,4);Ray(11,14,2,2,mid,2);
                break;
            case 1:
                Oval(12,14,8,8,Ink);Oval(12,14,7,7,mid);Oval(12,14,5,5,baseColor);Oval(12,14,4,4,Ink);
                Bar(6,11,1,5,glint);Bar(15,18,2,1,Cream);
                Box(7,5,11,5,glint);Oval(12,6,5,5,Ink);Oval(12,6,4,4,mid);
                Oval(12,6,3,3,gem);Bar(10,4,2,2,Cream);Bar(12,6,1,1,glint);
                break;
            case 2:
                Box(5,3,14,18,mid);Box(4,5,14,14,glint);
                foreach(int y in new[]{3,17}){Box(2,y,18,5,baseColor);Bar(4,y+1,14,1,glint);}
                for(int j=0;j<3;j++)Bar(6,9+j*2,9-2*j,1,baseColor);
                Ray(15,14,1,7,gem,3);Ray(17,14,3,6,gem,3);
                Oval(16,14,4,4,Ink);Oval(16,14,3,3,gem);Bar(15,12,2,1,Cream);Bar(15,14,2,2,mid);
                break;
            case 3:
                for(int i=1;i<=16;i++)
                {
                    int r=Math.Min(Math.Min(i,17-i),i%4==0?4:6);
                    int x=20-i;
                    Bar(x-r,i+1,2*r+1,1,Ink);Bar(x-r+1,i+1,r,1,mid);Bar(x+1,i+1,r-1,1,baseColor);
                    if(i%4==1)Bar(x-r+1,i+1,r,1,glint);
                }
                Ray(3,21,15,-16,glint,2);Ray(2,20,10,-10,Cream);Bar(10,13,3,1,gem);break;
            case 4:
                Ray(6,3,0,19,Ink,3);Bar(6,3,1,19,Honey);Box(4,1,5,5,mid);
                Box(7,5,15,12,mid);Bar(8,6,13,1,glint);Bar(9,8,3,8,baseColor);Bar(16,9,4,7,baseColor);
                for(int i=0;i<5;i++)Bar(18+i,10-i/2,1,2+i,Ink);
                Oval(14,11,3,3,Ink);Oval(14,11,2,2,gem);Bar(13,10,1,1,Cream);break;
            default:
                for(int i=0;i<3;i++)
                {
                    int x=4+8*i,y=i==1?4:7;
                    Ray(x,y,12-x,11,Ink,6);Ray(x,y,12-x,11,mid,4);
                    Oval(x,y,3,3,Ink);Oval(x,y,2,2,gem);Bar(x-1,y-1,1,1,Cream);
                }
                Box(4,12,17,8,mid);Bar(5,13,15,1,glint);Bar(5,17,15,2,baseColor);
                Bar(6,15,2,2,gem);Bar(17,15,2,2,gem);Oval(12,15,4,4,Ink);Oval(12,15,3,3,gem);Bar(11,13,2,2,Cream);
                break;
        }
    }
}
