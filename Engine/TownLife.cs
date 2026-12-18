using System.Windows;

namespace LabyrinthOfAncients.Engine;

// Only positions, pauses and the next step are saved. Paths are recomputed
// with the same collision grid as the traveller when an area is revisited.
public sealed class ResidentSpot
{
    public double X { get; set; }
    public double Y { get; set; }
    public double Wait { get; set; }
    public double Stride { get; set; }
    public int Stop { get; set; }
    public string Activity { get; set; } = "";
    public int Minute { get; set; }
    public bool Arrived { get; set; }
    public int? NextX { get; set; }
    public int? NextY { get; set; }
}

public sealed partial class Chronicle
{
    public Dictionary<string,ResidentSpot> Residents { get; set; } = new();

    // A staffed desk and a person on rounds are different targets. The same
    // feet drive quest hand-ins, markers and interaction, even between tiles.
    internal Point ContactAt(string id,Point desk)
    {
        if(Routine.ById.TryGetValue(id,out var plan) && !plan.Merchant && plan.Available(this) &&
            Residents.GetValueOrDefault(id) is { Activity:"walk" or "work" or "shelter" } spot)
            return new Point(spot.X,spot.Y);
        return desk;
    }
    internal bool InReachOf(string id,int x,int y) => Battle==null &&
        (ContactAt(id,new Point(x,y))-new Point(X,Y)).LengthSquared < WorldNavigation.Reach*WorldNavigation.Reach;
}

internal sealed record Routine(string Id,Point Post,Point Home,double Speed,double Pause,Point[] Stops,
    string? Title=null,int Sprite=-1,Point? Shelter=null,string Region="Долина")
{
    internal const int CloseMinute=18*60;
    internal bool Merchant=>Id is "grocer" or "courier" or "shells" or "atelier";
    internal bool Available(Chronicle s)=>s.Region==Region && (Post.X<150 || s.Rank>=2) &&
        (Id!="nera" || s.WatchReturned) && (Id!="oren" || s.Ended) && (Id!="tessa" || s.SiteVisible(Id));
    internal bool Passer=>Sprite>=0;
    internal string Activity(Chronicle story)
    {
        int now=story.Minutes%1440;
        if(Id=="wanderer")return story.HoursOpen!=0?"walk":"home";
        if(Merchant)return now is >=460 and <CloseMinute ? "work":"home";
        if(Passer && now is <420 or >=1200)return "home";
        if(Shelter!=null && (story.OnJob("alarm") || story.RescueActive && !story.WatchReturned))return "shelter";
        if(Id=="mentor" && !story.Has("awake"))return "work";
        if(Id=="nera" && story.OnJob("alarm"))return "walk";
        if(Passer)return "walk";
        foreach(var (start,end) in PatrolHours)
            if(start<end ? story.Hour>=start && story.Hour<end : story.Hour>=start || story.Hour<end)return "walk";
        return "work";
    }

    private static readonly (int Start,int End)[] Regular=[(7,19)];
    private static readonly Dictionary<string,(int Start,int End)[]> Shifts=new()
    {
        ["archive"]=[(9,12),(15,17)], ["guild"]=[(7,9),(17,20)], ["nera"]=[(18,6)],
        ["masters"]=[(8,10),(14,17)], ["tessa"]=[(6,19)], ["oren"]=[(12,21)],
        ["harbour"]=[(6,11),(15,19)], ["pier"]=[(7,12),(15,18)],
        ["tutor"]=[(10,16)], ["chart"]=[(8,11),(16,19)], ["salter"]=[(6,17)]
    };
    private (int Start,int End)[] PatrolHours=>Shifts.GetValueOrDefault(Id,Regular);

    internal string Whereabouts(Chronicle story)
    {
        var (station,rounds)=Id switch
        {
            "archive"=>("у архива","у домов площади"),
            "guild"=>("Вельт у гильдии","Вельт у доски"),
            "nera"=>("у гильдии","дозор у трещины"),
            "tutor"=>("под башней","идёт к мастерам"),
            "masters"=>("Рута у купола","Рута у подмастерьев"),
            "harbour"=>("Таль у сходней","Таль проверяет швартовы"),
            "pier"=>("Таль у шхуны","Таль на настиле"),
            "tessa"=>("у камышей","вдоль моста"),
            "oren"=>("у гильдии","на Старой площади"),
            "chart"=>("у синей крыши","обход гавани"),
            "salter"=>("у солеварни","на соляных полях"),
            _=>("","")
        };
        if(rounds=="")return "";
        var now=Activity(story);
        if(now=="shelter")return Id=="guild"?"Тревога · у доски":"Тревога · у архива";
        if(Id=="nera" && story.OnJob("alarm"))return "Тревога · дозор у трещины";
        string hours=string.Join(", ",PatrolHours.Select(pair=>$"{pair.Start:00}–{pair.End:00}"));
        return (now=="walk"?rounds:station)+"   ·   Обход "+hours;
    }

    internal static readonly Routine[] All=[
        new("wanderer",new(Byways.Trader.X,Byways.Trader.Y),new(80,45),1.3,6,
            [new(81,26),new(81,36),new(80,44),new(80,36),new(80,26)]),
        new("mentor",new(14,25),new(14,25),2.65,5,[new(13,17),new(4,17),new(4,22),new(8,24),new(14,25)]),
        new("forge",new(24,22),new(24,22),1.6,7,[new(22,22),new(24,22)]),
        new("grocer",new(Market.Grocer,23),new(92,21),1.9,1.3,[]),
        new("courier",new(Market.Courier,23),new(108,21),2.35,.8,[]),
        new("atelier",new(92,21),new(108,21),2.1,1.3,[]),
        new("masters",new(156,22),new(156,22),1.53,6,[new(154,23),new(155,24),new(158,24),new(156,22)]),
        new("harbour",new(100,43),new(100,43),1.47,5,[new(99,43),new(99,45),new(101,45),new(101,43),new(100,43)]),
        new("pier",new(8,22),new(8,22),1.47,5,[new(9,23),new(9,25),new(7,25),new(7,23),new(8,22)],Region:Tideway.Isle),
        new("tessa",new(78,15),new(78,15),1.6,4,[new(78,14),new(75,14),new(77,14),new(78,15)]),
        new("oren",new(41,28),new(41,28),1.27,8,[new(42,25),new(48,25),new(46,27),new(41,28)]),
        new("archive",new(36,22),new(36,22),1.52,6,[new(36,24),new(40,24),new(43,22),new(39,22),new(36,22)],Shelter:new(37,22)),
        new("guild",new(42,27),new(42,27),1.82,5,[new(42,24),new(46,23),new(44,25),new(42,27)],Shelter:new(44,23)),
        new("nera",new(45,27),new(45,27),2.1,3,[new(48,27),new(50,25),new(53,25),new(51,26),new(45,27)]),
        new("tutor",new(164,22),new(164,22),1.65,5,[new(161,23),new(158,23),new(163,24),new(164,22)]),
        new("chart",new(12,17),new(12,17),1.57,5,[new(12,19),new(9,20),new(9,18),new(12,17)],Region:Tideway.Isle),
        new("salter",new(27,22),new(27,22),1.6,4,[new(27,24),new(30,23),new(29,22),new(27,22)],Region:Tideway.Isle),
        new("shells",new(9,10),new(5,16),2,1.1,[],Region:Tideway.Isle),
        new("baker",new(19,26),new(22,22),1.78,4,[new(13,26),new(9,24),new(18,24),new(23,26),new(19,26)],"Ольма · Пекарь",0,new(19,22)),
        new("gardener",new(39,23),new(36,21),1.64,4.2,[new(39,16),new(40,10),new(35,10),new(34,15),new(32,23),new(41,26),new(39,23)],"Ярко · Садовник",1,new(38,22)),
        new("reader",new(171,23),new(172,21),1.55,3.8,[new(165,24),new(161,23),new(160,27),new(172,27),new(171,23)],"Мевра · Картограф",2),
        new("mariner",new(101,27),new(100,21),1.89,3.4,[new(97,34),new(98,41),new(103,41),new(104,27),new(101,27)],"Финн · Моряк",3)
    ];
    internal static readonly Dictionary<string,Routine> ById=All.ToDictionary(r=>r.Id);
    internal static readonly Landmark[] Passers=All.Where(r=>r.Passer)
        .Select(r=>new Landmark(r.Region,(int)r.Post.X,(int)r.Post.Y,r.Id,r.Title!)).ToArray();
}

internal sealed class TownResident(Routine plan)
{
    internal Routine Plan=>plan;
    private readonly Queue<Point> route=new();
    private ResidentSpot spot=new();
    internal Point Position=>new(spot.X,spot.Y);
    internal bool Visible=>spot.Activity.Length>0 && !(spot.Activity=="home" && spot.Arrived);
    internal bool Walking { get; private set; }
    internal double Stride=>spot.Stride;
    internal bool Nearby(Chronicle s)=>plan.Available(s) && Math.Abs(plan.Post.X-s.X)<34;

    private Point Target(string activity)=>activity switch
    {
        "shelter"=>plan.Shelter!.Value,
        "work"=>plan.Post,
        "home"=>plan.Home,
        _=>plan.Stops[spot.Stop]
    };

    private bool Valid(ResidentSpot previous,WorldNavigation nav,Chronicle s) =>
        previous.Stop>=0 && previous.Stop<Math.Max(1,plan.Stops.Length) &&
        previous.Minute>=0 && previous.Minute<=s.Minutes &&
        previous.Activity is "work" or "walk" or "home" or "shelter" &&
        previous.Wait is >=-1 and <=10 && previous.Stride is >=0 and <1 &&
        Math.Abs(previous.X-plan.Post.X)<24 && Math.Abs(previous.Y-plan.Post.Y)<22 &&
        nav.CanStand(s,new Point(previous.X,previous.Y));

    // A commission can advance the clock half an hour while the sheet is
    // open. At the closing bell none of that time was spent walking home.
    private bool ClosingBell(Chronicle state,ResidentSpot from)=>plan.Merchant &&
        from.Activity=="work" && state.Minutes%1440==Routine.CloseMinute &&
        state.Minutes/1440==from.Minute/1440;

    internal void Bind(WorldNavigation nav,Chronicle s)
    {
        Walking=false;
        route.Clear();
        spot=new();
        if(!plan.Available(s))return;
        var activity=plan.Activity(s);
        if(s.Residents.GetValueOrDefault(plan.Id) is {} previous && previous.Minute/1440==s.Minutes/1440 &&
            Valid(previous,nav,s) && (previous.Activity==activity || ClosingBell(s,previous)))
        {
            spot=previous;
            if(spot.Activity!=activity)SetActivity(activity,s,false);
            if(previous.NextX is int x && previous.NextY is int y && (new Point(x,y)-Position).Length<=1.01 &&
                nav.Clear(s,Position,new Point(x,y))) route.Enqueue(new Point(x,y));
            if(spot.Arrived && Position!=Target(activity))spot.Arrived=false;
        }
        else SetActivity(activity,s,true);
        s.Residents[plan.Id]=spot;
    }

    private void SetActivity(string activity,Chronicle state,bool snap)
    {
        route.Clear();
        spot.NextX=spot.NextY=null;
        spot.Activity=activity;
        spot.Stop=0;
        spot.Minute=state.Minutes;
        if(snap)
        {
            var start=activity=="walk" ? plan.Post:Target(activity);
            spot.X=start.X;spot.Y=start.Y;
        }
        spot.Arrived=Position==Target(activity);
        spot.Wait=activity=="walk" ? plan.Pause : plan.Merchant && activity=="home" ? plan.Pause:0;
    }

    internal void Advance(WorldNavigation nav,Chronicle state,double dt,bool paused)
    {
        Walking=false;
        if(!Nearby(state))return;
        // Rank and story changes can reveal a new person between two moves.
        if(spot.Activity=="")Bind(nav,state);
        if(paused)return;
        var now=plan.Activity(state);
        if(now!=spot.Activity || spot.Minute/1440!=state.Minutes/1440)
            SetActivity(now,state,(state.Minutes-spot.Minute>=30 || state.Minutes<spot.Minute) && !ClosingBell(state,spot));
        spot.Minute=state.Minutes;
        if(spot.Arrived)
        {
            // A saved stop pointing at the next waypoint must advance the lap.
            if(now!="walk")return;
            spot.Arrived=false;
        }
        if(spot.Wait>0){spot.Wait=Math.Max(0,spot.Wait-dt);return;}
        var goal=Target(now);
        if(route.Count==0)
        {
            var path=nav.Path(state,Position,goal);
            if(path==null){spot.Wait=1;return;}
            foreach(var step in path)route.Enqueue(step);
        }
        Point before=Position;
        Point after=nav.Follow(state,before,route,plan.Speed*dt,out bool blocked);
        spot.X=after.X;spot.Y=after.Y;
        spot.Stride=(spot.Stride+(after-before).Length)%1;
        Walking=before!=after;
        spot.NextX=spot.NextY=null;
        if(blocked){spot.Wait=.5;return;}
        if(route.TryPeek(out var next))
        {
            spot.NextX=(int)next.X; spot.NextY=(int)next.Y;
            return;
        }
        if((after-goal).LengthSquared>1e-10)return;
        if(now!="walk"){spot.Arrived=true;return;}
        spot.Stop=(spot.Stop+1)%plan.Stops.Length;
        spot.Wait=spot.Stop==0 ? plan.Pause:plan.Passer?1.8:.35;
    }
}
