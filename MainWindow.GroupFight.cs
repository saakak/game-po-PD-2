using System.Windows;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;
using static LabyrinthOfAncients.UI.TurnMotion;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void AimCorners(DrawingContext dc,Point centre,double cell,double radius,string tint)
    {
        var pen=new Pen(Ink(tint),Math.Max(2,cell/20));
        for(int x=-1;x<=1;x+=2)
        for(int y=-1;y<=1;y+=2)
        {
            var corner=centre+new Vector(x*radius*cell,y*radius*cell);
            dc.DrawLine(pen,corner,corner-new Vector(x*cell*.18,0));
            dc.DrawLine(pen,corner,corner-new Vector(0,y*cell*.18));
        }
    }

    // Include reinforcements when sorting the interpolated
    // feet in depth order. Actor identity never depends on that display order.
    private void DrawGroup(DrawingContext dc,CaveEncounter f,TurnMotion? m,double t,Point player,
        double px,double pulse,Action<Point,double,string> light)
    {
        double c=Cell;
        Point body(EnemyBase u)=>m==null?Arena(u.Position):ProjectStep(m.PathOf(u).At(t));
        var target=body(m?.Focus??f.Enemy);
        var paw=CompanionPosition(f,m,t);
        var dir=MotionInk.Direction(player,target);
        var bearAim=m?.CompanionTarget is {} chosen ? body(chosen):target;
        Span<(double Depth,int Which)> order=stackalloc (double,int)[f.Foes.Count+2];
        int n=0;
        order[n++]=(player.Y,-1);
        if(paw.HasValue)order[n++]=(paw.Value.Y,-2);
        for(int i=0;i<f.Foes.Count;i++)
        {
            var unit=f.Foes[i];
            if(!unit.IsAlive && (m==null || m.DeathTime(unit)<0 || t>=m.DeathTime(unit)+228))continue;
            order[n++]=(body(unit).Y,i);
        }
        for(int i=1;i<n;i++)
        {
            var pair=order[i];
            int j=i;
            while(j>0 && order[j-1].Depth>pair.Depth){order[j]=order[j-1];j--;}
            order[j]=pair;
        }

        if(!f.Won)
        {
            var hover=Aim(cursor);
            bool inspectCell=!f.Aiming && f.OpponentAt(hover)==null && f.Marked(hover);
            if(inspectCell)
            {
                foreach(var unit in f.Foes)
                    if(f.Affects(unit,hover))AimCorners(dc,body(unit),c,.46,"#FFFFBD");
            }
            else if(!f.ChimeAim)AimCorners(dc,body(f.Enemy),c,.46,f.Aiming?"#7EFFF0":"#FFD97E");
        }
        for(int k=0;k<n;k++)
        {
            int id=order[k].Which;
            if(id==-1){PaintHeroAction(dc,f,m,t,player,dir,px);continue;}
            if(id==-2){PaintBearAction(dc,f,m,t,paw!.Value,bearAim,px);continue;}
            var unit=f.Foes[id];
            bool resonating=id==0 && f.Resonating;
            bool raised=f.Intent(unit).Strike.HasValue && (m==null || t>=m.ReturnHit+119 || f.Aiming);
            var p=body(unit);
            double vanish=unit.IsAlive?0:Smooth((t-m!.DeathTime(unit))/225);
            bool enters=m!=null && unit==f.ArrivedThisTurn && t<310;
            double entry=enters?Smooth((t-45)/265):1;
            if(enters)
            {
                var outwards=f.Grid.Room.ExitNormal;
                double away=c*(1-entry)*.44;
                p+=new Vector(outwards.X*away,outwards.Y*away);
                light(p,c*1.12,"#85F89758");
                dc.PushOpacity(entry);
            }
            if(m!=null)
            {
                for(int j=0;j<m.Replies.Length;j++)
                {
                    if(m.Replies[j].Source!=unit)continue;
                    double age=t-m.ReplyAt(j);
                    double swing=CaveEncounter.Shoots(unit)?0:Arc((age+87)/175);
                    p+=MotionInk.Direction(p,Arena(m.Replies[j].At))*(px*(swing*3.4-Arc((age+152)/65)));
                }
                p+=MotionInk.Direction(player,p)*(px*2.7*m.Recoil(unit,t));
                p+=new Vector(0,vanish*px*4);
            }
            if(vanish>0)dc.PushOpacity(1-vanish);
            dc.DrawEllipse(Ink("#8D201B27"),null,p+new Vector(0,px*6),px*8,px*2);
            if(resonating)light(p,c*1.52,f.InMine?"#79A369EF":"#88FF754F");
            PaintOpponent(dc,f,unit,p,player,px,pulse,m,t,raised);
            if(vanish>0)dc.Pop();
            if(enters)dc.Pop();
        }

        if(m!=null)
        {
            PaintContact(dc,f,m,t,player,target,paw,px);
            var ink=new MotionInk(dc,px);
            for(int j=0;j<m.Replies.Length;j++)
            {
                var hit=m.Replies[j];
                var point=Arena(hit.At);
                var from=body(hit.Source);
                var v=MotionInk.Direction(from,point);
                double lag=t-m.ReplyAt(j);
                PaintTechnique(dc,ink,hit,from,lag,px);
                if(lag is >-148 and <225)
                {
                    if(hit.Technique==null)
                    {
                        if(CaveEncounter.Shoots(hit.Source))ink.Arrow(from-new Vector(0,px*3),point,(lag+148)/148);
                        else if((from-point).Length>px*25)ink.Dart(from-new Vector(0,px*3),point,(lag+74)/74,MotionInk.Lava);
                    }
                    if(hit.Result==StrikeResult.Miss)ink.Rake(point,v,(lag+40)/196,MotionInk.Frost);
                    else ink.Spark(point-v*px*3,lag/190,hit.Result==StrikeResult.Block?MotionInk.Gold:MotionInk.Lava,9);
                }
                if(hit.Counter>0 && lag is >70 and <290)
                {
                    ink.Sweep(player,-v,(lag-72)/155,MotionInk.Gold,16,true);
                    ink.Spark(from,(lag-CounterDelay)/147,MotionInk.Gold);
                }
                if(lag is >=0 and <470)
                {
                    string label=hit.Result switch {StrikeResult.Hit when hit.Lost==0=>"Спасён",StrikeResult.Block when hit.Lost==0=>"Блок",StrikeResult.Block=>$"Блок −{hit.Lost}",StrikeResult.Miss=>"Мимо",_=>$"−{hit.Lost}"};
                    dc.PushOpacity(Math.Min(1,(470-lag)/136));
                    Caption(dc,label,point-new Vector(0,c*.83+lag*.21),hit.Result==StrikeResult.Block?"#FFDB70":hit.Result==StrikeResult.Miss?"#A5F0FF":"#FF927A");
                    dc.Pop();
                }
            }
        }

        foreach(var unit in f.Foes)
        {
            var pos=body(unit);
            int life=m?.LifeOf(unit,t)??Math.Max(0,(int)unit.CurrentHp);
            if(life<=0)
            {
                if(m!=null && m.DeathTime(unit)>=0)
                    new MotionInk(dc,px).Spark(pos,(t-m.DeathTime(unit)-18)/213,MotionInk.Gold,8);
                continue;
            }
            bool selected=unit==f.Enemy;
            double width=Math.Round(c*.68);
            var baseAt=Pixel(pos+new Vector(-width/2,c*.37));
            double hp=Math.Max(1,Math.Round(width*life/unit.EffectiveMaxHp));
            dc.DrawRectangle(Ink("#271827"),null,new Rect(baseAt.X-2,baseAt.Y-2,width+4,7));
            dc.DrawRectangle(Ink(selected?"#FFCC62":"#FF6759"),null,new Rect(baseAt.X,baseAt.Y,hp,3));
            if(f.Intent(unit).Strike.HasValue)
            {
                var left=baseAt+new Vector(-5,-1);
                dc.DrawRectangle(Ink("#FFDD75"),null,new Rect(left.X-2,left.Y-8,3,7));
                dc.DrawRectangle(Ink("#FFDD75"),null,new Rect(left.X-2,left.Y+1,3,3));
            }
        }

        // Draw the overlap on the victim, irrespective of how many distinct
        // cells the attackers originally aimed at. Keep paws clear of the rim.
        Rect lastCount=Rect.Empty;
        void ShowThreat(GridPosition at,bool bear)
        {
            int count=f.MarkCount(at);
            if(count==0)return;
            var p=Arena(at);
            double r=c/2-2;
            if(bear || count>1)
            {
                var pen=new Pen(Ink(count>1?"#FFFFB2":"#FF9D59"),3);
                foreach(int d in new[]{-1,1})
                {
                    var corner=p+new Vector(d*r,r);
                    dc.DrawLine(pen,corner,corner-new Vector(d*c*.22,0));
                    dc.DrawLine(pen,corner,corner-new Vector(0,c*.18));
                }
            }
            if(count<=1 || m is {Replies.Length:>0} && t<m.ReplyAt(m.Replies.Length-1)+328 ||
                m!=null && t<(bear?m.Bear:m.Hero).End)return;
            // A second row of enemies can stand directly behind the player.
            // Keep the text out of their silhouettes and clear of Morosh.
            double high=c*(bear && story.BearStage>=2?1.57:1.04)+8;
            ReadOnlySpan<Vector> offsets=[
                new(0,-high),new(-c*.92,-c*.72),new(c*.92,-c*.72),new(0,c*.55)];
            foreach(var offset in offsets)
            {
                var point=p+offset;
                var box=new Rect(point.X-18,point.Y-3,36,25);
                if(box.Top<8 || box.Left<0 || box.Right>Viewport.ActualWidth ||
                   box.Bottom>Viewport.ActualHeight || lastCount.IntersectsWith(box))continue;
                bool obscures=false;
                for(int j=0;j<f.Foes.Count;j++)
                {
                    var foe=f.Foes[j];
                    if(!foe.IsAlive)continue;
                    var actor=body(foe);
                    bool large=foe==f.Leader && f.IsKeeper;
                    double w=c*(large?.81:.54),h=c*(large?1.25:.84);
                    if(!box.IntersectsWith(new Rect(actor.X-w,actor.Y-h,w*2,h+c*.41)))continue;
                    obscures=true;
                    break;
                }
                if(obscures)continue;
                if(bear && box.IntersectsWith(new Rect(player.X-c*.59,player.Y-c*.82,c*1.18,c*1.24)))continue;
                if(!bear && paw is {} companion && box.IntersectsWith(
                    new Rect(companion.X-c*.76,companion.Y-c*1.38,c*1.52,c*1.8)))continue;
                lastCount=Caption(dc,"×"+count,point,"#FFCB77");
                break;
            }
        }
        if(!f.Won)
        {
            ShowThreat(f.Player,false);
            if(f.Deployed)ShowThreat(f.Bear!.Position,true);
        }
        if(f.Won && (m==null || !m.Clearing || t>=m.KillAt+228))PaintExitGuide(dc,f);
    }
}
