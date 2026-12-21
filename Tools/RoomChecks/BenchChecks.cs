using LabyrinthOfAncients.Engine;
using System.IO;

internal static class BenchChecks
{
    private static void Check(bool ok,string line)
    {
        if(!ok)throw new InvalidOperationException("Мастерские Тарвы · "+line);
    }
    private static Chronicle Reload(Chronicle s)
    {
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".json");
        try{s.Save(path);return Chronicle.Load(path);}
        finally{if(File.Exists(path))File.Delete(path);}
    }
    private static WorkshopPuzzle Solve(bool liquid,int recipe,Random? rng=null,int day=0)
    {
        var p=new WorkshopPuzzle(liquid,recipe,day);
        Check(!p.Complete,"a shift never starts solved");
        if(rng!=null)
            for(int i=0;i<32 && !p.Complete;i++)p.Move(rng.Next(p.Count));
        for(int i=0;i<24 && !p.Complete;i++)Check(p.Move(p.Hint()),"suggested move");
        Check(p.Complete && p.Hint()==-1 && !p.Move(1),"end state");
        return p;
    }
    internal static void Run()
    {
        var random=new Random(579);
        foreach(bool potions in new[]{true,false})
        for(int task=0;task<4;task++)
        for(int n=0;n<100;n++) Solve(potions,task,random);
        foreach(bool potions in new[]{true,false})
        for(int day=1;day<=8;day++)
        {
            var p=Solve(potions,0,day:day);
            p.Reset();
            var same=new WorkshopPuzzle(potions,0,day);
            var next=new WorkshopPuzzle(potions,0,day+1);
            Check((p.Position,p.Goal)==(same.Position,same.Goal) && (p.Position,p.Goal)!=(next.Position,next.Goal),
                "day changes, reset does not");
            for(int j=0;j<20;j++)Solve(potions,0,random,day);
        }
        foreach(var name in new[]{"Мечник","Друид","Крюкарь"})
        foreach(var points in new[]{9,12})
        foreach(bool liquid in new[]{true,false})
        {
            string trade=liquid?Chronicle.Alchemist:Chronicle.Mechanic;
            var h=new Chronicle{Name=name,Region="Долина",Rank=2,Trade=Chronicle.SmithName,
                CraftPoints=points-2,Coins=240,Points=7};
            h.Flags.UnionWith(["blade.paid","awake"]);h.Add("Точность",2);
            var admission=Solve(liquid,0);
            Check(!h.LearnBench(trade,admission) && !h.ChangeTrade(trade),"no remote lesson");
            h.X=liquid?95:92;h.Y=liquid?23:21;
            h.Minutes=18*60;Check(!h.LearnBench(trade,admission),"closing hour");
            h.Rest();
            h.Rank=1;Check(!h.LearnBench(trade,admission),"rank");
            h.Rank=2;
            Check(!h.LearnBench(trade,Solve(!liquid,0)) && h.LearnBench(trade,admission) && !h.LearnBench(trade,admission),
                "matching lesson, no replay");
            h=Reload(h);
            h.Coins=44;Check(!h.ChangeTrade(trade) && h.Investment==points,"affordability");
            h.Coins=240;Check(h.ChangeTrade(trade) && !h.ChangeTrade(trade) && h.Coins==195 && h.CraftPoints==points/2 &&
                h.Get("Точность")==0 && h.Points==7,"points and fee");
            string basis=liquid?"Фильтрация":"Раскрой", branch=liquid?"Перегонка":"Подгонка";
            Check(!h.Practice(branch) && h.Practice(basis) && h.Practice(basis) && !h.Practice(basis) &&
                h.Practice(branch) && h.Practice(branch) && !h.Practice(branch),"tree");
            int before=h.Investment;
            Check(!h.BenchPractice(Solve(liquid,0)) && !h.BenchPractice(Solve(liquid,0,day:h.Day-1)) &&
                h.BenchPractice(Solve(liquid,0,day:h.Day)) && !h.BenchPractice(Solve(liquid,0,day:h.Day)) &&
                h.Investment==before+1,"one shift today, no reused lesson");
            foreach(var r in Chronicle.BenchRecipes.Where(p=>p.Trade==trade))
            {
                h.Add(r.Main,9);h.Add(r.Extra,9);
                int extra=h.Get(r.Extra),main=h.Get(r.Main);
                var solved=Solve(liquid,r.Pattern);
                Check(!h.BenchCraft(r,new WorkshopPuzzle(liquid,r.Pattern)) && !h.BenchCraft(r,Solve(liquid,0)) &&
                      h.BenchCraft(r,solved) && !h.BenchCraft(r,solved) && h.Get(r.Product)==1 &&
                      h.Get(r.Extra)==extra-r.Extras+1 && h.Get(r.Main)==main-r.MainCount(h),"manual "+r.Product);
                int xp=h.Experience,budget=h.CraftPoints;
                Check(h.BenchCraft(r)==!r.Unique && h.Experience==xp && h.CraftPoints==budget,"auto "+r.Product);
                h=Reload(h);
            }
            int invested=h.Investment;
            Check(h.ChangeTrade(Chronicle.SmithName) && h.Investment==invested/2 && h.Get(basis)+h.Get(branch)==0,
                "all new skills returned");
            int ingredients=h.Get(liquid?"Ягоды":"Медный лом");
            Check(h.ChangeTrade(trade) && h.Coins==195 && h.Get(liquid?"Ягоды":"Медный лом")==ingredients,"licence and kit once");
            if(liquid)
            {
                h.Energy=2;h.Flags.Add("spent");
                Check(h.Eat(Chronicle.Tonic) && h.Energy==37 && h.Has("spent"),"flask keeps fatigue");
                Check(h.PrepareForFight(Chronicle.Balm) && !h.PrepareForFight(Chronicle.Balm),"one dose");
                h=Reload(h);
                var fight=new CaveEncounter(h);
                Check(fight.State.MaxHealth==h.BattleHealth+12 && !h.Has("ready."+Chronicle.Balm),"balm used");
                h=Reload(h);fight=new CaveEncounter(h);
                Check(fight.State.MaxHealth==h.BattleHealth+12 && !h.Eat(Chronicle.Tonic),"health on reload");
                h.Battle=null;Check(new CaveEncounter(h).State.MaxHealth==h.BattleHealth,"no double buff");
            }
            else
            {
                var item=new Gear{Slot="Оружие",Durability=7};
                int kits=h.Get(Chronicle.RepairKit);
                Check(!h.MendOnRoad(item),"foreign item");
                h.Bag.Add(item);
                Check(h.MendOnRoad(item) && !h.MendOnRoad(item) && item.Durability==12 && h.Get(Chronicle.RepairKit)==kits-1,
                    "repair cap");
                h.X=74;h.Y=25;h.Add("mount",h.Minutes+35);
                Check(h.Mounted && h.Pace==10,"stirrups");
                Check(h.PrepareForFight(Chronicle.Spring) && !h.PrepareForFight(Chronicle.Spring),"spring armed");
                h=Reload(h);
                var fight=new CaveEncounter(h);
                Check(fight.AllySpikeDamage==0,"spring preview");
                if(name=="Крюкарь")
                {
                    fight.Ability();
                    Check(fight.Aiming && fight.Select(fight.Enemy.Position) && fight.TrapFired &&
                        h.Has("ready."+Chronicle.Spring),"enemy does not consume spring");
                    h.Battle=null;
                    fight=new CaveEncounter(h);
                }
                if(name=="Друид")
                {
                    fight.State.Cub=new(4,6);
                    fight.State.Player=new(3,6);
                    h=Reload(h);
                    fight=new CaveEncounter(h);
                    int hp=h.BearHp;
                    Check(fight.Select(new(3,5)) && fight.State.Cub==CaveEncounter.Trap && fight.TrapFired &&
                        hp==h.BearHp && !h.Has("ready."+Chronicle.Spring),"spring protects Morosh");
                    h.Battle=null;Check(h.PrepareForFight(Chronicle.Spring),"replacement spring");
                    fight=new CaveEncounter(h);
                }
                // Place the hero adjacent before the enemy has walked onto the trap.
                fight.State.Player=new(4,6);
                h=Reload(h);
                fight=new CaveEncounter(h);
                Check(fight.Select(CaveEncounter.Trap) && fight.TrapFired && !h.Has("ready."+Chronicle.Spring) &&
                    fight.State.Hp==fight.State.MaxHealth,"spring activated once "+name);
            }
        }
        Console.WriteLine("OK Tarva: 800 puzzle variations, all six products, 3 roles, 9/12 points, hours, fees, reload, equipment and traps.");
    }
}
