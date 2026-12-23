using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private static string ExpressTime(int minutes)=>minutes<60 ? $"{minutes} мин" :
        $"{minutes/60} ч"+(minutes%60==0?"":$" {minutes%60} мин");

    private void ExpressChoices(Action returnToMap)
    {
        int revision=sheetRevision;
        var row=new WrapPanel{Tag="atlas.express",HorizontalAlignment=HorizontalAlignment.Center,
            Margin=new Thickness(0,4,6,2)};
        row.Children.Add(BadgeImage(HudArt.Clock,24,true));
        var title=AtlasText("Перемотать время",15,"#FFDE98");
        title.Margin=new Thickness(0,0,10,0);
        row.Children.Add(title);
        foreach(var post in PostHouse.Stops)
        {
            if(story.ExpressTo(post,atlasRoutes) is not {} trip)continue;
            string city=story.GroundX(post.X)<story.GroundX(story.X)?"←  "+post.Town:post.Town+"  →";
            string price=Chronicle.Money(trip.Fare);
            string detail=trip.Problem==null ? $"{price}   ·   +{ExpressTime(trip.Minutes)}" :
                trip.Minutes>0 ? $"Нужно {price}   ·   В кошельке {Chronicle.Money(story.Coins)}" : trip.Problem;
            string label=city+"   ·   "+detail;
            var link=new Button{Tag=post.Id,Content=label,Style=(Style)FindResource("SheetChoice"),
                FontSize=15,Padding=new Thickness(14,6,14,6),Margin=new Thickness(3,0,3,0),
                Background=Ink("#265447"),Foreground=Ink("#FFF3CA"),BorderBrush=Ink("#B9CF91"),
                IsEnabled=trip.Problem==null,ToolTip=trip.Problem??"Сразу к станции. Сроки заказов продолжают идти."};
            AutomationProperties.SetName(link,"Перемотать время   ·   "+label);
            ToolTipService.SetShowOnDisabled(link,true);
            link.Click+=(_,_)=>{
                if(link.IsEnabled && revision==sheetRevision && atlasOpen && activeJourney && fight==null && story.Battle==null)
                    ConfirmExpress(trip,returnToMap);
            };
            row.Children.Add(link);
        }
        Options.Children.Add(row);
    }

    private void ConfirmExpress(ExpressTrip trip,Action returnToMap)
    {
        var post=trip.To;
        int arrival=trip.Departure+trip.Minutes;
        WarmArrival(post.Arrival.X,post.Arrival.Y);
        Sheet("Сразу в "+(post.Town=="Тарва"?"Тарву":post.Town));
        CurrencyCard("Игровое время   ·   +"+ExpressTime(trip.Minutes),trip.Fare,
            $"Прибытие на станцию   ·   {Chronicle.ClockTime(arrival)}");
        if(post.Town=="Тарва" && arrival/60%24 is <8 or >=18)Say("К прибытию лавки будут закрыты.");
        foreach(var order in story.Expiring(trip.Minutes))
            Options.Children.Add(Description(HudArt.Order,"Истечёт срок   ·   "+order.Title,
                $"{Chronicle.ClockTime(story.Job(order.Key)!.Deadline)}   ·   Репутация −{order.Penalty}"));
        Illustrated(Choice("Оплатить и перемотать время",()=>{
            if(!activeJourney || fight!=null || story.Battle!=null)return;
            if(!story.TakeExpress(trip)){returnToMap();return;}
            markedWalk=null;
            buyerTrip=null;
            PlaceTraveller(Traveller);
            land.Warm(story);
            DrawProvince(false);
            gameAudio.PlayCue("threshold");
            FinishAction($"Прибытие   ·   {post.Town}   ·   {story.Hour:00}:{story.Minutes%60:00}");
        }),HudArt.Clock);
        Choice("Отмена   ·   К карте",returnToMap);
    }
}
