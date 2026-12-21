using LabyrinthOfAncients.Engine;

internal static class MarketOrderChecks
{
    internal static void Run()
    {
        static void Check(bool ok,string label)
        {
            if(!ok)throw new InvalidOperationException("Мира · "+label);
        }
        static Chronicle Customer()=>new(){Trade=Chronicle.SmithName,Region="Долина",
            X=Market.Grocer,Y=23,Minutes=480,Coins=120};
        static Blueprint Plan(string id)=>Outfitting.Find(id)!;
        var s=Customer();
        s.Add("Полотно");
        var quilt=s.QuoteOrder(Plan("quilt"))!;
        Check(quilt.Total==25 && !quilt.Partial,"остатки");
        s.Coins=24;
        Check(!s.BuyOrder(quilt) && s.Coins==24 && s.Get("Полотно")==1 && s.Get("Кожа")==0,"недостаточно денег");
        s.Coins=25;
        s.Minutes=1080;
        Check(!s.BuyOrder(quilt),"закрыто");
        s.Minutes=480;
        s.Battle=new();
        Check(!s.BuyOrder(quilt),"бой");
        s.Battle=null;
        s.X=10;
        Check(!s.BuyOrder(quilt),"вдали от лавки");
        s.X=Market.Grocer;
        s.Trade=Chronicle.Runecrafter;
        Check(!s.BuyOrder(quilt),"смена профессии");
        s.Trade=Chronicle.SmithName;
        s.Add("Торг",5);s.Reputation=6;
        Check(!s.BuyOrder(quilt),"устаревшая скидка");
        var discounted=s.QuoteOrder(Plan("quilt"))!;
        Check(discounted.Total==20 && s.BuyOrder(discounted) && !s.BuyOrder(discounted) &&
            s.Coins==5 && s.Get("Полотно")==2 && s.Get("Кожа")==1,"подтверждение");
        var cloth=Chronicle.Goods.Single(g=>g.Name=="Полотно");
        s.Coins=100;
        Check(s.TradeGood(cloth,true) && !s.BuyOrder(discounted),"продажа");
        var stale=s.QuoteOrder(Plan("quilt"))!;
        Check(s.TradeGood(cloth,true) && !s.BuyOrder(stale) && s.Get("Полотно")==0,"изменение остатков");
        var refill=s.QuoteOrder(Plan("quilt"))!;
        Check(refill.Total==2*s.Offer(cloth) && s.BuyOrder(refill) && s.Coins<100,"докупка");
        Check(s.QuoteOrder(Plan("fleece"))==null,"лицензия");
        s.Flags.UnionWith(["smith.license","unique.twin"]);
        Check(s.QuoteOrder(Plan("twin"))==null,"уникальный предмет");

        s=Customer();
        var sail=s.QuoteOrder(Plan("sail"))!;
        Check(sail.Partial && s.BuyOrder(sail) && s.Get("Парусная нить")==0 &&
            s.Get("Полотно")==1 && s.Bag.Count==0,"Лиор и детали");
        s.Trade=Chronicle.Runecrafter;
        Check(s.QuoteOrder(Plan("leaves"))!.Total==0,"до ярмарки");
        s.Minutes+=1440;
        var fair=s.QuoteOrder(Plan("leaves"))!;
        s.Minutes+=1440;
        Check(!s.BuyOrder(fair),"ярмарка прошла");
        s.Minutes-=1440;
        Check(fair.Total==44 && s.BuyOrder(fair) && s.Get("Звездолист")==2 && s.FreshLeaves==0 &&
            s.Shards==0 && s.Bag.Count==0,"только ярмарочное сырьё");

        foreach(var plan in Outfitting.Plans)
        {
            s=Customer();
            s.Trade=plan.Rune?Chronicle.Runecrafter:Chronicle.SmithName;
            if(plan.Requires.Length>0)s.Flags.Add(plan.Requires);
            s.Minutes+=1440;
            s.Coins=10000;
            s.Reputation=6;s.Add("Торг",5);
            var order=s.QuoteOrder(plan)!;
            Check(s.BuyOrder(order)==(order.Total>0),plan.Id);
            foreach(var good in Chronicle.Goods.Where(g=>s.Get(g.Name)>0))
            {
                int count=plan.Materials.Where(m=>m.Item==good.Name).Sum(m=>m.Count);
                Check(s.Get(good.Name)==count && s.Offer(good)>s.Sale(good) && s.TradeGood(good,true,count),good.Name);
            }
            Check(order.Total==0?s.Coins==10000:s.Coins<10000,"выкуп "+plan.Id);
        }
    }
}
