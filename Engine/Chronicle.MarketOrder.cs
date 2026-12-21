namespace LabyrinthOfAncients.Engine;

internal sealed record OrderMaterial(string Name,int Have,int Need,int Price,string Source)
{
    internal int Missing=>Math.Max(0,Need-Have);
    internal int Cost=>Missing*Price;
}

internal sealed record MarketOrder(Blueprint Plan,int Day,OrderMaterial[] Lines)
{
    internal int Total=>Lines.Sum(line=>line.Cost);
    internal bool Partial=>Lines.Any(line=>line.Missing>0 && line.Price==0);
}

public sealed partial class Chronicle
{
    internal MarketOrder? QuoteOrder(Blueprint plan)
    {
        if(!ReferenceEquals(Outfitting.Find(plan.Id),plan) || !DesignKnown(plan) ||
            !(plan.Rune?Runist:Smith))return null;

        var lines=new List<OrderMaterial>();
        foreach(var group in plan.Materials.GroupBy(m=>m.Item))
        {
            string name=group.Key;
            var good=Goods.SingleOrDefault(g=>g.Name==name);
            int need=group.Sum(m=>m.Count), have=Get(name);
            int price=good is {Price:>0} && (!good.FairOnly || MarketDay) && need-have<=99 ? Offer(good):0;
            string source=Outfitting.MaterialHelp(name);
            if(good is {FairOnly:true} && !MarketDay)
                source+=$". Ярмарка Миры в день {Day+(5-Day%3)%3}";
            if(name is "Железо" or "Уголь" && Smith)
                source+=$" или набор у Миры за {Money(SupplyOffer.Price)}";
            lines.Add(new(name,have,need,price,source));
        }
        foreach(var group in plan.Parts.GroupBy(id=>id))
        {
            var part=Outfitting.Find(group.Key)!;
            string source=part.Rune?"Рунная мастерская Ирдена":"Кузница Торна в Велисе";
            if(part.Price>0)source+=$" или Лиан в Тарве за {part.Price} м.";
            lines.Add(new(part.NameFor(this),Components(group.Key).Count(),group.Count(),0,source));
        }
        return new(plan,Day,lines.ToArray());
    }

    internal bool BuyOrder(MarketOrder quote)
    {
        if(HoursOpen==0 || !Trail.Nearby(this,new Landmark("Долина",Market.Grocer,Market.StallY+1,"grocer","Мира")) ||
            QuoteOrder(quote.Plan) is not {} current || current.Day!=quote.Day ||
            !current.Lines.SequenceEqual(quote.Lines) || current.Total<=0 || Coins<current.Total)return false;

        // Validate the entire basket before changing either ledger.
        Coins-=current.Total;
        foreach(var line in current.Lines)
            if(line.Cost>0)ReceivePurchase(line.Name,line.Missing);
        return true;
    }
}
