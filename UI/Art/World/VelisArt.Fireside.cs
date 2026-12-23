namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    internal void CabinWindow(bool night)
    {
        Box(0,0,49,42,0xd78b56);Bar(1,6,47,24,0xf6c783);
        for(int x=0;x<48;x+=8)Box(x,32,9,10,Wood);
        Box(0,0,49,7,Wood);Bar(1,1,47,2,Honey);
        Box(0,3,6,39,Wood);Bar(1,6,1,32,Oak);
        Box(10,7,34,25,Oak);Box(12,9,30,21,night?0x192859:0x84d8e8);
        if(night)
        {
            Oval(33,14,4,4,0xffedb5);Oval(35,12,3,4,0x192859);
            foreach(var (x,y) in new[]{(16,12),(21,16),(22,11),(36,20),(29,17)})Bar(x,y,1,1,0xd6e5ff);
        }
        else
        {
            Bar(16,12,9,2,0xe7fbff);Bar(18,11,4,2,0xe7fbff);Bar(31,17,7,2,0xe7fbff);
        }
        for(int i=0;i<6;i++)Oval(15+i*4,25+i%3,4,3,night?0x214461:Leaf);
        Box(25,9,3,21,Honey);Box(12,18,30,3,Wood);Box(9,29,36,4,Oak);
        for(int side=0;side<2;side++)
        {
            int x=9+30*side;
            for(int y=0;y<20;y++)
            {
                int n=2+Math.Abs(12-y)/2;
                Bar(x+(side>0?6-n:0),9+y,n,1,Brick);
                Bar(x+(side>0?7-n:0),9+y,n-1,1,Roof);
            }
            Box(x-1,19,7,3,Honey);
        }
        Box(7,6,40,4,Wood);Bar(8,7,38,1,Honey);
    }
    internal void FamilyShelf()
    {
        Box(0,2,42,39,Wood);
        for(int j=0;j<3;j++)
        {
            int y=j*11+5;
            Box(3,y,36,11,0x592f2f);
            int[] book=[0x4ea998,0xb44443,0xe7b259,0x566595,0xbb6d4d,Cream];
            for(int i=0;i<8;i++)
            {
                int tall=4+(i*3+j)%5;
                int x=5+i*4;
                Bar(x,y+9-tall,3,tall,book[(i+2*j)%6]);Bar(x,y+7,2,1,Cream);
            }
            Bar(2,y+10,38,1,Honey);
        }
        Box(0,0,42,5,Oak);Bar(2,1,38,1,Honey);
        Box(0,36,42,4,Wood);Bar(2,37,38,1,Oak);
        Box(25,26,10,10,Oak);Box(26,27,8,7,0xb66140);Bar(29,29,2,2,Cream);
    }
    internal void RoomFern()
    {
        Oval(12,25,10,3,Wood);Box(6,15,14,11,Brick);Box(4,15,18,5,Oak);
        Bar(7,20,3,5,Sun);Bar(5,16,16,1,Honey);
        foreach(var (x,y) in new[]{(6,5),(18,4),(12,2),(4,11),(20,11),(10,9),(15,12)})
        {
            Ray(12,14,x-12,y-14,Deep,2);Oval(x,y,4,3,Deep);
            Oval(x,y-1,3,2,Leaf);Bar(x-2,y-2,3,1,Lime);
        }
    }
    internal void TeaStand(int frame)
    {
        foreach(int x in new[]{3,24})Box(x,17,5,15,Wood);
        Box(0,11,32,14,Oak);Bar(1,12,30,2,Honey);Bar(3,20,26,1,Wood);
        Box(2,16,18,7,0x2a8586);Bar(4,19,12,1,0xa9d9b8);
        Oval(12,13,7,6,Ink);Oval(12,13,6,5,0x4e6271);Bar(9,10,4,2,0x88afba);
        Box(8,6,8,4,Oak);Bar(11,5,2,2,Honey);
        Ray(6,13,-4,-4,Ink,2);Box(17,9,5,5,Oak);
        Box(22,14,7,6,Cream);Bar(23,15,5,2,Wood);
        for(int i=0;i<3;i++)Bar(24+(i+frame)%3,11-i*3,2,2,i==0?Cream:0xe9c9a0);
    }
    internal void WallRelic(string role,int stage)
    {
        Box(0,0,43,27,Brick);Box(2,2,39,23,0x36485b,Honey);
        if(role=="Мечник")
        {
            Ray(13,5,15,15,Ink,3);Ray(13,5,13,13,0xc0e5e3,2);
            Ray(28,5,-15,15,Ink,3);Ray(28,5,-13,13,Cream,2);
            Box(15,8,14,10,Honey);Box(17,9,10,9,0x287f84);Oval(21,13,2,2,Honey);
            for(int i=0;i<4;i++)Box(5+i*9,21,6,4,i<stage?Cream:Wood);
        }
        else if(role=="Друид")
        {
            Oval(21,15,6,5,Oak);Oval(21,15,4,4,Cream);
            foreach(var (u,v) in new[]{(12,11),(17,6),(24,6),(30,11)})Oval(u,v,2,3,Honey);
            Branch(7,17,Leaf,Lime);Branch(35,18,Leaf,Lime);
        }
        else
        {
            Box(6,5,31,16,0xe7c787);Ray(9,16,8,-7,Brick,2);Ray(17,9,8,7,Brick,2);Ray(25,16,8,-9,Brick,2);
            Bar(29,6,5,2,0x4d7862);
        }
    }
    internal void CotRunner()
    {
        Box(1,1,47,16,0x7e3736);Box(4,3,41,12,0xb75338,Honey);
        for(int x=6;x<44;x+=8){Ray(x,9,4,-3,Honey);Ray(x,9,4,3,Honey);}
    }
}
