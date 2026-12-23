using System.Windows;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;
using static LabyrinthOfAncients.UI.TurnMotion;
using static LabyrinthOfAncients.UI.MotionInk;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void ShowTurnVitals(CaveEncounter f,TurnMotion motion,double age)
    {
        var life=motion.LifeAt(age);
        if(TravellerMeter.Value!=life.Hero)
        {
            TravellerMeter.Value=life.Hero;
            UpdateVitalsText(true);
            // Do not offer treatment for a projectile still in flight.
            if(life.Hero==f.State.Hp)ShowDressing(f);
            else DressingButton.Visibility=Visibility.Collapsed;
        }
        if(FoeBar.Value!=life.Enemy)
        {
            FoeBar.Value=life.Enemy;
            FoeLife.Text=$"{life.Enemy} / {FoeBar.Maximum:0}";
        }
        if(f.Bear!=null && CompanionMeter.Value!=life.Bear)
        {
            CompanionMeter.Value=life.Bear;
            CompanionReadout.Text=life.Bear<=0?"Ранен":$"{life.Bear} / {story.BearMax}";
        }
    }

    private void PaintHeroAction(DrawingContext dc,CaveEncounter f,TurnMotion? m,double t,Point p,Vector dir,double px)
    {
        var act=HeroAct.Rest;
        int frame=IdleFrame(Seconds);
        bool flip=dir.X<-.01;
        double lift=0,shift=0;
        if(m!=null)
        {
            (act,frame)=m.HeroPose(t,frame);
            double contact=t-m.Contact;
            int index=m.ResponseAt(f.Player,t);
            double hit=t-(index<0?m.ReturnHit:m.ReplyAt(index));
            var response=index<0?default:m.Replies[index];
            if(f.Group && index>=0 && hit<210)
            {
                dir=Direction(p,ProjectStep(m.PathOf(response.Source).At(t)));
                flip=dir.X<-.01;
            }
            if(m.Act==HeroAct.Walk && m.Hero.Moves && t<m.Hero.End)
            {
                var delta=m.Hero.At(t+4)-m.Hero.At(t-4);
                if(Math.Abs(delta.X)>.0001)flip=delta.X<0;
                lift=Math.Abs(Math.Sin(Math.PI*frame/4))*.58;
            }
            else if(m.Act!=HeroAct.Walk && (contact<208 || m.Act==HeroAct.Guard && hit<170))
            {
                double wind=Arc(t/m.Release),snap=Arc((contact+38)/176);
                shift=act switch
                {
                    HeroAct.Slash or HeroAct.Bash=>-1.6*wind+3.3*snap,
                    HeroAct.Guard=>-1.4*Arc(hit/145),
                    HeroAct.Pull=>1.3*wind-1.8*Arc(contact/168),
                    HeroAct.Shoot or HeroAct.Spring=>-1.9*Arc((t-m.Release)/124),
                    _=>snap-wind
                };
                if(act==HeroAct.Spring)lift=5.1*Arc((t-68)/207);
                if(act is HeroAct.Call or HeroAct.Rise)lift=1.5*Arc((t-42)/219);
            }
            if(response.Counter>0 && hit is >=68 and <275)shift=3*Arc((hit-72)/183);
            if(act==HeroAct.Hurt)shift=-3.1*Arc(hit/176);
        }
        var feet=p+new Vector(0,px*6);
        dc.DrawEllipse(Ink("#8523142A"),null,feet,px*(8-lift*.27),2*px);
        var at=feet+dir*(shift*px)-new Vector(0,lift*px);
        var sprite=VelisArt.Fighter(story.Name,story.TrainingStage,act,frame,flip,weapon:story.WeaponArt,aimY:dir.Y);
        dc.DrawImage(sprite,new Rect(Pixel(at-new Vector(VelisArt.FootX*px,VelisArt.FootY*px)),
            new Size(Math.Round(px*VelisArt.PoseWidth),Math.Round(px*VelisArt.PoseHeight))));
    }

    private Point? CompanionPosition(CaveEncounter f,TurnMotion? m,double t)
    {
        if(f.Bear==null)return null;
        if(m==null)return f.Deployed?Arena(f.Bear.Position):null;
        if(!f.Deployed && (m.From.Bear==null ||
            t>(m.Act==HeroAct.Call?239:m.BearExit)+193))return null;
        return ProjectStep(m.Bear.At(t));
    }

    private void PaintBearAction(DrawingContext dc,CaveEncounter f,TurnMotion? m,double t,Point p,Point enemy,double px)
    {
        var dir=Direction(p,enemy);
        int stage=f.Bear!.VisualStage,frame=IdleFrame(Seconds)==2?5:0;
        double opacity=1,rise=0,swipe=0;
        if(m!=null)
        {
            double hit=t-m.BearHit;
            if(m.Act==HeroAct.Call)
            {
                opacity=1-Smooth(t/213);
                rise=6*(1-opacity);
            }
            if(m.Act==HeroAct.Rise)
            {
                opacity=Smooth(t/132);
                rise=4*(1-opacity);
            }
            if(m.Bear.Moves && t<m.Bear.End)
            {
                frame=VelisArt.BearStep(m.Bear.Footfall(t));
                rise+=Arc((t-m.Bear.Start)/(m.Bear.End-m.Bear.Start))*(m.Act==HeroAct.Rush?4:1.55);
            }
            if(m.BearAttacks && hit is >=-84 and <184)
            {
                frame=hit<0?3:4;
                swipe=Arc((hit+34)/178)*4-Arc((hit+98)/65);
            }
            swipe-=m.Recoil(f.Bear!,t)*2.5;
            if(!f.Deployed && m.Act!=HeroAct.Call)
                opacity=1-Smooth((t-m.BearExit)/190);
        }
        if(opacity<=0)return;
        if(opacity<1)dc.PushOpacity(opacity);
        var (width,height)=VelisArt.BearSize(stage);
        var feet=p+new Vector(0,px*6);
        dc.DrawEllipse(Ink("#93231520"),null,feet,px*width*.4,px*(2+stage*.4));
        var at=feet+dir*(px*swipe)-new Vector(0,px*rise);
        if(dir.X<0)dc.PushTransform(new ScaleTransform(-1,1,at.X,at.Y));
        dc.DrawImage(Art($"morosh/{stage}/{frame}",width,height,a=>a.Morosh(stage,frame)),
            new Rect(Pixel(at-new Vector(width*px*.5,height*px)),new Size(Math.Round(width*px),Math.Round(height*px))));
        if(dir.X<0)dc.Pop();
        if(opacity<1)dc.Pop();
    }

    private void PaintContact(DrawingContext dc,CaveEncounter f,TurnMotion m,double t,Point player,Point enemy,Point? cub,double px)
    {
        var ink=new MotionInk(dc,px);
        if(m.Chime!=null || m.Caught>=0)PaintChime(dc,m,t,player,px);
        if(m.Pulses.Length>0)PaintLegend(dc,m,t,player,px);
        if(m.Cue=="heal")
        {
            double u=(t-m.Contact+46)/322;
            if(u>=0 && u<=1)
            {
                var c=player-new Vector(0,px*(7+u*12));
                double r=px*(1+Arc(u)*2);
                ink.Line(c-new Vector(r,0),c+new Vector(r,0),Mint,2);
                ink.Line(c-new Vector(0,r),c+new Vector(0,r),Mint,2);
                ink.Spark(player,u,Mint,6);
            }
        }
        var hand=player-new Vector(0,px*2);
        var start=Arena(m.From.Hero)-new Vector(0,px*2);
        var aim=Arena(m.From.Enemy)-new Vector(0,px*3);
        var target=enemy-new Vector(0,px*3);
        var dir=Direction(start,aim);
        double hit=t-m.Contact,reply=t-m.ReturnHit;
        int glow=m.Act switch
        {
            HeroAct.Thorn or HeroAct.Rush=>Mint,
            HeroAct.Pull or HeroAct.Spring or HeroAct.Shoot=>Frost,_=>Gold
        };
        switch(m.Act)
        {
            case HeroAct.Slash:
                ink.Sweep(hand,dir,(t-13)/163,Gold,15);
                break;
            case HeroAct.Guard:
                if(m.Counter>0 && !f.Group)
                {
                    ink.Sweep(hand,dir,(reply-72)/155,Gold,16,true);
                    ink.Spark(target,(reply-CounterDelay)/147,Gold);
                }
                break;
            case HeroAct.Bash:
                if(hit is >=-30 and <112)
                {
                    var normal=new Vector(-dir.Y,dir.X);
                    for(int i=-1;i<=1;i++)
                    {
                        var p=hand+normal*(px*4*i)+dir*(px*(4+(hit+30)*.135));
                        ink.Line(p,p-dir*px*4,i==0?Snow:Gold,1.3);
                    }
                }
                break;
            case HeroAct.Pull:
                if(t>=m.Release && t<m.Enemy.End+130)
                {
                    var tip=hit<0?start+(aim-start)*Smooth((t-m.Release)/(m.Contact-m.Release)):
                        target+(hand-target)*Smooth((t-m.Enemy.End)/130);
                    ink.Chain(hand+dir*px*3,tip,hit<0?1:t<m.Enemy.End?0:2.7);
                    ink.Spark(aim,hit/126,Frost,5,7);
                }
                break;
            case HeroAct.Shoot:
            case HeroAct.Spring:
            case HeroAct.Thorn:
                ink.Dart(start+dir*px*6,aim,(t-m.Release)/(m.Contact-m.Release),glow,m.Act==HeroAct.Thorn);
                if(m.Act==HeroAct.Spring && t is >=68 and <272)
                    ink.Spark(start+new Vector(0,px*7),(t-68)/204,Frost,6,6);
                if(m.Act==HeroAct.Thorn && t<m.Contact)
                    ink.Glint(start+dir*px*6,glow,.5+Arc(t/m.Contact));
                break;
            case HeroAct.Call:
            case HeroAct.Rise:
                if(cub is {} paw && t<290)
                {
                    double u=Unit(t/290);
                    dc.PushOpacity(Arc(u));
                    ink.Ring(paw+new Vector(0,px*5),px*(5+10*Arc(u)),.4,Mint);
                    for(int i=0;i<6;i++)
                    {
                        double v=(u+i/6d)%1;
                        if(m.Act==HeroAct.Call)v=1-v;
                        var pos=hand+(paw-hand)*v-new Vector(0,Arc(v)*px*11);
                        ink.Dot(pos,i%2==0?Snow:Mint,1.6);
                    }
                    dc.Pop();
                }
                break;
        }
        if(m.Act is HeroAct.Slash or HeroAct.Bash or HeroAct.Shoot or HeroAct.Spring or HeroAct.Thorn)
        {
            bool deflected=m.From.Repeat && m.Act is HeroAct.Shoot or HeroAct.Thorn;
            if(deflected && hit is >=0 and <169)
                ink.Sweep(aim-dir*px*6,-dir,hit/169,Lilac,6,true);
            ink.Spark(aim,hit/166,deflected?Lilac:glow,deflected?4:7);
        }
        if(m.BearAttacks && cub is {} claw)
        {
            double swipe=t-m.BearHit;
            var pawTarget=m.CompanionTarget is {} chosen ? ProjectStep(m.PathOf(chosen).At(t))-new Vector(0,px*3) : target;
            ink.Rake(pawTarget,Direction(claw,pawTarget),(swipe+34)/163,m.Act==HeroAct.Rush?Mint:Gold);
            ink.Spark(pawTarget,swipe/180,Mint,5);
        }
        if(m.TrapFired)ink.Spark(Arena(CaveEncounter.Trap),(t-m.TrapAt)/185,Lava,8,7);
        if(f.Group)return;
        if(m.Replies.Length>0)PaintTechnique(dc,ink,m.Replies[0],enemy,reply,px);
        if(m.Result!=StrikeResult.None && reply is >-148 and <225)
        {
            var at=Arena(m.Impact)-new Vector(0,px*2);
            var toward=Direction(enemy,at);
            if(m.Replies.Length==0 || m.Replies[0].Technique==null)
            {
                if(CaveEncounter.Shoots(m.Focus))ink.Arrow(target,at,(reply+148)/148);
                else if((enemy-at).Length>px*25)ink.Dart(target,at,(reply+74)/74,Lava);
            }
            if(m.Result==StrikeResult.Miss)
            {
                ink.Rake(at,toward,(reply+40)/196,Frost);
                if(f.Trip?.Id==EncounterId.Challenge)ink.Spark(target,(reply-60)/165,Lilac);
            }
            else ink.Spark(at-toward*px*3,reply/190,m.Result==StrikeResult.Block?Gold:Lava,9);
        }
        if(m.Clearing)ink.Spark(target,(t-m.KillAt-60)/204,Gold,11,15);
    }
}
