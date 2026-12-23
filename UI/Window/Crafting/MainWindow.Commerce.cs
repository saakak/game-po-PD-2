using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void EquipmentStall(string feedback="")
    {
        Sheet("Мастерская Лиана");
        CurrencyCard("Кошелёк",story.Coins,"Лавка открыта с 08:00 до 18:00");
        if(feedback.Length>0)Say(feedback);
        foreach(var plan in Outfitting.Plans.Where(p=>p.Price>0))
        {
            var pair=GearPair.For(plan.Id);
            var item=PriceTag(Choice($"{plan.NameFor(story)}"+(pair==null?"":"   ·   "+pair.Name)+$"\n{plan.Effects()}",()=>{
                if(story.BuyStockGear(plan.Id)){gameAudio.PlayCue("trade");EquipmentStall("Покупка в сумке   ·   "+plan.Title);}
            },story.Coins>=plan.Price),plan.Price,DesignArt(plan));
            if(pair!=null)item.ToolTip=pair.Hint(plan.Id);
        }
        PriceTag(Choice($"Кварц   ·   В сумке {story.Shards}",()=>{
            if(story.ShopQuartz()){gameAudio.PlayCue("gold");EquipmentStall("Кварц в сумке.");}
        },story.Coins>=Chronicle.ShardPrice),Chronicle.ShardPrice,HudArt.Rune);
        Choice("Ремонт и чары",()=>Visit(places.Single(p=>p.Id=="atelier")));
        Back();
    }

    // The intent belongs to one movement queue. Stopping or choosing another
    // route cannot turn a later visit to the smith into a sale.
    private (Queue<Point> Route,string Id)? buyerTrip;

    private string? LocalBuyer()
    {
        if(fight!=null)return null;
        if(story.Region=="Дом")return "forge";
        if(story.Region!="Долина")return null;
        double best=double.MaxValue;
        string? buyer=null;
        foreach(var id in new[]{"forge","grocer"})
        {
            if(id=="grocer" && story.HoursOpen==0)continue;
            var target=places.Single(p=>p.Id==id);
            if(!IsLocal(target) || NextOnFoot(id)!=id || Distance(target)>best+WorldNavigation.Reach)continue;
            var path=guidePlanner.TravelPath(story,Traveller,PositionOf(target),true);
            if(path==null)continue;
            double distance=0;
            var from=Traveller;
            double minutes=0;
            foreach(var next in path)
            {
                distance+=story.Between(from,next).Length;
                minutes+=story.ClockDistance(from,next)/Chronicle.WalkPerMinute;
                from=next;
            }
            if(id=="grocer" && story.Minutes%1440+minutes+story.WalkRemainder/Chronicle.WalkPerMinute>=Routine.CloseMinute)continue;
            if(distance<best){best=distance;buyer=id;}
        }
        return buyer;
    }
    private void OfferTrophyRoute()
    {
        int bid=story.TrophyPurse();
        if(bid<=0 || LocalBuyer() is not {} buyer)return;
        string who=buyer=="forge"?"К Торну":"К Мире";
        PriceTag(Choice(who+"   ·   Продать трофеи",()=>FindBuyer(buyer)),bid,HudArt.Chest,true);
    }
    private void FindBuyer(string id)
    {
        Approach(NextOnFoot(id));
        if(destination!=null)buyerTrip=(route,id);
    }
    private void ArriveAtStop(Landmark p)
    {
        var request=buyerTrip;
        buyerTrip=null;
        if(request is {} trip && trip.Route==route)
        {
            if(p.Id=="street" && story.Region=="Дом")
            {
                Visit(p);
                FindBuyer(trip.Id);
                return;
            }
            if(p.Id==trip.Id && story.AtBuyer(p.Id=="forge"))
            {
                BrowseGoods(true,thorn:p.Id=="forge");
                return;
            }
        }
        Visit(p);
    }

    private void TradeTabs(bool sell,bool thorn)
    {
        var tabs=new UniformGrid{Rows=1,Margin=new Thickness(0,0,5,5)};
        foreach(bool sale in new[]{false,true})
        {
            bool current=sell==sale;
            var label=sale?"Продать":thorn?"К Торну":"Купить";
            var b=BagCommand(label,()=>{
                if(!sale && thorn)Visit(places.Single(p=>p.Id=="forge"));
                else BrowseGoods(sale,thorn:thorn);
            },current);
            if(current)
            {
                b.Background=Ink("#2B6947");
                b.BorderBrush=Ink("#ADDB76");
                b.IsHitTestVisible=false;b.Focusable=false;
            }
            tabs.Children.Add(b);
        }
        Options.Children.Add(tabs);
    }
    private void BrowseGoods(bool sell,string message="",bool thorn=false)
    {
        if(!story.AtBuyer(thorn)){FinishAction("Подойди к продавцу. Мира работает с 08:00 до 18:00.");return;}
        string who=thorn?"Торн":"Мира";
        Sheet(who+(sell?"   ·   Выкуп":"   ·   Лавка"));
        SheetFrame.MaxWidth=780;
        TradeTabs(sell,thorn);
        string time=story.MarketDay?"Ярмарка до 18:00":"Ярмарка   ·   День "+(story.Day+(5-story.Day%3)%3);
        CurrencyCard("Кошелёк",story.Coins,sell?"Выбери товар, затем подтверди цену.":"Скидка "+story.Discount+"%   ·   "+time);
        if(message.Length>0)Options.Children.Add(Line(message,15,"#AEF0B8",true));
        var offers=Chronicle.Goods.Where(g=>sell?g.BuyBack>0 && story.Get(g.Name)>0:g.Price>0 && (!g.FairOnly || story.MarketDay))
            .OrderByDescending(g=>g.FairOnly).ToArray();
        if(sell && story.TrophyPurse() is >0 and var total)
            PriceTag(Choice("Выбрать трофеи",()=>SelectTrophies(false,thorn)),total,HudArt.Chest,true);
        if(sell)
        {
            var gear=story.Bag.Where(item=>story.GearBid(item)>0).ToArray();
            if(offers.Length==0 && gear.Length==0)Say("Продавать пока нечего. Первую бляху можно найти в Пещере звона.");
            if(gear.Length>0)Section("Запасное снаряжение");
            foreach(var item in gear)
            {
                int bid=story.GearBid(item);
                PriceTag(Choice($"{item.Name}   ·   +{item.Power}   ·   {item.Durability}/12",()=>
                {
                    Sheet(item.Name);
                    Options.Children.Add(Description(GearIcon(item.Slot),item.Slot+"   ·   "+QualityName(item.Quality),
                        "Продажу нельзя отменить. Проверь рецепты."));
                    PriceTag(Choice("Подтвердить продажу",()=>
                    {
                        bool paid=story.SellGear(thorn,item,bid);
                        if(paid)gameAudio.PlayCue("gold");
                        BrowseGoods(true,paid?item.Name+"   ·   +"+Chronicle.Money(bid):"Сделка отменена.",thorn);
                    }),bid,HudArt.Coins,true);
                    Choice("Оставить себе",()=>BrowseGoods(true,thorn:thorn));
                    Back();
                }),bid,GearIcon(item.Slot),true);
            }
            if(offers.Length>0)Section("По одному   ·   Трофеи и материалы");
        }
        foreach(var good in offers)
        {
            int amount=story.Get(good.Name),price=sell?story.Sale(good):story.Offer(good);
            string eventTag=!sell && good.FairOnly?"Ярмарка   ·   ":"";
            var b=PriceTag(Choice($"{eventTag}{good.Name}   ·   В сумке {amount}",()=>TradeQuantity(good,sell,thorn),sell||story.Coins>=price),price,
                StockIcon(good.Name),sell);
            b.ToolTip=good.Use;
        }
        Back();
    }

    private void TradeQuantity(Commodity good,bool sell,bool thorn)
    {
        int price=sell?story.Sale(good):story.Offer(good);
        int stock=story.Get(good.Name);
        Sheet(good.Name);
        CurrencyCard("Кошелёк",story.Coins,$"За штуку {price} м.   ·   В сумке {stock}");
        Options.Children.Add(Description(StockIcon(good.Name),good.Name,good.Use));
        if(good.Name==Chronicle.Starleaf)
            Say($"Свежие ×{story.FreshLeaves}   ·   Сушёные ×{stock-story.FreshLeaves}");
        if(sell && good.Name is "Ягоды" or "Янтарь" or Chronicle.Starleaf)
            Say("Может понадобиться для заказа.");
        foreach(int n in (sell?new[]{1,3,Math.Min(99,stock)}:new[]{1,2,5}).Distinct())
        {
            if(sell && n>stock)continue;
            PriceTag(Choice((sell?"Продать":"Купить")+$" ×{n}",()=>{
                if(!story.TradeAtCounter(thorn,good,sell,n,stock,price))
                {
                    BrowseGoods(sell,"Товар или цена изменились. Проверь сумму.",thorn);
                    return;
                }
                gameAudio.PlayCue(sell?"gold":"trade");
                BrowseGoods(sell,$"{good.Name}   {(sell?"−":"+")}{n}    ·    {(sell?"+":"−")}{n*price} м.",thorn);
            },sell || n*price<=story.Coins),n*price,StockIcon(good.Name),sell);
        }
        Choice("Назад к списку",()=>BrowseGoods(sell,thorn:thorn));
        Back();
    }
}
