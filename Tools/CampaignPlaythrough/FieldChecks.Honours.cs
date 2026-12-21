#nullable disable
using System.Windows;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;

internal sealed partial class FieldChecks
{
    // Continue ordinary campaign saves after restarting the WPF process.
    // No flag, time, loot or reputation injection in this extension.
    private void Honours()
    {
        foreach(string role in new[]{"Мечник","Друид","Крюкарь"})
        {
            call("ResumeCampaign_Click",null,new RoutedEventArgs());Pick(role);tick(3);
            Test(State.Name==role && State.Ended && State.Has("witness.home") &&
                State.Seals==3 && State.Rank==2 && State.UniqueOrders==0,"epilogue restarted at D "+role);
            var bear=State.BearId;
            void Sleep(){Go("Тарва · Постоялый двор");Pick("Спать до");}
            void RankUp(string next)
            {
                Test(State.NextBadge().Ready && State.NextRank==next,"all merits registered for "+next);
                KeyPress(Key.I);Pick("Заслуги гильдии");
                Test(Option("К следующей цели   ·   Гильдия"),"route to certify "+next);
                if(role=="Мечник")Shot("merits-"+next);
                Pick("К карточке героя");Back();
                UseRoute("guild");Pick("Получить ранг "+next);
                if(role=="Мечник")Shot("rank-"+next);
                Back();Reload();
                Test(State.Badge==next && State.BearId==bear,"earned "+next+" persists "+role);
                Go("Гильдия");Test(!Option("Получить ранг "+next),"no repeat "+next);Back();
            }
            Sleep();
            KeyPress(Key.J);Pick("Заслуги гильдии");
            if(role=="Мечник")Shot("merits-start");
            Pick("К журналу заданий");Back();
            ClearExcursion(EncounterId.Festival,"Турнир на Старой","Выйти на учебный");
            Duty("alarm");Go("Сигнальный флажок");Pick("Поднять рыжий флаг");
            Go("Колокол ремесленного");Pick("Предупредить жителей");TurnIn("alarm");
            Duty("search");Go("Сломанный указатель");Pick("Осмотреть следы");Go("Почтальон Тесса");Pick("Взять записку");TurnIn("search");
            RankUp("C");
            Sleep();
            Duty("passage");ClearExcursion(EncounterId.Lookout,"Дозорная гряда","Вступить в бой");TurnIn("passage");
            Sleep();
            ClearExcursion(EncounterId.Challenge,"Ирден · Зал испытаний","Начать испытание Айры");
            RankUp("B");
            Sleep();
            Duty("kindness");Go("Куст у заставы");Pick("Собрать ягоды");TurnIn("kindness");
            Duty("hunt");ClearExcursion(EncounterId.Hound,"Южный привал","Вступить в бой");TurnIn("hunt");
            Sleep();
            ClearExcursion(EncounterId.Postern,"Тайная почта · Северный","Войти в затерянную");
            Duty("facets");Go("Восточная метка");Pick("Зарисовать восточную");Go("Западная метка");Pick("Зарисовать западную");
            Duty("facets",false);Pick("Вписать третью грань");Pick("На юг");Back();TurnIn("facets");
            Duty("letter");Go("Наставница Эйра");Pick("Передать лекарство");TurnIn("letter");
            Duty("greens");
            for(int i=0;i<8 && !State.Ready(Notice.ByKey("greens"));i++)
            {
                var plant=Trail.Shrubs.FirstOrDefault(p=>!State.Picked(p) && State.Quality(p)==2);
                if(plant==null){Sleep();continue;}
                Go(plant.Title);Pick("Собрать ягоды");
            }
            TurnIn("greens");Test(State.UniqueOrders==8,"all eight town orders paid "+role);
            UseRoute("harbour");Pick("Взяться за огни");
            UseRoute("float");Pick("Взять янтарное");UseRoute("westLight");Pick("Зажечь западный");
            UseRoute("harbour");Pick("Получить плату за огни");
            UseRoute("harbour");Pick("Отплыть в Лиор");
            UseRoute("chart");Pick("Взять бумагу");UseRoute("tideMark");Pick("Снять оттиск");
            UseRoute("fireglass");Pick("Снять оттиск");UseRoute("chart");Pick("Передать оттиски");
            Go("Шхуна в Тарву");Pick("Вернуться в Тарву");
            RankUp("A");
            Test(State.Badge=="A" && State.Ended && State.BearId==bear && State.UniqueOrders==Notice.All.Length &&
                 State.Contracts.Values.All(job=>job.State==JobState.Paid && job.Wins==1) &&
                 Excursion.Events.Where(e=>!e.OnHighway).All(e=>State.Get("wins."+e.Id)==1),
                 "all merits, single rewards and same companion "+role);
            // Highway encounters can be walked past. This campaign never
            // opted in. RoadFights verifies the separate single payout.
            Test(Excursion.Events.Where(e=>e.OnHighway).All(e=>State.Get("wins."+e.Id)==0),
                "no unintended roadside rewards for A "+role);
            KeyPress(Key.I);Pick("Заслуги гильдии");Shot("honours-"+role);Back();
            KeyPress(Key.J);Pick("Отслеживать «Третий рожок»");Reload();
            Test(State.CurrentJob()?.Place=="mailNorth","letter pinned at A "+role);
            KeyPress(Key.J);Pick("Снять отметку «Третий рожок»");Reload();
            Test(!State.FollowingLetter && State.CurrentJob()==null && State.AfterwordGoal()==null &&
                State.LetterGoal.Place=="mailNorth","unpin persists at A "+role);
            Exit();
        }
    }
}
