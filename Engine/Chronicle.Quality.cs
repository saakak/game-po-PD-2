namespace LabyrinthOfAncients.Engine;

public enum GearQuality { Common, Rare, Epic, Legendary }

public sealed partial class Chronicle
{
    // The starter tool is the hero's existing base attack, not a second
    // stackable item. It is always available when no weapon is equipped.
    internal string StarterName=>Name switch {"Друид"=>"Садовый серп","Крюкарь"=>"Учебный крюк",_=>"Старый меч"};
    internal string? VisibleWeapon
    {
        get
        {
            foreach(var item in Bag)
                if(item.Worn && item.Slot==WeaponSlot && item.Durability>0)return item.Blueprint??"basic";
            return null;
        }
    }
    internal Gear? WornForRepair
    {
        get
        {
            Gear? worn=null;
            foreach(var item in Bag)
                if(item.Worn && item.Slot is WeaponSlot or CoatSlot && item.Durability<=3 &&
                    (worn==null || item.Durability<worn.Durability))worn=item;
            return worn;
        }
    }
    internal bool UsingStarter=>VisibleWeapon==null;
    internal string WeaponArt=>VisibleWeapon??"starter";
    internal static GearQuality CraftedQuality(Blueprint plan)=>
        plan.Tier==1 || plan.Id=="ore"?GearQuality.Rare:GearQuality.Epic;
    internal const int PolishPrice=36;
    internal bool GuildPolish=>Rank>=2 && !Has("quality.gift") && !Has("inlay");
    internal bool CanPolish(Gear item)=>Rank>=2 && Battle==null && Bag.Contains(item) &&
        Outfitting.Wearable(item) && item.Durability>0 && item.Quality==GearQuality.Rare &&
        (GuildPolish || Coins>=PolishPrice && Shards>=1);
    internal bool Polish(Gear item)
    {
        if(!CanPolish(item))return false;
        if(GuildPolish)Flags.Add("quality.gift");
        else{Coins-=PolishPrice;Add("Кварц",-1);}
        item.Quality=GearQuality.Epic;
        return true;
    }
    internal int SmithFee=>Reputation>=5?24:30;
    internal bool AcceptHeat(Gear item)=>Battle==null && Has("awake") && Bag.Contains(item) &&
        item.Slot==WeaponSlot && item.Durability>0 && item.AllowsHeat && item.Power<HeatLimit(item);
    internal bool OrderHeat(Gear item,int power)
    {
        if(!AcceptHeat(item) || item.Power!=power || Coins<SmithFee ||
            Region!="Долина" || !InReachOf("forge",VelisQuarter.Forge,VelisQuarter.Door))return false;
        Coins-=SmithFee;
        item.Power++;
        Elapse(30);
        return true;
    }
    internal int HeatLimit(Gear item)
    {
        int initial=Outfitting.Profile(item)?.Power??0;
        return (initial>=10?initial+2:10)+Get("Высокая сталь");
    }
}
