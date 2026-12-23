namespace LabyrinthOfAncients.Engine;

public sealed partial class Chronicle
{
    internal const int EnchantFee=30, EnchantGrade=2, LicenseCost=60, ShardPrice=9;
    internal const string Runecrafter="Маг-рунник", SmithName="Кузнец";
    internal bool Runist => Trade==Runecrafter;
    internal int LicenseFee => Has("rune.license") ? 0 : LicenseCost;
    internal int RuneGrade => 2+Get("Начертание")+Get("Глубина");
    internal int ShardCost => 2-Get("Огранка");
    internal int Shards => Get("Кварц");
    internal static int RepairCost(Gear item) => Math.Max(0,12-item.Durability)*2;

    private bool OwnWeapon(Gear g) => Battle==null && g.Slot=="Оружие" && Bag.Contains(g);

    internal bool Repair(Gear item)
    {
        int fee=RepairCost(item);
        if(Battle!=null || HoursOpen==0 || fee==0 || Coins<fee || !Bag.Contains(item) ||
            !Outfitting.Wearable(item) || item.Slot==CharmSlot) return false;
        Coins-=fee;
        item.Durability=12;
        return true;
    }

    // The workshop and bag are two mutually exclusive locations in one
    // Chronicle snapshot. Payment and deposit happen together, even across 18:00.
    internal bool OrderRune(Gear item)
    {
        if(Service!=null || HoursOpen==0 || !OwnWeapon(item) || !item.AllowsRune || item.Durability<=0 ||
            item.Rune>=EnchantGrade || Coins<EnchantFee || item.Worn && WouldLoseLastHp(item)) return false;
        Bag.Remove(item);
        Energy=Math.Min(Energy,MaxEnergy);
        Service=item;
        Service.Rune=EnchantGrade;
        Coins-=EnchantFee;
        Elapse(30);
        return true;
    }

    internal bool CollectRune()
    {
        // The clerk leaves the completed order in the lockbox after hours.
        if(Battle!=null || Service is not { } item || Bag.Any(g=>g.Id==item.Id)) return false;
        if(Bag.Any(g=>g.Worn && g.Slot==item.Slot)) item.Worn=false;
        Bag.Add(item);
        Service=null;
        return true;
    }

    internal bool LearnTracing() => Battle==null && Rank>=2 && Has("blade.paid") && Flags.Add("rune.lesson");

    internal bool ChangeTrade(string target)
    {
        if(!TradeAccess || Trade==target || target is not (Runecrafter or SmithName or Alchemist or Mechanic))return false;
        int cost=TradeCost(target);
        if(Coins<cost || target!=SmithName && !Has(TradeMark(target)+".lesson") ||
            target is Alchemist or Mechanic && !AtBench(target))return false;
        Coins-=cost;
        if(target!=SmithName && Flags.Add(TradeMark(target)+".license"))
        {
            if(target==Runecrafter)Add("Кварц",2);
            else
            {
                var kit=BenchRecipes.First(p=>p.Trade==target);
                Add(kit.Main,kit.Units);
                Add(kit.Extra,kit.Extras);
            }
        }
        Retrain(target);
        return true;
    }

    internal bool BuyQuartz()
    {
        if(!Runist || Battle!=null || Coins<ShardPrice) return false;
        Coins-=ShardPrice;
        Add("Кварц");
        return true;
    }

    internal bool Inscribe(Gear item)
    {
        if(!Runist || !OwnWeapon(item) || !item.AllowsRune || item.Durability<=0 || item.Rune>=RuneGrade || Shards<ShardCost) return false;
        Add("Кварц",-ShardCost);
        item.Rune=RuneGrade;
        if(Flags.Add("rune.first")) CraftPoints++;
        return true;
    }
}
