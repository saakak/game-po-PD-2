using System.Windows.Media.Imaging;

namespace LabyrinthOfAncients;

// The same articulated pixel actors are used in the world, the turn arena,
// the real-time descent and the guide. The foot anchor stays fixed relative to the stage in every cel.
internal enum HeroAct
{
    Rest, Walk, Plant, Hurt, Slash, Guard, Bash, Shoot, Pull, Spring,
    Thorn, Call, Rush, Roar, Rise, Dragon, Breath, Orb, Frost, Volt, Fire, Spell
}

internal sealed partial class VelisArt
{
    internal const int PoseWidth=56,PoseHeight=42,FootX=28,FootY=36;
    private readonly record struct PoseKey(string Name,int Build,HeroAct Act,int Frame,bool Flip,bool Dragon,string? Weapon,int? Pitch);
    private static readonly Dictionary<PoseKey,BitmapSource> actorFrames=new();
    private static readonly Queue<PoseKey> poseOrder=new();
    private const int PoseLimit=768;

    internal static BitmapSource Fighter(string hero,int training,HeroAct action,int frame,bool flip=false,bool dragon=false,string? weapon=null,double? aimY=null)
    {
        // Only five arena angles enter the cache. Null is the relaxed town carry.
        int? pitch=aimY is double slope?(int)Math.Round(Math.Clamp(slope,-1,1)*2):null;
        var key=new PoseKey(hero,Math.Clamp(training,0,4),action,Math.Clamp(frame,0,8),flip,dragon,weapon,pitch);
        if(actorFrames.TryGetValue(key,out var ready))return ready;
        var cel=new VelisArt(PoseWidth,PoseHeight);
        cel.JointPose(hero,key.Build,action,key.Frame,dragon,weapon,pitch);
        if(flip)
            for(int y=0;y<cel.h;y++)Array.Reverse(cel.pixels,y*cel.w,cel.w);
        if(actorFrames.Count>=PoseLimit)actorFrames.Remove(poseOrder.Dequeue());
        poseOrder.Enqueue(key);
        return actorFrames[key]=cel.Image();
    }

    internal const int PortraitWidth=39,PortraitHeight=27;
    internal void Portrait(string hero,int training,string weapon)
    {
        var cel=new VelisArt(PoseWidth,PoseHeight);
        cel.JointPose(hero,training,HeroAct.Rest,0,false,weapon);
        Blit(cel,20-FootX,25-FootY);
    }

    private void Blit(VelisArt part,int x,int y)
    {
        for(int j=0;j<part.h;j++)
        for(int i=0;i<part.w;i++)
        {
            int color=part.pixels[j*part.w+i];
            if(color!=0 && (uint)(x+i)<(uint)w && (uint)(y+j)<(uint)h)
                pixels[(y+j)*w+x+i]=color;
        }
    }

    // The opening in the crescent stays transparent as it swings. The pole
    // meets the socket at (2,6) both when carried and when turned to strike.
    private static readonly string[] SickleTip=[
        "...####...",
        "..#LLLM#..",
        ".#LMSMML#.",
        ".#MS##SML#",
        ".#S#..#ML#",
        ".#G#...#L#",
        "#GLG#..#L#",
        "#GJG#.#ML#",
        ".#G#.#ML#.",
        ".##.#SL#..",
        "...#LL#...",
        "..####...."
    ];

    // Frame 2 stores the weight, frame 4 is contact, 5–8 are follow-through.
    // Arms, boots, scarf and the item each have their own timing.
    private void JointPose(string hero,int stage,HeroAct act,int f,bool dragon,string? weapon=null,int? pitch=null)
    {
        const int edge=0x291e34,iron=0x7190ad,steel=0xc4e4ee,skin=0xffce8c;
        bool fitted=weapon!=null;
        bool sword=hero=="Мечник",druid=hero=="Друид",hook=hero=="Крюкарь";
        bool oracle=!sword&&!druid&&!hook;
        int coat=sword?0x335579:druid?Leaf:hook?0x755579:Cornflower;
        int scarf=sword?0xe83229:hook?0x319caa:0x79b54a;
        int trim=sword?0xff7841:hook?0x79e8cf:Lime;
        int Pick(int a,int b,int c,int d,int e,int g,int j,int k,int l)=>f switch
            {0=>a,1=>b,2=>c,3=>d,4=>e,5=>g,6=>j,7=>k,_=>l};
        bool plant=act==HeroAct.Plant,walk=act==HeroAct.Walk || plant,rest=act==HeroAct.Rest;
        int Settle(int v)=>plant?(int)Math.Round(v*.5,MidpointRounding.AwayFromZero):v;
        bool brace=act is HeroAct.Guard or HeroAct.Bash;
        bool hurt=act==HeroAct.Hurt;
        bool up=act is HeroAct.Call or HeroAct.Roar or HeroAct.Rise or HeroAct.Dragon or HeroAct.Spell;
        int lean=act switch
        {
            HeroAct.Slash or HeroAct.Bash or HeroAct.Rush=>Pick(0,-1,-2,0,3,3,2,1,0),
            HeroAct.Hurt=>Pick(0,-2,-3,-3,-2,-1,-1,0,0),
            HeroAct.Spring or HeroAct.Shoot=>Pick(0,0,1,1,-2,-2,-1,0,0),
            HeroAct.Roar=>Pick(0,-1,-1,0,2,2,1,1,0),
            HeroAct.Breath=>Pick(0,-2,-3,-1,3,3,1,0,0),
            HeroAct.Rise=>Pick(0,1,1,0,-1,-1,0,0,0),
            HeroAct.Orb=>Pick(0,0,-1,1,2,-1,-1,0,0),
            HeroAct.Pull=>Pick(0,-1,-1,1,2,1,-2,-1,0),
            HeroAct.Guard=>Pick(0,-1,-1,0,1,-1,-1,0,0),
            HeroAct.Rest or HeroAct.Walk or HeroAct.Plant=>0,
            _=>Pick(0,0,-1,-1,1,2,1,0,0)
        };
        int dip=walk?Pick(0,0,-1,0,0,0,-1,0,0):rest?Pick(0,0,-1,-1,-1,0,0,0,0):
            hurt?Pick(0,1,2,2,1,1,0,0,0):brace?Pick(0,1,2,2,1,2,1,1,0):
            up?Pick(0,1,2,0,-2,-1,-1,0,0):Pick(0,1,1,0,-1,0,1,1,0);
        if(act==HeroAct.Rise)dip=Pick(0,2,3,2,-2,-3,-1,0,0);
        if(act==HeroAct.Breath)dip=Pick(0,0,-1,-1,0,1,1,0,0);
        int x=FootX+lean,y=FootY-23+dip;
        int stride=walk?Settle(Pick(-1,-1,0,1,2,2,1,0,-1)):0;
        int open=walk||rest?0:Pick(0,1,2,2,2,2,1,1,0);
        if(dragon || act==HeroAct.Dragon)
        {
            int wing=act==HeroAct.Dragon?Pick(0,2,4,8,12,11,9,8,7):act==HeroAct.Breath?Pick(7,8,11,13,12,10,9,8,7):walk?6+Math.Abs(stride):7-dip;
            foreach(int side in new[]{-1,1})
            {
                int root=x+side*5;
                for(int i=0;i<wing;i++)
                {
                    int high=y+11-i, low=y+19-i/3-(i%4);
                    Bar(root+side*i,high,side>0?2:1,low-high,0x732f43);
                    Bar(root+side*i,high+1,1,low-high-3,0xda5436);
                    Bar(root+side*i,high+1,1,1,Honey);
                }
            }
        }
        if(sword||hook)
        {
            int lift=walk?Settle(Pick(-1,0,2,3,2,0,-1,-2,-1)):rest?Pick(0,1,1,0,-1,-1,0,0,0):Pick(0,0,-1,-1,3,4,3,1,0);
            for(int i=0;i<14;i++)
            {
                int top=y+14-(int)Math.Round((double)i*lift/12)+((i+f/2)%9<4?0:1);
                int tail=x-6-i;
                Bar(tail,top,2,6-i/5,edge);
                Bar(tail,top+1,2,4-i/5,scarf);
                if(i<11)Bar(tail,top+1,1,1,trim);
                if(i>8)Bar(tail,top+6-i/5,1,1,scarf);
            }
        }
        for(int i=0;i<2;i++)
        {
            int side=i*2-1;
            int lift=walk?Settle(i==0?Pick(0,1,3,1,0,0,0,0,0):Pick(0,0,0,0,0,1,3,1,0)):0;
            if(act==HeroAct.Spring && f is 4 or 5 or 6)lift=i==1?3:1;
            int boot=FootX-3+side*(3+open+stride);
            Ray(x-2+side*3,y+17,boot-(x-2+side*3),FootY-4-y-17-lift,edge,4);
            Box(boot,FootY-4-lift,6,5,Wood,edge);
            Bar(boot+1,FootY-3-lift,3,1,Oak);
            Bar(boot+4,FootY-2-lift,1,1,Honey);
        }

        var body=new VelisArt(32,25);
        if(oracle)body.Hood(15,9,Cornflower,Lupine,0xc0fff0,0,true);
        else body.CampaignActor(hero,0,stage,true);
        Blit(body,x-15,y);
        if(!oracle)
        {
            if(hurt && f is >=1 and <=5 || rest && f==7)
                foreach(int eye in new[]{x-3,x+2})
                {
                    Bar(eye,y+10,2,2,skin);
                    Ray(eye-1,y+10,2,hurt?1:0,edge);
                }
        }
        if(dragon || act==HeroAct.Dragon && f>=3)
        {
            Ray(x-5,y+5,-4,-5,edge,3);Ray(x-4,y+5,-4,-4,Honey,2);
            Ray(x+5,y+5,4,-5,edge,3);Ray(x+6,y+5,4,-4,Honey,2);
            Bar(x-1,y+5,3,2,Sun);
        }
        int elbows=walk?Settle(Pick(2,1,0,-1,-2,-1,0,1,2)):0;
        int reach=rest||walk?0:Pick(0,-1,-2,1,4,3,2,0,0);
        int handX=x+6+elbows+reach;
        int handY=y+17+(walk?Math.Min(0,elbows):0);
        if(up) handY=y+Pick(17,15,12,9,7,9,12,15,17);
        if(act==HeroAct.Rise)handY=y+Pick(17,18,19,16,9,6,9,14,17);
        if(act==HeroAct.Roar)handY=y+Pick(17,16,15,12,11,12,14,16,17);
        if(hurt){handX=x+6;handY=y+14;}
        void Arm(int side,int u,int v)
        {
            int px=x+side*5,py=y+16;
            Ray(px-2,py-2,u-px,v-py,edge,5);
            Ray(px-1,py-1,u-px,v-py,coat,3);
            Box(u-2,v-2,5,5,skin,edge);
            Bar(u-1,v-1,3,1,Honey);
        }
        int back=act==HeroAct.Roar?Pick(0,0,0,2,5,4,2,1,0):0;
        Arm(-1,x-6-elbows-back,y+(up?Pick(17,16,15,12,10,10,13,16,17):17+Math.Min(0,-elbows)));
        if(sword)
        {
            int aim=pitch??0,depth=Math.Abs(aim);
            int dx=pitch==null?8:13-depth,dy=pitch==null?-15:-11+aim*2;
            handX+=2;
            if(walk)
            {
                dx+=elbows*2;
                dy+=elbows;
                handX=Math.Max(x+7,handX);
            }
            if(brace)
            {
                // Keep the steel behind the rising shield, above its top edge.
                handX=x+Pick(7,7,8,8,9,8,8,7,7);
                handY=y+Pick(17,16,15,15,15,15,16,17,17);
                dx=Pick(dx,6,3,2,2,2,3,6,dx);
                dy=Pick(dy,-14,-15,-15,-16,-15,-15,-14,dy);
            }
            if(act==HeroAct.Breath && f is >=1 and <=7)
            {
                handX=x+Pick(7,7,6,6,7,8,8,8,7);
                handY=y+Pick(17,17,18,18,18,18,18,17,17);
                dx=Pick(dx,12,14,14,12,12,14,12,dx);
                dy=Pick(dy,-7,-3,2,5,5,0,-6,dy);
                if(f is >=3 and <=6)
                {
                    Bar(x+1,y+13,4,2,edge);
                    Bar(x+3,y+13,3,1,Sun);
                    Bar(x+4,y+12,1,1,Cream);
                }
            }
            if(hurt)
            {
                handX=x+Pick(7,7,6,6,6,7,7,7,7);
                handY=y+Pick(17,17,18,18,18,18,17,17,17);
                dx=Pick(dx,11,12,12,13,13,12,11,dx);
                dy=Pick(dy,-6,0,3,4,2,-3,-7,dy);
            }
            if(act==HeroAct.Slash)
            {
                handX=x+Pick(8,9,10,10,8-depth,8-depth,8,7,8);
                handY=y+Pick(17,14,11,12,15+Math.Min(aim,0),16,17,18,17);
                dx=Pick(dx,3,-6,6,16-depth*4,15-depth*3,13,12,dx);
                dy=Pick(dy,-16,-15,-16,-1+aim*5,3+aim*3,6,-3,dy);
            }
            Arm(1,handX,handY);
            HeldSword(handX,handY,dx,dy,weapon??"practice");
            if(brace)
            {
                int extend=act==HeroAct.Bash?Pick(0,0,-1,1,4,3,2,0,0):0;
                var shield=new VelisArt(14,16);
                shield.Guard();
                Blit(shield,x+Pick(6,6,6,6,7,6,6,6,6)-3+extend+Pick(-3,-2,-1,0,0,0,0,-1,-3),
                    handY-7+Pick(4,3,1,0,0,0,1,3,4));
            }
        }
        else if(hook)
        {
            handY-=act is HeroAct.Shoot or HeroAct.Spring or HeroAct.Pull ? Pick(0,2,3,3,3,2,2,1,0):0;
            Arm(1,handX,handY);
            bool loaded=rest||walk||f<4||f>=7;
            int tilt=(pitch??0)+(walk?elbows/2:0);
            if(fitted)HeldHook(handX,handY,weapon!,tilt,loaded);
            else
            {
                Box(handX-3,handY-2,10,6,iron,edge);
                Box(handX-3,handY-1,5,5,0x208b9f,edge);
                Bar(handX+1,handY-1,4,1,steel);
                Ray(handX+3,handY,1,act==HeroAct.Pull?4:3,edge,2);
                Ray(handX+3,handY,1,-3,edge,2);
                Bar(handX+4,handY-3,1,7,0x71e4db);
                if(loaded)
                {
                    Ray(handX+5,handY,3,0,edge,2);
                    Ray(handX+5,handY,3,0,steel);
                    Bar(handX+7,handY-1,1,3,Cream);
                }
                Grip(handX,handY+1,false);
            }
        }
        else if(druid)
        {
            int dx=act switch
            {
                HeroAct.Thorn=>Pick(2,0,-2,2,8,7,5,3,2),
                HeroAct.Rush=>Pick(2,3,4,7,10,9,7,4,2),
                HeroAct.Call=>Pick(2,-1,-3,-1,1,3,4,3,2),
                HeroAct.Roar=>Pick(2,1,-1,2,5,6,4,3,2),
                _=>2
            };
            Arm(1,handX,handY);
            if(fitted)
            {
                dx=Math.Min(dx+(walk?elbows/2:0),6);
                int lift=dx>5?-6+(pitch??0)*2:Math.Max(-10,7-handY);
                HeldSickle(handX,handY,dx,lift,weapon!);
                return;
            }
            int dy=dx>5?-6:-10;
            Ray(handX-dx/3-1,handY-dy/3-1,dx+dx/3,dy+dy/3,edge,3);
            Ray(handX-dx/3,handY-dy/3,dx+dx/3,dy+dy/3,Ochre);
            Grip(handX,handY,true);
            int budX=handX+dx,budY=handY+dy;
            Ray(budX,budY,-3,-3,Deep,3);Ray(budX,budY,2,-4,Leaf,2);
            Bar(budX,budY-4,2,2,Lime);
            Oval(budX,budY,3,3,Deep);Oval(budX,budY,2,2,Lime);
            Bar(budX-1,budY-1,2,2,0xeeffcb);
        }
        else
        {
            Arm(1,handX,handY);
            int color=act switch {HeroAct.Volt=>0xe3a0ff,HeroAct.Fire=>Sun,HeroAct.Frost=>0x73ddfc,_=>SeaLight};
            int lift=act switch
            {
                HeroAct.Walk or HeroAct.Rest or HeroAct.Plant=>0,
                HeroAct.Orb=>Pick(0,0,1,2,1,1,1,0,0),
                HeroAct.Spell=>Pick(0,2,6,10,13,11,7,2,0),
                HeroAct.Fire=>Pick(0,1,2,3,8,7,3,1,0),
                HeroAct.Volt=>Pick(0,2,3,6,4,5,2,1,0),
                _=>Pick(0,1,3,4,6,5,3,1,0)
            };
            foreach(int side in new[]{-1,1})
            {
                int cx=x+side*(9+lift/2),cy=y+16-lift-(side==1?1:0);
                if(act==HeroAct.Orb && side>0)cx+=Pick(0,-1,-2,2,6,3,1,0,0);
                if(act==HeroAct.Volt)cy+=side*lift/2;
                if(act==HeroAct.Fire && side<0)cy+=lift;
                if(act==HeroAct.Spell)cx-=side*lift;
                Oval(cx,cy,3,3,Abyss);
                Oval(cx,cy,2,2,side>0?color:Lupine);Bar(cx-1,cy-1,2,2,Chalk);
            }
        }
    }
}
