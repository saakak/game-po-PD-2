using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void MarketOrders()
    {
        Sheet("Мира   ·   Сырьё по рецепту",
            $"В кошельке {Chronicle.Money(story.Coins)}   ·   Скидка {story.Discount}%"+
            (story.MarketDay?"   ·   Ярмарка":"")+"\nМира   ·   Загляну в твою сумку и посчитаю, что докупить. Решишь после сверки.");
        Choice("К прилавку Миры",()=>Visit(places.Single(p=>p.Id=="grocer")));
        foreach(var order in Outfitting.Plans.Select(story.QuoteOrder).OfType<MarketOrder>()
            .OrderByDescending(o=>o.Total>0))
        {
            string status=order.Total>0 ? Chronicle.Money(order.Total)+(order.Partial?"   ·   Часть сырья":"   ·   Всё недостающее")
                : order.Partial?"Где найти материалы и детали":"Всё в сумке";
            Illustrated(Choice($"{order.Plan.NameFor(story)}   ·   {status}",()=>ShowOrder(order)),DesignArt(order.Plan));
        }
        Back();
    }

    private void ShowOrder(MarketOrder order,string message="")
    {
        Sheet(order.Plan.NameFor(story),message);
        Say($"В кошельке {Chronicle.Money(story.Coins)}   ·   Скидка {story.Discount}%   ·   День {order.Day}");
        foreach(var line in order.Lines)
        {
            string detail=line.Missing==0?"Хватает":line.Price>0
                ? $"Докупить {line.Missing} × {line.Price} м. = {line.Cost} м."
                : $"Не хватает {line.Missing}   ·   {line.Source}";
            Say($"{line.Name}   ·   В сумке {line.Have} из {line.Need}\n{detail}");
        }
        if(order.Plan.Parts.Length>0)
            Say("Для сборки подходят снятые, исправные вещи без улучшений.");
        if(order.Total>0)
        {
            if(order.Partial)Say("В комплект войдут только позиции с пометкой «Докупить». Остальное нужно добыть отдельно.");
            if(story.Coins<order.Total)Say("Не хватает "+Chronicle.Money(order.Total-story.Coins)+".");
            else if(story.Smith && story.Coins-order.Total<story.Rent)
                Say($"После покупки на аренду горна не хватит. Оставь {story.Rent} м. или воспользуйся домашним горном.");
            Choice("Купить комплект   ·   "+Chronicle.Money(order.Total),()=>{
                bool bought=story.BuyOrder(order);
                if(bought)gameAudio.PlayCue("trade");
                if(story.HoursOpen==0){Visit(places.Single(p=>p.Id=="grocer"));return;}
                if(story.QuoteOrder(order.Plan) is not {} updated){MarketOrders();return;}
                ShowOrder(updated,bought?"Сырьё в сумке. Уплачено "+Chronicle.Money(order.Total)+".":
                    "Покупка не состоялась. Проверь новый расчёт и подойди к Мире.");
            },story.Coins>=order.Total && story.HoursOpen==1);
        }
        else Say(order.Partial?"Сегодня у Миры нет недостающих материалов в розницу.":"Все материалы и детали собраны.");
        Choice("К списку рецептов",MarketOrders);
        Choice("К прилавку Миры",()=>Visit(places.Single(p=>p.Id=="grocer")));
        Back();
    }
}
