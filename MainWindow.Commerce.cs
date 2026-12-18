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
            PriceTag(Choice($"{plan.NameFor(story)}\n{plan.Effects()}",()=>{
                if(story.BuyStockGear(plan.Id)){gameAudio.PlayCue("trade");EquipmentStall("Покупка в сумке   ·   "+plan.Title);}
            },story.Coins>=plan.Price),plan.Price,DesignArt(plan));
        PriceTag(Choice($"Кварц   ·   В сумке {story.Shards}",()=>{
            if(story.ShopQuartz()){gameAudio.PlayCue("gold");EquipmentStall("Кварц в сумке.");}
        },story.Coins>=Chronicle.ShardPrice),Chronicle.ShardPrice,HudArt.Rune);
        Choice("Ремонт и чары",()=>Visit(places.Single(p=>p.Id=="atelier")));
        Back();
    }

    private void BrowseGoods(bool sell,string message="")
    {
        Sheet(sell?"Мира   ·   Выкуп":"Тарва   ·   Ряды Миры");
        SheetFrame.MaxWidth=810;
        string time=story.MarketDay?"Сегодня ярмарка до 18:00.":"Следующая ярмарка   ·   День "+(story.Day+(5-story.Day%3)%3);
        CurrencyCard("Кошелёк",story.Coins,sell?"Мира выкупает сырьё и трофеи.":"Скидка "+story.Discount+"%   ·   "+time);
        if(message.Length>0)Options.Children.Add(Line(message,15,"#AEF0D8",true));
        var offers=Chronicle.Goods.Where(g=>sell?g.BuyBack>0 && story.Get(g.Name)>0:g.Price>0 && (!g.FairOnly || story.MarketDay))
            .OrderByDescending(g=>g.FairOnly).ToArray();
        if(sell && story.TrophyPurse() is >0 and var total)
            PriceTag(Choice("Выбрать трофеи   ·   Продать вместе",()=>SelectTrophies(false)),total,HudArt.Chest,true);
        if(offers.Length==0)Say("В сумке пока нет товаров для выкупа. Бляха из Пещеры звона и шелуха кварца из штольни здесь в цене.");
        foreach(var good in offers)
        {
            int amount=story.Get(good.Name),price=sell?story.Sale(good):story.Offer(good);
            string eventTag=!sell && good.FairOnly?"Ярмарка   ·   ":"";
            PriceTag(Choice($"{eventTag}{good.Name}   ·   В сумке {amount}\n{good.Use}",()=>TradeQuantity(good,sell),sell||story.Coins>=price),price,
                StockIcon(good.Name),sell);
        }
        Choice(sell?"К товарам Миры":"Продать трофеи",()=>BrowseGoods(!sell));
        Back();
    }

    private void TradeQuantity(Commodity good,bool sell)
    {
        int price=sell?story.Sale(good):story.Offer(good);
        int stock=story.Get(good.Name);
        Sheet(good.Name);
        CurrencyCard("Кошелёк",story.Coins,$"За штуку {price} м.   ·   В сумке {stock}");
        if(sell && good.Name is "Спелые ягоды" or "Волчий клык" or "Звездолист")
            Say("Этот материал может пригодиться для работы или гильдии.");
        foreach(int n in (sell?new[]{1,3,Math.Min(99,stock)}:new[]{1,2,5}).Distinct())
        {
            if(sell && n>stock)continue;
            PriceTag(Choice((sell?"Продать":"Купить")+$" ×{n}",()=>{
                if(!story.TradeGood(good,sell,n))return;
                gameAudio.PlayCue(sell?"gold":"trade");
                BrowseGoods(sell,$"{good.Name}   {(sell?"−":"+")}{n}    ·    {(sell?"+":"−")}{n*price} м.");
            },sell || n*price<=story.Coins),n*price,StockIcon(good.Name),sell);
        }
        Choice("Назад к списку",()=>BrowseGoods(sell));
        Back();
    }
}
