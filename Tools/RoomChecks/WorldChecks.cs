using System.Windows;
using LabyrinthOfAncients.Engine;

internal static class WorldChecks
{
    internal static void Run()
    {
        var nav=new WorldNavigation();
        var state=new Chronicle{Region="Долина"};
        void Require(bool pass,string scenario)
        {
            if(!pass) throw new InvalidOperationException("World: "+scenario);
        }
        void Walk(Point start,Point end,bool interaction=false)
        {
            var path=nav.Path(state,start,end,interaction);
            Require(path!=null,$"no path {start} -> {end}");
            var here=start;
            foreach(var cell in path!)
            {
                Require(here.X==cell.X || here.Y==cell.Y,"corner cut");
                Require(nav.Clear(state,here,cell),$"blocked edge {here} -> {cell}");
                here=cell;
            }
            var reached=nav.Follow(state,start,path,2*Highway.Length+1200,out bool blocked);
            Require(!blocked && reached==here && (interaction ? nav.CanInteract(state,reached,end) : reached==end),"arrival");
        }

        void FollowFree(Point from,Point target,bool interact=false)
        {
            var way=nav.TravelPath(state,from,target,interact);
            Require(way!=null,$"no free path {from} -> {target}");
            var snapshots=way!.ToArray();
            foreach(double step in new[]{.031,.137,.337,.54,200.0})
            {
                var at=from;
                var road=new Queue<Point>(snapshots);
                for(int n=0;road.Count!=0 && n<200000;n++)
                {
                    var next=nav.Follow(state,at,road,step,out bool blocked);
                    Require(!blocked && nav.CanStand(state,next) && state.Between(at,next).Length<=step+1e-6,
                        $"free corner or speed at {next} from {from} to {target}");
                    at=next;
                }
                Require(interact ? nav.CanInteract(state,at,target) : at==target,"free arrival "+target);
            }
        }
        // A non-centred tap must stay valid through a variable refresh rate,
        // including short final steps beside corners and the curved river.
        var taps=new Random(41602);
        Point Spot()
        {
            for(int i=0;i<200;i++)
            {
                var place=new Point(3.1+taps.NextDouble()*26,16+taps.NextDouble()*17);
                if(nav.CanStand(state,place))return place;
            }
            throw new InvalidOperationException("No spot");
        }
        var previous=Spot();
        for(int i=0;i<640;i++)
        {
            var target=Spot();
            var way=nav.TravelPath(state,previous,target);
            Require(way!=null,$"tap {i} not connected {previous} -> {target}");
            var here=previous;
            int frames=0;
            while(way!.Count>0 && ++frames<1200)
            {
                double step=.025+.42*taps.NextDouble();
                var next=nav.Follow(state,here,way,step,out var stalled);
                if(stalled || !nav.CanStand(state,next) || (next-here).Length>step+1e-6)
                    throw new InvalidOperationException($"Tap {i} {previous} -> {target} stopped at {here} -> {next}");
                here=next;
            }
            Require(here==target,$"stalled tap {i} {previous} -> {target} at {here}");
            previous=here;
        }
        Console.WriteLine("Walking: 640 fractional trips with variable frame time passed.");
        Point diagonal=new(10.375,26.375);
        var straight=nav.TravelPath(state,new Point(8,24),diagonal)!;
        Require(straight.Count==1 && straight.Peek()==diagonal,"unrounded diagonal");
        var first=nav.Follow(state,new Point(8,24),straight,1,out _);
        Require(Math.Abs(first.X-8-Math.Sqrt(.5))<.00001 && Math.Abs(first.Y-24-Math.Sqrt(.5))<.00001,"45 degrees, unit speed");
        FollowFree(new(8,24),diagonal);
        FollowFree(new(8,24),new(13.13,17.22));
        FollowFree(new(13.13,17.22),new(4.09,17));
        FollowFree(new(4.09,17),new(8.15,23.12));
        FollowFree(new(8.15,23.12),new(24,22),true);
        Require(nav.TravelPath(state,new(8,24),new(8,20))==null &&
                nav.TravelPath(state,new(8,24),new(56.89,25.09))==null,"no click through house or lock");
        foreach(var b in Province.Buildings.Append(VelisQuarter.Cottage).Append(VelisQuarter.Smithy))
        {
            for(int y=b.Front-b.Depth+1;y<=b.Front;y++)
            for(int x=b.X-b.Width/2;x<=b.X+b.Width/2;x++)
                Require(!nav.CanStand(state,new Point(x,y)),"foundation");
        }
        foreach(var (x,y,length) in VelisQuarter.Fences)
            for(int i=0;i<length;i++) Require(!nav.CanStand(state,new Point(x+i,y)),"fence");
        foreach(int x in new[]{8,24})
        {
            for(int i=-3;i<=3;i++)
            {
                Point hit=nav.Move(state,new Point(x,22),new Vector(i,-15));
                Require(hit.Y>=21.75 && nav.CanStand(state,hit),"fast wall/diagonal");
            }
            var rescued=nav.Spawn(state,new Point(x,20));
            Require(nav.CanStand(state,rescued),"saved inside wall");
        }
        Require(!nav.CanStand(state,new Point(2,24)) && !nav.CanStand(state,new Point(2,26)),"river");
        Require(nav.Move(state,new Point(2,25),new Vector(0,7)).Y<25.5,"bridge edge");
        for(int y=5;y<=45;y++)
        {
            if(y==VelisQuarter.BridgeY)continue;
            Require(!nav.CanStand(state,new Point(2,y)),"river joins the lake, row "+y);
        }
        Require(nav.Move(state,new Point(6,24),new Vector(0,-6)).Y>23.5,"fence sweep");
        // A route may cross a waypoint with a tiny fractional remainder.
        // Consume it without treating the next waypoint as a collision.
        Point walker=new(8,24);
        var route=nav.Path(state,walker,new(13,17))!;
        for(int frame=0;frame<500 && route.Count>0;frame++)
        {
            walker=nav.Follow(state,walker,route,.25,out bool stalled);
            Require(!stalled && nav.CanStand(state,walker),"frame movement");
        }
        Require(walker==new Point(13,17),"multi-frame approach");
        Require(!nav.CanInteract(state,new Point(5,24),new Point(5,22.2)),"through fence");
        Walk(new(8,24),new(0,25));
        Point pos=new(14,25);
        foreach(var stop in new Point[]{new(13,17),new(4,17),new(4,22),new(8,24),new(14,25)})
        {
            Walk(pos,stop);
            pos=stop;
        }
        Walk(pos,new(24,22),true);
        Walk(pos,new(EastWatch.Column,EastWatch.Road),true);
        foreach(var site in new[]{NorthBank.Fishing,NorthBank.Bakery,NorthBank.Orchard})
            FollowFree(pos,new Point(site.X,site.Y),true);
        foreach(var (x,y) in NorthBank.Trees)
            Require(!nav.CanStand(state,new(x,y)),"no walking through lake tree");
        foreach(var (x,y,n) in NorthBank.Rails)
            for(int i=0;i<n;i++) Require(!nav.CanStand(state,new(x+i,y)),"lake fence");
        for(int x=49;x<=53;x++)
        for(int y=5;y<=8;y++)
            Require(!nav.CanStand(state,new(x,y)),"mill base");
        foreach(var (x,y) in new[]{(51,7),(48,5),(56,12),(44,1)})
            Require(nav.CanStand(state,nav.Spawn(state,new(x,y))),"old slot placed near new geometry");
        Require(!state.LandPerch() && !state.Bake(NorthBank.Bun),"no remote fishing or baking");
        for(int y=0;y<=50;y++)
            Require(!nav.CanStand(state,new Point(56,y)),"closed watch boundary "+y);
        Require(nav.Path(state,pos,new(64,21),true)==null,"gate bypass");
        state.Flags.Add("door");
        for(int y=0;y<=50;y++)
        {
            Require(nav.CanStand(state,new Point(56,y))==(y is >=24 and <=26),"open watch boundary "+y);
            var from=new Point(55,y);
            if(!nav.CanStand(state,from) || EastWatch.Passage(y))continue;
            Require(nav.Move(state,from,new Vector(12,0)).X<=55.21,"wall no speed-through "+y);
        }
        foreach(var (from,to) in new (Point,Point)[]{(new(54,10),new(60,12)),(new(45,40),new(60,38)),(new(57,25),new(54,23))})
        {
            var queue=nav.TravelPath(state,from,to);
            Require(queue!=null,"walk to other side "+from+" → "+to);
            bool through=false;
            Point here=from;
            for(int tick=0;queue!.Count>0 && tick<2500;tick++)
            {
                here=nav.Follow(state,here,queue,.094,out bool blocked);
                if(Math.Abs(here.X-56)<.5)
                {
                    Require(here.Y is >=23.75 and <26.25,"one real opening");
                    through=true;
                }
                Require(!blocked && nav.CanStand(state,here),"route through lanterns");
            }
            Require(through && here==to,"went through the real gate");
        }
        Console.WriteLine("Velis: permanent fence both states, 3 crossings, mill, old spawns, dock, trees and garden passed.");
        Walk(pos,new(64,21),true);
        Walk(new(64,21),new(8,22),true);
        Walk(new(64,21),new(100,25));
        Point adit=new(Chronicle.MineX,Chronicle.MineY);
        Walk(new(100,25),adit,true);
        Walk(adit,new(134,14));
        CheckAdit();
        void CheckAdit()
        {
            var shaft=Chronicle.Adit;
            for(int y=shaft.Front-shaft.Depth+1;y<=shaft.Front;y++)
            for(int x=shaft.X-shaft.Width/2;x<=shaft.X+shaft.Width/2;x++)
                Require(!nav.CanStand(state,new(x,y)),"adit footprint");
            Require(nav.CanStand(state,adit) && nav.Move(state,adit,new Vector(0,-12)).Y>=shaft.Front+.75,
                "adit landing and wall");
        }
        foreach(int x in new[]{Market.Grocer,Market.Courier})
        {
            Require(!nav.CanStand(state,new(x,22)),"stall counter");
            Walk(new(100,25),new(x,23),true);
        }
        foreach(int y in new[]{14,25,36})
        {
            Walk(new(100,25),new(134,y));
            Walk(new(134,y),new(149,25));
            Require(nav.Path(state,new Point(149,25),new Point(151,y))==null,"rank bypass");
        }
        Require(!nav.CanStand(state,new Point(134,23)) && !nav.CanStand(state,new Point(137,23)),"rune bank");
        Require(!state.Certify(),"rank without achievements");
        state.LearnFirst();
        state.Flags.UnionWith(["watch.paid","blade.paid"]);
        Require(state.Certify() && state.Badge=="D" && !state.Certify(),"attestation");
        Walk(new(149,25),new(164,22),true);
        Walk(new(164,22),new(192,25));
        Walk(new(192,25),new(8,22),true);
        FollowFree(new(192,25),new(8,22),true);
        Console.WriteLine("Free walking: fractional targets, 45 degrees, swept corners, 5 frame budgets and gate checks passed.");
        Require(nav.Map.Loaded<=42,"map cache cap");
        Require(state.TakeDelivery() && !state.TakeDelivery() && !state.ReturnReceipt(),"delivery order");
        Require(state.HandParcel() && !state.HandParcel(),"one receipt");
        state.Minutes=18*60;
        Require(!state.ReturnReceipt() && !state.BuyLunch(),"closed post");
        Require(state.StayAtInn() && state.Hour==8 && state.ReturnReceipt() && !state.ReturnReceipt(),"morning delivery");
        var gear=new Gear{Slot="Оружие",Power=3};
        Require(!state.Engrave(gear),"foreign gear");
        state.Bag.Add(gear);
        Require(state.Engrave(gear) && gear.Bonus==4 && !state.Engrave(gear),"single engraving");
        Console.WriteLine("Market and Irden: three bridges, shutters, delivery, inn, rank, gates, engraving and return passed.");
        Console.WriteLine("World: solids, sweep, bridge, patrol, spawn, gate and cave routes passed.");
    }
}
