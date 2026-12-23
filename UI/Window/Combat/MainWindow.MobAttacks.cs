using System.Windows;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;
using static LabyrinthOfAncients.UI.MotionInk;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    // Use the same gold diamond on the source, the highlighted cells
    // and the two HUD cards. It never replaces a normal red warning.
    private static void AttackGem(MotionInk ink,Point at,double size)
    {
        ink.Disc(at,size*1.35,Edge);
        ink.Line(at-new Vector(0,size),at+new Vector(size,0),Gold,1);
        ink.Line(at+new Vector(size,0),at+new Vector(0,size),Gold,1);
        ink.Line(at+new Vector(0,size),at-new Vector(size,0),Gold,1);
        ink.Line(at-new Vector(size,0),at-new Vector(0,size),Gold,1);
        ink.Dot(at,Snow,.8);
    }

    // Reply.Cells is the footprint at the moment of release. The board may
    // already contain a different telegraph by the time the frame is painted.
    private void PaintTechnique(DrawingContext dc,MotionInk ink,EnemyReply reply,Point origin,double lag,double px)
    {
        if(reply.Technique is not {} attack || reply.Cells==null || lag is <-148 or >375)return;
        var point=Arena(reply.At);
        var dir=Direction(origin,point);
        var start=origin-new Vector(0,px*3);
        double t=lag/204;
        switch(attack.Trait)
        {
            case StrikeTrait.Volley:
                foreach(var tile in reply.Cells)
                {
                    var aim=Arena(tile)-new Vector(0,px*2);
                    ink.Arrow(start,aim,(lag+148)/148);
                    if(tile!=reply.At)ink.Spark(aim,t,Gold,3,4);
                }
                break;
            case StrikeTrait.Pierce:
                if(lag is >=-84 and <112)
                {
                    double extension=TurnMotion.Arc((lag+84)/196);
                    var tip=start+dir*((point-start).Length+px*7)*extension;
                    ink.Line(start,tip,Edge,2.7);
                    ink.Line(start,tip,Gold,1.4);
                    ink.Glint(tip,Snow,1.1);
                }
                break;
            case StrikeTrait.Heavy:
                if(t is >=0 and <1)
                {
                    dc.PushOpacity(1-t);
                    ink.Ring(point,(3+16*t)*px,.52,Gold,1.4);
                    foreach(var tile in reply.Cells)
                    {
                        var ground=Arena(tile)+new Vector(0,px*6);
                        ink.Spark(ground,t,Lava,4,7);
                        ink.Line(ground-new Vector(4*px,0),ground+new Vector(4*px,0),Gold);
                    }
                    dc.Pop();
                }
                break;
            case StrikeTrait.Siphon:
                ink.Dart(start,point,(lag+108)/108,Lilac);
                if(reply.Restored>0)
                {
                    ink.Dart(point,start,lag/110,Mint,true);
                    ink.Spark(start,(lag-110)/188,Mint,5);
                    if(lag>=110)
                    {
                        dc.PushOpacity(Math.Min(1,(375-lag)/95));
                        Caption(dc,"+"+reply.Restored,start-new Vector(0,px*(18+(lag-110)*.03)),"#8AFFBD");
                        dc.Pop();
                    }
                }
                break;
            case StrikeTrait.Finisher:
                ink.Rake(point,dir,(lag+75)/183,Lava);
                ink.Rake(point,-dir,(lag+18)/182,Gold);
                break;
            case StrikeTrait.Centre:
                if((point-origin).Length>px*25)ink.Dart(start,point,(lag+108)/108,Lava,true);
                else ink.Sweep(origin,dir,(lag+100)/194,Gold,16);
                if(t is >=0 and <1)
                    foreach(var tile in reply.Cells)ink.Spark(Arena(tile),t,Lava,3,6);
                break;
        }
    }
}
