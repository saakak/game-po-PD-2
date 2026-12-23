using System.Windows;
using System.Windows.Controls;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private ProgressBar? coachTrip;
    private long coachStart;
    private (PostHouse From,PostHouse To)? ParcelRide()
    {
        if(!story.Overland || story.Road!=null || !story.Has("parcel.taken") || story.Has("parcel.paid") ||
            story.Tracking.Length!=0 || story.Investigating || story.Service!=null)return null;
        bool signed=story.Has("parcel.signed");
        if(signed ? story.X>=55 || story.HoursOpen==0 : story.X is <86 or >=116)return null;
        var origin=PostHouse.Stops[signed?0:1];
        var target=PostHouse.Stops[signed?1:0];
        return story.FareProblem(origin,target)==null ? (origin,target):null;
    }
    private void OfferParcelRide(Landmark? target)
    {
        if(target?.Id is not ("forge" or "courier") || ParcelRide() is not {} ride)return;
        var (from,to)=ride;
        string city=to.Town=="Тарва"?"Тарву":to.Town;
        var b=PriceTag(Choice($"К станции   ·   Повозка в {city}   ·   {from.HoursTo(to)} ч в игре",()=>Approach(from.Id)),
            from.FareTo(to),HudArt.Map);
        b.ToolTip="Идти до станции. Оплата после выбора билета.";
    }

    private void AtStation(PostHouse station)
    {
        Say(showing?"В показе оставлены короткие переходы.":"Сначала пройди тракт пешком или верхом. Затем можно ездить на повозке.");
        CurrencyCard("Кошелёк",story.Coins);
        if(story.Hired) Say($"Конь ждёт за заставой. Осталось {story.Get("mount")-story.Minutes} игровых минут.");
        else PriceTag(Choice("Нанять коня   ·   5 игровых часов",()=>{
            if(story.Hire(station)) FinishAction("Конь ждёт за городом. Выходи по дороге пешком, дальше поедешь верхом.");
        },story.Coins>=story.Rental),story.Rental,HudArt.Steps);
        foreach(var next in PostHouse.Stops.Where(t=>Math.Abs(t.X-station.X) is >0 and <85))
        {
            string target=NextOnFoot(next.Id);
            string label=target=="door"?"Открыть заставу":target=="eastgate"?"К вратам Ирдена   ·   нужен D":
                (story.Hired?"Верхом":"Пешком")+"   ·   "+next.Town+(showing?"":story.Hired?"   ·   ≈ 4 мин":"   ·   ≈ 5 мин");
            Illustrated(Choice(label,()=>Approach(target)),HudArt.Steps);
        }
        foreach(var stop in PostHouse.Stops.Where(p=>p!=station))
        {
            var reason=story.CoachProblem(station,stop);
            PriceTag(Choice($"Повозка в {(stop.Town=="Тарва"?"Тарву":stop.Town)}   ·   {station.HoursTo(stop)} ч",()=>{
                WarmArrival(stop.X,stop.Y+1);
                Sheet("Поездка   ·   "+station.Town+" → "+stop.Town);
                int time=story.Minutes+60*station.HoursTo(stop);
                CurrencyCard("Билет",station.FareTo(stop),$"В пути {station.HoursTo(stop)} ч   ·   Прибытие {time/60%24:00}:{time%60:00}");
                if(stop.Town=="Тарва" && (time/60%24 is <8 or >=18)) Say("К прибытию лавки будут закрыты. Постоялый двор работает круглые сутки.");
                DeadlineWarning(time-story.Minutes);
                Choice("Оплатить поездку и выехать",()=>Ride(station,stop));
                Choice("Остаться на станции",()=>Visit(station.Sign));
                Back();
            },reason==null),station.FareTo(stop),HudArt.Map);
            if(reason!=null) Say(reason);
        }
    }

    private void Ride(PostHouse from,PostHouse to)
    {
        if(!story.TakeCoach(from,to)) { Visit(from.Sign);return; }
        // Debit, local time and arrival share one save. The skippable travel
        // animation can never charge a second fare, even if the window closes.
        PlaceTraveller(Traveller);
        land.Warm(story);
        DrawProvince(false);
        gameAudio.PlayCue("wood");
        Sheet("Медный тракт",from.Town+"   →   "+to.Town);
        coachStart=Environment.TickCount64;
        coachTrip=new ProgressBar { Maximum=1600, Style=(Style)FindResource("HudMeter"),
            Foreground=Ink("#2F8C82"),Margin=new Thickness(0,0,8,15) };
        Options.Children.Add(coachTrip);
        Choice("Пропустить   ·   Esc",CloseSheet);
    }

    private void UpdateCoach()
    {
        if(coachTrip==null) return;
        coachTrip.Value=Environment.TickCount64-coachStart;
        if(coachTrip.Value>=coachTrip.Maximum) CloseSheet();
    }
}
