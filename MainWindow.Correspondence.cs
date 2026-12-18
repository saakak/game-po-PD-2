using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private bool TessaAtPost=>story.LetterAvailable && story.Has("correspondence.proof");

    private void LetterAt(string id)
    {
        if(!story.LetterAvailable || id is not ("mailNorth" or "mailSouth" or "chart"))return;
        if(story.LetterDone)
        {
            if(id=="chart")Say(story.LetterPublic
                ? "Ильта   ·   Из архива прислали поправку. Теперь возле имени Савеля стоит дата предупреждения."
                : "Ильта   ·   В архиве копию без подписи не приняли. А рыбаки всё равно читают её вслух у маяка.");
            if(id=="mailSouth")Say(story.LetterPublic
                ? "Тесса   ·   Савелю поверили. Только у дверей той семьи теперь караул. Спрашивают, кто показал девочке ход."
                : "Тесса   ·   Старушка узнала свой детский почерк. Письмо спрятала, а мне показала, как тогда обходила караул.");
            return;
        }
        var goal=story.LetterGoal;
        if(goal.Place!=id)
        {
            if(id=="chart" && goal.Place=="mailSouth")
                Say("Ильта   ·   Совпало до последней щербинки! Обе половины настоящие. "+goal.Task);
            else if(id!="chart")Say(Chronicle.LetterTitle+"   ·   "+goal.Task);
            return;
        }
        void Advance(bool changed)
        {
            if(!changed){Tell("Подойди ближе и проверь цель в журнале.");return;}
            if(story.LetterDone)
            {
                SaveJourney();
                gameAudio.PlayCue("gold");
                Sheet(Chronicle.LetterTitle+"   ·   Сдано");
                Say(story.LetterPublic
                    ? "Тесса   ·   Я сама прибью письмо к доске. Пока все смотрят, отведу семью к старому мосту. Им надо узнать об этом от меня."
                    : "Тесса   ·   Смотри, как дрожит последняя буква. Девочке тогда было всего восемь. Отнесу письмо ей домой, а у доски оставлю копию.");
                CurrencyCard("Получено",Chronicle.LetterPay,$"Репутация +{Chronicle.LetterTrust}   ·   Новая запись в летописи",true);
                Say("Объявление можно прочесть на досках Велиса и Тарвы.");
                Back();
                return;
            }
            SaveJourney();
            gameAudio.PlayCue("page");
            Visit(places.Single(p=>p.Id==id));
        }
        switch(id)
        {
            case "mailNorth":
                Say("Третий рожок   ·   Из раструба торчит угол конверта. На нём рукой Савеля выведено «Сравни два берега». Под сургучом две половинки штемпеля. Какая из них настоящая?");
                Choice("Достать письмо Савеля",()=>Advance(story.TakeLetter()));
                break;
            case "chart":
                Say("Ильта   ·   У столба на оттиске скол, а у маяка двойная черта. Приложим их к сгибу. Если письмо прошло через оба поста, увидим целый рожок.");
                Choice("Совместить оттиски на сгибе",()=>Advance(story.CompareLetter()));
                break;
            case "mailSouth":
                Say("Тесса   ·   Третий рожок! Так метили срочную почту до первого звона. Читай. «Под площадью разлом. Уведите людей. Савель». А внизу расписалась девочка, что пронесла письмо в обход караула.");
                Say("Архив поверит только подлиннику. Вывесим его — семью нарочной начнут допрашивать. Можно отдать им письмо, а на доску повесить копию без имени.");
                Say($"За любой выбор   ·   {Chronicle.Money(Chronicle.LetterPay)}   /   Репутация +{Chronicle.LetterTrust}");
                Choice("Вывесить подлинник на доске",()=>Advance(story.DeliverLetter(true)));
                Choice("Вернуть подлинник семье",()=>Advance(story.DeliverLetter(false)));
                break;
        }
    }
}
