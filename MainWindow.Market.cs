using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private const string MarketTime="Лавки Тарвы открыты с 08:00 до 18:00. После закрытия ищи постоялый двор к востоку от почты или спи дома бесплатно.";
    private string ParcelStage => story.Has("parcel.paid") ? "Сдан" : story.Has("parcel.signed") ?
        "Верни расписку Рен на почте Тарвы" : story.Has("parcel.taken") ? "Отдай посылку Торну в Велисе" : "Доступен на почте Тарвы";

    private void MarketStall(bool post)
    {
        if(story.HoursOpen==0)
        {
            Say("На ставне висит табличка «До утра».");
            Say(MarketTime);
            Choice("К постоялому двору",()=>Approach("inn"));
            Choice("Вернуться домой",()=>Approach("home"));
            return;
        }
        Say("Часы работы   08:00 – 18:00");
        if(!post)
        {
            Say("Мира · Яблоки с западного склона. Последние зелёные я оставляю для пирога.");
            CurrencyCard("Кошелёк",story.Coins,$"Энергия   {story.Energy}/{story.MaxEnergy}");
            BenchOffer(Chronicle.Alchemist);
            PriceTag(Choice("Купить пирог   ·   +10 энергии",()=>{
                if(story.BuyLunch()) FinishAction($"Тёплый пирог • энергия {story.Energy}/{story.MaxEnergy}.");
            },story.Coins>=Chronicle.LunchPrice && story.Energy<story.MaxEnergy),Chronicle.LunchPrice,HudArt.Energy);
            PriceTag(Choice("Железо и уголь",()=>{
                if(story.Supplies()) FinishAction("Мира выдала железо и уголь.");
            },story.Smith && story.Coins>=Chronicle.SupplyPrice),Chronicle.SupplyPrice,HudArt.Forge);
            if(!story.Smith) Say("Припасы для ковки продаются ученикам Торна.");
            Choice("Сырьё и еда   ·   Скидка "+story.Discount+"%"+(story.MarketDay?"   ·   Ярмарка":""),()=>BrowseGoods(false));
            Choice("Продать трофеи и материалы",()=>BrowseGoods(true));
            if(story.Smith || story.Runist)Choice("Собрать сырьё по рецепту",MarketOrders);
            return;
        }
        if(!story.Has("blade.paid"))
        {
            Say("Рен · Нужен гонец, которого Торн знает в лицо. Загляни, когда закончишь заказ Леты.");
            return;
        }
        Say("Расписка Торна   ·   "+ParcelStage);
        if(story.Has("parcel.paid")) Say("Рен · Торн расписался всем молотом! Теперь этот оттиск у меня над столом.");
        else if(story.Has("parcel.signed"))
            PriceTag(Choice("Вернуть расписку Рен",()=>{
                if(!story.ReturnReceipt()) return;
                Sheet("Доставка подтверждена","Рен · Печать с наковальней. Узнаю Торна! За дорогу и за то, что не вскрыл свёрток.");
                CurrencyCard("Доставка",Chronicle.DeliveryPay,"Репутация +2   ·   Опыт +45",true);
                if(story.Name=="Друид" && !story.Has("inlay")) Say("Рен · Видишь, как светится знак у него на лбу? Морош стал стражем чащи.");
                gameAudio.PlayCue("gold");
                Back();
            }),Chronicle.DeliveryPay,HudArt.Order,true);
        else
        {
            Say("Рен · Отнеси коробку с клеймами кузнецу Торну. Он у горна в Велисе. Принеси мне его расписку.");
            Say("Без срока. За расписку ещё +2 репутации и +45 опыта.");
            if(!story.Has("parcel.taken"))
                PriceTag(Choice("Взять посылку для Торна",()=>{
                    if(story.TakeDelivery()) FinishAction("Посылка в сумке. Иди в кузницу Торна в Велисе.");
                }),Chronicle.DeliveryPay,HudArt.Order,true);
        }
    }

    private void Approach(string id)
    {
        var p=places.Single(item=>item.Id==id);
        if(p.Region!=story.Region) { Tell("Для этого пути сначала вернись в нужную область.");return; }
        CloseSheet();
        Walk(p.X,p.Y,p);
    }

    private void Exchange()
    {
        Say("У входа в Дом весов — план рынка. Слева от весов красный навес Миры. Справа, под бирюзовым, Рен принимает почту.");
        Say(MarketTime);
        if(story.Has("blade.paid")) Say("Расписка Торна   ·   "+ParcelStage);
        Choice("Южный причал   ·   Шхуна в королевство Лиор",()=>Approach("harbour"));
        Choice("Подойти к прилавку Миры",()=>Approach("grocer"));
        Choice("Ремонт и чары   ·   мастерская Лиана",()=>Approach("atelier"));
        Choice("Подойти к почте Рен",()=>Approach("courier"));
        Choice("Подойти к постоялому двору",()=>Approach("inn"));
    }

    private void Inn()
    {
        Say("Овин · Здесь отсыпается вся почтовая братия. Постель наверху, завтрак на рассвете.");
        CurrencyCard("Кошелёк",story.Coins,"Ночлег восстановит энергию и здоровье спутника.");
        DeadlineWarning(story.Day*1440+480-story.Minutes);
        PriceTag(Choice("Спать до 08:00 следующего дня",()=>{
            if(story.StayAtInn()) FinishAction("Ты отдохнул. В Тарве открылись лавки.");
        },story.Coins>=Chronicle.InnPrice),Chronicle.InnPrice,HudArt.House);
        if(story.Coins<Chronicle.InnPrice) Choice("К бесплатной постели в Велисе",()=>Approach("home"));
    }
}
