#nullable disable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;

internal sealed partial class FieldChecks
{
    // Accelerated WPF journey with interaction and reload checkpoints. The
    // independent Trek scenario is responsible for measuring real time.
    private void TrailRide()
    {
        New("Друид");
        State.Flags.UnionWith(["door","awake","cub.fed"]);
        State.Region="Долина";
        State.Rank=2;
        State.Energy=55;
        var id=State.BearId;
        var nav=(WorldNavigation)get("navigation");
        var leg=Highway.Copper;
        Point Feet()=>new(State.X,State.Y);
        void Place(Point place){call("PlaceTraveller",place);tick(2);}
        void Start(string target)=>call("Approach",target);
        void Reach(TrailStop stop)
        {
            Start(stop.Place.Id);Hike();
            Test(stop.InRange(State) && nav.CanInteract(State,Feet(),new Point(stop.Place.X,stop.Place.Y)),
                "arrived by a passable trail "+stop.Place.Title);
        }
        void FollowUntil(int x)
        {
            int budget=800;
            while((State.Road!=leg || State.X<x) && get("destination")!=null && budget-->0)tick(1);
            Test(budget>0 && State.Road==leg && State.X>=x && State.X<=x+14,"progress to "+x);
        }
        foreach(var road in Highway.Both)
        foreach(bool backtrack in new[]{false,true})
        {
            double dir=backtrack?-1:1;
            Place(new(backtrack?road.Cut+1:road.Cut,25));
            Point oldCamera=(Point)get("camera");
            for(int j=0;j<9;j++)
            {
                call("MoveWorld",new Vector(dir,0),.055);
                var eye=(Point)get("camera");
                var onScreen=(Point)call("Screen",State.X,State.Y);
                var restored=(Point)call("FloorAt",onScreen);
                if(State.Between(eye,oldCamera).Length>.45 || State.Between(restored,Feet()).Length>1e-6 ||
                   !nav.CanStand(State,(Point)get("bearPosition")) || !nav.CanStand(State,Feet()))
                    throw new Exception("camera, pick or bear jumped on the bridge "+Feet());
                oldCamera=eye;
            }
            Test(State.Road==road && State.BearId==id,"camera and Morosh cross "+road.Title+" "+dir);
            if(!backtrack)Shot("trail-bridge-"+road.Index);
        }
        Place(new(51,24));
        Go("Велис · Почтовая станция");
        Pick("Пешком   ·   Тарва");
        Test(State.RoadDestination=="post.tarva" && !State.RouteKnown(leg),"first trip by road");
        FollowUntil(leg.First+38);
        Shot("trail-valley");
        var stopAt=Feet();
        Reload();
        Test(State.BearId==id && State.Between(Feet(),stopAt).Length<.01 && State.RoadDestination=="post.tarva" &&
            ((Landmark)get("displayedStop"))?.Id=="post.tarva" && get("destination")==null,
            "reload mid-road keeps position, companion and chosen town");
        call("RouteButton_Click",null,new RoutedEventArgs());
        Test(((Landmark)get("destination"))?.Id=="post.tarva","resume from HUD");
        var trade=TrailStop.All[2];
        FollowUntil(trade.Place.X-24);
        for(int i=0;i<100 && State.X<trade.Place.X-5;i++)call("MoveWorld",new Vector(),.05);
        var prompt=(Button)w.FindName("PlacePrompt");
        call("QuarterHud",true,call("Nearby"));
        Test(prompt.Visibility==Visibility.Visible && prompt.Content.ToString().Contains("Подойти") &&
            !State.AtPeddler && !State.ShopOnRoute("Кварц"),"F visible on approach, no remote sale");
        capture("trail-turn");
        KeyPress(Key.F);Hike();
        Test(State.AtPeddler && trade.InRange(State),"F walks to caravan");
        Shot("trail-trader");
        int money=State.Coins,stock=State.Get("Кварц");
        Pick("Кварц");
        Test(State.Coins==money-12 && State.Get("Кварц")==stock+1,"purchase from a real roadside stop");
        Pick("Продолжить путь");
        Test(((Landmark)get("destination"))?.Id=="post.tarva","merchant resumes original trip");
        var mill=TrailStop.All[3];
        Reach(mill);
        KeyPress(Key.Escape);
        Shot("trail-mill");
        var camp=TrailStop.All[4];
        int energy=State.Energy;
        Reach(camp);
        Pick("Отдохнуть");
        Test(State.Energy==energy+12 && !camp.Use(State),"only one rest at camp");
        KeyPress(Key.Escape);
        var cache=TrailStop.All[5];
        int amber=State.Get("Янтарь");
        Reach(cache);
        Pick("Забрать");
        KeyPress(Key.Escape);
        Shot("trail-stash");
        Reload();
        Test(State.BearId==id && cache.Collected(State) && camp.Collected(State) && !cache.Use(State) &&
            State.Get("Янтарь")==amber+1 && State.Get("Кварц")==stock+1 && State.Coins==money-12 &&
            State.Energy==energy+12,"cache, camp and trade persist once");
        call("RouteButton_Click",null,new RoutedEventArgs());Hike();
        Test(State.RouteKnown(leg) && State.Road==null && State.RoadDestination==null && !State.RouteKnown(Highway.Rune),
            "only first coach route opens on arrival");
        Test(State.CoachProblem(PostHouse.Stops[1],PostHouse.Stops[0])==null,"return ticket offered");
        Pick("Повозка в Велис");
        Pick("Оплатить поездку");
        KeyPress(Key.Escape);
        Reload();
        Test(State.X==51 && State.Y==24 && State.Coins==money-30 && State.BearId==id && State.RouteKnown(leg),
            "return by coach saved with one fare");
        Exit();
    }
}
