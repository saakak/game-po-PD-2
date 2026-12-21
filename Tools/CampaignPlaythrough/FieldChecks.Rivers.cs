#nullable disable
using System.Windows;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;

internal sealed partial class FieldChecks
{
    private void Rivers()
    {
        New("Мечник");
        w.Width=1200;w.Height=740;w.UpdateLayout();
        State.Region="Долина";
        State.Flags.UnionWith(["awake","door"]);
        State.Rank=2;
        KeyPress(Key.Subtract);
        KeyPress(Key.Subtract);
        var nav=(WorldNavigation)get("navigation");
        void At(int x,int y,string caption)
        {
            call("PlaceTraveller",new Point(x,y));
            Shot("river-"+caption);
            Test(nav.CanStand(State,new Point(State.X,State.Y)),caption+$" · {State.X}, {State.Y}");
        }
        At(116,46,"cape");
        At(79,45,"spit");
        At(190,40,"irden");
        KeyPress(Key.M);Shot("river-atlas");KeyPress(Key.M);
        At(32,29,"lane");
        At(43,15,"courts");
        At(143,55,"cove");
        foreach(var road in Highway.Both)
        {
            At(road.First+19,25,road.Index+"-west");
            At(road.Last-18,25,road.Index+"-east");
            if(road==Highway.Copper)
            {
                int bank=road.Last-6;
                Test(!nav.CanStand(State,new Point(road.Last,20)) && road.Tile(bank,20)=='.',
                    "no orphan path at closed shortcut");
                State.Flags.Add("rope.bridge");
                Test(nav.CanStand(State,new Point(road.Last,20)) && road.Tile(bank,20,true)=='=',
                    "bridge and approach visible together");
                Shot("river-rope-open");
                State.Flags.Remove("rope.bridge");tick(2);
                Test(!nav.CanStand(State,new Point(road.Last,20)),"shortcut respects active save");
            }
            At(road.First+9,53,road.Index+"-landing");
            int x=road.First+Highway.Stage+89;
            At(x,road.Centre(x),road.Index+"-ford");
            x=road.First+Highway.Stage*3+26;
            At(x,road.Centre(x),road.Index+"-woods");
        }
        foreach(var hut in RiverHouse.All)
        {
            var road=hut.Road;
            var seat=new Point(hut.Seat.X,hut.Seat.Y);
            var from=new Point(hut.Seat.X,road.Centre(hut.Seat.X));
            for(int x=hut.Home.X-2;x<=hut.Home.X+2;x++)
            for(int y=hut.Home.Front-1;y<=hut.Home.Front;y++)
                Test(!nav.CanStand(State,new Point(x,y)) && road.Tile(x,y)=='#',"solid riverside wall "+hut.Seat.Id);
            Test(nav.TravelPath(State,from,seat,true)!=null && !nav.CanStand(State,new Point(seat.X,seat.Y-1)),
                "tree beside a reachable reader "+hut.Seat.Title);
            call("PlaceTraveller",new Point(seat.X+1.3,seat.Y+.85));
            tick(2);
            Test((Landmark)call("Nearby")==hut.Seat,"sitting under tree "+hut.Seat.Title);
            if(road.Part(hut.Home.X)==3)Shot("river-villager-"+road.Index);
            KeyPress(Key.F);
            Test(DialogShown() && (string)((System.Windows.Controls.TextBlock)w.FindName("SheetTitle")).Text==hut.Seat.Title,
                "resident answers "+hut.Seat.Title);
            KeyPress(Key.Escape);
            Test(!DialogShown(),"walk away");
        }
        bool DialogShown()=>((FrameworkElement)w.FindName("Shade")).IsVisible;
        // A projected sign may pan; path markers have to remain on the same soil.
        var copper=Highway.Copper;
        call("PlaceTraveller",new Point(copper.First+4,25));
        call("WalkToPin",copper.First+13,25,"Просека");
        tick(1);
        Point[] Markers()=>((List<Point>)get("visibleSteps")).ToArray();
        var before=Markers();
        capture("river-route-start");
        Console.WriteLine($"At {State.X}, {State.Y}, marks {string.Join(" / ",before)} → {get("displayedStop")} · route {((Queue<Point>)get("route")).Count}");
        Test(before.Length>=3 && before.All(p=>nav.CanStand(State,p)),"walkable route marks");
        tick(1);
        Test(Markers().All(p=>before.Any(q=>State.Between(p,q).Length<.002)),"world-anchored route");
        double first=before.First().X;
        for(int i=0;i<15 && State.X<=first;i++)tick(1);
        Test(State.X>first && Markers().Length>0 && Markers().All(p=>p.X>State.X &&
            before.Any(q=>State.Between(p,q).Length<.002)),"passed marks disappear underfoot");
        capture("river-route-mid");
        KeyPress(Key.Add);
        Test(Markers().Length>0 && Markers().All(p=>before.Any(q=>State.Between(p,q).Length<.002)),
            "zoom preserves trail");
        tick(60);
        Test(State.X==copper.First+13 && State.Y==25 && Markers().Length==0,"arrived and trail cleared");
        Exit();
    }
}
