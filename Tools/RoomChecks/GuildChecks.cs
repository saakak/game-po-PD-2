using System.IO;
using System.Windows;
using LabyrinthOfAncients.Engine;

internal static class GuildChecks
{
    internal static void Run()
    {
        static void Check(bool yes,string what)
        {
            if(!yes)throw new InvalidOperationException("Guild · "+what);
        }
        // Keep the early story affordable. Only renewable rewards have a
        // smaller budget. A first-time visit still pays the same on every mode.
        foreach(var mode in Enum.GetValues<JourneyDifficulty>())
            Check(new Chronicle{Difficulty=mode}.Coins==120 && Chronicle.WatchPay==90,"opening purse and patrol");
        Check(Notice.All.Where(x=>x.Daily).Sum(x=>x.Money)==199 &&
            Excursion.Events.Where(x=>x.Repeatable).Sum(x=>x.Purse)==106,"repeatable reward pools");
        foreach(int value in new[]{0,1,29,30,31,299,300,301,329,330,359,360,98765,int.MaxValue})
        {
            var (gold,silver,copper)=Chronicle.Split(value);
            Check(silver is >=0 and <10 && copper is >=0 and <30 && (long)gold*300+silver*30+copper==value,
                "denominations "+value);
        }
        Check(Chronicle.Split(300)==(1,0,0) && Chronicle.Split(30)==(0,1,0),"currency rates");
        Console.WriteLine("Кошелёк · 30/300, ежедневные заказы 199, повторные бои 106, старт 120 + 90 за дозор");
        var market=new Chronicle{Region="Долина",X=Market.Grocer,Y=24};
        market.Add("Кварц",4);market.Add("Спелые ягоды",2);market.Add("Шелуха кварца",2);
        market.Add("Ключ небосвода");market.Add("Торг",3);
        var lot=market.TrophyStock().ToArray();
        int cash=market.Coins;
        Check(lot.Length==2 && market.TrophyPurse()==73,"resale quote, stacks and bargaining");
        var raw=Chronicle.Goods.Single(g=>g.Name=="Кварц");
        Check(!market.SellToMira([]) && !market.SellToMira([lot[0],lot[0]]) &&
              !market.SellToMira([lot[0],new(raw,4,market.Sale(raw))]) &&
              !market.SellToMira([lot[0],lot[1] with {Price=500}]) && !market.SellTrophies(),"counter and item checks");
        market.Add("Ключ небосвода");
        Check(!market.SellToMira(lot) && market.Get("Шелуха кварца")==2 && market.Coins==cash,"stale quotes are atomic");
        market.Minutes=18*60;
        Check(!market.SellToMira([lot[0]]),"stall closed");
        market.Minutes=480;market.X=56;
        Check(!market.SellToMira([lot[0]]),"no remote sales");
        market.X=Market.Grocer;market.Coins=int.MaxValue-5;
        Check(!market.SellToMira([lot[0]]) && market.Get("Шелуха кварца")==2,"no wrapping proceeds");
        market.Coins=cash;
        Check(market.SellToMira([lot[0]]) && !market.SellToMira([lot[0]]) && market.Coins==cash+20 &&
              market.Get("Ключ небосвода")==2 && market.Get("Спелые ягоды")==2 && market.Get("Кварц")==4,
              "only selected trophies sold once");
        Console.WriteLine("Мира · проверены стопки, торг, выбор, закрытие, расстояние, сырьё и повторная продажа");
        var s=new Chronicle{Region="Долина",Rank=3,X=46,Y=22};
        var nav=new WorldNavigation();
        var board=new Landmark("Долина",46,22,"board","Доска");
        var boards=Notice.Places.Where(p=>p.Id.EndsWith("Board")).Append(board).ToArray();
        s.Flags.UnionWith(["door","awake","mine.paid","rift.heard"]);
        foreach(var start in boards)
        foreach(var goal in Notice.Places.Concat(Excursion.Places).Concat(Trail.Shrubs).Concat(Trail.Anchors))
        {
            var a=new Point(start.X,start.Y);var b=new Point(goal.X,goal.Y);
            var path=nav.Path(s,a,b,true);
            Check(path!=null,start.Id+" to "+goal.Id);
            var end=nav.Follow(s,a,path!,600,out bool blocked);
            Check(!blocked && nav.CanInteract(s,end,b),"blocked approach "+goal.Id);
        }
        Check(nav.Map.Loaded<=42,"bounded chunk cache");
        var alarm=Notice.ByKey("alarm");var letter=Notice.ByKey("letter");
        var free=Notice.ByKey("kindness");
        var txt=s.Snapshot();
        foreach(var order in Notice.All){_ = s.Unavailable(order);_ = s.Assignment(order);_ = s.Ready(order);}
        Check(s.Snapshot()==txt,"read-only views");
        Check(!s.Sign(letter) && s.Sign(alarm) && !s.Sign(alarm) && s.CurrentJob()?.Place=="warnWest","board guards");
        s.X=98;s.Y=27;
        Check(s.Sign(letter) && s.Tracking=="letter" && s.FollowJob("alarm") && !s.FollowJob("unknown"),"tracking");
        Check(!s.PayJob(alarm) && !s.RecordStep("alarm","warnEast"),"no remote stage");
        s.X=51;s.Y=27;
        Check(s.RecordStep("alarm","warnEast") && !s.RecordStep("alarm","warnEast") && s.StepOf("alarm")==2,"reverse order");
        s.Elapse(89);
        Check(s.OnJob("alarm") && s.Expiring(1).Count()==1,"deadline minus one");
        s.Elapse(1);s.SettleDeadlines();
        Check(s.Job("alarm")!.Failures==1 && s.Reputation==-2 && s.Tracking=="" &&
            !s.Decline(alarm) && s.OnJob("letter"),"deadline boundary and tracking");
        s.X=46;s.Y=22;Check(!s.Sign(alarm) && s.Sign(free),"cooldown and recovery");
        s.Add("Ягоды",2);s.Add("Янтарь");
        int money=s.Coins;
        Check(s.PayJob(free) && !s.PayJob(free) && s.Coins==money+free.Money && s.Reputation==0 && s.Get("Ягоды")==0,"one reward");
        s.Rest();
        Check(s.Reputation==-2 && s.Job("letter")!.Failures==1 && s.Sign(free) && s.Decline(free) &&
            s.Reputation==-2 && s.Sign(alarm),"sleep and second offer");
        s.X=30;s.Y=24;Check(s.RecordStep("alarm","warnWest"),"west");
        s.X=51;s.Y=27;Check(s.RecordStep("alarm","warnEast") && s.Ready(alarm),"east");
        s.X=46;s.Y=22;Check(s.PayJob(alarm) && !s.PayJob(alarm) && s.Reputation==1 && !s.SiteVisible("warnWest"),"alarm done");
        s.Rank=2;s.X=42;s.Y=27;
        Check(!s.Promote(2),"missing tournament");
        s.Add("wins.Festival");
        s.Residents["guild"]=new ResidentSpot{Activity="walk",X=46,Y=23};
        Check(!s.Promote(2),"no remote rank at an empty desk");
        s.X=46;s.Y=24;
        Check(!s.Promote(3) && s.Promote(2) && !s.Promote(2) && s.Badge=="C","two distinct orders, C");
        s.Residents.Clear();s.X=42;s.Y=27;
        s.Flags.UnionWith(["seal.light","seal.fire","seal.stone"]);
        Check(!s.Promote(3),"missing trial");
        s.Add("wins.Challenge");
        Check(s.Promote(3) && !s.Promote(3) && s.Badge=="B","B");
        s.Flags.UnionWith(["chart.paid","heart.beats"]);
        Check(!s.Promote(4),"missing secret");
        s.Flags.Add("postern.open");s.X=27;Check(!s.Promote(4),"no remote certification");
        s.X=42;Check(s.Promote(4) && !s.Promote(5) && s.Badge=="A","A");

        string temp=Path.Combine(Path.GetTempPath(),"velis-board-"+Guid.NewGuid().ToString("N")+".json");
        try
        {
            s.Save(temp);s=Chronicle.Load(temp);
            s.SettleDeadlines();
            Check(s.Badge=="A" && s.Reputation==1 && s.Job("kindness")!.Wins==1 &&
                s.Job("alarm")!.Failures==1 && s.Job("alarm")!.Wins==1,"history after reload");
            var old=new Chronicle().Snapshot();
            File.WriteAllText(temp,old.Replace("\"Residents\":{},","").Replace("\"Contracts\":{},",""));
            Check(Chronicle.Load(temp).Residents.Count==0 && Chronicle.Load(temp).Contracts.Count==0,"old save");
            void Reject(Chronicle bad)
            {
                bad.Save(temp);
                try { _=Chronicle.Load(temp);throw new Exception("Invalid field state accepted"); }
                catch(InvalidDataException){}
            }
            s.Contracts["unknown"]=new();
            Reject(s);s.Contracts.Remove("unknown");
            s.Battle=new CaveState{Trip=EncounterId.Festival};
            Reject(s);s.Battle=null;
            s.X=39;s.Y=28;s.Elapse(9*60);
            var arena=Excursion.ById(EncounterId.Festival);
            Check(s.BeginExcursion(arena)!=null,"ticket");
            s.Save(temp);
            var live=Chronicle.Load(temp);
            Check(live.Battle?.Trip==EncounterId.Festival && live.EntryPrice(arena)==0,"trip reload");
            live.Battle!.MineDepth=1;Reject(live);
        }
        finally { if(File.Exists(temp))File.Delete(temp); }

        var town=new Chronicle{Rank=2,Region="Долина",X=10,Y=25};
        town.Flags.UnionWith(["awake","door"]);
        foreach(var r in Routine.All)
        {
            town.Region=r.Region;
            town.X=r.Post.X;town.Y=r.Post.Y;
            var previous=r.Post;
            foreach(var next in r.Stops.Concat(new[]{r.Post,r.Home}).Concat(r.Shelter.HasValue?[r.Shelter.Value]:Array.Empty<Point>()))
            {
                Check(nav.Path(town,previous,next)!=null,r.Id+" route to "+next);
                previous=next;
            }
        }
        Console.WriteLine("Guild: all boards and field routes, deadline, withdrawal, restoration, ranks C/B/A, old saves and NPC patrols passed.");
    }
}
