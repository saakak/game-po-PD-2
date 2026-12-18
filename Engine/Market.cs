namespace LabyrinthOfAncients.Engine;

// Points below are on the walking side of the stall. The counter occupies
// the row behind the shopkeeper, never the main east–west road.
internal static class Market
{
    internal const int West=86, East=115, Grocer=95, Courier=105, StallY=22;
    internal static readonly Landmark Mira=new("Долина",Grocer,23,"grocer","Тарва · Лавка Миры");
    internal static readonly Landmark Lian=new("Долина",92,21,"atelier","Тарва · Мастерская Лиана");
    internal static readonly (int X,int Y)[] Orchards=[
        (87,18),(88,21),(88,28),(91,29),(96,31),(104,31),(110,29),(113,28),(114,21),(112,17),
        (90,11),(94,12),(106,12),(110,12),(92,39),(103,38),(107,39),(114,38)];
    internal static bool Counter(int x,int y) => y==StallY && (Math.Abs(x-Grocer)<=1 || Math.Abs(x-Courier)<=1);
}

public sealed partial class Chronicle
{
    public const int DeliveryPay=60, InnPrice=12, LunchPrice=6;
    public bool TakeDelivery() => HoursOpen==1 && Has("blade.paid") && !Has("parcel.paid") && Flags.Add("parcel.taken");
    public bool HandParcel() => Has("parcel.taken") && !Has("parcel.paid") && Flags.Add("parcel.signed");
    public bool ReturnReceipt()
    {
        if(HoursOpen==0 || !Has("parcel.taken") || !Has("parcel.signed") || !Flags.Add("parcel.paid")) return false;
        Coins+=DeliveryPay;
        Reputation+=2;
        Gain(45);
        return true;
    }
    public bool StayAtInn()
    {
        if(Coins<InnPrice) return false;
        Coins-=InnPrice;
        Rest();
        return true;
    }
    public bool BuyLunch()
    {
        if(HoursOpen==0 || Coins<LunchPrice || Energy>=MaxEnergy) return false;
        Coins-=LunchPrice;
        Energy=Math.Min(MaxEnergy,Energy+10);
        return true;
    }
}
