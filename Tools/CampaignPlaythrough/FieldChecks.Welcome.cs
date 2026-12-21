#nullable disable
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using LabyrinthOfAncients.Engine;

internal sealed partial class FieldChecks
{
    private void Welcome()
    {
        void Talk(string expected)
        {
            var panel=(Border)w.FindName("SheetFrame");
            var phrase=(TextBlock)w.FindName("SpeechLine");
            Test(((Image)w.FindName("SpeakerArt")).Source!=null && ((Image)w.FindName("AnswerArt")).Source!=null &&
                ReferenceEquals(((Image)w.FindName("AnswerArt")).Source,((Image)w.FindName("JourneyPortrait")).Source) &&
                ((TextBlock)w.FindName("SpeakerName")).Text==expected && phrase.IsVisible &&
                phrase.Text.Length<=130 && panel.VerticalAlignment==VerticalAlignment.Bottom &&
                panel.ActualHeight<=306 && panel.ActualWidth>w.ActualWidth*.67,expected+" · speech area and portraits");
        }
        foreach(string role in new[]{"Мечник","Друид","Крюкарь"})
        {
            New(role);
            if(role=="Друид"){Go("Угол героя");Pick("Покормить Мороша");}
            Go("Выйти на улицу");
            if(role=="Мечник")
            {
                Go("Кузница Торна");Talk("Торн");Shot("talk-thorn");
                Pick("научиться драться");Talk("Торн");
                KeyPress(Key.D1);
                int max=240;
                while(get("destination")!=null && max-->0)tick(1);
                Test(max>0,"Thorn gives directions");
            }
            else Go("Наставница Эйра");
            Talk("Эйра");Shot("talk-"+role);
            Pick("куда исчезла");Talk("Эйра");
            KeyPress(Key.Right);Test((int)get("currentPage")==1,"read by keyboard");
            KeyPress(Key.Left);Test((int)get("currentPage")==0,"previous phrase");
            KeyPress(Key.D1);Talk("Эйра");KeyPress(Key.NumPad1);
            Test(!State.Has("awake"),"lore without training");
            KeyPress(Key.D1);CampaignPlaythrough.Practice(role,key,tick);
            Test(State.Has("awake"),role+" real reply");
            Talk("Эйра");Shot("talk-trained-"+role);
            KeyPress(Key.D1);
            int steps=500;
            while(get("destination")!=null && steps-->0)tick(1);
            Test(steps>0 && get("destination")==null,"found board");
            Talk("Доска заказов");Shot("talk-board");
            KeyPress(Key.Escape);
            Test(!State.Has("watch.taken") && State.Reputation==0,"read only");
            Go("Доска заказов");KeyPress(Key.D1);Test(State.Has("watch.taken"),"contract");
            Go("Кузница Торна");Talk("Торн");Shot("talk-apprentice");
            Pick("Что за стук");Talk("Торн");Pick("Вернёмся");Pick("Стать учеником");
            Test(!((Border)w.FindName("Speech")).IsVisible,"workbench full size");
            KeyPress(Key.Escape);Exit();
        }
    }
}
