#nullable disable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;

internal sealed partial class FieldChecks
{
    private void Compass()
    {
        var nav=(WorldNavigation)get("navigation");
        var marker=(Button)w.FindName("Waymark");
        var mini=(Button)w.FindName("PocketMapButton");
        var routeButton=(Button)w.FindName("RouteButton");
        var overlay=(Grid)w.FindName("Wayfinding");
        void Click(Button b)
        {
            Test(b.IsVisible && b.IsEnabled,"click "+b.Name);
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            tick(2);
        }
        void CheckHud(string stage)
        {
            var root=(Grid)w.FindName("Journey");
            root.UpdateLayout();
            FrameworkElement Element(string name)=>(FrameworkElement)w.FindName(name);
            Rect Bounds(FrameworkElement el)=>el.TransformToAncestor(root).TransformBounds(new Rect(el.RenderSize));
            var area=new Rect(root.RenderSize);
            Test(Bounds(Element("WorldFrame"))==area,"full viewport "+stage);
            string[] names=["HeroIsland","PlaceIsland","CommandIsland","PocketMapButton","Waymark",
                "ActionDock","FirstSteps","ZoomPad","PlacePrompt","TrailNotice"];
            var taken=new List<(string Name,Rect Area)>();
            foreach(string name in names)
            {
                var item=Element(name);
                if(!item.IsVisible)continue;
                var rect=Bounds(item);
                if(!area.Contains(rect) || rect.IsEmpty)
                    throw new Exception($"HUD outside {stage}: {name} {rect}");
                foreach(var other in taken)
                    if(rect.IntersectsWith(other.Area))
                        throw new Exception($"HUD overlap {stage}: {name} {rect} / {other.Name} {other.Area}");
                taken.Add((name,rect));
            }
            Test(!Element("ActionDock").IsVisible || Element("ActionDock").ActualWidth<root.ActualWidth*.72,
                "compact objective "+stage);
            // The off-screen QA window ignores input. Enable hit testing only
            // for this synchronous query, without dispatching messages.
            bool prior=w.IsHitTestVisible;
            try
            {
                w.IsHitTestVisible=true;
                foreach(string name in new[]{"TrainingButton","JourneyPack","JourneyMap","JourneyJournal","JourneyMenu","HeroCardButton"})
                {
                    var b=(Button)Element(name);
                    var rect=Bounds(b);
                    var target=root.InputHitTest(new Point(rect.Left+rect.Width/2,rect.Top+rect.Height/2)) as DependencyObject;
                    if(!b.IsVisible || b.ToolTip==null || rect.Width<36 || rect.Height<36 || target==null ||
                        target!=b && !b.IsAncestorOf(target))throw new Exception($"inaccessible HUD button {name} {rect} {target}");
                }
            }
            finally { w.IsHitTestVisible=prior; }
            Test(Element("SkillBadge").IsVisible==(State.Points>0) &&
                Element("CompanionChip").IsVisible==(State.Name=="Друид"),"conditional indicators "+stage);
        }
        void Mark(string id)
        {
            tick(3);
            var p=(Landmark)get("displayedStop");
            var line=(List<Point>)get("guideLine");
            Test(p?.Id==id && overlay.IsVisible && marker.IsVisible &&
                !string.IsNullOrWhiteSpace(((TextBlock)w.FindName("GoalDistance")).Text) &&
                Canvas.GetLeft(marker)>=0 && Canvas.GetTop(marker)>=0 &&
                Canvas.GetLeft(marker)+marker.ActualWidth<=overlay.ActualWidth+.5 &&
                Canvas.GetTop(marker)+marker.ActualHeight<=overlay.ActualHeight+.5,"visible waypoint "+id);
            Test(line.Count>1 && line.Zip(line.Skip(1)).All(pair=>nav.Straight(State,pair.First,pair.Second)) &&
                nav.CanInteract(State,line[^1],(Point)call("PositionOf",p)),"reachable route "+id);
        }
        void Arrive(bool inside=true)
        {
            int steps=960;
            while(get("destination")!=null && steps-->0)
            {
                tick(1);
                if(!nav.CanStand(State,new Point(State.X,State.Y)))throw new Exception("waypoint crossed solid");
            }
            tick(3);
            Test(steps>0 && (!inside || !overlay.IsVisible && ((Grid)w.FindName("Shade")).IsVisible),"reached and hid guidance");
        }
        foreach(string role in new[]{"Мечник","Друид","Крюкарь"})
        {
            w.Width=role=="Друид"?1920:role=="Мечник"?w.MinWidth:1326;
            w.Height=role=="Друид"?1080:role=="Мечник"?w.MinHeight:832;
            w.UpdateLayout();
            New(role);
            if(role=="Друид")
            {
                Mark("training");Shot("guide-cub");Click(marker);Arrive();Pick("Покормить Мороша");
            }
            Mark("street");Test(!mini.IsVisible,"no map inside cottage");
            CheckHud(role+" home");
            if(role=="Мечник")
            {
                Shot("guide-home");
                Click((Button)w.FindName("HeroCardButton"));
                Test(((Grid)w.FindName("Shade")).IsVisible && ((TextBlock)w.FindName("SheetTitle")).Text=="Инвентарь","portrait opens inventory");
                KeyPress(Key.Escape);Mark("street");
            }
            Click(marker);Arrive(false);
            Mark("mentor");Test(mini.IsVisible,"street map");CheckHud(role+" Velis");
            if(role=="Мечник")
            {
                Shot("guide-velis");
                double width=w.Width,height=w.Height;
                w.Width=1920;w.Height=1080;w.UpdateLayout();Mark("mentor");CheckHud("desktop");Shot("hud-wide");
                w.Width=width;w.Height=height;w.UpdateLayout();Mark("mentor");
                Click(mini);Test(!overlay.IsVisible && (bool)get("atlasOpen"),"tap map");KeyPress(Key.M);
                Walk(9,17);Mark("mentor");Shot("guide-behind-house");
                Test(((List<Point>)get("guideLine")).Count>=3,"route bends around cottage");
                Click(routeButton);Click(routeButton);Test(get("destination")==null,"can stop");Mark("mentor");
            }
            Click(marker);Arrive();
            OnScreen("Начать урок");
            KeyPress(Key.D1);CampaignPlaythrough.Practice(role,key,tick);
            OnScreen("Иду к доске");
            Test(State.Has("awake"),"trained "+role);
            KeyPress(Key.Escape);
            Mark("board");
            if(role=="Мечник")Test((bool)get("guideAtEdge"),"offscreen arrow");
            if(role=="Мечник")
            {
                Shot("guide-road");
                w.Width=w.MinWidth;w.Height=w.MinHeight;w.UpdateLayout();
                KeyPress(Key.Add);Mark("board");CheckHud("small zoomed");Shot("guide-small");
                KeyPress(Key.J);Shot("guide-journal");KeyPress(Key.Escape);
            }
            Click(marker);Arrive();
            KeyPress(Key.Right);Test((int)get("currentPage")==1,"optional detail");
            KeyPress(Key.Home);Test((int)get("currentPage")==0 && State.Reputation==0 && !State.Has("watch.taken"),"skip is neutral");
            OnScreen("Принять заказ");CheckPrice("Принять заказ",Chronicle.WatchPay,true);
            KeyPress(Key.D1);Test(State.Has("watch.taken"),"accept");
            Mark("door");Click(routeButton);Arrive();Pick("Поднять засов");
            Mark("cave");Reload();Mark("cave");Click(marker);Arrive();
            Test(State.Has("door") && State.Has("watch.taken") && !State.Has("watch.paid"),"contract + door saved");
            Test(((TextBlock)OnScreen("Войти в пещеру").Content).Text.Contains("25 энергии"),"first fight cost");
            if(role=="Друид")
            {
                int hp=State.BearHp;
                Back();State.BearHp=0;Go("Пещера звона");
                Test(!Option("Войти в пещеру") && ((TextBlock)w.FindName("SpeechLine")).Text.Contains("Морош"),
                    "injured companion identified at the entrance");
                Back();State.BearHp=hp;Go("Пещера звона");
            }
            FinishPatrol(false);
            Mark("guild");
            Test(((FrameworkElement)w.FindName("TrailNotice")).IsVisible &&
                ((TextBlock)w.FindName("TrailMessage")).Text.Contains("Жетон") &&
                ((TextBlock)w.FindName("StatusLine")).Text.Contains("Вельту"),"receipt does not replace the objective");
            CheckHud(role+" receipt");
            if(role=="Мечник")Shot("guide-badge");
            Click(routeButton);Arrive();
            int coins=State.Coins;
            Click(OnScreen("Сдать жетон"));
            Test(State.Has("watch.paid") && State.Coins==coins+Chronicle.WatchPay &&
                State.Reputation==3 && !Option("Сдать жетон"),"first reward "+role);
            int pay=State.Coins,bid=State.TrophyPurse(),scrap=State.Get("Медный лом");
            Test(bid>0 && scrap>0,"trophies and protected material "+role);
            OnScreen("К доске за заказом Леты");
            var offer=OnScreen("К Торну");
            CheckPrice("К Торну",bid,true);
            Shot("guide-reward-"+role);
            if(role=="Друид")
            {
                Back();Reload();Mark("board");
                KeyPress(Key.J);offer=OnScreen("К Торну");CheckPrice("К Торну",bid,true);
                Shot("guide-sale-journal");
            }
            Click(offer);
            Test(get("destination") is Landmark {Id:"forge"} &&
                ((TextBlock)w.FindName("StatusLine")).Text.Contains("Торн"),"directions to a real buyer");
            Arrive();
            Test(State.AtBuyer(true) && State.Coins==pay && State.TrophyPurse()==bid,"no automatic sale");
            Click(OnScreen("Выбрать трофеи"));
            var sell=OnScreen("Продать выбранное");
            CheckPrice("Продать выбранное",bid,true);
            Shot("guide-confirm-"+role);
            Click(sell);
            Test(State.Coins==pay+bid && State.TrophyPurse()==0 && State.Get("Медный лом")==scrap &&
                Options.Children.OfType<TextBlock>().Any(x=>x.Text.Contains("Трофеи проданы") && x.Text.Contains(Chronicle.Money(bid))),
                "actual receipt and no missing scrap "+role);
            Shot("guide-sold-"+role);
            Back();Reload();Mark("board");
            Test(!State.DeliverBadge() && State.Reputation==3 && State.Coins==pay+bid &&
                State.TrophyPurse()==0 && State.Get("Медный лом")==scrap,"no duplicate after reload "+role);
            KeyPress(Key.J);Test(!Option("К Торну"),"sold loot hides the suggestion");
            Back();
            Exit();
        }
    }
}
