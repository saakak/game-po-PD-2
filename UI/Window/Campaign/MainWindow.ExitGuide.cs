using System.Windows;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private CaveEncounter? guideRoom;
    private GridPosition guideOrigin;
    private List<GridPosition>? gateRoute;
    private Rect gateSign=Rect.Empty;
    private bool gateOffscreen;

    private void PaintExitGuide(DrawingContext dc,CaveEncounter f)
    {
        if(!ReferenceEquals(guideRoom,f) || guideOrigin!=f.Player)
        {
            guideRoom=f;
            guideOrigin=f.Player;
            gateRoute=null;
        }
        var room=f.Grid.Room;
        var gate=ArchBounds(f);
        double height=Viewport.ActualHeight,mid=gate.X+gate.Width/2;
        double centre=gate.Y+gate.Height/2;
        string title=f.InMine && !f.IsKeeper?"Подъёмник":"Выход";
        gateOffscreen=centre<4 || centre>height-4;
        if(!gateOffscreen)
        {
            // Keep the text out of the landing cell and away from the head
            // of a character on the south threshold.
            var label=room.ExitNormal.X==0
                ?new Point(GatePanel(f).Right+51,Math.Clamp(centre-9,6,height-26))
                :new Point(mid,gate.Top<32?gate.Bottom+5:gate.Top-26);
            gateSign=Caption(dc,title,label,"#A6FFDC");
            return;
        }

        // At tactical zoom the entire width is still visible. Find the
        // actual path crossing the top/bottom edge, including the last step
        // through the opening. The poster must never point through masonry.
        if(gateRoute==null)
        {
            gateRoute=f.ClearedRoute(room.Exit);
            if(gateRoute.Count==0 && !f.CanExit)return;
            gateRoute.Add(room.Exit);
            gateRoute.Add(room.ExitWall);
        }
        bool up=centre<4;
        double top=up?7:height-27;
        double x=mid;
        var previous=Arena(guideOrigin);
        foreach(var cell in gateRoute)
        {
            var next=Arena(cell);
            if(up?previous.Y>=0 && next.Y<0:previous.Y<=height && next.Y>height)
            {
                x=next.X;
                break;
            }
            previous=next;
        }
        double labelX=x;
        if(room.Chest is {} chest)
        {
            var p=Arena(chest);
            if(Math.Abs(p.X-x)<Cell*.6+60 && Math.Abs(p.Y-top-10)<Cell*.55+16)
                labelX+=(x>Viewport.ActualWidth/2?-1:1)*(Cell+66);
        }
        gateSign=Caption(dc,(up?"↑  ":"↓  ")+title,new Point(labelX,top),"#A6FFDC");
    }
}
