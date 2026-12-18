using System.Windows;
using System.Windows.Controls;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private ProgressBar? coachTrip;
    private long coachStart;
    private void AtStation(PostHouse station)
    {
        Say("Конь ускорит ход за городом. Повозка доставит на другую станцию.");
        CurrencyCard("Кошелёк",story.Coins);
        if(story.Hired) Say($"Конь ждёт за заставой. Осталось {story.Get("mount")-story.Minutes} игровых минут.");
        else PriceTag(Choice("Нанять коня   ·   5 игровых часов",()=>{
            if(story.Hire(station)) FinishAction("Конь ждёт за городом. Выходи по дороге пешком, дальше поедешь верхом.");
        },story.Coins>=story.Rental),story.Rental,HudArt.Steps);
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
