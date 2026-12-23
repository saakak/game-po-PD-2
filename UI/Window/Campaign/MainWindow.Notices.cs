using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void DeadlineWarning(int elapsed)
    {
        foreach(var n in story.Expiring(elapsed))
            Options.Children.Add(Description(HudArt.Order,$"Истечёт срок   ·   {n.Title}",
                $"До {Chronicle.ClockTime(story.Job(n.Key)!.Deadline)}. Если время пройдёт, репутация снизится на {n.Penalty}."));
    }

    private string JobDeadline(Notice n)
    {
        if(n.Limit<=0)return "Без срока";
        int due=story.OnJob(n.Key)?story.Job(n.Key)!.Deadline:story.Minutes+story.JobMinutes(n);
        return $"{due-story.Minutes} мин.   ·   сдать до {Chronicle.ClockTime(due)}";
    }
    private static string ExtraPrize(Notice n)=>n.Key switch
    {
        "greens"=>"   ·   Вяленые груши",
        "facets"=>"   ·   Кварц ×2 и очко ремесла",
        _=>""
    };

    private void TownBoard(string place)
    {
        Section("Поручения горожан");
        Say(story.TrustGreeting);
        if(story.LetterBulletin(place) is {} letter)
            Illustrated(Choice(letter.Button,()=>{
                Sheet(letter.Button,letter.Text);
                Options.Children.Add(Description(HudArt.Book,"Об этом говорят в городе",letter.Hint));
                Choice("К объявлениям",()=>Visit(places.Single(p=>p.Id==place)));
                Back();
            }),HudArt.Book);
        foreach(var n in Notice.All.Where(n=>n.Board==place).OrderByDescending(n=>story.Ready(n)).ThenByDescending(n=>story.OnJob(n.Key)))
        {
            bool active=story.OnJob(n.Key),ready=story.Ready(n);
            string state=ready?"Можно сдать":active?"В работе":story.Unavailable(n)??$"Ур. {n.Level}   ·   {JobDeadline(n)}";
            if(n.Key=="alarm" && !story.HeardCall)continue;
            var button=PriceTag(Choice($"{n.Title}   ·   {state}",()=>ReadNotice(n,true)),n.Money,
                ready?HudArt.Crown:active?HudArt.Book:HudArt.Order,true);
            if(ready){button.Background=Ink("#19433B");button.BorderBrush=Ink("#72B69D");}
        }
    }

    private void ReadNotice(Notice n,bool atDesk)
    {
        Sheet(n.Title);
        SheetFrame.MaxWidth=816;
        bool active=story.OnJob(n.Key);
        Options.Children.Add(Description(HudArt.Order,n.Author+"   ·   "+n.Location,n.Request,true));
        Say($"Ур. {n.Level}   ·   {n.Equipment}\nСдача   ·   {n.TownBoard}   ·   "+JobDeadline(n));
        CurrencyCard("Награда",n.Money,$"+{n.Xp} опыта   ·   Репутация +{n.Trust}"+ExtraPrize(n),true);
        Say(n.Penalty>0?$"Срыв принятого заказа   ·   репутация −{n.Penalty}. Просмотр бесплатный.":"Отказ без штрафа.");
        if(active)
        {
            string step=story.Assignment(n).Task;
            if(story.Ready(n) && atDesk)
            {
                string price=n.Key=="passage"?"   ·   Янтарь ×1":n.Key=="kindness"?"   ·   Ягоды ×2":n.Key=="greens"?"   ·   Звездолист ×2":"";
                Illustrated(Choice("Сдать поручение"+price,()=>{
                    if(!story.PayJob(n)){FinishAction("Сверь цель и срок в журнале.");return;}
                    gameAudio.PlayCue("gold");
                    Sheet("Поручение выполнено",n.Reaction);
                    if(n.Key=="search")Say("В конверте лежит крошечный фонарь, а на обороте схема северного лаза затерянной почты. Новый вход отмечен в журнале.");
                    CurrencyCard(n.Title,n.Money,$"+{n.Xp} опыта   ·   Репутация +{n.Trust}"+ExtraPrize(n),true);
                    Back();
                }),HudArt.Crown);
            }
            else if(n.Key=="facets" && story.StepOf(n.Key)==3 && atDesk)
                Choice("Вписать третью грань",()=>ThirdFacet(n));
            else Options.Children.Add(Description(HudArt.Steps,"Следующий шаг",step));
            if(story.Tracking!=n.Key)
                Choice("Отслеживать это поручение",()=>{
                    if(story.FollowJob(n.Key))FinishAction("В пути   ·   "+n.Title);
                });
            else Choice("Следить за сюжетом   ·   Сохранить поручение",()=>{story.FollowJob("");FinishAction("Поручение осталось в журнале.");});
            Choice("Отказаться от поручения…",()=>{
                Sheet("Отказаться от поручения?",n.Title+(n.Penalty==0?"   ·   Без штрафа.":$"\nРепутация {story.Reputation} → {story.Reputation-n.Penalty}.")+
                    " Взять заново можно со следующего игрового дня. Вещи в сумке останутся.");
                Choice("Оставить в работе",()=>ReadNotice(n,atDesk));
                Choice("Подтвердить отказ",()=>{
                    if(story.Decline(n))FinishAction($"Поручение снято. Репутация {story.Reputation}.");
                });
            });
        }
        else if(story.Unavailable(n) is string lockText)Say(lockText);
        else if(atDesk)
            Choice("Подписать поручение",()=>{
                if(!story.Sign(n)){FinishAction("Поручение уже недоступно. Проверь доску.");return;}
                gameAudio.PlayCue("page");
                FinishAction($"Принято   ·   {n.Title}   ·   {JobDeadline(n)}");
            });
        if(atDesk)Choice("К объявлениям",()=>Visit(places.Single(p=>p.Id==n.Board)));
        Back();
    }

    private void ThirdFacet(Notice n,string response="")
    {
        Sheet("Три грани   ·   Печать Сены",
            "На западе чаша повернута к востоку, на востоке та же чаша смотрит на запад. Третий камень стоит к северу от истока. Во все три чаши должна попасть речная вода.");
        if(response!="")Say(response);
        foreach(string answer in new[]{"На север","На юг","На восток"})
            Choice(answer,()=>{
                if(answer!="На юг"){ThirdFacet(n,"Обе первые чаши смотрят на реку. С какой стороны от третьего камня течёт вода?");return;}
                if(story.RecordStep(n.Key,"irdenBoard"))gameAudio.PlayCue("resonance");
                ReadNotice(n,true);
            });
        Back();
    }

    private void NoticeJournal(bool history)
    {
        var orders=Notice.All.Where(n=>story.Job(n.Key)!=null && (history || story.OnJob(n.Key))).OrderByDescending(n=>n.Key==story.Tracking)
            .ThenByDescending(n=>story.OnJob(n.Key)).ToList();
        if(orders.Count==0)return;
        Section("Городские доски");
        foreach(var order in orders)
        {
            var job=story.Job(order.Key)!;
            if(job.State==JobState.Active)
            {
                string when=JobDeadline(order);
                string lead=story.Tracking==order.Key?"В пути":"В работе";
                Illustrated(Choice($"{order.Title}   ·   {lead}   ·   {when}\n{story.Assignment(order).Task}   ·   {order.Prize}",
                    ()=>ReadNotice(order,false)),HudArt.Order);
            }
            else
            {
                bool paid=job.State==JobState.Paid;
                string result=paid?"Сдано   ·   "+order.Prize:"Снято   ·   "+(order.Penalty>0?$"Репутация −{order.Penalty}":"Без штрафа");
                Options.Children.Add(Description(paid?HudArt.Crown:HudArt.Book,order.Title,result+$"   ·   День {job.ResolvedDay}",paid));
            }
        }
    }

    private void NoticePlace(string id)
    {
        if(id is "tarvaBoard" or "irdenBoard"){TownBoard(id);Back();return;}
        var (key,line,button,feedback)=id switch
        {
            "tracks"=>("search","На щепке зацепилась синяя нить. На обороте письма читается «Рен, понесу мешок через северный мост».",
                "Осмотреть следы","След ведёт к северному мосту. По ту сторону тракта ждёт Тесса."),
            "tessa"=>("search","Тесса   ·   На мосту лопнула лямка. Ловлю письма в камышах. Отдай отцу вот это, пока он сам не помчался меня искать.",
                "Взять записку Тессы","Записка в сумке. Вернись к доске Тарвы."),
            "warnWest"=>("alarm","Из окон выглядывают люди. В ремесленных рядах условный сигнал тревоги — три быстрых удара.",
                "Предупредить жителей","Колокол услышали. Проверь второй сигнал и вернись к доске."),
            "warnEast"=>("alarm","Над северной крышей качается фонарь дозора. Стража ждёт ответа с площади.",
                "Поднять рыжий флаг","Стража ответила. Проверь западный сигнал и вернись к доске."),
            "markWest"=>("facets","Плоская чаша высечена на западном берегу. Носик указывает на восток, к воде.",
                "Зарисовать западную чашу","Метка в журнале. Сравни обе чаши у доски Ирдена."),
            "markEast"=>("facets","На восточном берегу чаша из чёрного камня. Выемка слева, на запад. В ней осталась капля реки.",
                "Зарисовать восточную чашу","Метка в журнале. Сравни обе чаши у доски Ирдена."),
            _=>throw new ArgumentOutOfRangeException(nameof(id))
        };
        Say(line);
        Choice(button,()=>{
            if(!story.RecordStep(key,id)){FinishAction("Сверь срок и цель в журнале.");return;}
            gameAudio.PlayCue(key=="alarm"?"watch-call":"page");
            FinishAction(story.Ready(Notice.ByKey(key))?"Цель выполнена   ·   "+Notice.ByKey(key).TownBoard:feedback);
        });
        Back();
    }

    private void ApothecaryLetter()
    {
        if(story.StepOf("letter")!=0)return;
        Say("Эйра   ·   Это для мальчика из западного дома? Я уже потеряла надежду, что Веся успеет.");
        Choice("Передать лекарство Эйре",()=>{
            if(!story.GiveLetter(residents["mentor"].Position)){FinishAction("Проверь время и подойди к Эйре.");return;}
            gameAudio.PlayCue("heal");
            FinishAction("Эйра завязала на платке узел. Верни его на доску Тарвы.");
        });
    }
}
