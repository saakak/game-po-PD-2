using System.Windows;
using System.Text.Json;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

internal static class HomeChecks
{
    internal static void Run()
    {
        void Require(bool yes,string line)
        {
            if(!yes)throw new InvalidOperationException("Homestead · "+line);
        }
        Chronicle Reload(Chronicle s)=>JsonSerializer.Deserialize<Chronicle>(s.Snapshot())!;
        var h=new Chronicle{Name="Друид"};
        h.Flags.Add("cub.fed");
        var id=h.BearId;
        Require(h.StartGarden() && !h.StartGarden() && !h.Water() && h.Sow() && !h.Sow() &&
            !h.Harvest() && h.Water() && h.Fertilise() && !h.Fertilise(),"plant and water");
        h.Minutes+=179;
        h=Reload(h);
        Require(!h.Harvest() && h.GardenStage==2 && !h.Water(),"no premature harvest");
        h.Minutes++;
        Require(h.Ripe && h.Harvest() && h.Get("Звездолист")==4 && !h.Harvest() &&
            h.FeedBear("Звездолист") && !h.FeedBear("Звездолист") && h.BearGrowth==1 &&
            h.Infuse() && !h.Infuse(),"food and crafting");
        h.Energy=20;h.Flags.Add("spent");
        Require(h.Eat("Настой звездолиста") && h.Energy==52 && h.Has("spent"),"food never cancels a tired expedition");
        for(int i=0;i<4;i++)
        {
            Require(h.Sow() && h.Water(),"replant");
            h.Rest();
            Require(h.Harvest() && !h.Has("spent") && h.BearHp==h.BearMax,"overnight");
            h.BearHp=12;
            Require(h.FeedBear("Звездолист") && h.BearHp<=h.BearMax,"feed");
        }
        h=Reload(h);
        Require(h.BearId==id && h.Get("fed.count")==3 && h.BearGrowth==3 && h.BearStage==2,"permanent companion growth cap");
        h.Region="Долина";
        var world=new WorldNavigation();
        foreach(var plant in Trail.Shrubs)
        {
            var end=new Point(plant.X,plant.Y);
            h.Flags.Add("door");
            Require(world.Path(h,new Point(56,25),end)!=null,"reachable "+plant.Id);
            h.X=plant.X;h.Y=plant.Y;
            Require(h.Gather(plant) && !Reload(h).Gather(plant),"no second harvest "+plant.Id);
        }
        h.Minutes+=1440;
        Require(h.Gather(Trail.Shrubs[^1]) && !h.Gather(Trail.Shrubs[0]),"regrowth and distance");
        var angler=new Chronicle{Name="Мечник",Region="Долина",X=NorthBank.Fishing.X,Y=NorthBank.Fishing.Y};
        Require(angler.LandPerch() && !Reload(angler).LandPerch() && !angler.Bake(NorthBank.FishPie),"one catch, no oven at pier");
        angler.X=NorthBank.Bakery.X;angler.Y=NorthBank.Bakery.Y;
        Require(angler.Bake(NorthBank.FishPie) && !angler.Bake(NorthBank.FishPie) && !angler.Bake(NorthBank.Bun),"only available ingredients");
        Require(!angler.Eat(NorthBank.FishPie) && angler.Get(NorthBank.FishPie)==1,"full pack energy preserves food");
        angler.Energy=92;
        Require(angler.Eat(NorthBank.FishPie) && angler.Energy==100 && !Reload(angler).Eat(NorthBank.FishPie),"energy cap and no duplicate meal");
        angler.Add("Ягоды",2);angler.Add(Chronicle.Flask);
        angler.Energy=0;angler.Flags.Add("spent");
        Require(angler.Bake(NorthBank.Bun) && angler.Get("Ягоды")==0 && angler.Eat(NorthBank.Bun) &&
            angler.Energy==19 && angler.Has("spent"),"flask boosts bun, fatigue stays");
        angler.Minutes=angler.Day*1440+540;
        angler.X=NorthBank.Fishing.X;angler.Y=NorthBank.Fishing.Y;
        Require(angler.LandPerch(),"next day catch");
        angler.X=Market.Grocer;angler.Y=Market.StallY+1;
        var fish=Chronicle.Goods.Single(g=>g.Name==NorthBank.Perch);
        int purse=angler.Coins;
        Require(!angler.TradeGood(fish,false) && angler.TradeGood(fish,true) && angler.Coins==purse+4 &&
            !Reload(angler).TradeGood(fish,true),"perch sale only once");
        Console.WriteLine("Lake: once a day, two recipes, energy capped, flask, fatigue and sale passed.");
        var hook=new Chronicle{Name="Крюкарь"};
        hook.Add("Железо",2);hook.Add("Янтарь");hook.Add("Медный лом",2);
        Require(!hook.HookLesson() && hook.LearnFirst() && !hook.TuneHook(true) && hook.HookLesson() &&
            !hook.HookLesson() && hook.TuneHook(true) && !hook.TuneHook(true) && hook.TuneHook(false),"bench");
        hook.Region="Долина";hook.Flags.Add("door");
        hook.X=67;hook.Y=20;
        Require(!world.CanStand(hook,new Point(70,20)) && hook.SetRope() && !hook.SetRope(),"rope access");
        hook=Reload(hook);
        Require(world.Clear(hook,new Point(67,20),new Point(Highway.Copper.First+8,20)) &&
            world.Clear(hook,new Point(73,20),new Point(Highway.Copper.Last-8,20)) &&
            world.TravelPath(hook,new Point(67,20),new Point(73,20)) is {Count:>1} &&
            !world.CanStand(hook,new Point(70,19)) && hook.HookReach==6 && hook.BoltBonus==2,"suspended bridge");
        var grid=new GridManager();
        Require(CaveEncounter.Pull(grid,new(1,2),new(7,2),[])==null &&
            CaveEncounter.Pull(grid,new(1,2),new(7,2),[],hook.HookReach)==new GridPosition(6,2),"six-cell pull");
        grid.Tiles[5,2].Type=TileType.Obstacle;
        Require(CaveEncounter.Pull(grid,new(1,2),new(7,2),[],hook.HookReach)==null,"six-cell wall");
        foreach(int cap in new[]{30,40,50})
        {
            var traveller=new Chronicle{Cap=cap};
            traveller.LearnFirst();traveller.Gain(5000);
            traveller=Reload(traveller);
            Require(traveller.Level==cap && traveller.Points==cap-1,"level cap");
            foreach(string skill in new[]{"Торг","Сбор","Следопыт"})
            {
                for(int i=0;i<5;i++)Require(traveller.Study(skill),skill);
                Require(!traveller.Study(skill),"rank five cap");
            }
            traveller.Region="Долина";
            Require(traveller.Pace==6.25 && traveller.Discount==10 && traveller.GatheringYield==4,"travel effects");
        }
        Console.WriteLine("Homestead: garden, clock, diet, persistent bear, 5 harvest points, bench, rope, 6-tile hook, 30/40/50 and skills passed.");
    }
}
