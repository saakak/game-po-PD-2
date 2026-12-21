#nullable disable
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

internal sealed partial class FieldChecks
{
    private void Lens()
    {
        New("Мечник");
        var field=(Image)w.FindName("Field");
        var frame=(Grid)w.FindName("WorldFrame");
        var value=(Button)w.FindName("ZoomValue");
        Point Roundtrip(Point local)
        {
            var screen=field.TranslatePoint(local,frame);
            var inverse=frame.TranslatePoint(screen,field);
            if((inverse-local).Length>.01)throw new Exception("Zoom inverse");
            return inverse;
        }
        foreach(var (width,height) in new[]{(1120,720),(1920,1080),(1340,840)})
        {
            w.Width=width;w.Height=height;w.UpdateLayout();KeyPress(Key.D0);
            string start=(string)value.Content;
            if(width==1920)Test(start!="100%","fullscreen auto zoom");
            for(int i=0;i<7;i++)KeyPress(Key.Subtract);
            Test(!((Button)w.FindName("ZoomLess")).IsEnabled && value.Content.ToString()!=start,"min zoom");
            Point target=(Point)call("Screen",9d,11d);
            Test(((Landmark)call("PickPlace",Roundtrip(target))).Id=="street","door @ min zoom");
            for(int i=0;i<10;i++)KeyPress(Key.OemPlus);
            Test(!((Button)w.FindName("ZoomMore")).IsEnabled,"max zoom");
            Point centre=(Point)call("Screen",State.X,State.Y);
            Test((field.TranslatePoint(centre,frame)-new Point(frame.ActualWidth/2,frame.ActualHeight/2)).Length<2,"centred");
            Test(((Landmark)call("PickPlace",Roundtrip((Point)call("Screen",9d,11d)))).Id=="street","door @ max zoom");
            Test(State.X==9 && State.Y==7 && State.Minutes==480,"camera only");
            KeyPress(Key.NumPad0);
            Test((string)value.Content==start,"reset");
            Shot("lens-home-"+width);
        }
        Go("Выйти на улицу");
        KeyPress(Key.Add);
        Shot("lens-town");
        Go("Наставница Эйра");Pick("Начать урок");CampaignPlaythrough.Practice(State.Name,key,tick);System.Threading.Thread.Sleep(345);
        Shot("lens-level");Test(((Canvas)w.FindName("Promotion")).Children.Count>1,"level-up and stars");
        Back();Go("Доска заказов");Pick("Принять заказ");Go("Засов заставы");Pick("Поднять засов");Go("Пещера звона");Pick("Войти в пещеру");
        for(int i=0;i<8;i++)KeyPress(Key.Subtract);
        Test(value.Content.ToString()=="100%","cannot zoom below full room");
        var f=Combat;
        foreach(int delta in Enumerable.Range(0,7))
        {
            if(delta>0)KeyPress(Key.Add);
            tick(2);w.UpdateLayout();
            var root=(Grid)w.FindName("Journey");
            Rect Box(string name)
            {
                var node=(FrameworkElement)w.FindName(name);
                return node.TransformToAncestor(root).TransformBounds(new Rect(node.RenderSize));
            }
            Test(Box("WorldFrame")==Box("Promotion") &&
                !Box("ActionDock").IntersectsWith(Box("WorldFrame")) &&
                !Box("HudHeader").IntersectsWith(Box("WorldFrame")),"combat safe area "+value.Content);
            foreach(string id in new[]{"ActionDetail","FoeThreat"})
            {
                var label=(TextBlock)w.FindName(id);
                Test(label.IsVisible && label.ActualHeight>0 && Box(id).Height/label.ActualHeight*label.FontSize>=12.9,
                    "legible "+id+" at "+value.Content);
            }
            foreach(var p in new[]{new GridPosition(0,0),new(11,11),new(0,11),new(11,0),f.Player,f.Enemy.Position,f.Grid.Room.Exit})
            {
                var screen=Roundtrip((Point)call("Arena",p));
                if((GridPosition)call("Aim",screen)!=p)throw new Exception("aim "+p);
            }
        }
        Test(value.Content.ToString()=="150%" && (int)get("battleZoom")==5,"max combat zoom, 49 targets incl. corners");
        Shot("lens-combat");
        KeyPress(Key.D0);Test(value.Content.ToString()=="100%","return to entire room");
        Shot("lens-full-room");
        Test(((Canvas)w.FindName("Promotion")).Children.Count==0,"no overlay in next scene");
        Exit();
    }
}
