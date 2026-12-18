namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    internal void Station(int phase)
    {
        Box(22,4,6,34,Wood,Ink);Bar(23,5,1,29,Oak);
        Box(19,33,12,5,Oak,Ink);
        Box(6,5,37,5,Oak,Ink);Bar(7,6,34,1,Honey);
        for(int i=0;i<2;i++) Box(11+i*23,8,4,6,Honey,Ink);
        Box(3,12,43,17,Wood,Abyss);
        Box(5,13,39,14,0x243546,Oak);
        for(int s=0;s<2;s++)
        {
            int x=13+s*23;
            Ray(x-2,20,5,0,Honey);
            Ray(x,17,s==0?-3:3,3,Honey);Ray(x,23,s==0?-3:3,-3,Honey);
        }
        Oval(24,20,7,7,Ink);Oval(24,20,6,6,Honey);Oval(24,20,5,5,Wood);
        Bar(19,19,11,2,Honey);Bar(23,15,2,11,Honey);
        Box(22,18,5,5,Cream,Ink);
        Box(23,0,4,8,Honey);
        Bar(26,0,14,5,Roof);Bar(26,1,14,2,Sun);
        Bar(39,phase==1?1:0,4,4,Roof);
    }

    internal void Rider(string hero,int pose,int stage,string weapon)
    {
        const int hide=0xbc6839, dark=0x613542, shadow=0x884237;
        for(int i=0;i<4;i++)
        {
            int x=8+i*7;
            int rise=pose==0 ? 0 : (i+pose)%2*2;
            Box(x,29,5,10-rise,shadow,Abyss);
            Bar(x+1,36-rise,4,3,dark);
        }
        Ray(8,24,-6,5,Ink,4);Ray(4,27,-2,5,dark,3);
        Oval(20,27,15,7,Abyss);Oval(20,27,14,6,hide);
        Bar(7,27,26,4,shadow);
        Box(13,20,12,10,0x2a6473,Abyss);Bar(14,26,10,2,Honey);
        var rider=new VelisArt(PoseWidth,PoseHeight);
        rider.JointPose(hero,stage,HeroAct.Rest,pose==0?0:pose==1?3:5,false,weapon);
        Blit(rider,19-FootX,(pose==0?24:23)-FootY);
        int v=pose==1?0:1;
        for(int j=0;j<2;j++) Box(26+7*j,11+v,4,8,hide,Abyss);
        Oval(31,20+v,8,7,Abyss);Oval(31,20+v,7,6,hide);
        Box(31,20+v,11,8,0xda9155,Abyss);
        Bar(38,23+v,2,2,Ink);Bar(30,18+v,3,4,Abyss);
        Bar(30,18+v,1,1,Cream);Bar(34,21+v,2,6,Wood);
        Ray(26,23+v,-5,-3,Ink,2);
        Bar(24,15+v,5,4,dark);Bar(24,16+v,3,9,Ink);
        Bar(28,14+v,5,2,Ink);Bar(31,14+v,4,3,dark);
        Box(27,24+v,4,4,Honey,Abyss);
    }
}
