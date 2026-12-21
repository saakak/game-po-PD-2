#nullable disable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Persistence;

internal sealed partial class FieldChecks
{
    private void FreeWalking()
    {
        Point Where()=>new(State.X,State.Y);
        Point Screen(double x,double y)=>(Point)call("Screen",x,y);
        bool Press(Point point,bool held=false)=>(bool)call("StartPointer",point,
            System.Diagnostics.Stopwatch.GetTimestamp()/(double)System.Diagnostics.Stopwatch.Frequency-(held?1:0));
        var world=(Image)w.FindName("Field");
        void Release()
        {
            if(!(bool)get("pointerDown"))return;
            var up=new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left)
                {RoutedEvent=UIElement.MouseLeftButtonUpEvent};
            world.RaiseEvent(up);
            Test(up.Handled && !(bool)get("pointerDown"),"WPF left release handled");
        }
        void Move(int frames){for(int j=0;j<frames;j++)call("MoveWorld",new Vector(),.04);}
        void Settings(WalkingMode expected,bool save)
        {
            KeyPress(Key.Escape);Pick("Звук и настройки");
            var toggle=(Button)w.FindName("WalkingChoice");
            toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Test((WalkingMode)get("pendingWalking")==expected,"preview "+expected);
            if(save)
            {
                call("SaveSettings_Click",null,new RoutedEventArgs());
                Test(new SaveService().LoadSettings().Walking==expected,"persistent "+expected);
            }
            call("ExitSettings_Click",null,new RoutedEventArgs());
            Back();
        }
        New("Мечник");
        var prompt=(Viewbox)w.FindName("FirstSteps");
        void Tip(string name)=>Test(prompt.IsVisible && (string)get("shownTip")=="help."+name,"tutorial "+name);
        Tip("home");Shot("first-steps");
        string Prompt()=>((TextBlock)w.FindName("TipBody")).Text;
        Settings(WalkingMode.Click,true);Test(Prompt().Contains("путь") || Prompt().Contains("для пути"),"click help on save");
        Settings(WalkingMode.Hold,true);Test(Prompt().Contains("Удерживай"),"hold help on save");
        Settings(WalkingMode.Smart,true);Test(Prompt().Contains("зажми"),"combined help on save");
        KeyPress(Key.H);Shot("first-guide");
        Pick("Выключить подсказки");Reload();
        Test(!prompt.IsVisible && State.Has("help.off"),"tips preference persists");
        KeyPress(Key.H);Pick("Включить подсказки");Tip("home");
        ((Button)w.FindName("GotIt")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Reload();Test(!prompt.IsVisible,"one-time tip acknowledgement");
        Go("Выйти на улицу");Tip("eira");Shot("first-street");
        var nav=(WorldNavigation)get("navigation");
        var settings=(GameSettings)get("settings");
        Test(settings.Walking==WalkingMode.Smart && Where()==new Point(8,24),"combined default");
        var target=new Point(10.375,26.375);
        Test(Press(Screen(target.X,target.Y)),"capture ground");
        Release();Move(1);
        Test(State.X>8 && Math.Abs(State.X-8-(State.Y-24))<1e-6,"first step 45 degrees");
        Hike();Reload();
        Test((Where()-target).Length<1e-6,"precise tap position persisted");
        var start=Where();
        Press(Screen(State.X+5,State.Y-2),true);Move(6);
        var delta=Where()-start;
        Test(delta.X>.3 && delta.Y<-.12 && (bool)get("steering"),"hold, arbitrary heading");
        double gait=(double)get("walkCycle");
        Release();start=Where();Move(1);
        Test(start==Where() && (double)get("plantTime")>0,"settling feet stay on the clicked ground");
        Move(5);
        Test((double)get("plantTime")==0 && (double)get("walkCycle")==gait,"standing still makes no extra footstep");
        Test(start==Where(),"release cancels motion");
        // A rapid drag past the slop threshold before the 150 ms deadline
        // starts steering, even if it began over a clickable door or NPC.
        var position=typeof(LabyrinthOfAncients.MainWindow).GetField("cursor",
            System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        Press(Screen(8,22));position.SetValue(w,Screen(State.X+3,State.Y+1));Move(2);
        Test((bool)get("steering") && Where().X>start.X && Where().Y>start.Y,"drag cancels pending door");
        var turn=Where();
        position.SetValue(w,Screen(turn.X-1,turn.Y+3));Move(2);
        Test(Where().X<turn.X && Where().Y>turn.Y,"steering changes heading while held");
        world.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice,Environment.TickCount){RoutedEvent=Mouse.LostMouseCaptureEvent});
        start=Where();Move(8);
        Test(!(bool)get("pointerDown") && start==Where() && State.Region=="Долина","lost capture clears drag and pending tap");
        Press(Screen(State.X+1,State.Y+2),true);Move(2);KeyPress(Key.M);
        Test(!(bool)get("pointerDown") && AtlasShown,"atlas cancels steering");
        KeyPress(Key.M);start=Where();Move(4);
        Test(start==Where(),"no movement on return");
        Settings(WalkingMode.Click,false);
        Test(settings.Walking==WalkingMode.Smart,"settings cancel");
        Settings(WalkingMode.Click,true);
        Test(!Press(Screen(8,24)),"instant click mode");
        Hike();Test(Where()==new Point(8,24),"click to walk");
        Settings(WalkingMode.Hold,true);
        Press(Screen(8,16),true);Move(48);Release();
        Test(State.Y>=21.75 && State.Y<22 && nav.CanStand(State,Where()),"held against house");
        Walk(8,24);Press(Screen(8,22));Release();Hike();
        Test(State.Region=="Дом" && nav.CanStand(State,Where()),"door tap in hold mode");
        Go("Выйти на улицу");Walk(8,24);
        Press(Screen(12,20),true);Move(45);Release();
        Test(nav.CanStand(State,Where()) && !VelisQuarter.Cottage.Contains(WorldNavigation.Cell(State.X),WorldNavigation.Cell(State.Y)),
            "diagonal hold cannot enter cottage");
        Settings(WalkingMode.Smart,true);
        Go("Наставница Эйра");Back();Go("Кузница Торна");Back();
        Walk(13,17);Walk(4,17);Walk(4,22);Walk(8,24);
        Exit();
    }
}
