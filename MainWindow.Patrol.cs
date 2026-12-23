using System.Windows;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private PatrolHint? patrolHint;
    private GridPosition? patrolCell;
    private long patrolErrorUntil;
    private bool patrolKey;

    // Exactly one gold target. Q prepares the hook, then the enemy
    // takes over the cue. Neither focus nor keyboard bindings change.
    private void MarkPatrolKey(bool on)
    {
        if(patrolKey==on)return;
        patrolKey=on;
        BattleSkill.Style=(Style)FindResource(on?"PatrolAction":"TrailAction");
    }

    private void ShowPatrolAction(CaveEncounter f)
    {
        patrolCell=null;
        if(!f.State.BellCave || f.State.Practice || f.Won || f.State.Hp<=0 || pendingSave)
        {
            MarkPatrolKey(false);
            return;
        }
        // Keep damage, shield feedback and failed clicks visible first. Only
        // suggest a new click once the game can actually accept that input.
        string line=f.Feedback;
        var glyph=HudArt.Sword;
        bool key=false;
        // The separate R card is optional. Do not remove the action and
        // target of the current lesson when the bear dodges a blow.
        if(patrolHint==null && !story.Has("help.off") && !Resolving(f) && !f.Aiming && f.ChimeReady && !story.Has("chime.used") &&
            Environment.TickCount64>=patrolErrorUntil && !f.WindingUp)
        {
            line="R   ·   Верни пойманный удар врагу.";
            glyph=HudArt.Bell;
        }
        else if(!story.Has("help.off") && !Resolving(f) && patrolHint is {} hint)
        {
            patrolCell=hint.Cell;
            if(Environment.TickCount64>=patrolErrorUntil)
            {
                line=hint.Text;
                key=hint.Cell==null && BattleSkill.IsEnabled;
                glyph=hint.Move switch
                {
                    PatrolMove.Walk=>HudArt.Steps,
                    PatrolMove.Shield=>HudArt.Shield,
                    PatrolMove.Hook or PatrolMove.AimHook or PatrolMove.CancelHook=>HudArt.Hook,
                    PatrolMove.Recall or PatrolMove.Call=>HudArt.Paw,
                    _=>HudArt.Sword
                };
            }
        }
        MarkPatrolKey(key);
        if(StatusLine.Text!=line)StatusLine.Text=line;
        if(GoalGlyph.Source!=glyph)GoalGlyph.Source=glyph;
    }

    private void PaintPatrolMark(DrawingContext dc,GridPosition cell,double size)
    {
        var at=Arena(cell);
        bool step=patrolHint?.Move==PatrolMove.Walk;
        double px=Math.Max(2,Math.Round(size/18));
        double bob=px*Math.Round(1+Math.Sin(Seconds*5));
        if(step)
            dc.DrawRectangle(Ink("#44F7B54C"),null,new Rect(at.X-size*.43,at.Y-size*.43,size*.86,size*.86));
        AimCorners(dc,at,size,.43,"#FFE37A");
        // A small stepped chevron, in the same gold as the trail in town.
        // Over an enemy it sits above the head. On floor it points at the dot.
        double y=Math.Round(at.Y-(step?size*.11:size*.85)-bob);
        for(int layer=0;layer<=1;layer++)
        {
            double outline=layer==0?px:0;
            var brush=Ink(layer==0?"#552D29":"#FFDD64");
            for(int i=0;i<3;i++)
            {
                double x=(3-i)*px,top=y-(3-i)*px;
                dc.DrawRectangle(brush,null,new Rect(at.X-x-outline,top-outline,x*2+outline*2,px+outline*2));
            }
        }
    }
}
