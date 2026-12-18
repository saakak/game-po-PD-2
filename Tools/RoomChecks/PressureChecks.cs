using System.IO;
using System.Windows;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

internal static class PressureChecks
{
    private static void Check(bool ok,string detail)
    {
        if(!ok)throw new InvalidOperationException("Башня · "+detail);
    }
    private static Chronicle Reload(Chronicle s)
    {
        string path=Path.GetTempFileName();
        try{s.Save(path);return Chronicle.Load(path);}
        finally{File.Delete(path);}
    }
    private static Chronicle Party(string name,JourneyDifficulty difficulty,RoadDungeon site,int level)
    {
        var h=new Chronicle{Name=name,Region=site.Door.Region,X=site.Door.X,Y=site.Door.Y+1,
            WorldSeed=7342,Difficulty=difficulty,BearGrowth=1,Coins=320,Reputation=4,Rank=2};
        if(!Byways.Active(h,site.Id))
            h.WorldSeed=Enumerable.Range(1,64).First(i=>Byways.Active(new Chronicle{WorldSeed=i},site.Id));
        h.Flags.UnionWith(["door","awake","blade.paid","watch.paid"]);
        h.Gain((level-1)*80);
        Check(h.JoinSmiths() && h.ForgePersonal() && h.Equip(h.Bag.Single()),"personal");
        Check(h.BuyStockGear("guard") && h.Equip(h.Bag.Last()),"armour");
        h.Rest();return h;
    }
    private static void Kit(Chronicle h)
    {
        foreach(string key in new[]{h.HeroDiscipline,h.Mastery,"Стойкость","Закалка","Первый шаг"})
            while(h.Study(key)){}
        var best=h.Bag.Where(g=>g.Durability>0 && g.Slot==Chronicle.WeaponSlot).OrderByDescending(g=>g.Power).FirstOrDefault();
        if(best!=null && !best.Worn)Check(h.Equip(best),"equip");
    }
    private static void Approach(Chronicle h,Landmark target)
    {
        var nav=new WorldNavigation();
        var p=new Point(target.X,target.Y);
        bool talking=target==Passage.Merchant;
        var start=new Point(h.X,h.Y);
        var path=nav.TravelPath(h,start,p,talking);
        Check(path!=null,"path to "+target.Id);
        var stop=nav.Follow(h,start,path!,100,out bool blocked);
        Check(!blocked && nav.CanStand(h,stop) && (talking?stop.Y>p.Y+.5 && nav.CanInteract(h,stop,p):stop==p),"arrival "+target.Id);
        h.X=stop.X;h.Y=stop.Y;
    }
    private static void Command(Chronicle h,CaveEncounter f)
    {
        int n=f.State.Turn;
        AscentPilot.Turn(h,f,c=>f.Select(c),()=>f.Ability(),()=>f.AimMastery());
        Check(f.State.Turn==n+1,h.Name+" "+f.Chamber?.Name+" stalled "+f.Feedback);
        Check(f.Remaining==f.Foes.Count(e=>e.IsAlive) && (f.State.Hp<=0 || f.Won==f.State.AllDefeated),"live slots");
        if(f.ArrivedThisTurn is {} reinforcement)
        {
            Check(!f.Replies.Any(r=>r.Source==reinforcement) && reinforcement.Position!=f.Player &&
                reinforcement.Position!=f.State.Cub && reinforcement.Position!=CaveEncounter.Trap &&
                reinforcement.Position!=f.Grid.Room.Chest && f.Foes.Count(e=>e.IsAlive && e.Position==reinforcement.Position)==1,
                "entry does not hit or displace");
        }
    }
    private static bool TestRoute(string role,JourneyDifficulty difficulty,RoadDungeon site)
    {
        int fee,turns=0,arrivals=0,merchants=0,minimum=int.MaxValue,rests=0;
        var h=Party(role,difficulty,site,site.Tower?6:Math.Max(site.Level,6));
        Guid bear=h.BearId;
        int n=h.RoomCount(site);
        int originalRep=h.Reputation;
        bool summit=site.Tower;
        var start=new Point(h.X,h.Y);
        Check(new WorldNavigation().CanStand(h,start),"blocked entry "+site.Id);
        fee=h.DescentPrice(site);
        Check(h.EnterHall(site.Id) && h.CrossThreshold()==null && h.Energy==h.MaxEnergy,"no remote or early payment");
        Approach(h,Passage.Back);
        Check(h.WalkOut() && h.Hall==null && start==new Point(h.X,h.Y) && h.Energy==h.MaxEnergy,"free return");
        for(int i=1;i<=n;i++)
        {
            string tag=$"{role} {difficulty} {site.Id} {i}";
            if(h.Name=="Друид" && h.BearHp<=0){h.Rest();rests++;}
            Kit(h);
            int energy=h.Energy;
            Check(h.EnterHall(site.Id) && h.Hall?.Next==i && h.Region==Passage.Map && h.Energy==energy && !h.AtPeddler,tag+" corridor");
            bool shop=h.Hall!.Shop(h);
            h=Reload(h);
            Check(h.Hall!.Shop(h)==shop && h.Difficulty==difficulty && h.BearId==bear,tag+" deterministic save");
            var grid=new WorldNavigation();
            for(int c=11;c<=13;c++)
            {
                var cell=new Point(c,5);
                Check(grid.CanStand(h,cell)!=shop,tag+" stall footprint");
                var spawn=grid.Spawn(h,cell);
                Check(grid.CanStand(h,spawn) && (spawn!=cell)==shop,tag+" old save on stall");
            }
            if(shop)
            {
                merchants++;Approach(h,Passage.Merchant);
                Check(h.AtPeddler,tag+" shop reachable");
                int coins=h.Coins;
                var foreign=new Gear{Name="Дубликат",Slot=Chronicle.WeaponSlot,Durability=0};
                Check(!h.MendOnRoute(foreign) && foreign.Durability==0 && h.Coins==coins,tag+" no foreign repair");
                Check(!h.ShopOnRoute("Зенит") && h.Coins==coins,tag+" legend not sold");
                foreach(var g in h.Bag.Where(g=>g.Worn && g.Durability<=7))
                    Check(h.MendOnRoute(g) && !h.MendOnRoute(g),tag+" mend");
            }
            Approach(h,Passage.Ahead);
            var f=h.CrossThreshold()??throw new InvalidOperationException("no room "+tag);
            Check(h.Energy==energy-(i==1?fee:0) && !h.InPassage && h.Hall==null && f.Dungeon==site &&
                start==new Point(h.X,h.Y) && !h.TakeDungeonChest(f) && !h.LeaveDungeon(f),tag+" first ticket");
            Check(difficulty!=JourneyDifficulty.Easy || f.Foes.Count<=2,tag+" easy cap");
            if(summit && i>=25)Check(f.IsKeeper && f.Foes.Count==1,tag+" boss duel");
            int waiting=f.Incoming;
            if(difficulty==JourneyDifficulty.Hard && !(summit && i>=25))Check(waiting>=1 && f.ArrivalIn==2,tag+" warning");
            h=Reload(h);f=new CaveEncounter(h);
            Check(f.Incoming==waiting,tag+" pending roster");
            bool hasPhase=false;
            int local=0,spawns=0;
            var tells=new List<int>();
            bool savedChain=false,savedHook=false;
            while(!f.Won && f.State.Hp>0 && local++<85)
            {
                int before=f.Incoming;
                var previous=f.State.Strike;
                bool chain=f.State.QuickFollow,braced=f.State.HookBraced;
                Command(h,f);turns++;
                if(summit && i>=25)
                {
                    if(f.Replies.Count>0)Check(previous!=null,tag+" no silent strike");
                    if(chain)Check(!f.State.Recovering,tag+" follow-up consumes no extra turn");
                    if(f.State.QuickFollow)
                    {
                        Check(!chain && f.Resonating && difficulty==JourneyDifficulty.Hard && f.State.Strike!=null,tag+" pair");
                        if(!savedChain)
                        {
                            var mark=f.State.Strike;
                            var pattern=f.State.StrikePattern;
                            h=Reload(h);f=new CaveEncounter(h);savedChain=true;
                            Check(f.State.QuickFollow && f.State.Strike==mark && f.State.StrikePattern==pattern,tag+" follow-up saved");
                        }
                    }
                    if(f.State.HookBraced)
                    {
                        Check(!braced && f.Landing==null && role=="Крюкарь",tag+" cannot chain pulls");
                        if(!savedHook)
                        {
                            h=Reload(h);f=new CaveEncounter(h);savedHook=true;
                            int turn=f.State.Turn;
                            Check(f.State.HookBraced && !f.Ability() && !f.Aiming && f.State.Turn==turn,tag+" hook delay after reload");
                        }
                    }
                }
                if(f.State.Strike!=null)
                {
                    if(summit && i>=28 && !f.Resonating && tells.Count>0)
                        Check(tells.Last()!=f.State.StrikePattern,tag+" repeated opening pattern "+string.Join(',',tells)+" -> "+f.State.StrikePattern);
                    tells.Add(f.State.StrikePattern);
                }
                if(summit && i>=25)Check(f.State.TowerWindups==tells.Count,tag+" windup count");
                if(f.Resonating)hasPhase=true;
                if(f.Incoming<before)
                {
                    spawns++;arrivals++;
                    if(f.State.Hp>0)
                    {
                        h=Reload(h);f=new CaveEncounter(h);
                        Check(f.Incoming==before-1,tag+" wave saved");
                    }
                }
            }
            if(!f.Won || f.State.Hp<=0)
            {
                Console.WriteLine($"FAIL {tag} · hero lv{h.Level} hp{f.State.Hp}/{h.BattleHealth} dmg{h.BasicDamage} cub{h.BearHp} turn{local} foe{f.FocusLife} pos{f.Player}/{f.Enemy.Position} {f.Feedback}");return false;
            }
            minimum=Math.Min(minimum,f.State.Hp);
            if(i>=25)Console.WriteLine($"Duel {tag} · lv{h.Level} turns{local} remaining {f.State.Hp}/{h.BattleHealth} tells {string.Join(',',tells)}");
            Check((!f.IsKeeper || hasPhase) && waiting==spawns && h.DepthOf(site)==i-1 && f.State.AllDefeated,tag+" phase + manual exit");
            var chest=f.Grid.Room.Chest!.Value;
            if(!f.CanLoot)Check(f.Select(f.ClearedRoute(chest).Last()),tag+" chest path");
            int got=h.Get(f.ChestTrophy),coinsBefore=h.Coins;
            Check(h.TakeDungeonChest(f) && !h.TakeDungeonChest(f) && h.Get(f.ChestTrophy)==got+1 &&
                h.Coins==coinsBefore+f.ChestMoney,tag+" chest paid once");
            h=Reload(h);f=new CaveEncounter(h);
            Check(f.Won && !h.TakeDungeonChest(f),tag+" no reload farm");
            if(!f.CanExit)Check(f.Select(f.ClearedRoute(f.Grid.Room.Exit).Last()),tag+" exit approach");
            int remaining=h.BearHp;
            Check(f.CanExit && h.LeaveDungeon(f) && !h.LeaveDungeon(f) &&
                h.Coins==coinsBefore+f.ChestMoney+f.GateMoney && h.DepthOf(site)==i,tag+" gate paid once");
            h=Reload(h);
            if(role=="Друид" && summit && i<30)
                Check(h.BearHp==Math.Min(h.BearMax,remaining+(h.BearMax+1)/2),tag+" single healing on new floor");
            if(f.Prize is {} prize)
            {
                var item=h.Bag.Single(g=>g.Blueprint==prize);
                Check(item.Quality==GearQuality.Legendary && item.AllowsRune && h.AcceptHeat(item) &&
                    h.HeatLimit(item)>item.Power && !h.Make(Outfitting.Find(prize)!,[]) && !h.BuyStockGear(prize),tag+" legendary provenance");
            }
        }
        Check(h.Completed(site) && !h.EnterHall(site.Id) && h.Descend(site)==null &&
            h.Reputation==originalRep+1 && h.BearId==bear,role+" completion "+site.Id);
        if(Byways.IsLock(site.Id))
        {
            int channel=site.Door.X<100?Byways.Copper:Byways.Rune;
            Check(Byways.Open(h,channel) && new WorldNavigation().CanStand(h,new Point(channel+.5,25)),role+" bridge after win");
        }
        if(summit)Check(h.Bag.Count(g=>g.Quality==GearQuality.Legendary)==4 && merchants>=6 && rests==0,"summit loot");
        Console.WriteLine($"Route {role} {difficulty} {site.Id} · {n} floors · {turns} turns · {arrivals} arrivals · {merchants} shops · minHP {minimum} · rests {rests}");
        return true;
    }
    internal static void Run()
    {
        int failures=0;
        foreach(var mode in Enum.GetValues<JourneyDifficulty>())
        foreach(string hero in new[]{"Мечник","Друид","Крюкарь"})
        {
            if(!TestRoute(hero,mode,RoadDungeon.HighTower))failures++;
            foreach(var d in RoadDungeon.All.Concat(Byways.Sites))if(!TestRoute(hero,mode,d))failures++;
        }
        Check(failures==0,$"не пройдено маршрутов {failures}");
    }
}
