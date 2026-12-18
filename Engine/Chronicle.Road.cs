namespace LabyrinthOfAncients.Engine;

internal sealed record PostHouse(string Id,string Town,int X,int Y)
{
    internal static readonly PostHouse[] Stops=[
        new("post.velis","Велис",51,23),new("post.tarva","Тарва",105,27),new("post.irden","Ирден",161,25)];
    internal Landmark Sign => new("Долина",X,Y,Id,Town+" · Почтовая станция");
    internal int FareTo(PostHouse other) => Math.Abs(X-other.X)>85?30:18;
    internal int HoursTo(PostHouse other) => Math.Abs(X-other.X)>85?2:1;
}

public sealed partial class Chronicle
{
    internal bool Hired => Get("mount")>Minutes;
    internal bool Mounted => Hired && Region=="Долина" && Battle==null &&
        (X is >=55 and <86 or >=116 and <150);
    internal int Rental => Reputation>=5 ? 9:12;
    internal double Pace => (Mounted?Get(Stirrups)>0?10:9:5)+(Region!="Дом" && !InChambers ? .25*Get("Следопыт"):0);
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
        if(origin==destination || !WaitingAt(origin) || !PostHouse.Stops.Contains(destination)) return "Подойди к станции.";
        if(!CanRide(destination.X)) return "Нужен ранг D. Подтверди два заказа у Вельта в Велисе.";
        if(!Has("door") && Math.Min(origin.X,destination.X)<56) return "Сначала подними засов восточной заставы.";
        if(Coins<origin.FareTo(destination)) return "Не хватает монет. Пешком можно дойти бесплатно.";
        return null;
    }

    internal bool TakeCoach(PostHouse origin,PostHouse destination)
    {
        if(CoachProblem(origin,destination)!=null) return false;
        Coins-=origin.FareTo(destination);
        Elapse(60*origin.HoursTo(destination));
        X=destination.X;
        Y=destination.Y+1;
        return true;
    }
}
