namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // A little demonstration bay shared by training and ability previews.
    internal void DrillFrame(string role,int training,int bearStage,int action,int frame,bool nursery)
    {
        PracticeBay();
        const int edge=0x1C192B;
        bool blade=role=="Мечник",druid=role=="Друид";
        bool contact=frame is >=4 and <=6;
        double lean=Math.Sin(frame*Math.PI/8);
        bool guard=blade && action==1,hook=!blade && !druid && action==1;
        double recoil=frame<4?0:Math.Sin((frame-4)*Math.PI/4);
        int target=145+(int)Math.Round(guard?-10*lean:hook?-20*recoil:(blade && action==2?9:5)*recoil);
        int x=(blade?112:70)+(int)Math.Round((blade?8:!druid && action==2?-12:3)*lean);
        if(!nursery)
        {
            Oval(145,66,16,3,edge);
            Ray(140,67,5,-12,Wood,3);Ray(151,67,-5,-12,Wood,3);
            Ray(145,63,target-145,-24,edge,5);
            Ray(146,63,target-145,-24,Oak,3);
            if(blade)
            {
                Ray(135,17,target-147,14,Oak,2);Ray(154,17,target-146,14,Oak,2);
                Box(121,13,48,6,Wood,edge);Bar(125,14,40,1,Honey);
                Box(target-9,28,21,30,0x97322D,edge);
                Bar(target-6,29,6,28,0xD35735);Bar(target-6,33,14,2,Honey);
                Bar(target-6,51,14,2,Honey);Box(target-4,38,10,10,Cream,Wood);
            }
            else
            {
                foreach(var (r,c) in new[]{(15,edge),(14,Oak),(12,Cream),(9,Roof),(6,Cream),(3,Roof)})
                    Oval(target,43,r,r,c);
                int reach=(int)(Math.Clamp((frame-1)/3d,0,1)*(target-93));
                if(!druid && frame is >1 and <8)
                {
                    if(hook)Ray(x+12,49,reach+5,-5,0xA7CAD0,2);
                    Ray(76+reach,45,9,-2,Honey,2);
                    Ray(84+reach,43,-3,-3,Cream,2);
                }
                if(druid && action==0 && frame is >1 and <7)
                {
                    for(int i=0;i<5;i++)
                    {
                        int gx=x+12+reach-i*3,gy=44+(i%3)*2;
                        Oval(gx,gy,4-i/2,2,i%2==0?Lime:Leaf);
                        Bar(gx-1,gy-1,2,1,Cream);
                    }
                }
            }
            if(contact)
                for(int i=-2;i<=2;i++)
                {
                    int d=frame-4;
                    Ray(target-6+i*(3+d),43-Math.Abs(i)*3-4*d,i*3,-9+3*d,
                        Math.Abs(i)==1?(guard?0x72fbee:Sun):Cream,2);
                }
        }
        if(druid)
        {
            var size=BearSize(bearStage);
            var pet=new VelisArt(size.Width,size.Height);
            bool assist=action>0 && !nursery;
            pet.Morosh(bearStage,assist && contact?4:assist && frame is >1 and <4?3:
                nursery && contact && action==2?3:action<0?0:BearStep(frame));
            int bx=nursery?118-(action==1?(int)Math.Round(9*lean):0):
                100+(assist?(int)Math.Round((32-size.Width/2)*lean):0);
            int jump=(int)Math.Round(lean*(assist?(action==2?10:4):nursery && action==0?4:0));
            Oval(bx,67,size.Width/2,2,edge);
            Blit(pet,bx-size.Width/2,68-size.Height-jump);
            if(nursery)
            {
                Box(90,60,14,7,Oak,edge);Bar(92,59,10,3,Leaf);Bar(96,58,4,3,Roof);
                if(action==0 && frame is >0 and <7)
                {
                    int note=81+frame*4;
                    Oval(note,43-frame,2,2,SeaLight);Bar(note+1,36-frame,1,7,SeaLight);
                    Ray(note+1,36-frame,4,1,Cream);
                }
                if(action==2 && contact){Box(bx+1,63,5,4,Cream);Bar(bx+3,64,1,2,Brick);}
                if(contact)
                {
                    int y=46-frame*2;
                    Oval(116,y,2,2,Roof);Oval(120,y,2,2,Roof);
                    Ray(115,y+1,3,4,Roof,2);Ray(121,y+1,-3,4,Roof,2);
                }
            }
        }
        var act=action<0?HeroAct.Rest:(role,action) switch
        {
            ("Мечник",0)=>HeroAct.Slash,("Мечник",1)=>HeroAct.Guard,("Мечник",_)=>HeroAct.Bash,
            ("Друид",0)=>HeroAct.Thorn,("Друид",1)=>HeroAct.Call,("Друид",_)=>HeroAct.Rush,
            (_,0)=>HeroAct.Shoot,(_,1)=>HeroAct.Pull,_=>HeroAct.Spring
        };
        if(nursery && action>=0)act=HeroAct.Call;
        var hero=new VelisArt(PoseWidth,PoseHeight);
        hero.JointPose(role,training,act,frame,false);
        Oval(x,66,10,2,edge);
        Blit(hero,x-FootX,66-FootY-(act==HeroAct.Spring?(int)(8*lean):0));
        foreach(int torch in new[]{11,228})
        {
            Oval(torch,28,5,7,Sun);Oval(torch+frame%3-1,30,3,5,Cream);
            Glow(torch,29,18,0xFF9938,.45);
        }
    }

    internal void PracticeBay()
    {
        const int edge=0x141929, mortar=0x252337;
        Bar(0,0,w,h,edge);
        for(int y=0;y<4;y++)
        for(int x=-1;x<11;x++)
        {
            int left=x*24+(y%2)*12;
            Box(left,y*10,25,11,(x+y)%3==0?0x303447:0x2a3044,edge);
            Bar(left+2,y*10+1,19,1,0x414459);
        }
        foreach(int x in new[]{18,60,106,134,180,222})
        {
            Box(x-6,-1,13,43,0x46465a,edge);
            Bar(x-3,0,5,39,0x38384e);
            Box(x-8,34,17,9,0x514c59,edge);
            Bar(x-6,35,13,1,0x90827a);
        }
        foreach(int x in new[]{37,195})
        {
            Box(x,1,10,26,0x2a817f,edge);
            Ray(x+1,18,4,5,Honey);
            Ray(x+5,23,3,-4,Honey);
            Bar(x+4,7,2,7,Cream);Bar(x+3,9,4,2,Honey);
            Bar(x-2,1,14,2,Oak);
        }
        Bar(0,44,w,h-44,mortar);Bar(0,42,w,2,0x786467);
        for(int y=0;y<4;y++)
        for(int x=-1;x<11;x++)
        {
            int left=24*x+(y%2)*12;
            int top=45+y*14;
            Bar(left,top,23,13,y==0?0x48424d:(x+y)%3==0?0x665254:0x605058);
            Bar(left+1,top,21,1,0x867071);
            Bar(left,top+12,23,1,0x40394a);
        }
        Bar(0,78,w,2,0xa98056);
        Bar(0,82,w,1,0x937158);
        for(int i=0;i<8;i++)Box(13+i*30,76,6,6,0xc0a276,0x573f46);
        foreach(int x in new[]{11,228})
        {
            Box(x-3,31,7,22,Wood,edge);
            Box(x-4,38,9,4,Honey,edge);
            Box(x-5,49,11,5,0x74605b,edge);
        }
    }
}
