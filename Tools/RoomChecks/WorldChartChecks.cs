using System.Windows;
using LabyrinthOfAncients.Engine;

internal static class WorldChartChecks
{
    internal static void Run()
    {
        RouteMemory();
        int surfaces=0,steps=0;
        var state=Chronicle.NewJourney("Мечник",40,JourneyDifficulty.Medium,false);
        void RoundTrip(string region,Point real,bool testCell=true)
        {
            Point map=WorldChart.Project(region,real);
            if(map.X<0 || map.X>=WorldChart.Width || map.Y<0 || map.Y>=WorldChart.Height ||
                WorldChart.Island(map)!=(region==Tideway.Isle) ||
                (WorldChart.Address(map)-real).Length>1e-6 ||
                testCell && WorldChart.Cell(map)!=real)
                throw new Exception($"Chart: {region} {real} -> {map} -> {WorldChart.Address(map)}");
        }
        foreach(string area in new[]{WorldChart.Valley,Tideway.Isle})
        {
            bool isle=area==Tideway.Isle;
            for(int j=0;j<=(isle?28:Byways.South);j++)
            for(int i=1;i<=(isle?41:192);i++)
            {
                var cell=new Point(i,j);
                if(!WorldChart.OnLand(cell,isle,state))continue;
                RoundTrip(area,cell);
                surfaces++;
            }
        }
        foreach(var road in Highway.Both)
        {
            double prior=WorldChart.LandX(road.Cut);
            for(int x=road.First;x<=road.Last;x++)
            {
                int y=road.Centre(x);
                var (top,bottom)=road.Banks(x);
                var here=WorldChart.Project(WorldChart.Valley,new Point(x,y));
                if(here.X<=prior || WorldChart.Crossing(here.X)!=road ||
                    WorldChart.Cell(here+new Vector(0,1.3))!=new Point(x,y) ||
                    WorldChart.Cell(here-new Vector(0,1.3))!=new Point(x,y))
                    throw new Exception("Chart: wrong highway "+x);
                RoundTrip(WorldChart.Valley,new Point(x,y));
                RoundTrip(WorldChart.Valley,new Point(x+.28,y+.16),false);
                RoundTrip(WorldChart.Valley,new Point(x,top),false);
                RoundTrip(WorldChart.Valley,new Point(x,bottom),false);
                RoundTrip(WorldChart.Valley,new Point(x,road.Fork(x)),false);
                prior=here.X;
                steps++;
            }
            if(prior>=WorldChart.LandX(road.Cut+1))
                throw new Exception("Chart: highway intersects the next town");
        }
        if(surfaces<5000 || steps!=4096 ||
            WorldChart.OnLand(new(100,65),false,state) ||
            WorldChart.OnLand(new(41,25),true,state) ||
            WorldChart.OnLand(new(18,18),true,state))
            throw new Exception("Chart: water selected");
        state.Flags.Add("causeway");
        if(!WorldChart.OnLand(new(18,18),true,state))
            throw new Exception("Chart: opened causeway ignored");
        Console.WriteLine($"World chart: {surfaces} land cells, {steps} road columns and two tides");
    }

    private static void RouteMemory()
    {
        var routes=new SurveyRoutes();
        var s=Chronicle.NewJourney("Мечник",40,JourneyDifficulty.Medium,false);
        s.Region=WorldChart.Valley;
        s.X=51;s.Y=24;
        Point a=new(s.X,s.Y),b=PostHouse.Stops[1].Arrival,c=PostHouse.Stops[2].Arrival;
        void Check(bool ok,string condition)
        {
            if(!ok)throw new InvalidOperationException("Survey cache · "+condition);
        }
        Check(routes.Preview(s,a,b)==null,"west gate closed");
        s.Flags.Add("door");
        var west=routes.Preview(s,a,b);
        Check(west!=null && ReferenceEquals(west,routes.Preview(s,a,b)),"west gate open and reused");
        Check(routes.Preview(s,a,c)==null,"east rank gate");
        s.Rank=2;
        var east=routes.Preview(s,a,c);
        Check(east!=null && east.SequenceEqual(new WorldNavigation().TravelPath(s,a,c)!),"matches walking through both tracts");
        s.Rank=1;
        Check(routes.Preview(s,a,c)==null,"no cached access to Irden");
        s.Coins=500;
        var paid=s.ExpressTo(PostHouse.Stops[1],routes);
        s.Coins=0;
        Check(paid is {Problem:null} && s.ExpressTo(PostHouse.Stops[1],routes)?.Problem!=null &&
            !s.TakeExpress(paid),"geometry reuse never grants a free ride");
        var coast=Byways.Coasts[0];
        int x=coast.Channel;
        Point start=new(x-4,25),end=new(x+4,25);
        double Distance()
        {
            var last=start;
            double length=0;
            foreach(var tile in routes.Preview(s,start,end)!)
            {
                length+=s.Between(last,tile).Length;
                last=tile;
            }
            return length;
        }
        double longWalk=Distance();
        s.X=x+.5;s.Y=Byways.CoastCross;
        Check(coast.Light(s) && Distance()<longWalk,"beacon changes the route without moving the pin");
        var lockhouse=Byways.Lock(s,x);
        s.Values["floor."+lockhouse.Id]=s.RoomCount(lockhouse);
        Check(Distance()==8,"new bridge, same origin and pin");
        s.Flags.Add("rope.bridge");
        Check(routes.Preview(s,b,b)?.Count==0 && routes.Preview(s,a,b)?.Count>0,"origin sensitive");
        Console.WriteLine("Survey cache · gates, beacon, bridge, route geometry and fare recheck passed");
    }
}
