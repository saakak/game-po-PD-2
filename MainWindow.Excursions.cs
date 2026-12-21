using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void ExcursionCard(Landmark p)
    {
        var e=Excursion.ById(Excursion.ForSite(p.Id));
        if(e.Id==EncounterId.Postern && story.Has("postern.open"))
        {
            Say("На стене почтовые рожки. После победы над Собирателем оба лаза открыты. В переходе тихо.");
            DeadlineWarning(6);
            Choice((p.Id=="mailNorth"?"К южному ходу":"К северному лазу")+"   ·   6 минут",()=>{
                if(!story.ThroughPost(p.Id))return;
                PlaceTraveller(Traveller);
                gameAudio.PlayCue("threshold");
                FinishAction($"Почтовый ход   ·   {story.Hour:00}:{story.Minutes%60:00}");
            });
            Back();return;
        }
        Options.Children.Add(Description(e.Id==EncounterId.Festival?HudArt.Shield:HudArt.Skull,
            $"{e.Foe}   ·   Рекомендуется ур. {e.Level}",e.Advice,true));
        if(e.Id==EncounterId.Postern)Say("Врагов двое. Собирателя прикрывает восставший. Южный ход откроется после обоих.");
        if(e.Id==EncounterId.Hound)
            Say(story.OnJob("hunt")?"Дозор ждёт вестей у доски Велиса.":
                "На доске Велиса есть отдельный заказ на гончую. Для зачёта возьми его до боя.");
        if(e.Id==EncounterId.Festival)
            Say("Ланн   ·   С восьми до шести здесь состязаются даже вестовые. Тренировка бесплатная. Первую победу отметят в гильдии, репутация +1.");
        int price=story.EntryPrice(e);
        string extra=e.Id==EncounterId.Challenge?"   ·   +1 очко ремесла":e.Id==EncounterId.Postern?"   ·   Перламутр и короткий путь":"";
        if(e.OnHighway)Say($"{price} энергии    ·    +{e.Xp} опыта    ·    {Chronicle.Money(e.Purse)}    ·    {e.Spoils}");
        else Say($"Расход   ·   {price} энергии из {story.Energy}. За повторный вход в тот же день доплаты нет.\nУ выхода   ·   {Chronicle.Money(e.Purse)}, +{e.Xp} опыта, {e.Spoils}"+extra+".");
        if(story.Refusal(e) is {} reason)Say(reason);
        else Illustrated(Choice(e.Id switch
        {
            EncounterId.Festival=>"Выйти на учебный круг",
            EncounterId.Postern=>"Войти в затерянную почту",
            EncounterId.Challenge=>"Начать испытание Айры",
            _=>"Вступить в бой"
        },()=>{
            if(story.BeginExcursion(e) is not {} battle){FinishAction("Условия изменились. Проверь допуск к бою.");return;}
            fight=battle;
            gameAudio.PlayCue(e.IsOutdoor?"equip":"threshold");
            gameAudio.SetBiome(fight.Ambience,fight.IsKeeper);
            CloseSheet();DrawFight();
        }),HudArt.Sword);
        if(e.OnHighway)ResumeLink();
        else if(e.IsOutdoor && e.Id!=EncounterId.Festival)
            Choice("Обойти   ·   Вернуться на главный тракт",()=>{
                CloseSheet();
                Walk(e.Id==EncounterId.Hound?77:142,25,null);
            });
        Back();
    }

    private void ExcursionPayout(Excursion e)
    {
        Sheet(e.Name+"   ·   Победа");
        string feedback=e.Id switch
        {
            EncounterId.CopperThieves=>"Из мешка выпали почтовые печати. Похоже, Тир узнал бы этих двоих.",
            EncounterId.RuneThieves=>"У костра остались порванные платки. Обозы снова пройдут к воротам Ирдена.",
            EncounterId.Cartguard=>"На щите выскоблен городской герб. Внутри шлема звенит осколок колокола.",
            EncounterId.Windwatch=>"Латник опустил оружие. Из ущелья донёсся его собственный голос, зовущий на смену.",
            EncounterId.Hound when story.Ready(Notice.ByKey("hunt"))=>"На тропе снова стучат колёса. Отметь победу на доске Велиса, чтобы получить плату гильдии.",
            EncounterId.Hound=>"Путники вернулись к костру. Завтра караул снова выставит пост.",
            EncounterId.Lookout=>"Из колчана выпала янтарная бусина. Под ней инициал старого смотрителя.",
            EncounterId.Festival=>story.Get("wins.Festival")==1?"Ланн   ·   Хорошая стойка. Я подписал лист испытания для Вельта. Репутация +1.":
                "Ланн   ·   Вот теперь шага за тобой не слышно. Возвращайся завтра.",
            EncounterId.Postern=>"Среди писем уцелел ключ от южного люка. С этого дня оба входа связаны коротким ходом. Ты нашёл ещё и перламутр.",
            _=>"Айра   ·   Знаки узнали тебя. Вельт увидит эту запись в книге. Ты получил очко ремесла."
        };
        Say(feedback);
        CurrencyCard("Получено",e.Purse,$"+{e.Xp} опыта   ·   {e.Spoils}",true);
        if(e.OnHighway)ResumeLink();
        Back();
    }

    private void RankCard(bool certify)
    {
        if(story.Rank==5)
        {
            Options.Children.Add(Description(HudArt.Crown,"Ранг A   ·   Высший ранг гильдии",
                $"Разных поручений выполнено   {story.UniqueOrders}/{Notice.All.Length}   ·   {story.EndingName}",true));
            return;
        }
        var (next,need,ready)=story.NextBadge();
        if(next=="")return;
        Options.Children.Add(Description(HudArt.Crown,$"Ранг {story.Badge} → {next}"+(ready?"   ·   Условия выполнены":""),
            need+(ready && !certify?" Подтверди в гильдии Велиса.":""),ready));
        if(ready && certify)
        {
            int rank=story.Rank;
            Choice("Подтвердить заслуги   ·   Получить ранг "+next,()=>{
                if(!story.Promote(rank))return;
                gameAudio.PlayCue("resonance");
                Sheet($"Ранг {story.Badge}   ·   Заслуги подтверждены","Вельт   ·   Это твоя строка в книге. Теперь за неё отвечаю и я.");
                if(story.Rank==3)Say("В Ирдене тебя ждут в Зале испытаний. На доске есть задание для старших разведчиков.");
                if(story.Rank==4)Say("Вельт   ·   У нас осталось три старых долга. Один под площадью, второй за морем, третий в почтовой сумке. Скоро можно будет закрыть книгу.");
                if(story.Rank==5)Say("Вельт   ·   Когда я записывал тебя в ученики, в этой книге было больше вычеркнутых имён, чем живых. А теперь даже на полях места нет.");
                RankCard(false);
                Back();
            });
        }
    }
}
