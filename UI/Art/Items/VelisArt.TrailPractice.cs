namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // One prop for the sign, the control and the animation on the table.
    // These are practice pieces, never items or coins from the saved bag.
    internal void TrailPiece(string skill,int kind)
    {
        if(skill=="Торг")
        {
            var die=new VelisArt(16,16);
            die.Coin(kind switch {0=>1,1=>30,_=>300});
            Blit(die,4,4);
        }
        else if(skill=="Следопыт")
        {
            Box(1,3,22,18,Oak);Bar(2,4,20,2,Honey);
            Bar(3,17,17,1,Wood);
            int dx=kind-1,dy=kind==1?-1:0;
            int x=12+dx*6,y=12+dy*6;
            foreach(int side in new[]{-1,1})
            {
                Ray(12-dx*5,12-dy*5,dx*11,dy*11,Cream,3);
                Ray(x,y,-dx*5+side*dy*5,-dy*5+side*dx*5,Cream,3);
            }
        }
        else if(skill=="Сбор")Stock(kind switch {0=>"Ягоды",1=>"Спелые ягоды",_=>"Звездолист"});
        else Stock(kind switch {0=>"Полотно",1=>"Вяленые груши",_=>"Черничный мёд"});
    }

    internal void TrailDrill(string role,int training,string skill,int move,int frame)
    {
        Bar(0,0,w,h,0x93d2c0);
        // Hills, orchard and a small rest stop outside Velis.
        for(int i=0;i<8;i++)
        {
            int x=i*36-5;
            Oval(x,32,31,14+(i*7)%13,0x659876);
            Oval(x+7,36,25,11+(i*5)%9,0x83b368);
        }
        for(int i=0;i<10;i++)
        {
            int x=i*27-4;
            Oval(x,40,18,13,Deep);Oval(x,36,14,12,Leaf);
            Oval(x-1,33,12,8,0x85aa48);
            Bar(x-7,29,5,2,Lime);Bar(x-9,31,3,1,Lime);
        }
        Bar(0,43,w,h-43,0x9dbc52);
        for(int x=3;x<w;x+=14)
        {
            Bar(x,45+x%18,6,2,0x84a447);
            if(x%3==0)Flower(x,68+x%9,x%2==0?Cream:Sun);
        }
        for(int i=0;i<32;i++)
        {
            int span=1+i*3/4;
            Bar(211-span,21+i,span*2+1,1,Wood);
            if(i>1)Bar(212-span,21+i,span*2-1,1,i%10<7?0xc45838:0xb34a38);
            Bar(210-span,21+i,2,1,Honey);
            if(i>13)Bar(210-(i-14)/2,21+i,i-13,1,Ink);
        }
        Oval(121,69,101,12,0x879a3e);
        Oval(119,68,97,11,0xd3a65b);
        var person=new VelisArt(PoseWidth,PoseHeight);
        person.JointPose(role,training,HeroAct.Rest,frame,false);
        Oval(31,60,10,2,Wood);Blit(person,31-FootX,60-FootY);
        // Three trays with the same order and spacing as the controls.
        Box(58,54,125,18,Wood);Bar(59,55,123,3,Honey);
        for(int i=0;i<3;i++)
        {
            int x=79+i*41;
            Box(x-18,40,37,23,0xba7142);
            Bar(x-16,42,33,18,0xf6c776);Bar(x-15,59,31,2,Oak);
            bool active=move==i;
            int lift=active?(int)Math.Round(16*Math.Sin(frame*Math.PI/8)):0;
            Oval(x,55,10-lift/4,2,0xb57840);
            if(active && lift>0)
            {
                Bar(x-15,60,31,2,0xfaf5b4);
                for(int s=-1;s<=1;s+=2)
                {
                    int u=x+s*(11+frame/2),v=42-lift/2+frame%3;
                    Bar(u-2,v,5,1,Cream);Bar(u,v-2,1,5,0xfffcde);
                }
            }
            var piece=new VelisArt(24,24);
            piece.TrailPiece(skill,i);
            Blit(piece,x-12,32-lift);
            for(int j=0;j<=i;j++)Bar(x-2*i+4*j-1,65,2,3,Cream);
        }
    }
}
