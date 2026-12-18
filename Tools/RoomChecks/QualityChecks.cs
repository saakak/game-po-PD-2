using LabyrinthOfAncients.Engine;
using System.IO;

internal static class QualityChecks
{
    internal static void Run()
    {
        static void Check(bool yes,string label){if(!yes)throw new Exception("Качество  "+label);}
        foreach(string role in new[]{"Мечник","Друид","Крюкарь"})
        {
            var h=new Chronicle{Name=role,Rank=2,Region="Долина",X=24,Y=22};
            h.Flags.Add("awake");
            Check(h.UsingStarter && h.JoinSmiths(),"начало");
            var simple=new Gear{Slot=Chronicle.WeaponSlot,Quality=GearQuality.Common};
            h.Bag.Add(simple);
            string before=h.Snapshot();
            Check(!h.Temper(simple,new Random(4),out _) && !h.Engrave(simple) && !h.OrderHeat(simple,simple.Power) &&
                !h.Polish(simple) && !h.OrderRune(simple) && h.Snapshot()==before,"обычное оружие нельзя улучшить");
            Check(h.ForgePersonal(),"ковка");var piece=h.Bag.Last();
            Check(piece.Quality==GearQuality.Rare && h.Equip(piece) && !h.UsingStarter,"первое оружие");
            int power=piece.Power,money=h.Coins;
            Check(!h.Engrave(piece) && !h.OrderRune(piece) && h.OrderHeat(piece,power) && !h.OrderHeat(piece,power) &&
                piece.Power==power+1 && h.Coins==money-h.SmithFee,"закалка, одна покупка");
            Check(h.Polish(piece) && piece.Quality==GearQuality.Epic && !h.Polish(piece) && h.Engrave(piece) && piece.Rune==1,
                "эпическое с руной");
            Check(h.ForgePersonal() && !h.Polish(h.Bag.Last()),"скидка использована");
            h.Add("Кварц");
            int now=h.Coins;
            Check(h.Polish(h.Bag.Last()) && h.Coins==now-36 && h.Shards==0,"платная огранка");
            string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".campaign");
            try
            {
                h.Save(file);h=Chronicle.Load(file);
                Check(!h.GuildPolish && h.Bag.Single(x=>x.Worn) is {Quality:GearQuality.Epic,Rune:1},"сохранение свойств");
                var old=new Chronicle{Name=role};
                old.Bag.Add(new Gear{Name=old.PersonalWeapon,Slot=Chronicle.WeaponSlot,Power=7,Rune=2,Worn=true});
                File.WriteAllText(file,old.Snapshot().Replace("\"Quality\":2,",""));
                var reload=Chronicle.Load(file);
                Check(reload.Bag[0].AllowsRune && reload.Bag[0].Bonus==9 && reload.Bag[0].Id==old.Bag[0].Id,"старая вещь");
                void RejectCorrupt(string payload)
                {
                    File.WriteAllText(file,payload);
                    try{Chronicle.Load(file);}
                    catch(InvalidDataException){return;}
                    throw new InvalidOperationException("Принято повреждённое сохранение");
                }
                var data=System.Text.Json.Nodes.JsonNode.Parse(old.Snapshot())!;
                data["Values"]=null;
                RejectCorrupt(data.ToJsonString());
                data=System.Text.Json.Nodes.JsonNode.Parse(old.Snapshot())!;
                data["Bag"]![0]=null;
                RejectCorrupt(data.ToJsonString());
                data=System.Text.Json.Nodes.JsonNode.Parse(old.Snapshot())!;
                data["Bag"]![0]!["Durability"]=-1;
                RejectCorrupt(data.ToJsonString());
            }
            finally{File.Delete(file);}
        }
        var smith=new Chronicle{Name="Мечник",Rank=2,Region="Долина",X=24,Y=22,Coins=410};
        smith.Flags.UnionWith(["awake","chart.paid"]);
        Check(smith.JoinSmiths() && smith.BuyStockGear("guard") && smith.BuyStockGear("guard"),"две одинаковые кольчуги");
        var first=smith.Bag[0].Id;
        var second=smith.Bag[1].Id;
        var shell=Outfitting.Find("shell")!;
        smith.Add("Перламутр",2);smith.Add("Лунная соль");
        Check(smith.CanMake(shell,[first]) && smith.CanMake(shell,[second]) && smith.Polish(smith.Bag[0]),"исходные заготовки");
        var saved=Path.GetTempFileName();
        try
        {
            smith.Save(saved);smith=Chronicle.Load(saved);
            var prior=smith.Snapshot();
            Check(!smith.CanMake(shell,[first]) && !smith.Make(shell,[first]) && smith.Snapshot()==prior,
                "эпическая кольчуга должна остаться в рюкзаке после загрузки");
            Check(smith.Components("guard").Single().Id==second && smith.Make(shell,[second]) &&
                smith.Bag.Single(g=>g.Id==first).Quality==GearQuality.Epic && !smith.Bag.Any(g=>g.Id==second),
                "разобран только обычный экземпляр");
        }
        finally{File.Delete(saved);}
        Check(Outfitting.Plans.All(p=>Chronicle.CraftedQuality(p)!=GearQuality.Legendary),"нельзя выковать легенду");
        var bag=new Chronicle{Coins=1400};
        Gear Post(string id,int rune=0,int lining=0)
        {
            var p=Outfitting.Find(id)!;
            var item=new Gear{Slot=p.Slot,Name=p.NameFor(bag),Blueprint=p.Id,Power=p.Power,Rune=rune,Lining=lining,
                Quality=p.Tier==4?GearQuality.Legendary:GearQuality.Epic};
            bag.Bag.Add(item);
            return item;
        }
        GearStats Read()=>new(bag.BasicDamage,bag.BattleHealth,bag.MaxEnergy);
        foreach(var piece in new[]{Post("guard",1,2),Post("shell"),Post("glow",3),Post("bell"),Post("redsky",2),Post("zenith")})
        {
            string snapshot=bag.Snapshot();
            var predicted=bag.CompareWithWorn(piece);
            var prior=Read();
            Check(snapshot==bag.Snapshot() && bag.Equip(piece) && Read()-prior==predicted && bag.CompareWithWorn(piece)==default,
                "сравнение "+piece.Name);
        }
        var damaged=bag.Bag.Last();
        damaged.Durability=0;
        Check(bag.UsingStarter && GearStats.Of(damaged)==default,"сломанное оружие не даёт бонусов");
        bag.Add(Chronicle.RepairKit);
        Check(bag.MendOnRoad(damaged) && !bag.UsingStarter && GearStats.Of(damaged)==new GearStats(25,25,20),
            "возврат всех эффектов после ремонта");
        Console.WriteLine("Качество · 3 героя, закалка, дар, руны, прежние вещи, запрет ковки легенд");
    }
}
