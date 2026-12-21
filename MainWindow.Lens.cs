using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    // One world pixel occupies 3 DIPs at 100%. Change only the layout of the
    // drawing surface. WPF inverts it in GetPosition(Field) before hit testing.
    private int streetPixels,battleZoom;
    private double battlePan;
    private CaveEncounter? followed;
    private int lastFocusRow;
    private bool manualPan;
    private (int Size,bool Combat,int Zoom)? lensState;
    private Point ToFrame(Point p)=>new(p.X*WorldScale.ScaleX,p.Y*WorldScale.ScaleY);
    private int AutoPixels=>Math.Clamp((int)Math.Round(Math.Min(WorldFrame.ActualWidth/440,WorldFrame.ActualHeight/215)),3,6);
    private int MinimumPixels=>story.InChambers || story.InPassage?AutoPixels:Math.Max(2,AutoPixels-2);
    private int MaximumPixels=>Math.Max(AutoPixels+2,6);

    private void ApplyZoom()
    {
        if(!activeJourney || WorldFrame.ActualHeight<=0)return;
        bool combat=fight!=null;
        // Explore edge to edge. In combat reserve both rows for controls
        // so the entire tactical grid is clickable even at the smallest size.
        int span=combat?1:3;
        if(Grid.GetRowSpan(WorldFrame)!=span)
        {
            Grid.SetRowSpan(WorldFrame,span);
            Grid.SetRow(WorldFrame,combat?1:0);
            Journey.UpdateLayout();
            cursor=Mouse.GetPosition(Field);
        }
        if(followed!=fight)
        {
            followed=fight;
            manualPan=false;
            lastFocusRow=-1;
            battlePan=0;
        }
        int size=combat?3:Math.Clamp(streetPixels==0?AutoPixels:streetPixels,MinimumPixels,MaximumPixels);
        var next=(size,combat,battleZoom);
        if(next==lensState)return;
        lensState=next;
        double scale=size/3d;
        if(WorldScale.ScaleX!=scale)
        {
            WorldScale.ScaleX=WorldScale.ScaleY=scale;
            WorldFrame.UpdateLayout();
            cursor=Mouse.GetPosition(Field);
        }
        ZoomValue.Content=(combat?100+10*battleZoom:(int)Math.Round(100*scale))+"%";
        ZoomLess.IsEnabled=combat?battleZoom>0:size>MinimumPixels;
        ZoomMore.IsEnabled=combat?battleZoom<5:size<MaximumPixels;
        ZoomValue.ToolTip=combat?"0   ·   Весь зал     ↑ ↓   ·   Обзор":"Масштаб под окно   ·   0";
    }
    private void FrameSizeChanged(object sender,SizeChangedEventArgs e)
    {
        if(!activeJourney || !IsLoaded)return;
        lensState=null;
        ApplyZoom();
    }
    private void WorldWheel(object sender,MouseWheelEventArgs e)
    {
        if(!activeJourney || Shade.IsVisible || e.Delta==0)return;
        ChangeZoom(Math.Sign(e.Delta));e.Handled=true;
    }
    private void ZoomMore_Click(object sender,RoutedEventArgs e)=>ChangeZoom(1);
    private void ZoomLess_Click(object sender,RoutedEventArgs e)=>ChangeZoom(-1);
    private void ZoomDefault_Click(object sender,RoutedEventArgs e)=>ChangeZoom(0);
    private void ChangeZoom(int step)
    {
        if(!activeJourney || Shade.IsVisible)return;
        if(fight is {} f)
        {
            battleZoom=step==0?0:Math.Clamp(battleZoom+step,0,5);
            manualPan=false;
            battlePan=FocusPan(f.Player.Y);
        }
        else
        {
            streetPixels=step==0?0:Math.Clamp((int)Math.Round(WorldScale.ScaleX*3)+step,MinimumPixels,MaximumPixels);
        }
        ApplyZoom();
        if(fight!=null)DrawFight();else DrawProvince(false);
    }
    private double PanLimit=>Math.Max(0,6*Cell+16-Viewport.ActualHeight/2);
    private double FocusPan(double y)=>Math.Clamp((5.5-y)*Cell,-PanLimit,PanLimit);
    private void FollowAction(CaveEncounter f,double dt)
    {
        if(battleZoom==0){battlePan=0;return;}
        if(f.Player.Y!=lastFocusRow)
        {
            manualPan=false;
            lastFocusRow=f.Player.Y;
        }
        int direction=0;
        if(IsActive && IsKeyboardFocusWithin)
        {
            if(Keyboard.IsKeyDown(Key.Up) || Keyboard.IsKeyDown(Key.W))direction++;
            if(Keyboard.IsKeyDown(Key.Down) || Keyboard.IsKeyDown(Key.S))direction--;
        }
        if(direction==0 && Field.IsMouseOver && cursor.X>135 && cursor.X<Viewport.ActualWidth-135)
            direction=cursor.Y<18?1:cursor.Y>Viewport.ActualHeight-18?-1:0;
        if(direction!=0)
        {
            manualPan=true;
            battlePan+=direction*dt*Cell*8;
        }
        if(!manualPan)
        {
            double row=turnMotion is {} motion && motion.Owner==f && motion.Age<motion.Hero.End
                ? motion.Hero.At(motion.Age).Y:f.Player.Y;
            battlePan+=(FocusPan(row)-battlePan)*(1-Math.Exp(-13*dt));
        }
        battlePan=Math.Clamp(battlePan,-PanLimit,PanLimit);
    }
}
