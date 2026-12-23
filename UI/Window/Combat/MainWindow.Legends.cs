using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void ReadLeaves(string? entry=null)
    {
        if(fight!=null) return;
        var entries=story.Leaves().Reverse().ToArray();
        int i=entry==null ? 0:Array.FindIndex(entries,p=>p.Id==entry);
        if(i<0) i=0;
        var page=entries[i];
        Sheet("Летопись Велиса");
        var panel=new StackPanel();
        var paper=new Border{
            Background=Ink("#ECE0C0"),CornerRadius=new CornerRadius(4),Padding=new Thickness(22,16,22,20),
            BorderBrush=Ink("#B48B54"),BorderThickness=new Thickness(2),Child=panel,Margin=new Thickness(0,0,7,9)
        };
        Options.Children.Add(paper);
        panel.Children.Add(new TextBlock{Text=$"ЛИСТ {entries.Length-i} / {entries.Length}     •     {page.Source}",
            Foreground=Ink("#6C4930"),FontSize=14,FontWeight=FontWeights.SemiBold});
        panel.Children.Add(new TextBlock{Text=page.Title,TextWrapping=TextWrapping.Wrap,FontSize=24,FontFamily=new FontFamily("Georgia"),
            FontWeight=FontWeights.Bold,Foreground=Ink("#36253A"),Margin=new Thickness(0,7,0,12)});
        panel.Children.Add(new TextBlock{Text=page.Text,TextWrapping=TextWrapping.Wrap,FontSize=18,LineHeight=28,
            FontFamily=new FontFamily("Georgia"),Foreground=Ink("#332635")});
        if(i>0) Choice("Позже   ·   "+entries[i-1].Title,()=>ReadLeaves(entries[i-1].Id));
        if(i+1<entries.Length) Choice("Раньше   ·   "+entries[i+1].Title,()=>ReadLeaves(entries[i+1].Id));
        Choice("Оглавление   ·   Все найденные листы",()=>{
            Sheet("Летопись   ·   Оглавление","Записи появляются после разговоров, находок и побед. Выбери лист, чтобы прочитать его.");
            foreach(var p in entries) Choice(p.Title+"   ·   "+p.Source,()=>ReadLeaves(p.Id));
            Choice("К журналу заданий",OpenJournal);
            Back();
        });
        Choice("К журналу заданий",OpenJournal);
        Back();
        gameAudio.PlayCue("page");
    }

    private void HearSignal()
    {
        if(story.Has("bell.restored")) { UnderSquare();return; }
        if(!story.Has("mine.paid"))
        {
            Say("У самой брусчатки слышен стук. На камень из щели выползла нитка белой пыли.");
            return;
        }
        if(story.Flags.Add("rift.heard")) gameAudio.PlayCue("watch-call");
        if(story.WatchReturned)
        {
            Say(story.WellRoute ? "Площадь затихла. За нетронутой решёткой мерцает одинокая лампа." :
                "У решётки горят три фонаря. Дежурные по очереди слушают, не позовёт ли ещё кто-нибудь.");
            if(story.RescueActive) Choice("Доложить о спасении Вельту",()=>Approach("guild"));
            return;
        }
        Say("Осколок в ладони отвечает на удары. Три коротких, пауза, ещё два. Из-под медной решётки тянет дымом.");
        Choice("Прислушаться к сигналу ещё раз",()=>gameAudio.PlayCue("watch-call"));
        if(!story.RescueActive)
        {
            Say("Кто-то отбивает один и тот же сигнал. Эйра обучала дозор. Она должна его узнать.");
            Choice("Узнать у Эйры, что значит сигнал",()=>Approach("mentor"));
            return;
        }
        Say("Есть два пути. Если поднять решётку, дозор выйдет прямо на площадь. Гильдии придётся оставить здесь ночной пост. Если вывести людей через колодец, решётка останется запертой.");
        Choice(story.AnswerCall,()=>Rescue(false));
        Choice("К колодцу   ·   вывести людей по старому водостоку",()=>Approach("well"));
    }

    private void AskEira()
    {
        if(story.Ended)
        {
            Say(story.Beating ? "Эйра · Вчера одной искры хватило на два фонаря. Два! К утру на улице собрался весь караул." :
                "Эйра · Двадцать лет будила город колоколом. Сегодня соседский петух справился без меня.");
            return;
        }
        if(story.WatchReturned)
        {
            Say(story.WellRoute ? "Эйра · Вис клянётся, что больше никогда не будет смеяться над моими узлами." :
                "Эйра · Дежурство у решётки беру на себя. Нэра пусть отоспится.");
            return;
        }
        Say("Эйра · Три и два? Это счёт шахтёров. Трое внизу, двое идут сами. Нэра всегда учила новобранцев считать и тех, кого несут.");
        if(story.RescueActive)
            Choice("К решётке на Старой площади",()=>Approach("rift"));
        else
        {
            Say("Трое под площадью   ·   Спаси дозор и доложи Вельту. Уровень любой, боя нет. Без срока. Награда за спасение — 75 медных, 2 репутации и 80 опыта.");
            Choice("Взяться за спасение дозора",()=>{
                if(story.AcceptRescue()) FinishAction("Эйра · Ищи медную решётку у трещины. Из старого стока есть и другой выход.");
            });
        }
    }

    private void AtWell()
    {
        if(story.RescueActive && !story.WatchReturned)
        {
            Say("Из ведра доносится шёпот. «Если слышишь меня, спусти конец с узлом. У Гелы сломана нога». На срубе висит моток крепкой верёвки.");
            Choice("Спустить верёвку и вывести дозор через колодец",()=>Rescue(true));
            Choice("Вернуться к решётке на площади",()=>Approach("rift"));
        }
        else Say(story.WellRoute ? "Нэра привязала к вороту ленту своего отряда. Верёвка сушится на солнце." :
            "На срубе висит деревянное ведро. Каждое утро Эйра берёт здесь воду для дежурных.");
    }

    private void Rescue(bool well)
    {
        if(!story.RescueWatch(well)) return;
        gameAudio.PlayCue(well?"wood":"gate");
        Sheet("Дозор на свету",well ?
            "Первой на петле поднимают Гелу. За ней по скобам выбираются Вис и Нэра. На последнем узле висит ещё один зажжённый фонарь." :
            "Медь скрипит, и на брусчатку падает луч света. Вис выносит Гелу, Нэра закрывает за собой решётку. Из щели выкатывается четвёртый фонарь.");
        Say("Нэра · Внизу с нами шёл человек. Держался за светом, за поворотами ждал. Говорил голосом Вельта. Ты же видел, что Вельт всё это время был наверху?");
        Say("Доложи Вельту на Старой площади. Журнал покажет, где сейчас он и Нэра.");
        Choice("К Вельту в гильдию",()=>Approach("guild"));
        Back();
    }

    private void RescueReport()
    {
        if(story.Has("rescue.paid"))
        {
            Say("Вельт · Трое вернулись, а в ведомости четыре имени. Дверь в нижнее святилище я опечатал. Нэра знает, зачем.");
            return;
        }
        if(!story.WatchReturned) return;
        Say("Вельт · Я приказал выдать четвёртую маслёнку. Мой брат Орен держал нижние ворота в ночь Разлома. Я всё надеялся, что он найдёт дорогу к нашему свету.");
        Choice("Доложить о спасении   ·   Передать четвёртый фонарь",()=>{
            if(!story.ConfirmRescue()) return;
            gameAudio.PlayCue("gold");
            Sheet("Трое под площадью   ·   Завершено","Вельт раскрывает книгу. Под тремя свежими подписями проступает четвёртая. Чернила ещё текут. «Орен. Смена окончена». Вельт медленно закрывает книгу.");
            CurrencyCard("Награда",Chronicle.RescuePay,"Репутация +2   ·   Опыт +80",true);
            Say((story.WellRoute?"Над колодцем повязали ленту дозора.":"У решётки зажгли три фонаря.")+" Нэра просит зайти к ней после смены.");
            Choice("Найти Нэру возле гильдии",()=>Approach("nera"));
            Back();
        });
    }

    private void TalkToNera()
    {
        if(story.Ended)
        {
            Say(story.Beating ? "Нэра · У нас новый пароль каждое утро. Сегодня спросим, как пахнет свежий хлеб." :
                "Нэра · Вис и Гела посадили здесь шафран. Если будешь мимо, плесни воды.");
            return;
        }
        if(!story.Has("rescue.paid"))
        {
            Say("Нэра · Вельт на площади. Покажи ему фонарь. Не говори пока, чей голос мы слышали.");
            Choice("Доложить Вельту",()=>Approach("guild"));
            return;
        }
        if(story.Flags.Add("nera.spoke")) gameAudio.PlayCue("page");
        Say("Нэра · На фитиле был узел. Мы же вяжем такие, когда прячем записку. Держи, только не читай вслух. Там внизу хорошо слышат.");
        Say("«Вельт, если я снова приду домой, не впускай меня. Я держу дверь с этой стороны». Внизу тонкая подпись — Орен.");
        Say("Нэра · Бабушка звала его Древним. Говорила, своего голоса у него нет. Я думала, она пугает детей.");
        Choice("Прочитать последнюю запись",()=>ReadLeaves("name"));
        if(!story.Has("bell.restored")) Choice("Показать записку Лете",()=>Approach("archive"));
    }
}
