namespace LabyrinthOfAncients.Engine;

public sealed partial class Chronicle
{
    public const string Commission="Клинок Леты";
    public const int CommissionPay=120;
    public const int SupplyPrice=18;
    public bool ApprenticeEligible => Trade is "" or "Нет";
    public bool Smith => Trade=="Кузнец";
    public string PersonalWeapon => Name switch
    {
        "Мечник"=>"Дозорный меч", "Друид"=>"Серп рощи", _=>"Стальной крюк"
    };
    public int WeaponPower => 4+Math.Max(Name=="Мечник"?1:0,Get("Точность"));
    public int TemperChance => Math.Min(100,80+10*Get("Техника"));
    public int Rent => Reputation>=3 ? 3 : 6;
    public bool HasStock => Get("Железо")>0 && Get("Уголь")>0;
    public Gear? OrderBlade => Bag.Find(g=>g.Name==Commission && g.Slot=="Заказ" && !g.Worn);
    public bool JoinSmiths()
    {
        if(!ApprenticeEligible || !Has("awake")) return false;
        Trade="Кузнец";
        Add("Железо",3);
        Add("Уголь",3);
        Gain(25);
        return true;
    }
    public bool Practice(string skill)
    {
        bool valid=Smith && skill is "Техника" or "Точность" && Get(skill)<2 ||
            Runist && skill is "Начертание" or "Огранка" && Get(skill)<1;
        if(!valid && !CanTrainTalent(skill) && !CanLearnField(skill) || Battle!=null || CraftPoints<1) return false;
        CraftPoints--;
        Add(skill);
        return true;
    }
    public bool Supplies()
    {
        if(!Smith || Coins<SupplyPrice) return false;
        Coins-=SupplyPrice;
        Add("Железо");
        Add("Уголь");
        return true;
    }
    public bool Equip(Gear item)
    {
        if(Battle!=null || !Outfitting.Wearable(item) || !Bag.Contains(item) || item.Durability<=0) return false;
        foreach(var gear in Bag.Where(g=>g.Slot==item.Slot)) gear.Worn=false;
        item.Worn=true;
        Energy=Math.Min(Energy,MaxEnergy);
        return true;
    }
    public bool ForgePersonal()
    {
        if(Battle!=null || !Smith || !HasStock || Coins<ForgeFee) return false;
        Coins-=ForgeFee;
        Add("Железо",-1);
        Add("Уголь",-1);
        Bag.Add(new Gear { Name=PersonalWeapon,Quality=GearQuality.Rare,Slot="Оружие",Power=WeaponPower });
        return true;
    }
    public bool Temper(Gear item,Random random,out bool improved)
    {
        improved=false;
        if(Battle!=null || !Smith || !HasStock || Coins<ForgeFee || item.Slot!="Оружие" || !Bag.Contains(item) || item.Durability<=0 || !item.AllowsHeat || item.Power>=HeatLimit(item)) return false;
        Coins-=ForgeFee;
        Add("Уголь",-1);
        improved=random.Next(100)<TemperChance;
        if(improved)
        {
            Add("Железо",-1);
            item.Power=Math.Min(HeatLimit(item),item.Power+2);
        }
        return true;
    }
    public bool TakeOrder()
    {
        if(!Has("watch.paid") || Has("blade.paid") || !Flags.Add("blade.taken")) return false;
        Add("Заготовка Леты");
        return true;
    }
    public bool ForgeOrder()
    {
        if(!Smith || !Has("blade.taken") || Has("blade.paid") || Get("Заготовка Леты")!=1 || OrderBlade!=null) return false;
        Add("Заготовка Леты",-1);
        Bag.Add(new Gear {Name=Commission,Quality=GearQuality.Common,Slot="Заказ",Power=WeaponPower});
        return true;
    }
    public bool DeliverOrder()
    {
        var blade=OrderBlade;
        if(!Has("blade.taken") || blade==null || !Flags.Add("blade.paid")) return false;
        Bag.Remove(blade);
        Reputation+=2;
        Coins+=CommissionPay;
        CraftPoints++;
        Gain(70);
        return true;
    }
}
