using System.IO;
using System.Windows;
using LabyrinthOfAncients.Engine;

internal static class HighwayChecks
{
    private static readonly WorldNavigation Nav=new();

    internal static void Run()
    {
        Check(TrailStop.All.Length==32 && Highway.Both.Length==2,"состав трактов");
        // Report both approaches to an inaccessible stop together with the broken trail.
        var failures=new List<string>();
        foreach(var road in Highway.Both)
        {
            CheckTerrain(road,failures);
            RoundTrip(road,false);
            RoundTrip(road,true);
            CheckStops(road,failures);
            Showcase(road);
        }
        ShopHours();
        OldSaves();
        Courier();
        Check(failures.Count==0,string.Join(Environment.NewLine,failures));
    }

    private static void Check(bool ok,string detail)
    {
        if(!ok)throw new InvalidOperationException("Тракты · "+detail);
    }

    private static Chronicle Hero(Point start,bool showcase=false)
    {
        var s=Chronicle.NewJourney("Мечник",40,JourneyDifficulty.Medium,showcase);
        s.WorldSeed=17;
        s.Region="Долина";
        s.Rank=2;
        s.Flags.UnionWith(["awake","door"]);
        s.X=start.X;s.Y=start.Y;
        return s;
    }

    private static Chronicle Reload(Chronicle s)
    {
        string file=Path.GetTempFileName();
        try { s.Save(file);return Chronicle.Load(file); }
        finally { File.Delete(file); }
    }

    private static (double Tiles,double Seconds) Walk(Chronicle s,Point goal,bool interact=false,Highway? crossing=null)
    {
        Point at=new(s.X,s.Y);
        var path=Nav.TravelPath(s,at,goal,interact)
            ?? throw new InvalidOperationException($"Нет пути {at} → {goal}");
        return Follow(s,path,goal,interact,crossing);
    }

    // Same order and swept segments as MoveWorld, including the boundary.
    private static (double Tiles,double Seconds) Follow(Chronicle s,Queue<Point> path,Point goal,bool interact,Highway? crossing=null)
    {
        const double dt=.05;
        Point at=new(s.X,s.Y);
        double tiles=0,seconds=0,roadSeconds=0;
        int entries=0,exits=0;
        while(path.Count>0)
        {
            var road=s.Road;
            double pace=s.Pace,budget=pace*dt;
            var next=Nav.Follow(s,at,path,budget,out bool blocked,out double walked);
            double distance=s.Between(at,next).Length;
            if(blocked || seconds>600 || distance>budget+1e-6 || !Nav.CanStand(s,next))
                throw new InvalidOperationException($"Шаг {at} → {next}, цель {goal}, пройдено {distance} из {budget}");
            if(road!=null && crossing!=null)
            {
                Check(road==crossing && s.Mounted && pace==11.25 && Highway.Length/pace>=180,
                    "скорость всадника на тракте");
                roadSeconds+=dt;
            }
            tiles+=distance;
            seconds+=dt;
            s.X=next.X;s.Y=next.Y;
            s.WalkTime(walked);
            if(road!=s.Road)
            {
                if(s.Road!=null)entries++;
                if(road!=null)
                {
                    exits++;
                    bool discover=!s.RouteKnown(road) && s.Between(at,next).X>0;
                    Check(s.ReachedRoadEnd(road)==discover && !s.ReachedRoadEnd(road),
                        "открытие повозки "+road.Title);
                }
            }
            at=next;
        }
        Check(interact?Nav.CanInteract(s,at,goal):at==goal,$"остановка в {at} вместо {goal}");
        if(crossing!=null)
            Check(entries==1 && exits==1 && roadSeconds>=180,$"{crossing.Title} · {entries}/{exits}, {roadSeconds:F2} с");
        return (tiles,seconds);
    }

    private static void CheckTerrain(Highway road,List<string> failures)
    {
        var s=Hero(new(road.Cut,25));
        Check(road.Last-road.First+1==2048 && s.GroundX(road.Cut+1)-s.GroundX(road.Cut)==2049,
            "ширина "+road.Title);
        foreach(var (a,b) in new[]{(road.Cut,road.First),(road.Last,road.Cut+1)})
        {
            double left=s.GroundX(a);
            Check(s.GroundX(b)==left+1,"разрыв у "+a);
            for(int i=0;i<=16;i++)
            {
                double dx=i/16d;
                double x=s.StreetX(left+dx);
                Check(x==(dx<.5?a+dx:b+dx-1) && s.GroundX(x)==left+dx,"адрес на шве "+x);
            }
            foreach(int y in new[]{14,24,25,26,36,55})
            {
                Point p=new(a,y),q=new(b,y);
                Check(Nav.Straight(s,p,q) && Nav.Clear(s,p,q) && Nav.Clear(s,q,p),$"шов {p} ↔ {q}");
            }
            Check(!Nav.CanStand(s,new(a,23)) && !Nav.CanStand(s,new(b,23)),"вода у "+a);
            if(road==Highway.Copper)
            {
                Check(!Nav.CanStand(s,new(a,20)) && !Nav.CanStand(s,new(b,20)),"закрытый канат");
                s.Flags.Add("rope.bridge");
                Check(Nav.Straight(s,new(a,20),new(b,20)),"натянутый канат");
                s.Flags.Remove("rope.bridge");
            }
        }

        int streams=0;
        var blocked=new List<int>();
        for(int x=road.First+1;x<=road.Last;x++)
        {
            int y=road.Fork(x),main=road.Centre(x);
            if(y==main && road.Fork(x-1)==road.Centre(x-1))continue;
            Point here=new(x,y),previous=new(x-1,road.Fork(x-1));
            if(!Nav.CanStand(s,here) || !Nav.Clear(s,previous,here) || !Nav.Clear(s,here,previous))
                blocked.Add(x);
            if(Math.Abs(y-main)<6 || Nav.Map.Tile(s.Region,x,y)!='b')continue;
            streams++;
            var across=new Point(x,main);
            Check(!Nav.CanStand(s,new(x,(main+y)/2)) && !Nav.Clear(s,here,across) && !Nav.Clear(s,across,here),
                "срез через ручей "+x);
        }
        Check(streams>0,"нет проверки воды на развилках "+road.Title);
        if(blocked.Count>0)
            failures.Add($"{road.Title} · непроходимых шагов на развилках {blocked.Count}, первый при X={blocked[0]}");
    }

    private static void CheckStops(Highway road,List<string> failures)
    {
        var stops=TrailStop.All.Where(t=>t.Leg==road).OrderBy(t=>t.Part).ToArray();
        Check(stops.Select(t=>t.Part).SequenceEqual(Enumerable.Range(0,16)),"участки "+road.Title);
        var s=Hero(new(road.Cut,25));
        s.Rank=1;
        s.Energy=20;
        int visits=0;
        foreach(bool back in new[]{false,true})
        {
            foreach(var stop in back?stops.Reverse():stops)
            {
                var p=stop.Place;
                Check(!stop.InRange(s) && !stop.Use(s),"удалённый сбор "+p.Id);
                Point goal=new(p.X,p.Y);
                var path=Nav.TravelPath(s,new(s.X,s.Y),goal,true);
                if(path==null)
                {
                    failures.Add($"Нет пути {s.X},{s.Y} → {p.Id} ({p.X},{p.Y})");
                    continue;
                }
                Follow(s,path,goal,true);
                Check(stop.InRange(s) && Nav.CanStand(s,goal) && !Nav.CanStand(s,new(p.X,p.Y-1)),"подход "+p.Id);
                visits++;
                if(!back && stop.Rest>0)
                {
                    s.Energy=s.MaxEnergy;
                    Check(!stop.Use(s) && !stop.Collected(s),"потерянный отдых "+p.Id);
                    s.Energy=20;
                }
                bool prize=stop.Kind is not (Wayside.Sign or Wayside.Trade);
                bool take=prize && !back;
                int energy=s.Energy,count=stop.Item==null?0:s.Get(stop.Item);
                Check(stop.Use(s)==take && !stop.Use(s) && stop.Collected(s)==prize &&
                    s.Energy==energy+(take?stop.Rest:0) &&
                    (stop.Item==null ? !prize || stop.Rest>0 : s.Get(stop.Item)==count+(take?1:0)),
                    "награда "+p.Id);
            }
            if(back)break;
            Point saved=new(road.Last-.25,25.125);
            Walk(s,saved);
            s.RoadDestination=PostHouse.Stops[road.Index].Id;
            var loaded=Reload(s);
            Check(loaded.Road==road && !loaded.RouteKnown(road) && new Point(loaded.X,loaded.Y)==saved &&
                loaded.RoadDestination==s.RoadDestination &&
                Nav.Spawn(loaded,saved)==saved && loaded.Minutes==s.Minutes && loaded.WalkRemainder==s.WalkRemainder,
                "загрузка в пути "+road.Title);
            s=loaded;
        }
        Walk(s,new(road.Cut,25));
        Check(!s.RouteKnown(road),"возврат без пересечения "+road.Title);
        Console.WriteLine($"{road.Title} · подходы в обе стороны {visits}/{stops.Length*2}");
    }

    private static void ShopHours()
    {
        int count=0;
        foreach(int x in new[]{4607,4500,4100,3600,2303,2048,1700})
        foreach(int margin in new[]{0,1})
        {
            var road=Highway.At(x)!;
            var at=new Point(x,road.Centre(x));
            var s=Hero(at);
            s.WorldSeed=1;
            s.Flags.UnionWith(["copper.fire","rune.fire"]);
            s.WalkRemainder=2.3;
            var goal=new Point(Market.Grocer,23);
            var path=Nav.TravelPath(s,at,goal,true)!;
            double units=s.WalkRemainder;
            foreach(var point in path){units+=s.ClockDistance(at,point);at=point;}
            double eta=units/Chronicle.WalkPerMinute;
            int departure=s.Minutes=Routine.CloseMinute-(int)eta-margin;
            Follow(s,path,goal,true);
            Check(Math.Abs(s.Minutes-departure+s.WalkRemainder/Chronicle.WalkPerMinute-eta)<1e-6,
                "часы на подходе к Мире "+x);
            Check(s.AtBuyer(false)==(margin==1),"лавка к приходу с "+x);
            count++;
        }
        Console.WriteLine($"Время до закрытия Миры · {count} переходов совпали с расчётом");
    }

    private static void OldSaves()
    {
        foreach(var (x,flag,copper,rune) in new[]{
            (51,"",false,false),(105,"",true,false),(161,"",true,true),
            (51,"mine.pass",true,false),(51,"stair.open",true,true),(51,"map.lockhouse",true,false)})
        {
            var s=Hero(new(x,25));
            s.Flags.Remove("road.survey");
            // Northern lockhouse was the selected entrance in this campaign.
            if(flag=="map.lockhouse")s.WorldSeed=1;
            if(flag!="")s.Flags.Add(flag);
            if(flag=="stair.open")s.Flags.Add("mine.paid");
            s=Reload(s);
            Check(s.X==x && s.Y==25 && s.Has("road.survey") && s.RouteKnown(Highway.Copper)==copper &&
                s.RouteKnown(Highway.Rune)==rune,$"старое сохранение {x} {flag}");
            s.X=161;
            s=Reload(s);
            Check(s.RouteKnown(Highway.Copper)==copper && s.RouteKnown(Highway.Rune)==rune,"повторная миграция");
        }
    }

    private static void Courier()
    {
        var order=Notice.ByKey("letter");
        var board=Notice.Places.Single(p=>p.Id==order.Board);
        var s=Hero(new(board.X,board.Y));
        s.Minutes=20*60; // Эйра у колодца после дневного обхода.
        var eira=Routine.ById["mentor"].Post;
        int start=s.Minutes,coins=s.Coins;
        Check(s.Sign(order) && s.Job(order.Key)!.Deadline==start+260 && !s.GiveLetter(eira),"срок доставки");
        var outward=Walk(s,eira,true);
        Check(s.GiveLetter(eira) && !s.GiveLetter(eira) && !s.PayJob(order),"передача Эйре");
        var home=Walk(s,new(board.X,board.Y),true);
        int elapsed=s.Minutes-start;
        Check(outward.Tiles>=2048 && home.Tiles>=2048 && elapsed is >=128 and <260,
            $"возврат к доске за {elapsed} мин");
        var late=Reload(s);
        late.Elapse(260-elapsed);
        Check(!late.PayJob(order) && late.Job(order.Key)!.State==JobState.Failed && late.Coins==coins,
            "срок истекает ровно через 260 минут");
        Check(s.PayJob(order) && !s.PayJob(order) && s.Coins==coins+order.Money,"оплата доставки");
        Console.WriteLine($"Лекарство к рассвету · пешком туда и обратно за {elapsed} из 260 мин");
    }

    private static void Showcase(Highway road)
    {
        var s=Hero(new(road.Cut-4,25),true);
        Check(s.ShortTrip && !s.Overland && s.RouteKnown(road) && !Nav.CanStand(s,new(road.First,25)) &&
            Walk(s,new(road.Cut+4,25)).Tiles==8 && Walk(s,new(road.Cut-4,25)).Tiles==8 &&
            !s.Has(road.Flag),"короткий мост показа "+road.Title);
    }

    private static Point Station(PostHouse stop)=>new(stop.X,stop.Y+1);

    private static void RoundTrip(Highway road,bool bridges)
    {
        var west=PostHouse.Stops[road.Index];
        var east=PostHouse.Stops[road.Index+1];
        var s=Hero(Station(west));
        if(bridges)
        {
            s.Flags.Add("rope.bridge");
            foreach(var coast in Byways.Coasts)
            {
                var site=Byways.Lock(s,coast.Channel);
                s.Values["floor."+site.Id]=s.RoomCount(site);
                Check(Byways.Open(s,coast.Channel) && Byways.Footpaths(s,coast.Channel),"открытие мостов");
            }
        }
        void Refused()
        {
            var before=s.Snapshot();
            Check(s.CoachProblem(west,east)!=null && !s.TakeCoach(west,east) && before==s.Snapshot(),
                "поездка без допуска "+road.Title);
        }
        Refused();
        s.Add(Chronicle.Stirrups);
        s.Gain(15*80);
        for(int i=0;i<Chronicle.MaxRank("Следопыт");i++)
            Check(s.Study("Следопыт"),"обучение следопыта");
        Check(s.Hire(west),"аренда коня");
        foreach(var (a,b) in new[]{(west,east),(east,west)})
        {
            double span=Math.Abs(s.Between(Station(a),Station(b)).X);
            var trip=Walk(s,Station(b),crossing:road);
            Check(span==2048+Math.Abs(a.X-b.X) && trip.Tiles>=span && s.RouteKnown(road),
                $"{a.Town} → {b.Town} · {trip.Tiles:F2} клеток, повозка {s.RouteKnown(road)}");
            Console.WriteLine($"{a.Town} → {b.Town} · {(bridges?"все мосты":"до открытия")} · {trip.Tiles:F1} клеток, {trip.Seconds:F2} с");
        }
        s=Reload(s);
        Check(s.RouteKnown(road),"маршрут после загрузки");
        if(road==Highway.Rune)
        {
            s.Rank=1;
            Refused();
            s.Rank=2;
        }
        int coins=s.Coins,minutes=s.Minutes;
        Check(s.TakeCoach(west,east) && new Point(s.X,s.Y)==Station(east) &&
            s.Coins==coins-18 && s.Minutes==minutes+60,"оплата повозки "+road.Title);
    }
}
