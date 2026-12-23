#nullable disable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using LabyrinthOfAncients;
using LabyrinthOfAncients.Engine;

internal sealed partial class FieldChecks
{
    private void WorldChartRun()
    {
        Panel Row(string id)=>Options.Children.OfType<Panel>().Single(p=>Equals(p.Tag,id));
        Canvas Surface()=>(Canvas)Options.Children.OfType<Border>().Select(b=>b.Child).OfType<Viewbox>().Single().Child;
        Canvas Map()=>(Canvas)Surface().Children[0];
        Matrix View()=>Map().RenderTransform.Value;
        Point Feet()=>new(State.X,State.Y);
        Point Pixel(Point p)
        {
            var dot=WorldChart.Project(State.Region,p);
            return new Point(2*dot.X,2*dot.Y);
        }
        void PickTile(Point p)=>((MainWindow.ChartCamera)Surface().DataContext).SelectAt(View().Transform(Pixel(p)));
        PointCollection Trace()=>Map().Children.OfType<Polyline>().Single(p=>Equals(p.Tag,"world.route")).Points;
        Button Find(string id)
        {
            var tabs=Row("atlas.tabs").Children.OfType<Button>();
            var action=tabs.FirstOrDefault(b=>Equals(b.Tag,"world."+id));
            return action??Row("world.selection").Children.OfType<Button>().Concat(Map().Children.OfType<Button>())
                .Single(b=>Equals(b.Tag,"world."+id));
        }
        string Info(string id)=>Row("world.selection").Children.OfType<StackPanel>().Single().Children.OfType<TextBlock>()
            .Single(e=>Equals(e.Tag,"world."+id)).Text;
        void CheckSigns(string phase)
        {
            var layer=Map();
            var boxes=new Dictionary<string,Rect>();
            foreach(var e in layer.Children.OfType<FrameworkElement>()
                .Where(e=>e.IsVisible && (e is Button || Equals(e.Tag,"world.hero")) &&
                    !Equals(e.Tag,"world.ship") && !Equals(e.Tag,"world.marker")))
            {
                var box=e.TransformToAncestor(layer).TransformBounds(new Rect(e.RenderSize));
                foreach(var other in boxes)
                    if(other.Value.IntersectsWith(box))
                        throw new Exception($"Overlapping chart signs in {phase}: {other.Key} and {e.Tag}");
                boxes.Add((string)e.Tag,box);
            }
            Test(boxes.Count>=8,"separate signs · "+phase+" · "+boxes.Count);
        }
        void Hit(string id)
        {
            var b=Find(id);
            if(!b.IsVisible || !b.IsEnabled || !b.Focusable)throw new Exception("Unavailable chart action "+id+" · "+b.Content);
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            tick(2);
        }
        void CheckView(string title)
        {
            var scroll=(ScrollViewer)w.FindName("SheetScroll");
            var area=new Rect(scroll.RenderSize);
            bool Visible(FrameworkElement e)=>area.Contains(e.TransformToAncestor(scroll).TransformBounds(new Rect(e.RenderSize)));
            var dot=Map().Children.OfType<Grid>().Single(c=>Equals(c.Tag,"world.hero"));
            Point centre=new(Canvas.GetLeft(dot)+dot.Width/2,Canvas.GetTop(dot)+dot.Height/2);
            var expected=State.Region=="Дом"?WorldChart.Project(WorldChart.Valley,new Point(VelisQuarter.Home,VelisQuarter.Door)):default;
            var at=State.Region=="Дом"?new Point(2*expected.X,2*expected.Y):Pixel(Feet());
            Test(AtlasShown && Surface().ClipToBounds && (centre-at).Length<.01,title+" · actual position");
            Test(Visible(Find("walk")) && Visible(Find("close")) && Visible(Surface()) &&
                Options.Children.OfType<Panel>().Where(p=>Equals(p.Tag,"atlas.express")).All(Visible),
                title+" · map, controls and fare in viewport");
        }
        void Open(Point at)
        {
            if(AtlasShown)KeyPress(Key.M);
            State.RoadDestination=null;
            call("PlaceTraveller",at);tick(2);
            KeyPress(Key.M);
            if(State.Road!=null)Hit("open");
            CheckView(State.Road?.Location(State.X)??State.Region);
        }
        w.Width=w.MinWidth;w.Height=w.MinHeight;
        New("Мечник");KeyPress(Key.M);
        Shot("world-home");
        CheckView("home");
        Hit("pier");
        Test((string)Find("walk").Content=="К двери" && Trace().Count==0,"no indoor route drawn on the sea");
        Hit("walk");Hike();
        Test(State.Overland && !AtlasShown,"map exits through real door");
        Teach();
        KeyPress(Key.M);
        Shot("world-start");
        CheckView("Velis");
        string initial=State.Snapshot();
        Test(!Find("forge").IsVisible && !Map().Children.OfType<Button>().Any(b=>Equals(b.Tag,"world.crypt")),
            "distant services and unexplored dungeon hidden");
        ((MainWindow.ChartCamera)Surface().DataContext).SelectAt(new Point(476,100));
        Test(Info("name").StartsWith("Тарва"),"click town miniature");
        Hit("post.tarva");
        Test((string)Find("walk").Content=="К заставе" && Trace().Count>1,"west checkpoint first");
        Hit("post.irden");
        Test(Info("info").Contains("ранг D"),"eastern rank before crossing");
        Hit("ship");
        Test((string)Find("walk").Content=="К заставе" && State.Snapshot()==initial,"preview is free");
        Hit("locate");Test(View().M11>1,"centre hero");
        Hit("forge");Test(Info("info").Contains("продажа") && Trace().Count>1,"sell at the smith");
        CheckSigns("near home");
        Hit("goal");Shot("world-objective");
        Hit("reset");Hit("plus");Hit("plus");Hit("plus");Hit("plus");
        Test(View().M11==3 && !Find("plus").IsEnabled,"zoom bounds");
        CheckSigns("3x services");
        Hit("minus");Hit("reset");
        Test(View().IsIdentity && !Find("minus").IsEnabled,"whole chart fits again");
        ((MainWindow.ChartCamera)Surface().DataContext).SelectAt(new Point(888,267));
        Test(!Find("walk").IsEnabled && !Find("flag").IsVisible && Info("name")=="Море","sea cannot be marked");
        Hit("post.tarva");Hit("walk");Hike();
        Test(!State.Has("door") && State.X<57,"back at the physical gate");
        Pick("Поднять засов");
        var a=new Point(51,24);
        Open(a);Hit("post.irden");
        CheckSigns("revealed entrances");
        Test((string)Find("walk").Content=="К воротам" && Info("info").Contains("ранг D"),"town rank stops at gate");
        PickTile(new Point(161,25));
        Test(!Find("walk").IsEnabled && !Find("flag").IsVisible,"rank cannot be bypassed with a ground pin");
        Hit("post.tarva");
        Test(Info("name").Contains("мин") && Trace().Count>45,"first tract has measured duration and trace");
        Shot("world-tarva-small");
        w.Width=1340;w.Height=840;tick(4);
        CheckView("resized");
        Hit("ship");Test(Info("info").Contains("Таль"),"ferry unlock explained");
        Shot("world-crossing");
        var flag=new Point(48,25);
        Hit("locate");PickTile(flag);Hit("flag");
        Test((Point)call("SavedMark")==flag && Find("marker").IsVisible,"flag under zoom");
        Shot("world-flag");
        Hit("close");Reload();KeyPress(Key.M);
        Hit("marker");Hit("walk");Hike();
        Test(State.Between(Feet(),flag).Length<.1 && (Point)call("SavedMark")==flag,"walk to saved flag");
        KeyPress(Key.M);Hit("marker");Hit("flag");Hit("close");Reload();
        Test(call("SavedMark")==null,"removed flag survives restart");

        // Late-game fixtures exercise both continuous 2,048-cell roads and
        // a revealed set of dungeons independently of the starting quest.
        State.Rank=2;
        State.Flags.Add("watch.taken");
        foreach(var site in State.Routes)State.Flags.Add("map."+site.Id);
        Open(a);Hit("post.irden");
        var full=Trace();
        Test(full.Count>100 && Highway.Both.All(h=>full.Any(p=>WorldChart.Crossing(p.X/2)==h))
            && Info("info").Contains("Тарву") && Info("name").Contains("мин"),"both tracts on one itinerary");
        Shot("world-irden");
        Hit("locate");Hit("plus");CheckSigns("late services");
        foreach(string id in new[]{"home","board","guild","mentor","lake","forge","exchange","grocer","inn",
            "atelier","masters","tutor","irdenBoard"})
        {
            Hit(id);
            Test(Find("walk").IsEnabled && Info("name").Length>0,"action for "+id);
        }
        Hit("forge");Hit("walk");Hike();
        Test(!AtlasShown && ((Grid)w.FindName("Shade")).IsVisible &&
            ((TextBlock)w.FindName("SheetTitle")).Text.Contains("Торн"),"real smith interaction from overview");
        Back();
        foreach(var leg in Highway.Both)
        {
            int x=leg.First+815;
            var pos=new Point(x,leg.Centre(x));
            Open(pos);
            Hit(PostHouse.Stops[leg.Index+1].Id);
            Shot("world-road-"+leg.Index);
            var stop=new Point(x+23,leg.Centre(x+23));
            Hit("locate");PickTile(stop);Hit("flag");
            Test((Point)call("SavedMark")==stop && Info("info").Contains(leg.Title),"pin on "+leg.Title);
            Hit("close");Reload();KeyPress(Key.M);Hit("open");Hit("marker");Hit("walk");Hike();
            Test(State.Between(Feet(),stop).Length<.1 && (Point)call("SavedMark")==stop,"recover road marker "+leg.Title);
        }
        // Use the ordinary quest and fare. The sea lane is never a
        // walkable shortcut, even when selected while standing on a dock.
        Open(new Point(100,26));
        void SeaLeg(string id,string action,string option)
        {
            if(!AtlasShown)KeyPress(Key.M);
            Hit(id);Test((string)Find("walk").Content==action,"chart directs "+action);
            Hit("walk");Hike();
            Pick(option);
        }
        SeaLeg("pier","К причалу","Взяться за огни");
        SeaLeg("ship","На склад","Взять янтарное");
        SeaLeg("pier","К створу","Зажечь западный");
        SeaLeg("ship","К причалу","Получить плату за огни");
        int fare=State.Coins;
        SeaLeg("pier","К причалу","Отплыть в Лиор");
        Reload();Test(State.Overseas && State.Coins==fare-Tideway.Fare,"ship fare exactly once");
        KeyPress(Key.M);CheckView("Лиор");Hit("post.velis");
        Test((string)Find("walk").Content=="К шхуне" && Info("info").Contains("оплачен") &&
            call("SavedMark")==null,"return via ship, separate pins by region");
        Shot("world-lior");
        Hit("locate");CheckSigns("Lior at port");
        foreach(string id in new[]{"chart","bunk","shells","fireglass","salter"})
        {
            Hit(id);Test(Find("walk").IsEnabled,"reachable on Lior "+id);
        }
        Hit("local");Test(Pins().Any(b=>Equals(b.Tag,"pier")),"island detail sheet");
        Hit("open");
        SeaLeg("post.tarva","К шхуне","Вернуться в Тарву");
        Reload();
        Test(State.Overland && State.Coins==fare-Tideway.Fare && call("SavedMark") is Point land &&
            Highway.At(land.X)==Highway.Rune,"paid return and flag restored on mainland");
        Exit();
    }
}
