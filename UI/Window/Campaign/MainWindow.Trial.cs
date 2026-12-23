using System.Windows;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void DrawTrialWarning(DrawingContext dc,CaveEncounter f)
    {
        if(f.TrialDodge() is not {} cell)return;
        var p=Arena(cell);
        double r=Cell*.31;
        var outline=new Pen(Ink("#142739"),5);
        var light=new Pen(Ink("#78FFDD"),2);
        foreach(var pen in new[]{outline,light})
        {
            dc.DrawEllipse(null,pen,p,r,r);
            var joint=new Point(p.X-r*.12,p.Y+r*.32);
            dc.DrawLine(pen,new Point(p.X-r*.5,p.Y-r*.05),joint);
            dc.DrawLine(pen,joint,new Point(p.X+r*.52,p.Y-r*.38));
        }
    }
}
