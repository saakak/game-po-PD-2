using LabyrinthOfAncients.Engine;
using System.IO;

internal static class ArtisanChecks
{
    static void Check(bool ok,string line)
    {
        if(!ok)throw new InvalidOperationException("Дом мастеров · "+line);
    }
    static Chronicle Reload(Chronicle s)
    {
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".json");
        try { s.Save(path);return Chronicle.Load(path); }
        finally { if(File.Exists(path))File.Delete(path); }
    }
    static Gear Give(Chronicle state,string id)
    {
        var plan=Outfitting.Find(id)!;
        var item=new Gear{Blueprint=id,Name=plan.NameFor(state),Slot=plan.Slot,Power=plan.Power};
        state.Bag.Add(item);
        Check(state.Equip(item),"надеть "+id);
        return item;
    }
    internal static void Run()
    {
        foreach(string role in new[]{"Мечник","Друид","Крюкарь"})
        foreach(int budget in new[]{9,12})
        {
            var h=new Chronicle{Name=role,Region="Долина",X=156,Y=23,Rank=1,Coins=44,Trade=Chronicle.SmithName,CraftPoints=budget};
            h.Add("Стойкость");h.Add("Железо",4);
            Check(!h.RegisterSmith() && !h.FinishPractice(0,2),"закрытый город");
            h.Rank=2;h.Coins=300;
            Check(!h.RegisterSmith() && !h.Practice("Клёпка"),"до клинка");
            h.Flags.Add("blade.paid");h.Coins=44;
            Check(!h.RegisterSmith() && !h.Has("smith.license"),"не хватает монет");
            h.Coins=300;h.X=146;
            Check(!h.RegisterSmith(),"вдали от Руты");h.X=156;
            Check(h.RegisterSmith() && !h.RegisterSmith() && h.Coins==255,"клеймо оплачено однажды");
            Check(!h.Practice("Клёпка") && !h.Practice("Вязь") && !h.Practice("Высокая сталь"),"зависимости");
            Check(h.Practice("Техника") && h.Practice("Техника") && h.Practice("Точность"),"основы");
            var coat=Give(h,"quilt");
            var charm=Give(h,"bell");
            var weapon=Give(h,"dawn");
            int hp=h.BattleHealth,energy=h.MaxEnergy;
            for(int i=1;i<=3;i++)
            {
                Check(h.Practice("Клёпка") && h.Practice("Высокая сталь") && h.Stitch(coat) && !h.Stitch(coat) &&
                    h.Get("Железо")==4-i && h.BattleHealth==hp+3*i && h.TemperLimit==10+i,"подкладка и предел "+i);
            }
            Check(!h.Stitch(charm) && !h.Stitch(weapon) && !h.Practice("Клёпка"),"неверная вещь или предел");
            Check(h.Unequip(coat) && !h.Components("quilt").Any() && h.Equip(coat),"защита от разборки");
            h.Add("Железо",2);h.Add("Уголь",2);
            var rng=new Random(1);
            Check(h.Temper(weapon,rng,out bool ok) && ok && h.Temper(weapon,rng,out ok) && ok &&
                !h.Temper(weapon,rng,out _) && weapon.Power==13,"высокая сталь");
            int beforeLicense=h.Coins;
            Check(h.Investment==budget && h.LearnTracing() && h.ChangeTrade(Chronicle.Runecrafter) &&
                  h.CraftPoints==budget/2 && h.Investment==budget/2 && h.TemperLimit==10 && h.Coins==beforeLicense-Chronicle.LicenseCost &&
                  h.Name==role && h.Get("Стойкость")==1 && h.BattleHealth==hp+9,"смена "+budget);
            Check(!h.Stitch(coat) && h.Practice("Начертание") && h.Practice("Огранка") &&
                h.Practice("Вязь") && h.Practice("Глубина") && h.RuneGrade==4,"руны и ветви");
            Check(h.Stitch(coat) && h.Stitch(charm) && !h.Stitch(charm) && !h.Stitch(weapon) &&
                h.BattleHealth==hp+11 && h.MaxEnergy==energy+3 && h.Shards==0,"вязь и клёпка вместе");
            Check(h.BuyQuartz() && h.Inscribe(weapon) && weapon.Rune==4 && !h.Inscribe(weapon),"сила руны");
            int fromRunes=h.Investment;
            Check(h.ChangeTrade(Chronicle.SmithName) && h.Investment==fromRunes/2 &&
                Artisan.Talents.All(t=>h.Get(t.Key)==0) && !h.RegisterSmith() && h.ArtisanLicense,"лицензия сохранена");
            h=Reload(h);
            Check(h.Bag.Single(g=>g.Id==coat.Id) is {Lining:3,Rune:1,Worn:true} && h.MaxEnergy==energy+3 &&
                h.BattleHealth==hp+11 && h.Bag.Single(g=>g.Id==weapon.Id).Bonus==17,"наследование вещей");
            for(int i=0;i<12;i++)
            {
                int points=h.CraftPoints,start=h.Minutes,goal=h.WorkGoal;
                var m=h.WorkMarks;
                var matches=(from a in Enumerable.Range(0,4) from b in Enumerable.Range(0,4)
                    where a<b && m[a]+m[b]==goal select (a,b)).ToArray();
                Check(matches.Length>=1,"разрешимая смена");
                Check(!h.FinishPractice(-1,4) && !h.FinishPractice(0,0) && !h.FinishPractice(0,1) &&
                    h.CraftPoints==points && h.Minutes==start,"ошибка бесплатна");
                var (left,right)=matches[0];
                Check(h.FinishPractice(left,right) && h.Minutes==start+45 && h.CraftPoints==points+1,"смена "+i);
                h=Reload(h);
                Check(!h.FinishPractice(left,right) && h.CompletedPractice,"повтор после загрузки");h.Rest();
            }
            h.Minutes=h.Day*1440-1;
            var pair=(from a in Enumerable.Range(0,4) from b in Enumerable.Range(0,4)
                where a<b && h.WorkMarks[a]+h.WorkMarks[b]==h.WorkGoal select (a,b)).First();
            Check(h.FinishPractice(pair.a,pair.b) && h.CompletedPractice && h.Hour==0,"после полуночи");
        }
        var courier=new Chronicle{Region="Долина",X=98,Y=27,Minutes=480};
        var timed=Notice.ByKey("letter");
        var watch=Give(courier,"hourglass");
        Check(courier.JobMinutes(Notice.ByKey("search"))==0 && courier.Sign(timed) &&
            courier.Job("letter")!.Deadline==770 && courier.Unequip(watch),"срок при подписании");
        courier=Reload(courier);courier.Elapse(289);
        Check(courier.OnJob("letter") && courier.Job("letter")!.Deadline==770,"часы сняты");
        courier.Elapse(1);courier=Reload(courier);
        Check(!courier.OnJob("letter") && courier.Reputation==-timed.Penalty,"штраф один раз");
        var plant=Trail.Shrubs[0];
        var herbs=new Chronicle{Region=plant.Region,X=plant.X,Y=plant.Y};
        Give(herbs,"silk");
        Check(herbs.Gather(plant) && !herbs.Gather(plant) && herbs.Get("Звездолист")==2,"плащ росы");
        Give(herbs,"clouds");
        Check(herbs.MaxEnergy==125 && herbs.Energy==100,"полотно не лечит при надевании");
        herbs.Rest();Check(herbs.Energy==125,"сон с облачным полотном");
        Console.WriteLine("OK Artisan · 24 recipes, 3 heroes, 9 → 4, 12 → 6, 12 shifts, timed order and equipment");
    }
}
