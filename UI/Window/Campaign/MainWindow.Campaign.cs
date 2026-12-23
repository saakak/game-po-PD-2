using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private static string Specialty(string name) => name switch
    {
        "Мечник"=>"Ближний бой   ·   Блокируй удар щитом и бей в ответ",
        "Друид"=>"До 3 клеток   ·   Покорми Мороша дома и сражайся с ним",
        _=>"До 4 клеток   ·   Стягивай врагов крюком на шипы"
    };

    private string GoalPlace()
    {
        if(story.Hall!=null)return CanProceed?"hall.in":"hall.out";
        if(story.CurrentJob() is { } duty) return duty.Place;
        if(story.SeaGoal() is { } voyage) return voyage.Place;
        if(story.Region=="Дом" && story.NextSealStep() is { Place:"sleep" }) return "sleep";
        if(story.InChambers && story.NextSealStep() is { } local) return local.Place;
        if(!story.Has("awake") && story.Name=="Друид" && !story.Has("cub.fed"))
            return story.Region=="Дом" ? "training" : "home";
        if(story.Investigating && !story.Has("bell.fragment") && story.NeedsRest)
            return story.Region=="Дом" ? "sleep" : story.X>84 && story.Coins>=Chronicle.InnPrice ? "inn":"home";
        if(story.Has("watch.taken") && !story.Has("cave") && (story.Energy<25 || story.Name=="Друид" && story.BearHp<=0))
            return story.Region=="Дом" ? "sleep" : "home";
        if(story.Region=="Дом") return "street";
        if(story.Service!=null) return "atelier";
        if(story.NextSealStep() is { } journey) return journey.Place;
        if(story.AfterwordGoal() is {} merit)return merit.Place;
        if(story.Investigating) return story.Has("bell.fragment") ? "archive":"mine";
        if(story.Has("mine.paid") && !story.Has("rift.heard")) return "rift";
        if(story.HeardCall && !story.Has("rescue.paid"))
            return story.WatchReturned?"guild":story.RescueActive?"rift":"mentor";
        if(story.Has("rescue.paid") && !story.Has("nera.spoke")) return "nera";
        if(!story.Has("awake")) return "mentor";
        if(!story.Has("watch.taken")) return "board";
        if(!story.Has("watch.paid"))
            return story.Has("watch.badge") ? "guild" : story.Has("door") ? "cave" : "door";
        if(story.Has("blade.paid"))
        {
            if(story.MayCertify && (!story.Has("parcel.taken") || story.Has("parcel.paid"))) return "guild";
            if(story.Has("parcel.paid"))
            {
                if(!NeedsGuildRune(story)) return story.Has("mine.paid") ? "" : "archive";
                return story.Bag.Any(item=>item.Slot=="Оружие" && item.Rune==0) ? "tutor" : "forge";
            }
            if(story.Has("parcel.taken") && !story.Has("parcel.signed")) return "forge";
            return story.HoursOpen==0 ? (story.Coins>=Chronicle.InnPrice ? "inn":"home") : "courier";
        }
        if(!story.Has("blade.taken")) return "board";
        return story.OrderBlade==null ? "forge" : "archive";
    }

    // A guild engraving is optional. Do not send the player to Sena if the
    // only weapon is broken or cannot reach epic quality at the counter.
    private static bool NeedsGuildRune(Chronicle story) => story.Rank>=2 && !story.Has("inlay") &&
        (story.Bag.Any(g=>g.Slot==Chronicle.WeaponSlot && g.Rune==0 && g.Durability>0 &&
            (g.AllowsRune || story.CanPolish(g))) ||
            story.Smith && !story.Bag.Any(g=>g.Slot==Chronicle.WeaponSlot));

    private string Goal() => JourneyObjective(story);
    private static string JourneyObjective(Chronicle story)
    {
        if(story.CurrentJob() is { } duty) return duty.Task;
        if(story.SeaGoal() is { } voyage) return voyage.Task;
        if(story.InChambers && story.NextSealStep() is { } local) return local.Task;
        if(!story.Has("awake"))
        {
            if(story.Name=="Друид" && !story.Has("cub.fed"))
                return "Покорми Мороша у миски дома.";
            string trial=story.Name switch { "Мечник"=>"блок щитом", "Крюкарь"=>"бросок крюка",_=>"зов Мороша" };
            return (story.Region=="Дом" ? "Выйди из дома. " : "")+$"У колодца Эйра покажет {trial}.";
        }
        if(story.Service!=null && !(story.Investigating && story.NeedsRest && !story.Has("bell.fragment")))
            return $"Заказ готов   ·   {story.Service.Name}. Забери его у Лиана в Тарве. Ящик у двери открыт и ночью.";
        if(story.Investigating) return MineObjective(story);
        if(story.NextSealStep() is { } journey) return journey.Task;
        if(story.AfterwordGoal() is {} merit)return merit.Task;
        if(story.Ended && story.Rank>=5 && story.LetterAvailable && !story.LetterDone)
            return "Ранг A подтверждён. В журнале J есть письмо «Третий рожок». Можно заняться им в любое время.";
        if(story.Has("mine.paid") && !story.Has("rift.heard")) return "Поднеси осколок к трещине на Старой площади Велиса.";
        if(story.HeardCall && !story.Has("rescue.paid")) return Chronicle.RescueName+"   ·   "+story.RescueStage+".";
        if(story.Has("rescue.paid") && !story.Has("nera.spoke")) return "Нэра ждёт справа от гильдии. Спроси, что она нашла в четвёртом фонаре.";
        if(!story.Has("watch.taken")) return "Старая площадь   ·   Возьми с доски «Пропавший дозор».";
        if(!story.Has("watch.paid"))
        {
            if(!story.Has("cave") && (story.Energy<25 || story.Name=="Друид" && story.BearHp<=0))
                return story.Name=="Друид"?"Выспись дома, чтобы восстановить силы и вылечить Мороша.":"Выспись дома, чтобы восстановить силы.";
            if(story.Has("watch.badge")) return "Отнеси жетон Вельту. Гильдия на Старой площади.";
            if(!story.Has("door")) return "Открой засов на востоке Велиса.";
            return story.Has("cave") ? "Забери жетон у выхода из Пещеры звона." : "Пещера звона   ·   Победи Восставшего и выйди через арку.";
        }
        if(story.Has("blade.paid"))
        {
            if(story.MayCertify && (!story.Has("parcel.taken") || story.Has("parcel.paid")))
                return "Подтверди у Вельта ранг D для прохода в Ирден.";
            if(story.Has("parcel.paid"))
            {
                if(!NeedsGuildRune(story)) return story.Has("mine.paid") ?
                    (story.Ended?"История Сердца завершена. Поручения и открытия — в журнале J.":"Открой журнал J и проверь следующую цель.") : "Обсуди с Летой оборот листа в архиве Велиса. Поручение «Второй голос».";
                return story.Bag.Any(item=>item.Slot=="Оружие" && item.Rune==0)
                    ? "Отнеси личное оружие Сене в Ирден. Первая гравировка за счёт гильдии."
                    : "Для гравировки у Сены выкуй личное оружие в кузнице Торна в Велисе.";
            }
            if(story.Has("parcel.taken") && !story.Has("parcel.signed")) return "Отнеси посылку в кузницу Торна в Велисе. Забери расписку.";
            if(story.HoursOpen==0) return "Рен на почте Тарвы с 08:00 до 18:00. Переночуй в Тарве или дома.";
            return story.Has("parcel.signed") ? "Верни расписку Рен у бирюзового прилавка в Тарве до закрытия в 18:00." :
                "За Медным трактом — рынок Тарвы. Рен предлагает доставку у бирюзового прилавка с 08:00 до 18:00.";
        }
        if(!story.Has("blade.taken")) return "На доске появился заказ «Клинок Леты».";
        if(!story.Smith) return "Пройди урок кузнеца Торна. Заготовка Леты в сумке.";
        return BladeStage(story)+".";
    }

    private void HomeCorner()
    {
        if(story.Name=="Друид")
        {
            Say($"Морош • здоровье {story.BearHp}/{story.BearMax}. У миски лежит горсть сладких корней.");
            if(!story.Has("cub.fed"))
            {
                void Care(bool play)
                {
                    if(!story.Flags.Add("cub.fed"))return;
                    story.BearHp=story.BearMax;story.Gain(12);
                    if(play)story.Add("Ягоды");
                    FinishAction("Морош снова на ногах. Эйра ждёт вас у колодца."+(play?" Морош нашёл ягоды ×1.":""));
                }
                Choice("Покормить Мороша и перевязать лапу",()=>Care(false));
                Choice("Игра с Морошем   ·   Уход за лапой и ягоды",()=>BeginDrill("Игра с Морошем",0,
                    "Покормить и перевязать лапу","Успокой медвежонка перед перевязкой.",()=>Care(true),
                    ()=>Visit(places.Single(p=>p.Id=="training")),nursery:true));
            }
            else Say("Морош сыт. Сон в постели восстановит его здоровье.");
            Choice("К грядке Друида",()=>Approach("garden"));
        }
        else if(story.Name=="Мечник")
        {
            int next=story.Training switch { <10=>10,<20=>20,<50=>50,_=>100 };
            Say($"Нашивки  {story.TrainingStage}/4     ·     Форма  {story.Training}/100     ·     Сегодня  {story.BagSessions}/{Chronicle.BagLimit}");
            if(story.Training==100)Say("Все четыре нашивки получены.");
            else if(!story.CanBox)Say("Мышцам нужен отдых. Вернись завтра.");
            else
            {
                void HitBag(TrainingDrill? session)
                {
                    int old=story.TrainingStage;
                    if(!story.FinishBoxing(session,showing))return;
                    gameAudio.PlayCue(old!=story.TrainingStage?"resonance":"impact");
                    FinishAction((old!=story.TrainingStage?"Новая нашивка!   ":"")+ $"Форма   {story.Training}/100     ·     Сегодня  {story.BagSessions}/{Chronicle.BagLimit}");
                }
                if(showing)Choice("Тренировка у груши   ·   +50 в показе",()=>HitBag(null));
                else
                {
                    Say($"Следующая нашивка при {next}. Меняет вид бойца.");
                    DeadlineWarning(story.BagDuration);
                    Illustrated(Choice($"Серия на груше   ·   +{story.BagReward}   ·   {story.BagDuration} мин",
                        ()=>BeginDrill("Серия на груше",story.TrainingStage,"Зачесть тренировку   ·   +"+story.BagReward,
                            "",()=>HitBag(drill),()=>Visit(places.Single(p=>p.Id=="training")),boxing:true)),HudArt.Sword);
                }
            }
        }
        else HookWorkbench();
        PrepareTea();
    }

    private void Mentor()
    {
        ApothecaryLetter();
        if(story.HeardCall)
        {
            AskEira();
            OfferPractice();
            return;
        }
        void OfferPractice()
        {
            if(story.Has("awake"))Choice("Перезвон   ·   Уроки Эйры",StudyList);
            if(story.Has("awake") && EiraLesson.Available(story))
                Choice("Повторить урок   ·   без награды",BeginEiraLesson);
        }
        void Origins()
        {
            Choice("Спросить, куда исчезла магия",()=>{
                Sheet("Пятая искра", "Раньше одной искрой я зажигала пять фонарей. Теперь — один.");
                Say("После взрыва Сердца даже лучшие едва держат ранг B. Колокол тоже замолчал. До прошлой недели.");
                Choice("А что случилось с дозором?",()=>{
                    Sheet("Под площадью",story.Has("blade.paid") ?
                        "Лета пишет, что звон был до взрыва? Я тянула верёвку. Я ударила уже после.":
                        "Вчера Нэра повела дозор под площадь. Ночью я услышала их сигнал. Из-под земли.");
                    Choice("К испытанию Эйры",()=>Visit(places.Single(p=>p.Id=="mentor")));
                    if(story.Has("awake"))Choice("Проверю доску",()=>Approach("board"));
                    Back();Conversation("mentor","Эйра");
                });
                Choice("К испытанию Эйры",()=>Visit(places.Single(p=>p.Id=="mentor")));
                Back();Conversation("mentor","Эйра");
            });
        }
        if(story.Has("awake"))
        {
            Say(story.Has("blade.paid") ? "Звон до взрыва? Я держала верёвку. Клянусь, я ударила уже после." :
                "Нэра увела дозор под площадь. С тех пор колокол звучит из-под земли.");
            if(!story.Has("watch.taken"))Choice("Проверю доску заказов",()=>Approach("board"));
            else if(story.Has("watch.badge") && !story.Has("watch.paid"))Choice("Отнесу жетон Вельту",()=>Approach("guild"));
            OfferPractice();
            Origins();
            return;
        }
        if(!EiraLesson.Available(story))
        {
            Say(story.Has("cub.fed")?"Морошу нужен сон. Отдохните дома.":"Сначала накорми медвежонка в своём уголке дома.");
            Choice("Пойти домой",()=>Approach("home"));
        }
        else
        {
            Say(story.Name switch
            {
                "Мечник"=>"Подойди к чучелу. Когда оно замахнётся, закройся щитом.",
                "Друид"=>"Позови Мороша и ударьте по одной мишени.",
                _=>"Подтяни мишень на шипы. Крюк летит по прямой."
            });
            Choice("Начать урок   ·   "+story.Technique,BeginEiraLesson);
        }
        Origins();
    }

    private void LessonResult(EiraLesson lesson)
    {
        if(lesson.Practice)
        {
            Sheet("Урок повторён",lesson.Note);
            Choice("Ещё раз",BeginEiraLesson);
            Back();
            Conversation("mentor","Эйра");
            return;
        }
        Sheet("Ранг E  ·  "+story.Technique,lesson.Note+(story.Has("watch.taken")?"":" Возьми «Пропавший дозор» на доске."));
        Options.Children.Add(Description(story.Name switch {"Мечник"=>HudArt.Shield,"Друид"=>HudArt.Paw,_=>HudArt.Hook},
            "Ранг E   ·   "+story.Technique,"Q   ·   Применить в бою",true));
        if(story.Has("watch.taken"))
            Choice("Продолжить дозор",()=>Approach(NextOnFoot(GoalPlace())));
        else Choice("Иду к доске",()=>Approach("board"));
        Choice("Вернуть удар врага   ·   Урок Перезвона",()=>StudyChime(ChimeVoice.Clear));
        Back();
        Conversation("mentor","Эйра");
    }

    private const string WatchTitle="Пропавший дозор";
    private string WatchStatus() => story.Has("watch.paid") ? "Сдан" : story.Has("watch.badge") ?
        "Жетон у тебя • вернись в гильдию" : story.Has("watch.taken") ? "В работе • найди жетон" : "Доступен";
    private void WatchCard()
    {
        if(story.Has("watch.paid"))return;
        Say(story.Has("watch.badge")?"Сдай жетон Вельту в гильдии на Старой площади.":
            story.Has("cave")?"Забери жетон у входа в Пещеру звона и отнеси Вельту.":
            "Победи Восставшего в Пещере звона. Отнеси жетон Вельту.");
        Say("Ур. 2   ·   Первый приём   ·   Без срока и штрафов\nОпыт +50   ·   Репутация +3");
        if(!story.Has("watch.taken"))
            PriceTag(Choice("Принять заказ «Пропавший дозор»",()=>{
                if(!story.TakeWatch())return;
                story.FollowJob("");
                FinishAction(!story.Has("awake")?"Заказ принят   ·   Сначала урок Эйры":
                    story.Has("door")?"Заказ принят   ·   К Пещере звона":"Заказ принят   ·   К восточной заставе");
            }),Chronicle.WatchPay,HudArt.Order,true);
    }
    private void Guild()
    {
        if(story.Ended)
        {
            if(story.Flags.Add("witness.home")) gameAudio.PlayCue("page");
            Say("Эпилог   ·   "+story.EndingName);
            Say("Вельт · Брат зашёл с чёрного хода, забрал мою кружку и первым делом выбросил из неё соль. Я не успел спросить пароль.");
            Say(story.Beating ? "Орен · Первый удар наш, второй ваш. Если услышите третий, будите меня." :
                "Орен · Разреши поспать до обеда. Дежурство у меня было длинное.");
            Choice("Последняя страница летописи",()=>ReadLeaves("after"));
        }
        else if(story.WatchReturned) RescueReport();
        else Say(story.Has("watch.paid") ? "Вельт · Жетон дозора теперь в архиве. Лета переписала все имена." :
            "Распорядитель Вельт · Третий звон за неделю. Дозор ещё не вернулся.");
        if(story.MayCertify)
            Choice("Подтвердить два заказа   ·   Ранг E → D",()=>{
                if(!story.Certify()) return;
                Sheet("Ранг D   ·   Ирден открыт","Вельт · Жетон и клинок. Обе записи в книге твои. Теперь печать на Дороге рун узнает тебя.");
                Say("В Ирдене рунница Сена сделает одну гравировку бесплатно. По дороге загляни на почту Тарвы.");
                gameAudio.PlayCue("gate");
                Back();
            });
        else if(story.Rank>=2)
        {
            Say($"Твой ранг {story.Badge} подтверждён. Все три прохода в Ирден открыты.");
            RankCard(true);
        }
        if(!story.Has("watch.taken")) Say("Начни с доски заказов на Старой площади.");
        else Say(WatchTitle+"   ·   "+WatchStatus());
        if(story.Has("watch.badge") && !story.Has("watch.paid"))
            Choice("Сдать жетон дозора",()=>{
                if(!story.DeliverBadge()) return;
                gameAudio.PlayCue("gold");
                Sheet("Жетон возвращён","Вельт · Спасибо! Лета оставила заказ на доске.");
                Say("Царапины на жетоне складываются в слова «Мы слышим вас».");
                CurrencyCard("Награда получена",Chronicle.WatchPay,"Репутация +3   ·   Опыт +50",true);
                if(!showing && !story.Has("map.crypt")) Say("Вельт · За мостом на Тарву сверни на север. На лентах у склепа есть имена.");
                if(showing) Say("Быстрый переход   ·   Esc → «Три печати».");
                Choice("К доске за заказом Леты",()=>Approach("board"));
                OfferTrophyRoute();
                Back();Conversation("guild","Вельт");
            });
    }
    private void JournalLetter()
    {
        if(story.LetterAvailable)
        {
            var goal=story.LetterGoal;
            Options.Children.Add(Description(story.LetterDone?HudArt.Crown:HudArt.Order,
                Chronicle.LetterTitle+"   ·   "+(story.LetterDone?"Сдано":story.FollowingLetter?"В пути":"По желанию, без срока"),
                (story.LetterDone ? (story.LetterPublic?"Подлинник на доске":"Подлинник у семьи") : goal.Task)+
                $"\n{Chronicle.Money(Chronicle.LetterPay)}   /   Репутация +{Chronicle.LetterTrust}",story.LetterDone));
            if(story.LetterRoute() is {} route && LocalPlaces().Any(p=>p.Id==route.Place))
            {
                string next=route.Place switch { "street"=>"Выйти из дома", "harbour"=>"К причалу Таль",
                    "pier"=>"К шхуне в Тарву", _=>"Идти к цели" };
                Choice(next+" «Третий рожок»",()=>Approach(route.Place));
                bool pinned=story.FollowingLetter;
                Choice(pinned?"Снять отметку «Третий рожок»":"Отслеживать «Третий рожок»",()=>{
                    if(story.FollowJob(pinned?"":Chronicle.LetterId))
                        FinishAction(pinned?"Письмо осталось в журнале.":"В пути   ·   "+Chronicle.LetterTitle);
                });
            }
        }
    }

    private void JournalQuests()
    {
        NoticeJournal(true);
        JournalLetter();
        if(story.SeekingSeals)
        {
            Options.Children.Add(Description(HudArt.Bell,"Дверь Орена   ·   "+story.SealStatus,
                "Камень — Пещера звона. Свет — звонница Ирдена, ранг D. Огонь — ключ Этта и подъёмник штольни. С тремя печатями иди в святилище через трещину."));
        }
        if(story.Ended) Options.Children.Add(Description(HudArt.Crown,"История Сердца завершена",story.EndingName+"   ·   Репутация +5, опыт +140.",true));
        if(story.Service!=null) Options.Children.Add(Description(HudArt.Chest,"Заказ у Лиана",story.Service.Name+" можно забрать из ящика мастерской Тарвы в любое время."));
        void Contract(string key,string title,string step,int coins,int standing,string detail="")
        {
            bool paid=story.Has(key+".paid");
            Options.Children.Add(Description(paid ? HudArt.Crown:HudArt.Order,
                title+"   ·   "+(paid ? "Сдан":step),(paid?"Получено   ·   ":"Награда   ·   ")+Chronicle.Money(coins)+
                $"   /   Репутация +{standing}"+(paid || detail==""?"":"\n"+detail),paid));
        }
        if(story.Has("harbour.taken"))
            Contract("harbour","Два огня",story.Has("beacon")?"Вернись к Таль":story.Has("lens")?"Зажги западный створ":"К складу на востоке",30,1);
        if(story.Has("chart.taken"))
            Contract("chart","Стёртое имя",story.Readings<2?$"Оттиски {story.Readings}/2":"Вернись к Ильте",75,2,"Королевство Лиор. Оттиски у северного столба и восточного маяка.");
        if(story.Has("salt.taken"))
            Contract("salt","Белая вода",$"Соль {story.SaltCount}/2 · Солевар Нис",45,1,story.Overseas?story.SaltGoal().Task:"Отправляйся из Тарвы в Лиор. Солеварня на южном острове.");
        if(story.HeardCall)Contract("rescue",Chronicle.RescueName,story.RescueStage,Chronicle.RescuePay,2);
        if(story.Has("blade.paid"))
        {
            Contract("mine",Chronicle.MineTitle,MineStage,Chronicle.MinePay,3,"Поручение Леты. Вход в штольню на Дороге рун.");
            Contract("parcel","Расписка Торна",ParcelStage,Chronicle.DeliveryPay,2,"Почта Тарвы работает с 08:00 до 18:00.");
        }
        if(story.Has("blade.taken"))Contract("blade",Chronicle.Commission,BladeStatus(),Chronicle.CommissionPay,2);
        if(story.Has("watch.taken"))Contract("watch",WatchTitle,WatchStatus(),Chronicle.WatchPay,3);
        RankCard(false);
        if(story.Job("search")?.Wins>0)Options.Children.Add(Description(HudArt.Steps,"Затерянная почта",
            story.Has("postern.open")?"Северный лаз и южный ход соединены. Переход занимает 6 минут.":"На схеме Тессы северный лаз отмечен к западу от Тарвы."));
        if(story.MayCertify)Options.Children.Add(Description(HudArt.Crown,"Подтверждение ранга","Два заказа выполнены. Подтверди ранг D в гильдии Велиса."));
        if(story.Rank>=2)Options.Children.Add(Description(HudArt.Rune,"Гравировка Сены",story.Has("inlay")?
            "Руна получена в Ирдене. Даёт +1 к урону.":"В Ирдене можно бесплатно усилить одно личное оружие.",story.Has("inlay")));
        Options.Children.Add(Description(HudArt.Shield,"Испытание Эйры",story.Has("awake")?
            $"Освоено   ·   {story.Technique}   (Q)":Specialty(story.Name),story.Has("awake")));
        if(story.Region=="Дом")Say("Выйди на улицу, чтобы выбрать цель в городе.");
    }
}
