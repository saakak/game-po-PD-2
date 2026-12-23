#nullable disable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Diagnostics;
using LabyrinthOfAncients;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

internal sealed partial class FieldChecks
{
    private void RoadAtlas()
    {
        ExpressRoads();
        New("Мечник");
        State.Region="Долина";
        State.Flags.Add("awake");
        var valley=new SurveyGrid(State.Region);
        Panel Row(string id)=>Options.Children.OfType<Panel>().Single(p=>Equals(p.Tag,id));
        Button Station(int i)=>Row("atlas.stations").Children.OfType<Button>().Single(b=>Equals(b.Tag,PostHouse.Stops[i].Id));
        Canvas Strip()=>(Canvas)Row("atlas.stations").Children.OfType<Viewbox>().Single().Child;
        Canvas Local()=>Strip().Children.OfType<Canvas>().Single(c=>Equals(c.Tag,"atlas.local"));
        TextBlock RouteText()=>(TextBlock)Strip().Children.OfType<Viewbox>().Single().Child;
        string Caption()=>RouteText().Text;
        string Card(Button station,string tag)=>((StackPanel)station.Content).Children.OfType<TextBlock>().Single(t=>Equals(t.Tag,tag)).Text;
        void Hover(Button button,bool start)=>button.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice,0)
            {RoutedEvent=start?Mouse.MouseEnterEvent:Mouse.MouseLeaveEvent});
        Canvas Paper()=> (Canvas)Options.Children.OfType<Viewbox>().Single().Child;
        Point Feet()=>new(State.X,State.Y);
        void OpenAt(Point at)
        {
            if(AtlasShown)KeyPress(Key.M);
            call("PlaceTraveller",at);
            tick(2);
            KeyPress(Key.M);
            AtlasDetails();
            Test(AtlasShown && Feet()==at,"inspect without moving "+at);
        }
        void Start(Button button,string expected)
        {
            var before=Feet();
            int time=State.Minutes;
            string shown=State.Road!=null && button.Tag is string id && id.StartsWith("post.")?Card(button,"atlas.distance"):null;
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Test(!AtlasShown && Feet()==before && State.Minutes==time && ((Landmark)get("destination"))?.Id==expected &&
                ((Queue<Point>)get("route")).Count>0,"walking queue without warp "+expected);
            if(shown!=null)
            {
                double walked=0;
                var last=before;
                foreach(var tile in (Queue<Point>)get("route")){walked+=State.Between(last,tile).Length;last=tile;}
                Test(int.Parse(shown.Split(' ')[0])==(int)Math.Ceiling(walked),"sign matches actual walk "+expected);
            }
            // The campaign runner fast-forwards long routes inside a tick.
            // Request one ordinary movement frame for the first-step check.
            call("MoveWorld",new Vector(),.055);
            double step=State.Between(before,Feet()).Length;
            Test(step>0 && step<2,"normal first step "+expected);
        }
        var home=new Point(51,24);
        OpenAt(home);
        var pin=Pins().Single(b=>Equals(b.Tag,"exchange"));
        Test(Canvas.GetLeft(pin)==409 && Canvas.GetTop(pin)==49,"unchanged Tarva market pin");
        Test(Paper().Children.OfType<Image>().Any(i=>i.Width==52),"hero retained on town overview");
        Start(Station(1),"door");
        State.Flags.Add("door");
        OpenAt(home);
        Test(call("PinGround",valley.Project(new Point(51,24)))==null,"mark on valley sheet");
        Shot("road-atlas-velis");
        Start(Station(1),"post.tarva");
        Test(State.Between(Feet(),((Queue<Point>)get("route")).Last()).Length>Highway.Length,"full crossing from town");
        w.Width=w.MinWidth;w.Height=w.MinHeight;
        foreach(var road in Highway.Both)
        {
            var cache=TrailStop.All.First(s=>s.Leg==road && s.Kind==Wayside.Cache);
            var camp=TrailStop.All.First(s=>s.Leg==road && s.Kind==Wayside.Camp);
            foreach(int x in new[]{road.First,cache.Place.X,camp.Place.X-8,road.Last})
            {
                OpenAt(new Point(x,road.Centre(x)));
                var chart=Local();
                var marker=chart.Children.OfType<Ellipse>().Single(e=>Equals(e.Tag,"atlas.hero"));
                double cx=Canvas.GetLeft(marker)+marker.Width/2;
                var position=Strip().Children.OfType<Ellipse>().Single(m=>Equals(m.Tag,"atlas.position"));
                var centre=RoadChart.Around(State).Project(Feet());
                double progress=(Canvas.GetLeft(position)+position.Width/2-12)/(RoadChart.Width-24);
                Test(Math.Abs(progress-(x-road.First+.5)/Highway.Length)<.001 && Math.Abs(cx-centre.X)<.01 &&
                    Math.Abs(Canvas.GetTop(marker)+marker.Height/2-centre.Y)<.01 && cx>=21 && cx<=chart.Width-21 &&
                    ((TextBlock)w.FindName("SheetTitle")).Text.Contains(road.Location(x)),"section marker "+x);
                var paper=Paper();
                var portrait=chart.Children.OfType<Image>().Single(i=>i.Width==50);
                Test(new Rect(chart.RenderSize).Contains(new Rect(Canvas.GetLeft(portrait),Canvas.GetTop(portrait),50,39)) &&
                    !paper.Children.OfType<Image>().Any(i=>i.Width==52) &&
                    paper.Children.OfType<Polyline>().All(l=>l.Points.All(p=>new Rect(paper.RenderSize).Contains(p))),
                    "one portrait on the local road, valley trace stays on paper "+x);
                var links=Row("atlas.stops").Children.OfType<Button>()
                    .Where(b=>b.Tag is string id && TrailStop.ById.ContainsKey(id)).ToArray();
                double Range(TrailStop s)=>State.Between(Feet(),new Point(s.Place.X,s.Place.Y)).LengthSquared;
                var nearest=TrailStop.All.Where(s=>s.Leg==road && !s.Collected(State) &&
                    s.Kind is not (Wayside.Sign or Wayside.Cache)).MinBy(Range);
                var stop=links.Single(b=>TrailStop.ById[(string)b.Tag].Kind!=Wayside.Sign);
                Test(stop.IsEnabled && Equals(stop.Tag,nearest.Place.Id),"one nearest public stop, no caches "+x);
                var bell=TrailStop.All.Where(s=>s.Leg==road && s.Kind==Wayside.Sign).MinBy(Range);
                Test(State.Knows(road.Tune()) ? links.Length==1 :
                    links.Length==2 && links.Single(b=>Equals(b.Tag,bell.Place.Id)).IsEnabled,
                    "separate link to nearest unlearned bell "+x);
                if(x==road.First)
                {
                    Shot("road-first-"+road.Index);
                    Start(Station(road.Index),PostHouse.Stops[road.Index].Id);
                }
                else if(x==road.Last)
                {
                    if(road==Highway.Rune)
                    {
                        var gateCard=(StackPanel)Station(2).Content;
                        Test(gateCard.Children.OfType<TextBlock>().Any(label=>label.Text.Contains("нужен D")) &&
                            Card(Station(2),"atlas.time").Length>0,"rank and time to gate both visible");
                        Shot("road-locked");
                        Start(Station(2),"eastgate");
                        State.Rank=2;
                        OpenAt(new Point(x,road.Centre(x)));
                    }
                    Start(Station(road.Index+1),PostHouse.Stops[road.Index+1].Id);
                }
                else if(x==camp.Place.X-8)
                {
                    var east=Station(road.Index+1);
                    var oldRoute=Caption();
                    var oldGoal=State.RoadDestination;
                    Hover(east,true);
                    var trace=chart.Children.OfType<Polyline>().First().Points;
                    Test(trace.Count>1 && Math.Abs(trace[0].X-cx)<.01 && trace[^1].X>cx &&
                        chart.ClipToBounds && Caption().Contains("→"),"eastbound preview "+road.Title);
                    State.Energy=50;
                    Shot("road-atlas-"+road.Index);
                    Hover(east,false);
                    Test(Caption()==oldRoute && oldGoal==State.RoadDestination,"hover restores current goal "+road.Title);
                    Shot("road-atlas-default-"+road.Index);
                    Start(stop,camp.Place.Id);
                    Hike();
                    Test(camp.InRange(State) && !camp.Collected(State),"arrived without spending stop "+road.Title);
                    Pick("Отдохнуть");
                    Test(camp.Collected(State) && State.Energy==50+camp.Rest,"one rest "+road.Title);
                    KeyPress(Key.Escape);
                    var at=Feet();
                    Reload();
                    Test(State.Between(at,Feet()).Length<.01 && State.Road==road &&
                        (Point)call("SavedMark")==home,"road save and original pin "+road.Title);
                    KeyPress(Key.M);
                    Test(!Row("atlas.stops").Children.OfType<Button>().Any(b=>Equals(b.Tag,camp.Place.Id)),
                        "spent camp hidden after reload "+road.Title);
                    Start(Pins().Single(b=>Equals(b.Tag,"exchange")),"exchange");
                    KeyPress(Key.M);
                    Start(Row("atlas.stops").Children.OfType<Button>().Single(b=>Equals(b.Tag,"exchange")),"exchange");
                }
            }
        }
        // A saved flag west of the traveller must not override a live plan
        // east. Reopen with M during movement and after an actual save reload.
        foreach(var road in Highway.Both)
        {
            int x=TrailStop.All.First(t=>t.Leg==road && t.Kind==Wayside.Camp).Place.X-8;
            var at=new Point(x,road.Centre(x));
            State.RoadDestination=null;
            OpenAt(at);
            Test(Caption().Contains("Выбери") && Local().Children.OfType<Polyline>().All(l=>l.Points.Count==0),
                "free exploration never invented a destination "+road.Title);
            Start(Station(road.Index+1),PostHouse.Stops[road.Index+1].Id);
            KeyPress(Key.M);
            Test(Caption().Contains(road.East) && Caption().Contains("→") &&
                Local().Children.OfType<Polyline>().First().Points[^1].X>RoadChart.Width,
                "chosen town overrides saved pin "+road.Title);
            Test(Caption().Contains("Осталось") && Caption().Contains("% тракта"),"remaining portion of this tract");
            Shot("east-"+road.Index);
            var chevrons=Local().Children.OfType<Canvas>().Single(c=>Equals(c.Tag,"atlas.arrows"));
            Test(chevrons.Children.OfType<Polygon>().Any(p=>p.Points[0].X>p.Points[2].X),"next turn points east");
            foreach(var (width,height) in new[]{(1120,720),(1340,840),(1920,1080)})
            {
                w.Width=width;w.Height=height;tick(2);w.UpdateLayout();
                var scroll=(ScrollViewer)w.FindName("SheetScroll");
                var label=RouteText();
                var measure=label.TransformToAncestor(Strip()).TransformBounds(new Rect(label.RenderSize));
                Test(scroll.ScrollableWidth==0 && measure.Height>=16 && new Rect(Strip().RenderSize).Contains(measure) &&
                    Row("atlas.stations").ActualHeight+Row("atlas.stops").ActualHeight<scroll.ViewportHeight,
                    $"both cities, directions and time within viewport {width} {road.Title}");
                if(road.Index==0 && width>1120)Shot("east-"+width);
            }
            w.Width=w.MinWidth;w.Height=w.MinHeight;tick(2);
            var goal=Caption();
            Hover(Station(road.Index),true);
            Test(Caption().Contains(road.West) && Caption().Contains("←") && Caption().Contains("Просмотр"),
                "west preview "+road.Title);
            Hover(Station(road.Index),false);
            Test(Caption()==goal && State.RoadDestination==PostHouse.Stops[road.Index+1].Id,
                "preview did not redirect the walk "+road.Title);
            KeyPress(Key.Escape);
            Reload();KeyPress(Key.M);
            Test(Caption()==goal && (Point)call("SavedMark")==home,"map and target after reload "+road.Title);
            Start(Station(road.Index),PostHouse.Stops[road.Index].Id);
            Test(((string)call("ShortDirection")).StartsWith((road.Part(x)+1)+"/"),"same sector in HUD to west");
            KeyPress(Key.M);
            Test(Caption().Contains(road.West) && Caption().Contains("←"),"return journey "+road.Title);
            Test(Local().Children.OfType<Canvas>().Single().Children.OfType<Polygon>().Any(p=>p.Points[0].X<p.Points[2].X),
                "next turn points west");
            Shot("west-"+road.Index);
        }
        // A two-leg trip names the intermediate town. A deliberate ground
        // destination wins over it while the player is walking to the flag.
        var waypoint=TrailStop.All[2];
        State.RoadDestination="post.irden";
        int fork=waypoint.Place.X-31;
        OpenAt(new Point(fork,Highway.Copper.Centre(fork)));
        Test(Caption().Contains("Ирден через Тарву") && Caption().Contains("→"),"route via intermediate town");
        Shot("road-via-tarva");
        var markButton=Options.Children.OfType<DockPanel>().SelectMany(r=>r.Children.OfType<Button>())
            .Single(button=>Equals(button.Tag,"map.walk"));
        Hover(markButton,true);
        Test(Caption().Contains("Моя метка") && Caption().Contains("←"),"preview personal mark");
        markButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        KeyPress(Key.M);
        Test(Caption().Contains("Моя метка") && Caption().Contains("←") && State.RoadDestination=="post.irden",
            "active pin wins while retaining town for later");
        var heading=Caption();
        Row("atlas.express").Children.OfType<Button>().Single(b=>Equals(b.Tag,"post.tarva"))
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Pick("Отмена");
        Test(Caption()==heading && State.RoadDestination=="post.irden","express cancellation keeps active pin over saved city");
        KeyPress(Key.Escape);
        // Compare the estimate with a real, uninterrupted dispatcher run.
        // Walking inside Velis is slower. A short rental expires en route.
        State.RoadDestination=null;
        foreach(int rental in new[]{0,2,300})
        {
            State.Values["mount"]=State.Minutes+rental;
            OpenAt(new Point(Highway.Copper.First+96,Highway.Copper.Centre(Highway.Copper.First+96)));
            string prediction=Card(Station(0),"atlas.time");
            int eta=int.Parse(prediction.Split(' ')[1]);
            var frame=new DispatcherFrame();
            var timer=new DispatcherTimer(DispatcherPriority.Normal){Interval=TimeSpan.FromMilliseconds(20)};
            var watch=Stopwatch.StartNew();
            Station(0).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            timer.Tick+=(_,_)=>{
                if(((Queue<Point>)get("route")).Count==0 || watch.Elapsed.TotalSeconds>40)frame.Continue=false;
            };
            timer.Start();
            try { Dispatcher.PushFrame(frame); }
            finally { timer.Stop();watch.Stop(); }
            double real=watch.Elapsed.TotalSeconds;
            Test(State.Road==null && State.Between(Feet(),new Point(51,23)).Length<2 &&
                prediction.EndsWith(" с") && Math.Abs(eta-real)<2 && State.Hired==(rental==300),
                $"station estimate · rental {rental} · map {eta}s · actual {real:F2}s");
            // The final movement and the station dialogue are separate frames.
            tick(2);
            Test(((Grid)w.FindName("Shade")).IsVisible && ((TextBlock)w.FindName("SheetTitle")).Text.Contains("Велис"),
                "arrived at Velis station");
            KeyPress(Key.Escape);
        }
        State.ShortTrip=true;
        OpenAt(home);
        Test(!Options.Children.OfType<Panel>().Any(p=>Equals(p.Tag,"atlas.stations") || Equals(p.Tag,"atlas.express")) &&
            State.ExpressTo(PostHouse.Stops[1])==null,"short showcase keeps original map");
        KeyPress(Key.M);
        State.ShortTrip=false;
        Exit();
    }

    private void ExpressRoads()
    {
        New("Друид");
        var (width,height)=(w.Width,w.Height);
        w.Width=w.MinWidth;w.Height=w.MinHeight;
        var velis=PostHouse.Stops[0];var tarva=PostHouse.Stops[1];var irden=PostHouse.Stops[2];
        var nav=(WorldNavigation)get("navigation");
        var bear=State.BearId;
        Point Feet()=>new(State.X,State.Y);
        void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Button[] Links()=>Options.Children.OfType<Panel>().Single(p=>Equals(p.Tag,"atlas.express"))
            .Children.OfType<Button>().ToArray();
        Button To(PostHouse post)=>Links().Single(b=>Equals(b.Tag,post.Id));
        IEnumerable<DockPanel> Cards()=>Options.Children.OfType<Border>().Select(b=>b.Child).OfType<DockPanel>();
        bool CardText(string text)=>Cards().SelectMany(c=>c.Children.OfType<StackPanel>())
            .SelectMany(p=>p.Children.OfType<TextBlock>()).Any(t=>t.Text.Contains(text));
        void Blocked(PostHouse post,string reason)
        {
            var link=To(post);
            var snapshot=State.Snapshot();
            Click(link);
            Test(!link.IsEnabled && link.Content.ToString().Contains(reason) && AtlasShown &&
                State.ExpressTo(post) is {Problem:not null} quote && !State.TakeExpress(quote) &&
                snapshot==State.Snapshot(),"express refused · "+reason);
        }
        Button Preview(PostHouse post)
        {
            var link=To(post);
            var scroll=(ScrollViewer)w.FindName("SheetScroll");
            var area=link.TransformToAncestor(scroll).TransformBounds(new Rect(link.RenderSize));
            if(!new Rect(scroll.RenderSize).Contains(area))
            {
                Console.WriteLine($"Coach link outside sheet: {area} in {scroll.RenderSize}, viewport {scroll.ViewportHeight}");
                Shot("express-clipped");
            }
            Test(link.IsVisible && link.IsEnabled && area.Height>=32 && new Rect(scroll.RenderSize).Contains(area) &&
                link.Content.ToString().Contains(post.Town) && link.Content.ToString().Contains("18 м.") &&
                link.Content.ToString().Contains('+'),"visible express destination, fare and game time · "+post.Town);
            var snapshot=State.Snapshot();
            Click(link);
            var confirm=OnScreen("Оплатить и перемотать время");
            var fare=Cards().SelectMany(c=>c.Children.OfType<CurrencyStrip>()).Single();
            Test(!AtlasShown && State.Snapshot()==snapshot && fare.IsVisible && fare.Value==18 &&
                ((TextBlock)w.FindName("SheetTitle")).Text.Contains(post==tarva?"Тарву":post.Town),
                "quote before payment · "+post.Town);
            return confirm;
        }
        int Travel(PostHouse post,bool deadline=false)
        {
            var trip=State.ExpressTo(post);
            // Independently follow the real collision path without moving the hero.
            var path=nav.TravelPath(State,Feet(),new Point(post.X,post.Y+1));
            var end=nav.Follow(State,Feet(),path,10000,out bool blocked,out double cost);
            int elapsed=(int)Math.Ceiling(cost/Chronicle.WalkPerMinute),arrival=State.Minutes+elapsed;
            int cash=State.Coins,xp=State.Experience,energy=State.Energy;
            double fraction=State.WalkRemainder;
            var confirm=Preview(post);
            Test(!blocked && path.Count==0 && elapsed>0 && trip.Minutes==elapsed &&
                CardText(Chronicle.ClockTime(arrival)) && CardText("Истечёт срок")==deadline,
                $"arrival clock and deadline · {post.Town} +{elapsed} min");
            if(deadline)Shot("express-deadline");
            Click(confirm);
            var saved=Chronicle.Load((string)get("savePath"));
            string after=State.Snapshot();
            Click(confirm);
            Test(!State.TakeExpress(trip) && State.Snapshot()==after && saved.Minutes==arrival &&
                saved.Coins==cash-18 && new Point(saved.X,saved.Y)==end && saved.RoadDestination==null &&
                State.Minutes==arrival && State.Coins==cash-18 && Feet()==end && State.WalkRemainder==fraction,
                "one atomic arrival, no replay · "+post.Town);
            tick(3);
            Test(Feet()==end && (Point)get("camera")==end && nav.CanStand(State,(Point)get("bearPosition")) &&
                State.BearId==bear && State.Road==null && State.RoadDestination==null && get("destination")==null &&
                ((Queue<Point>)get("route")).Count==0 && State.Energy==energy && State.Experience==xp &&
                !Highway.Both.Any(State.RouteKnown) && !Excursion.Events.Any(e=>e.OnHighway && State.Completed(e)) &&
                !TrailStop.All.Any(s=>s.Collected(State)),"safe landing without encounters or rewards · "+post.Town);
            return elapsed;
        }

        KeyPress(Key.M);
        Test(!Options.Children.OfType<Panel>().Any(p=>Equals(p.Tag,"atlas.express")) && State.ExpressTo(tarva)==null,
            "no express from home");
        KeyPress(Key.M);
        Go("Выйти на улицу");
        KeyPress(Key.M);
        Blocked(tarva,"засов");
        KeyPress(Key.M);
        Go("Засов заставы");Pick("Поднять засов");
        Walk(51,24);
        KeyPress(Key.M);
        Test(Links().Length==1 && State.ExpressTo(irden)==null && !State.TakeCoach(velis,tarva),
            "first journey, no shortcut over Tarva or undiscovered coach");
        var pin=new Point(51,24);
        AtlasDetails();
        call("PinGround",new SurveyGrid(State.Region).Project(pin));w.UpdateLayout();
        var before=State.Snapshot();
        var cancelled=Preview(tarva);
        Pick("Отмена");
        Click(cancelled);
        Test(AtlasShown && State.Snapshot()==before,"cancel and stale payment leave journey intact");
        var stale=Preview(tarva);
        int purse=State.Coins;
        State.Coins=17;
        Click(stale);w.UpdateLayout();
        Blocked(tarva,"18 м.");
        State.Coins=purse;
        Test(State.Snapshot()==before,"funds rechecked at payment");
        KeyPress(Key.M);KeyPress(Key.M);
        int full=Travel(tarva);
        Reload();
        Test(Feet()==tarva.Arrival && State.Coins==purse-18 && (Point)call("SavedMark")==pin &&
            !State.TakeCoach(tarva,velis),"first crossing, map pin and coach rules survive reload");

        // The two Velis orders are complete. Rank D still requires Velt.
        State.Flags.UnionWith(["awake","cub.fed","watch.taken","watch.paid","blade.paid"]);
        State.Rank=1;
        KeyPress(Key.M);
        Blocked(irden,"ранг D");
        KeyPress(Key.M);
        Go("Тарва · Почта Рен");Pick("Взять посылку");
        KeyPress(Key.M);
        Travel(velis);
        Test((string)call("GoalPlace")=="forge" && !State.Has("parcel.signed"),"parcel still needs Thorn");
        Go("Кузница Торна");Pick("Отдать посылку");
        Go("Гильдия");Pick("Подтвердить два заказа");Back();
        call("Approach","courier");
        int budget=600;
        while((State.Road!=Highway.Copper || State.X<Highway.Copper.First+500) && budget-->0)tick(1);
        Test(budget>0 && State.RoadDestination=="courier","walked onto the first road with receipt");
        KeyPress(Key.M);
        Test(Links().Length==2 && To(velis).IsEnabled && State.ExpressTo(irden)==null,"both ends of Copper only");
        Shot("express-copper");
        Preview(tarva);Pick("Отмена");
        Test(State.RoadDestination=="courier" && Travel(tarva)<full && (string)call("GoalPlace")=="courier",
            "remaining time only, resume delivery in town");
        Go("Тарва · Почта Рен");Pick("Вернуть расписку");Back();Reload();
        Test(State.Coins==purse-54+Chronicle.DeliveryPay && !State.ReturnReceipt(),"delivery paid exactly once");

        State.Elapse(23*60-State.Minutes);
        Duty("letter");
        KeyPress(Key.M);
        int day=State.Day;
        Travel(irden);
        Test(State.Day==day+1 && State.Tracking=="letter" && State.StepOf("letter")==0 &&
            State.ExpressTo(velis)==null,"midnight keeps active job, no two-leg jump");
        KeyPress(Key.M);
        Travel(tarva);
        // Use the nearest visible encounter to the main track. There may be
        // several camps on this leg, and none should pay out for a skipped trip.
        var danger=RoadThreat.All.Where(c=>c.Road==Highway.Rune && c.Visible(State))
            .MinBy(c=>Math.Abs(c.Place.Y-c.Road.Centre(c.Place.X)));
        int x=danger.Place.X;
        call("PlaceTraveller",new Point(x,Highway.Rune.Centre(x)));tick(2);
        State.RoadDestination=irden.Id;
        KeyPress(Key.M);
        var ticket=State.ExpressTo(tarva);
        var oldPay=Preview(tarva);
        KeyPress(Key.Escape);
        KeyPress(Key.F);Pick("Вступить в бой");
        var fighting=State.Snapshot();
        key(Key.M);Click(oldPay);
        Test(Combat?.Trip==danger.Trip && !AtlasShown && State.ExpressTo(tarva)==null &&
            !State.TakeExpress(ticket) && fighting==State.Snapshot(),"no escape from a live road battle");
        call("ActionButton_Click",null,new RoutedEventArgs());tick(2);
        int trust=State.Reputation,due=State.Job("letter").Deadline;
        State.Elapse(due-State.Minutes-State.ExpressTo(tarva).Minutes);
        State.Values["mount"]=due;
        KeyPress(Key.M);
        Test(To(irden).IsEnabled && Links().Length==2 && State.ExpressTo(velis)==null,"both ends of Rune only");
        Travel(tarva,true);
        Reload();
        Test(State.Minutes==due && !State.Hired && State.Job("letter") is {State:JobState.Failed,Failures:1} &&
            State.Tracking=="" && State.Reputation==trust-Notice.ByKey("letter").Penalty &&
            (Point)call("SavedMark")==pin && State.RoadDestination==null,"exact deadline and rental expire once after reload");
        Exit();
        w.Width=width;w.Height=height;
    }
}
