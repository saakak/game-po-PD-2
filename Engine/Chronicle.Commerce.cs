namespace LabyrinthOfAncients.Engine;

internal sealed record Commodity(string Name,int Price,int BuyBack,string Use,bool FairOnly=false);

public sealed partial class Chronicle
{
    internal static readonly Commodity[] Goods=[
        new("Полотно",6,2,"Стёганка, лист крушины, подкладка и ремкомплект"),
        new("Кожа",9,3,"Броня, клык на шнурке и стремена"),
        new("Медный лом",5,2,"Колокольчик, ремкомплект, пружина и стремена"),
        new("Янтарь",12,5,"Лист крушины, воронёный сплав и фляга"),
        new("Волчий клык",17,7,"Талисман и заказ охотника"),
        new("Семена",2,0,"Сад Друида"),
        new("Перегной",4,1,"Более щедрый урожай"),
        new("Вяленые груши",9,3,"+12 энергии или сырьё для тоника"),
        new("Кварц",0,3,"Руны, сплавы, фляга и пружина"),
        new("Звездолист",22,7,"Ветвь рассвета, живица, настой и корм для Мороша",true),
        new("Черничный мёд",15,5,"+22 энергии при употреблении",true),
        new("Ягоды",0,2,"Настой, живица и ягодный тоник"),
        new("Спелые ягоды",0,4,"Корм для Мороша и поручения травника"),
        new(NorthBank.Perch,0,4,"Начинка для расстегая на мельнице Велиса"),
        new("Шелуха кварца",0,9,"Трофей из штольни"),
        new("Бронзовая бляха",0,12,"Трофей из пещеры"),
        new("Осколок нимба",0,21,"Трофей с террас"),
        new("Тёплый шлак",0,21,"Трофей из Литейной"),
        ..Treasury.Loot
    ];
    internal bool MarketDay=>Day%3==2;
    internal int Discount=>Math.Min(25,(Reputation>=6?10:Reputation>=3?5:0)+(Wears("bell")?5:0)+Get("Торг")*2);
    internal int Offer(Commodity good)=>good.Price<=0 ? 0 : Math.Max(good.BuyBack+1,(good.Price*(100-Discount)+99)/100);
    internal int Sale(Commodity good)=>good.BuyBack<=0?0:good.BuyBack+
        (good.Price==0 && good.Name!="Кварц" && Get("Торг")>=3 ? 1:0);
    internal static bool TrophyForSale(Commodity g)=>Treasury.Index(g.Name)>=0 ||
        g.Name is "Бронзовая бляха" or "Тёплый шлак" or "Осколок нимба" or "Шелуха кварца";
    internal readonly record struct TrophyStack(Commodity Good,int Count,int Price)
    {
        internal long Amount=>(long)Count*Price;
    }
    internal IEnumerable<TrophyStack> TrophyStock()=>Goods.Where(g=>TrophyForSale(g) && Get(g.Name)>0)
        .Select(g=>new TrophyStack(g,Get(g.Name),Sale(g)));
    internal int TrophyPurse()=>(int)Math.Min(int.MaxValue,TrophyStock().Sum(row=>row.Amount));

    internal bool SellToMira(IReadOnlyList<TrophyStack> lot)=>HoursOpen!=0 && Trail.Nearby(this,Market.Mira) && PayTrophies(lot);

    // Check the whole quote before removing anything. The button from an
    // older screen must never sell a new stack or a crafting ingredient.
    private bool PayTrophies(IReadOnlyList<TrophyStack> lot)
    {
        if(lot.Count==0 || lot.Count>Goods.Length)return false;
        long total=0;
        var seen=new HashSet<string>();
        foreach(var row in lot)
        {
            var g=row.Good;
            if(g==null || !Goods.Contains(g) || !TrophyForSale(g) || !seen.Add(g.Name) ||
                row.Count<=0 || row.Count!=Get(g.Name) || row.Price!=Sale(g) || row.Price<=0)return false;
            total+=row.Amount;
        }
        if(total+Coins>int.MaxValue)return false;
        foreach(string name in seen)Values.Remove(name);
        Coins+=(int)total;
        return true;
    }

    internal bool TradeGood(Commodity good,bool sell,int count=1)
    {
        if(Battle!=null || HoursOpen==0 || !Goods.Contains(good) || count is <1 or >99)return false;
        int price=sell?Sale(good):Offer(good);
        if(price<=0 || !sell && good.FairOnly && !MarketDay || sell && Get(good.Name)<count || !sell && Coins<price*count)return false;
        int delta=sell?-count:count;
        Coins-=delta*price;
        Add(good.Name,delta);
        return true;
    }
    internal bool ShopQuartz(int count=1)
    {
        if(Battle!=null || HoursOpen==0 || count is <1 or >99 || Coins<ShardPrice*count)return false;
        Coins-=ShardPrice*count;
        Add("Кварц",count);
        return true;
    }
    internal static readonly (string Name,int Restore)[] Snacks=[
        ("Лимонник",18),("Вяленые груши",12),("Черничный мёд",22),("Настой звездолиста",32),(Tonic,30),
        (NorthBank.FishPie,24),(NorthBank.Bun,14)];
    internal bool Eat(string item)
    {
        int value=SnackStrength(Snacks.FirstOrDefault(s=>s.Name==item).Restore);
        if(Battle!=null || Get(item)<=0 || Energy>=MaxEnergy || value<=0)return false;
        Add(item,-1);
        Energy=Math.Min(MaxEnergy,Energy+value);
        return true;
    }
    internal bool Infuse()
    {
        if(Battle!=null || Get("Ягоды")<2 || Get("Звездолист")<1)return false;
        Add("Ягоды",-2);Add("Звездолист",-1);
        Add("Настой звездолиста");
        return true;
    }
}
