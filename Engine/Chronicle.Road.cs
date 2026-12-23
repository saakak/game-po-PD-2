using System.Windows;

namespace LabyrinthOfAncients.Engine;

internal sealed record PostHouse(string Id,string Town,int X,int Y)
{
    internal static readonly PostHouse[] Stops=[
        new("post.velis","Велис",51,23),new("post.tarva","Тарва",105,27),new("post.irden","Ирден",161,25)];
    internal Landmark Sign => new("Долина",X,Y,Id,Town+" · Почтовая станция");
    internal Point Arrival=>new(X,Y+1);
    internal int FareTo(PostHouse other) => Math.Abs(X-other.X)>85?30:18;
    internal int HoursTo(PostHouse other) => Math.Abs(X-other.X)>85?2:1;
}

// A quote only lives on the open map. It is never a ticket stored in a save.
internal sealed record ExpressTrip(PostHouse To,Point Start,int Departure,int Fare,int Minutes,string? Problem);

public sealed partial class Chronicle
{
    internal bool Hired => Get("mount")>Minutes;
    private Highway? RidingRoad(double x)=>x switch
    {
        >=55 and <86=>Highway.Copper,
        >=116 and <150=>Highway.Rune,
        _=>Overland?Highway.At(x):null
    };
    private bool CanRideHere(double x) => Region=="Долина" && Battle==null && RidingRoad(x)!=null;
    internal bool Mounted => Hired && CanRideHere(X);
    internal int Rental => Reputation>=5 ? 9:12;
    internal double Pace => PaceAt(X,Hired);
    internal double PaceAt(double x,bool hired)
    {
        bool onRoad=Overland && Highway.At(x)!=null;
        double speed=hired && CanRideHere(x)?Get(Stirrups)>0?10:9:onRoad?7:5;
        return speed+(Region!="Дом" && !InChambers ? .25*Get("Следопыт"):0);
    }
    private bool WaitingAt(PostHouse stop) => Battle==null && Region=="Долина" &&
        PostHouse.Stops.Contains(stop) && (X-stop.X)*(X-stop.X)+(Y-stop.Y)*(Y-stop.Y)<1.9*1.9;

    internal bool Hire(PostHouse stop)
    {
        if(Hired || !WaitingAt(stop) || Coins<Rental) return false;
        Coins-=Rental;
        Values["mount"]=Minutes+300;
        return true;
    }

    internal string? CoachProblem(PostHouse origin,PostHouse destination)
    {
        if(!WaitingAt(origin))return "Подойди к станции.";
        return FareProblem(origin,destination);
    }

    // The journal can show a fare before walking to the station. Boarding
    // still checks the live position and all requirements in TakeCoach.
    internal string? FareProblem(PostHouse origin,PostHouse destination)
    {
        if(origin==destination || !PostHouse.Stops.Contains(origin) || !PostHouse.Stops.Contains(destination))return "Выбери другую станцию.";
        if(!CanRide(destination.X)) return "Нужен ранг D. Подтверди два заказа у Вельта в Велисе.";
        if(!Has("door") && Math.Min(origin.X,destination.X)<56) return "Сначала подними засов восточной заставы.";
        foreach(var road in Highway.Both)
            if(Math.Min(origin.X,destination.X)<=road.Cut && Math.Max(origin.X,destination.X)>road.Cut && !RouteKnown(road))
                return $"Сначала пройди участок {road.West} — {road.East} пешком или верхом.";
        if(Coins<origin.FareTo(destination)) return "Не хватает монет. Пешком можно дойти бесплатно.";
        return null;
    }

    internal bool TakeCoach(PostHouse origin,PostHouse destination)
    {
        if(CoachProblem(origin,destination)!=null) return false;
        PayAndArrive(destination,origin.FareTo(destination),60*origin.HoursTo(destination));
        return true;
    }

    private void PayAndArrive(PostHouse destination,int fare,int minutes)
    {
        Elapse(minutes);
        Coins-=fare;
        X=destination.Arrival.X;
        Y=destination.Arrival.Y;
        RoadDestination=null;
    }

    internal ExpressTrip? ExpressTo(PostHouse destination,SurveyRoutes? previews=null)
    {
        if(!Overland || Battle!=null || InPassage)return null;
        int to=Array.IndexOf(PostHouse.Stops,destination);
        if(to<0)return null;

        // A town offers adjacent towns only. On a road (including its short
        // approaches) either end is possible, irrespective of the saved goal.
        int from=Highway.Side(X);
        if(RidingRoad(X) is {} leg)
        {
            if(to!=leg.Index && to!=leg.Index+1)return null;
            from=to==leg.Index?leg.Index+1:leg.Index;
        }
        else if(Math.Abs(from-to)!=1)return null;

        var origin=PostHouse.Stops[from];
        int fare=origin.FareTo(destination);
        var start=new Point(X,Y);
        ExpressTrip Blocked(string why)=>new(destination,start,Minutes,fare,0,why);
        if(!CanRide(destination.X))return Blocked("Нужен ранг D");
        if(!Has("door") && Math.Min(origin.X,destination.X)<EastWatch.Column)return Blocked("Подними засов заставы");

        // Price is per leg, but only the remaining, traversable path costs
        // game time. Keep fractional footsteps for the next ordinary walk.
        var path=previews==null ? new WorldNavigation().TravelPath(this,start,destination.Arrival) :
            previews.Preview(this,start,destination.Arrival);
        if(path==null || path.Count==0)return Blocked("Нет пути");
        double distance=0;
        var previous=start;
        foreach(var next in path)
        {
            distance+=ClockDistance(previous,next);
            previous=next;
        }
        int duration=(int)Math.Ceiling(distance/WalkPerMinute);
        if(duration<=0 || Minutes>int.MaxValue-duration)return Blocked("Поездка недоступна");
        return new(destination,start,Minutes,fare,duration,Coins<fare?"Не хватает монет":null);
    }

    internal bool TakeExpress(ExpressTrip trip)
    {
        if(trip.Problem!=null || ExpressTo(trip.To)!=trip)return false;
        // Skipping the scenery claims no stops, fights or first-walk flags.
        PayAndArrive(trip.To,trip.Fare,trip.Minutes);
        return true;
    }
}
