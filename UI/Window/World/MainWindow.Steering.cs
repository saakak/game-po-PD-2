using System.Windows;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Persistence;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private WalkingMode pendingWalking;
    private void CycleWalking_Click(object sender,RoutedEventArgs e)
    {
        ShowWalkingChoice(pendingWalking switch
        {
            WalkingMode.Smart=>WalkingMode.Click, WalkingMode.Click=>WalkingMode.Hold, _=>WalkingMode.Smart
        });
    }

    private void ShowWalkingChoice(WalkingMode mode)
    {
        pendingWalking=mode;
        (WalkingChoice.Content,WalkingHint.Text)=mode switch
        {
            WalkingMode.Click=>("Ходьба   ·   По щелчку     ›","Нажми на землю один раз. Герой обойдёт препятствия и остановится в выбранном месте."),
            WalkingMode.Hold=>("Ходьба   ·   Удержание     ›","Зажми ЛКМ и веди курсор. Отпусти, чтобы остановиться. Короткий клик по объекту — подойти."),
            _=>("Ходьба   ·   Щелчок и удержание     ›","Нажми на точку для обхода препятствий или зажми ЛКМ и веди героя за курсором.")
        };
    }

    private bool pointerDown,steering;
    private Point pressedAt,groundAtPress;
    private Landmark? pressedPlace;
    private double pressTime;

    private Point FloorAt(Point pos) => new(story.StreetX(story.GroundX(camera.X)+(pos.X-Viewport.ActualWidth/2)/TileSize),
        camera.Y+(pos.Y-ViewCentreY)/TileSize);

    // Keep the original world point for a tap. When dragging, recompute the
    // direction from the on-screen hero after every camera update.
    private bool StartPointer(Point pos,double now)
    {
        EndPointer(false);
        route.Clear();destination=null;
        cursor=pressedAt=pos;
        pressedPlace=PickPlace(pos);
        groundAtPress=FloorAt(pos);
        pointerDown=true;
        pressTime=now;
        if(settings.Walking==WalkingMode.Click)EndPointer(true);
        else if(settings.Walking==WalkingMode.Hold && pressedPlace==null)steering=true;
        return pointerDown;
    }

    private Vector? SteerPointer(double now,double budget)
    {
        if(!pointerDown)return null;
        if(!steering && (now-pressTime>=.15 || (cursor-pressedAt).LengthSquared>=36))steering=true;
        if(!steering)return null;
        Vector delta=story.Between(Traveller,FloorAt(cursor));
        double distance=delta.Length;
        const double stop=.14;
        if(distance<=stop)return new Vector();
        // Ease in the last few pixels. The camera lags by a fraction of a
        // second, so pointing back at the hero must not produce oscillation.
        return delta*(Math.Min(distance-stop,budget*Math.Min(1,(distance-stop)/.55))/distance);
    }

    private void FieldRelease(object sender,MouseButtonEventArgs e)
    {
        if(!pointerDown)return;
        e.Handled=true;
        EndPointer(true);
    }

    private void FieldLostCapture(object sender,MouseEventArgs e)=>EndPointer(false);

    private void EndPointer(bool released)
    {
        if(!pointerDown)return;
        bool tap=released && !steering && activeJourney && fight==null && !Shade.IsVisible;
        pointerDown=steering=false;
        var target=pressedPlace;
        pressedPlace=null;
        if(Field.IsMouseCaptured)Field.ReleaseMouseCapture();
        if(!tap)return;
        if(target!=null)WalkTo(PositionOf(target),target);
        else if(settings.Walking!=WalkingMode.Hold)
        {
            // A click on a walkable tile next to a wall may be too close for
            // the actor's feet. Only fall back to that same tile if it is free.
            var goal=groundAtPress;
            if(!navigation.CanStand(story,goal))
                goal=new Point(WorldNavigation.Cell(goal.X),WorldNavigation.Cell(goal.Y));
            WalkTo(goal,null);
        }
    }
}
