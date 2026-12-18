using System.Windows;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using static LabyrinthOfAncients.UI.MotionInk;
using static LabyrinthOfAncients.UI.TurnMotion;

namespace LabyrinthOfAncients.UI;

public partial class IsometricRenderer
{
    private void DrawVisualEffects(DrawingContext dc,CombatEngine combat,IReadOnlyList<ActiveVisualEffect> effects)
    {
        if(effects.Count==0)return;
        var grid=combat.Grid;
        double px=grid.TileWidth/32;
        var ink=new MotionInk(dc,px);
        Point At(GridPosition p)=>grid.GridToScreen(p.X,p.Y);
        for(int i=0;i<effects.Count;i++)
        {
            var fx=effects[i];
            if(!fx.Active)continue;
            var e=fx.Event;
            if(!combat.IsPositionVisible(e.From))continue;
            double t=fx.Phase,age=fx.FrameAge;
            var from=At(e.From);
            var to=At(e.To);
            if(e.SourceId is {} originId && poses.TryGetValue(originId,out var source))
            {
                if(e.Kind==VisualEventKind.Projectile)fx.Origin??=source.Shown;
                var originPoint=fx.Origin??source.Shown;
                from=grid.GridToScreen(originPoint.X,originPoint.Y);
                if(e.From==e.To && e.TargetId==null)to=from;
            }
            if(e.TargetId is {} targetId && poses.TryGetValue(targetId,out var recipient))
            {
                // Capture contact in world space. A floating number stays where
                // the hit landed while its target can already be moving away.
                if(age>=fx.Contact)fx.Impact??=recipient.Shown;
                var targetPoint=fx.Impact??recipient.Shown;
                to=grid.GridToScreen(targetPoint.X,targetPoint.Y);
            }
            if(fx.Spell is {} spell)
            {
                if(spell==OracleSpell.EEE_AbyssGaze)
                {
                    to=from;
                    foreach(var cell in grid.GetLineCells(e.From.X,e.From.Y,e.To.X-e.From.X,e.To.Y-e.From.Y,6,false))
                    {
                        if(!combat.IsPositionVisible(cell))break;
                        to=At(cell);
                    }
                }
                else if(!combat.IsPositionVisible(e.To))continue;
                SpellMotion.Draw(dc,spell,from,to,px,t);
                continue;
            }
            if(!combat.IsPositionVisible(e.To))continue;
            var color=BrushFromHex(e.ColorHex);
            int rgb=(color.Color.R<<16)+(color.Color.G<<8)+color.Color.B;
            var hand=from-new Vector(0,px*9);
            var chest=to-new Vector(0,px*9);
            var aim=Direction(hand,chest);
            switch(e.Kind)
            {
                case VisualEventKind.Projectile:
                    double u=Unit(age/fx.Contact);
                    if(fx.Action==HeroAct.Breath)
                    {
                        for(int j=0;j<8;j++)
                        {
                            double travel=(age-j*15)/fx.Contact;
                            if(travel is <0 or >1)continue;
                            var p=hand+(chest-hand)*travel+
                                new Vector(0,Math.Sin(travel*8+j*.8)*px*2);
                            ink.Disc(p,(4-j*.31)*px,j%2==0?Lava:Gold);
                            ink.Dot(p,Snow,2);
                        }
                    }
                    else if(u<1)ink.Dart(hand,chest,u,rgb,fx.Action==HeroAct.Thorn);
                    if(fx.Action==HeroAct.Orb && u<1)
                        ink.Glint(hand+(chest-hand)*u,Lilac,1.3);
                    break;
                case VisualEventKind.Slash:
                    if(e.Sound is "claw" or "maul")ink.Rake(chest,aim,(age-20)/148,Gold);
                    else ink.Sweep(hand,aim,age/182,rgb,Math.Clamp((chest-hand).Length/px*.83,12,24),fx.Second);
                    break;
                case VisualEventKind.Burst:
                    dc.PushOpacity(Math.Min(1,Math.Min(16*t,3*(1-t))));
                    switch(fx.Action)
                    {
                        case HeroAct.Guard:
                            ink.Ring(chest,px*(10+4*Arc(t)),1.02,Frost,1.1);
                            ink.Glint(chest+new Vector(8,-6)*px,Gold,Arc(t)*1.6);
                            break;
                        case HeroAct.Dragon:
                            ink.Spark(chest,t,Lava,13,16);
                            for(int j=-1;j<=1;j+=2)
                                ink.Sweep(chest,new Vector(j,0),t,Gold,14,j<0);
                            break;
                        case HeroAct.Call:
                        case HeroAct.Rise:
                            if(e.Departure is {} origin && combat.IsPositionVisible(origin))
                            {
                                Point exit=At(origin);
                                ink.Ring(exit,(1-t)*px*13,.42,Mint);
                                for(int j=0;j<6;j++)
                                {
                                    double phase=Unit(t*1.7-j*.08);
                                    var p=exit+(to-exit)*phase-new Vector(0,Arc(phase)*17*px);
                                    ink.Dot(p,j%2==0?Snow:Mint,1.5);
                                }
                            }
                            ink.Ring(to,px*(5+10*Arc(t)),.45,Mint);
                            for(int j=-2;j<=2;j++)
                            {
                                double v=(t+j*.2+1)%1;
                                ink.Glint(chest+new Vector(j*5,7-v*19)*px,Mint,Arc(v)*.84);
                            }
                            break;
                        case HeroAct.Roar:
                            for(int j=0;j<2;j++)
                            {
                                double a=Unit(t*1.48-j*.38);
                                ink.Ring(to,px*(5+28*a),.47,j==0?Mint:Gold,1.7*(1-a));
                            }
                            break;
                        case HeroAct.Rush:
                            for(int j=0;j<3;j++)
                            {
                                var p=hand+(chest-hand)*Unit(t*1.5-j*.15);
                                var wing=new Vector(-aim.Y,aim.X)*px*3;
                                ink.Line(p-wing,p+aim*(px*3),Gold);
                                ink.Line(p+wing,p+aim*(px*3),Gold);
                            }
                            break;
                        case HeroAct.Frost:
                        case HeroAct.Volt:
                        case HeroAct.Fire:
                            for(int j=0;j<4;j++)
                            {
                                var p=chest+Polar(j*Math.PI*.5+t*3)*px*(3+11*(1-t));
                                if(fx.Action==HeroAct.Frost)ink.Glint(p,Frost);
                                else if(fx.Action==HeroAct.Volt)
                                {
                                    var corner=p+new Vector(px*4,-px*2);
                                    ink.Line(p,corner,Lilac);ink.Line(corner,corner+new Vector(-px,px*4),Snow);
                                }
                                else ink.Disc(p-new Vector(0,t*8*px),px*1.8,Lava);
                            }
                            break;
                        default:
                            ink.Ring(to-new Vector(0,3*px),px*(5+18*Smooth(t)),.5,rgb,1.8*(1-t)+.3);
                            break;
                    }
                    dc.Pop();
                    break;
                case VisualEventKind.FloatingText:
                    if(e.IsContact && e.Sound!="miss")
                        ink.Spark(chest,age/173,e.Sound=="shield"?Frost:rgb,7,10);
                    if(e.Text.Length==0)break;
                    if(to.X<0 || to.X>board!.Width || to.Y<0 || to.Y>board.Height+px*10)break;
                    var bounds=Readout(e.Text,16,color).Bounds;
                    double w=bounds.Width+9,h=bounds.Height+6;
                    double y=to.Y-Math.Max(42,grid.TileWidth*1.07)-t*35-h/2;
                    var rect=PlaceReadout(barBounds,new Rect(to.X-w/2,y-fx.TextLift,w,h),board.Width);
                    fx.TextLift=Math.Max(fx.TextLift,y-rect.Y);
                    barBounds.Add(rect);
                    var textAt=new Point(rect.X+w/2,rect.Y+h/2);
                    if(t>.68)dc.PushOpacity((1-t)/.32);
                    Label(dc,e.Text,textAt+new Vector(1,1.6),16,Brushes.Black);
                    Label(dc,e.Text,textAt,16,color);
                    if(t>.68)dc.Pop();
                    break;
            }
        }
    }
}
