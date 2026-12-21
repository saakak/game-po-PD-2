namespace LabyrinthOfAncients.Engine;

public sealed partial class Chronicle
{
    internal static readonly (string Name,int Price)[] WaysideGoods=[
        ("Вяленые груши",10),("Кожа",11),("Звездолист",25),("Кварц",12),("Черничный мёд",18)];
    internal bool RoadShop=>Region==Byways.Trader.Region && HoursOpen!=0 &&
        Residents.GetValueOrDefault("wanderer") is {Activity:"walk"};
    internal bool AtPeddler=>Battle==null && (Hall?.AtCounter(this,new(X,Y))==true
        || Road!=null && TrailStop.All.Any(stop=>stop.Kind==Wayside.Trade && stop.InRange(this))
        || RoadShop && InReachOf("wanderer",Byways.Trader.X,Byways.Trader.Y));

    internal bool ShopOnRoute(string name)
    {
        if(!AtPeddler)return false;
        int price=WaysideGoods.FirstOrDefault(g=>g.Name==name).Price;
        if(price<1 || Coins<price || Get(name)==int.MaxValue)return false;
        Coins-=price;
        ReceivePurchase(name,1);
        return true;
    }
    internal int WaysideFee(Gear item)=>Outfitting.Wearable(item) && item.Slot is WeaponSlot or CoatSlot && RepairCost(item)>0
        ?RepairCost(item)+3:0;
    internal bool MendOnRoute(Gear item)
    {
        int fee=WaysideFee(item);
        if(!AtPeddler || fee==0 || !Bag.Contains(item) || Coins<fee)return false;
        Coins-=fee;
        item.Durability=12;
        return true;
    }
    internal bool SellTrophies()=>SellOnRoute(TrophyStock().ToArray());
    internal bool SellOnRoute(IReadOnlyList<TrophyStack> lot)=>AtPeddler && PayTrophies(lot);
}
