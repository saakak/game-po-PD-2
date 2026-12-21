#nullable disable
using LabyrinthOfAncients.Engine;

internal sealed partial class FieldChecks
{
    private void UseRoute(string target)
    {
        tick(2);
        Test((string)call("GoalPlace")==target && get("displayedStop") is Landmark actual && actual.Id==target,"next marker "+target);
        var button=(System.Windows.Controls.Button)w.FindName("RouteButton");
        bool here=call("Nearby") is Landmark contact && contact.Id==target;
        string label=(string)button.Content;
        Test(button.IsVisible && button.IsEnabled &&
            (here ? label.EndsWith("  F") && (target!="harbour" || label=="Говорить  F") : label=="К цели"),
            $"route displayed · {target} · {label}");
        if(here)Test(((System.Windows.Controls.TextBlock)w.FindName("GoalDistance")).Text=="Рядом","already at target");
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
        int limit=1200;
        while(get("destination")!=null && limit-->0)tick(1);
        tick(3);
        Test(limit>0 && Options.IsVisible,"target panel "+target);
    }
    private void Letters()
    {
        foreach(bool publish in new[]{true,false})
        {
            QualifyForPost(publish?"Мечник":"Крюкарь");
            ClearExcursion(EncounterId.Postern,"Тайная почта · Северный","Войти в затерянную");
            Test(!State.LetterAvailable,"post alone does not unlock the letter");
            Go("Причал Таль");Pick("Взяться за огни");
            Go("Склад сигнальных");Pick("Взять янтарное");
            Go("Западный створ");Pick("Зажечь западный");
            Go("Причал Таль");Pick("Получить плату за огни");
            Go("Причал Таль");Pick("Отплыть в Лиор");
            Go("Картограф Ильта");Pick("Взять бумагу");
            Go("Северный мерный");Pick("Снять оттиск");
            Go("Маяк Ракушечного");Pick("Снять оттиск");
            Go("Картограф Ильта");Pick("Передать оттиски");
            Test(State.LetterGoal.Place=="mailNorth","two threads combined");
            Go("К шхуне в Тарву «Третий рожок»");Pick("Вернуться в Тарву");
            Go("Идти к цели «Третий рожок»");Pick("Достать письмо Савеля");Back();Reload();
            int till=State.Coins;
            Test(State.LetterGoal.Place=="chart" && State.FollowingLetter && State.CurrentJob()?.Place=="harbour","letter persists");
            KeyPress(System.Windows.Input.Key.J);
            Pick("Снять отметку «Третий рожок»");Reload();
            Test(!State.FollowingLetter && State.LetterGoal.Place=="chart","pin can be removed without cancelling");
            KeyPress(System.Windows.Input.Key.J);Pick("Отслеживать «Третий рожок»");Reload();
            Test(State.FollowingLetter && State.Coins==till,"re-pin after reload without payment");
            UseRoute("harbour");Pick("Отплыть в Лиор");
            if(publish){KeyPress(System.Windows.Input.Key.J);Shot("letters-track");KeyPress(System.Windows.Input.Key.Escape);}
            UseRoute("chart");Pick("Совместить оттиски на сгибе");Back();Reload();
            Test(State.LetterGoal.Place=="mailSouth","proof persists");
            UseRoute("pier");Pick("Вернуться в Тарву");
            int coins=State.Coins,rep=State.Reputation;
            Walk(83,34);
            Test(((WorldNavigation)get("navigation")).CanStand(State,new System.Windows.Point(84,36.15)), "Tessa stands on ground");
            if(publish)Shot("letters-post");
            UseRoute("mailSouth");
            if(publish)Shot("letters-fate");
            Pick(publish?"Вывесить подлинник на доске":"Вернуть подлинник семье");
            Shot(publish?"letters-public":"letters-family");
            Test(State.LetterDone && State.Tracking=="" && State.LetterPublic==publish && State.Coins==coins+60 && State.Reputation==rep+2,"choice paid");
            Back();Reload();
            Go("Тайная почта · Южный");
            Test(!Option("Вывесить подлинник") && !Option("Вернуть подлинник") && Option("К северному лазу"),"single reward, route still open");
            Pick("К северному лазу");Reload();
            Test(State.Y==15 && State.LetterPublic==publish && State.Coins==coins+60 && State.Reputation==rep+2 &&
                State.Leaves().Single(p=>p.Id=="third-horn").Text.Contains(publish?"вывесила подлинник":"копия без подписи"),"outcome in chronicle");
            foreach(string id in new[]{"tarvaBoard","board"})
            {
                Go(id=="tarvaBoard"?"Тарва · Доска гильдии":"Доска заказов");
                var message=State.LetterBulletin(id)!.Value;
                Test(Option(message.Button) && State.Tracking.Length==0,"posted on "+id);
                Pick(message.Button);if(id=="board")Shot(publish?"letters-archive":"letters-copy");
                Pick("К объявлениям");Back();
                Test(State.Coins==coins+60 && State.Reputation==rep+2,"notice never pays twice");
            }
            Go("Личный дом");Go("Постель");Pick("Спать до");Go("Выйти на улицу");
            Walk(19,26);
            for(int i=0;i<2;i++)Talk("baker");
            Test(State.NeighbourLine("baker").Contains(publish?"Караульные":"записку"),"Olma heard about the decision");
            Talk("baker",publish?"letters-olma-public":"letters-olma-copy");
            Exit();
        }
    }
}
