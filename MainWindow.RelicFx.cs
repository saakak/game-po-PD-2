using System.Windows;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;
using static LabyrinthOfAncients.UI.MotionInk;
using static LabyrinthOfAncients.UI.TurnMotion;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    // One accent per cast, regardless of the number of targets. The original
    // swing, block and hit stay audible under the weapon's response.
    private void SoundLegend(string id,int at,float pan)
    {
        string cue=id switch
        {
            "vigil"=>"QQE_MoltenArmor","brand"=>"forge-3","watchfire"=>"fire",
            "moonbow"=>"frost","redsky"=>"critical","zenith"=>"WEE_HeavenlyWrath",
            _=>"heal"
        };
        gameAudio.PlayCue(cue,at,pan,id=="abysmal"?.35f:.52f);
    }

    private void PaintLegend(DrawingContext dc,TurnMotion m,double t,Point hero,double px)
    {
        var ink=new MotionInk(dc,px);
        var hand=hero-new Vector(0,px*3);
        for(int i=0;i<m.Pulses.Length;i++)
        {
            var pulse=m.Pulses[i];
            double d=t-m.PulseAt(pulse);
            if(d is <-108 or >370)continue;
            var at=Arena(pulse.At);
            var centre=at-new Vector(0,px*3);
            var dir=Direction(hand,centre);
            double u=Unit(d/255),fade=1-Unit((d-133)/122);
            switch(m.Owner.Relic)
            {
                case "vigil" when d>=0:
                    // The two halves of the shield close on the saved unit.
                    dc.PushOpacity(fade);
                    for(int s=-1;s<=1;s+=2)
                    {
                        double x=s*(10+6*(1-Smooth(d/90)))*px;
                        var rim=centre+new Vector(x,-8*px);
                        var basePoint=centre+new Vector(x*.82,5*px);
                        ink.Line(centre-new Vector(0,px*11),rim,Gold,1.5);
                        ink.Line(rim,basePoint,Gold,1.6);
                        ink.Line(basePoint,centre+new Vector(0,px*10),Snow,1.7);
                        ink.Glint(rim,Snow,.8);
                    }
                    dc.Pop();
                    break;
                case "brand" when d>=0:
                    dc.PushOpacity(fade);
                    ink.Ring(at,px*(3+Smooth(u)*(i==0?21:10)),.59,i==0?Lava:Gold,1.5);
                    ink.Spark(centre,u,Lava,i==0?11:5,12);
                    dc.Pop();
                    break;
                case "abysmal" when d>=0:
                    dc.PushOpacity(fade);
                    for(int j=0;j<3;j++)
                    {
                        double a=Math.Tau*(u*.6+j/3d);
                        ink.Glint(at+new Vector(Math.Cos(a)*11*px,(Math.Sin(a)*4+4-20*u)*px),Mint,.85);
                    }
                    ink.Ring(at+new Vector(0,px*5),px*(5+9*u),.36,Mint);
                    dc.Pop();
                    break;
                case "watchfire":
                    ink.Dart(Arena(m.Replies[pulse.Reply].At),centre,(d+96)/96,Lava);
                    ink.Spark(centre,d/194,Gold,9,13);
                    break;
                case "moonbow":
                    // A travelling crescent also connects a sword's extra tile.
                    if(d is >=-96 and <103)
                    {
                        var mid=hand+(centre-hand)*Smooth((d+96)/102);
                        var normal=new Vector(-dir.Y,dir.X);
                        for(int j=-4;j<=4;j++)
                        {
                            var q=mid+normal*(px*2*j)-dir*(px*j*j*.36);
                            ink.Dot(q,Frost,2.4);
                            ink.Dot(q+dir*px,Snow,1.1);
                        }
                    }
                    ink.Spark(centre,u,Frost);
                    break;
                case "redsky":
                    ink.Sweep(centre-dir*px*9,dir,(d+42)/170,0xff5564,12,true);
                    ink.Sweep(centre-dir*px*9,dir,(d+15)/171,Gold,12);
                    break;
                case "zenith":
                    if(d is >=-104 and <15)
                    {
                        var tip=centre+new Vector(9*px,-33*px)*(1-Unit((d+104)/104));
                        ink.Line(tip,tip+new Vector(5*px,-16*px),Lilac,1.65);
                        ink.Glint(tip,Gold,1.15);
                    }
                    ink.Spark(centre,d/235,Lilac,8,15);
                    break;
            }
            if(d is <0 or >365)continue;
            string? label=m.Owner.Relic switch
            {
                "vigil"=>"Клятва · 1 ОЗ",
                "abysmal"=>"+"+pulse.Amount+" ОЗ",
                "watchfire"=>"−"+pulse.Amount,
                _ when i>0=>"−"+pulse.Amount,
                _=>null
            };
            if(label==null)continue;
            bool rescue=m.Owner.Relic=="vigil";
            dc.PushOpacity(Math.Min(1,(365-d)/99));
            Caption(dc,label,at-new Vector(0,px*((rescue?31:21)+u*5)),
                m.Owner.Relic=="abysmal"?"#97FFD2":"#FFDC89");
            dc.Pop();
        }
    }

    private void PaintEscape(DrawingContext dc,Point at,double size,double pulse)
    {
        // A single suggested step. Other exits stay clickable, and this
        // marker never replaces a warning, the chime or an ability preview.
        double px=Math.Max(1,Math.Round(size/20));
        dc.DrawRectangle(Ink("#BA155844"),null,new Rect(at.X-size*.42,at.Y-size*.42,size*.84,size*.84));
        AimCorners(dc,at,size,.42,"#94FFD7");
        var ink=new MotionInk(dc,px);
        for(int s=-1;s<=1;s+=2)
        {
            var p=at+new Vector(s*px*2.35,s*px*(1.5+Math.Round(pulse)));
            ink.Line(p-new Vector(.45*px*s,2.4*px),p+new Vector(0,px),Mint,2.7);
            ink.Dot(p+new Vector(0,px*3),Snow,2);
        }
    }

    // A small mark inside the same red cell works without a colour key.
    private static void SignatureMark(DrawingContext dc,Point p,double px,int pattern,double pulse)
    {
        var ink=new MotionInk(dc,px);
        double r=px*(2.5+.65*pulse);
        switch(pattern)
        {
            case CaveEncounter.Horns:
                for(int s=-1;s<=1;s+=2)
                {
                    var elbow=p+new Vector(1.3*s*r,.63*r);
                    ink.Line(p+new Vector(0,r),elbow,Gold);
                    ink.Line(elbow,p+new Vector(1.6*s*r,-r),Snow);
                }
                break;
            case CaveEncounter.Crown:
                for(int s=-1;s<=1;s+=2)
                {
                    ink.Line(p-new Vector(0,1.3*r),p+new Vector(r*s,0),Frost);
                    ink.Line(p+new Vector(0,1.3*r),p+new Vector(r*s,0),Snow);
                }
                break;
            case CaveEncounter.Fangs:
                for(int s=-1;s<=1;s++)
                    ink.Line(p+new Vector(s*r,r),p+new Vector(s*r,-r*(s==0?1.6:.6)),s==0?Snow:Gold);
                break;
            case CaveEncounter.Hourglass:
                for(int s=-1;s<=1;s+=2)
                {
                    var end=p+new Vector(s*r,r);
                    ink.Line(end,p-new Vector(s*r,r),Snow);
                    ink.Line(p+new Vector(-r,s*r),p+new Vector(r,s*r),Lilac);
                }
                break;
        }
    }

    // Behind actors, and only on the captured walkable cells. The reply
    // clock is shared with the health meter, counter, dodge and impact cue.
    private void PaintSignature(DrawingContext dc,TurnMotion m,double t,double px)
    {
        double d=t-m.ReplyAt(m.SignatureReply);
        if(d is <0 or >=SignatureDuration || m.From.Footprint==null)return;
        var ink=new MotionInk(dc,px);
        double u=d/SignatureDuration,h=px*(2+11*Arc(.15+.85*Smooth(u)));
        dc.PushOpacity(Math.Min(1,(1-u)*1.8));
        foreach(var cell in m.From.Footprint)
        {
            var at=Arena(cell);
            var foot=at+new Vector(0,px*5);
            switch(m.From.Signature)
            {
                case CaveEncounter.Horns:
                    for(int s=-1;s<=1;s+=2)
                    {
                        var spike=foot+new Vector(s*px*6,-h);
                        ink.Line(foot+new Vector(s*px*3,0),spike,0xb86c50,4);
                        ink.Line(foot+new Vector(s*px*2,0),spike,Gold,1.4);
                        ink.Dot(spike,Snow,2);
                    }
                    break;
                case CaveEncounter.Crown:
                    ink.Ring(foot,px*7,.38,Frost);
                    ink.Line(foot,foot-new Vector(0,h*1.6),Lilac,3);
                    ink.Glint(foot-new Vector(0,h),Frost,1.4);
                    break;
                case CaveEncounter.Fangs:
                    for(int s=-1;s<=1;s++)
                    {
                        var p=foot+new Vector(px*4*s,0);
                        var flame=p+new Vector(px*2*Math.Sin(8*u+s),-h*(s==0?1.35:.81));
                        ink.Line(p,flame,0xff5933,3);
                        ink.Line(p,p+(flame-p)*.71,Gold,1.6);
                        ink.Dot(flame-new Vector(0,px*3),Gold,1.5);
                    }
                    break;
                case CaveEncounter.Hourglass:
                    for(int j=0;j<4;j++)
                    {
                        var v=Polar(Math.PI*(j*.5+u*.88));
                        ink.Line(at+v*px*1.2,at+v*px*(8-4*u),Lilac,1.3);
                        ink.Dot(at+v*px*8,Snow,1.9);
                    }
                    ink.Glint(at,Gold,.9);
                    break;
            }
        }
        dc.Pop();
    }
}
