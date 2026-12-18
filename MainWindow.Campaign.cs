using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private static string Specialty(string name) => name switch
    {
        "Мечник"=>"Ближний бой • блок щитом и ответный удар",
        "Друид"=>"Атака до 3 клеток • медвежонок Морош сражается рядом",
        _=>"Атака до 4 клеток • притягивает врага на ловушки"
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

    private static bool NeedsGuildRune(Chronicle story) => story.Rank>=2 && !story.Has("inlay") &&
        (story.Bag.Any(g=>g.Slot=="Оружие" && g.Rune==0) || story.Smith && !story.Bag.Any(g=>g.Slot=="Оружие"));

    private string Goal() => JourneyObjective(story);
    private static string JourneyObjective(Chronicle story)
    {
        if(story.CurrentJob() is { } duty) return duty.Task;
        if(story.SeaGoal() is { } voyage) return voyage.Task;
        if(story.InChambers && story.NextSealStep() is { } local) return local.Task;
        if(!story.Has("awake"))
        {
            if(story.Name=="Друид" && !story.Has("cub.fed"))
                return "Покорми Мороша в уголке героя дома. J — выбрать место.";
            string trial=story.Name switch { "Мечник"=>"блок щитом", "Крюкарь"=>"бросок крюка",_=>"зов Мороша" };
            return (story.Region=="Дом" ? "Выйди из дома. " : "")+$"Пройди испытание Эйры • {trial}. J — маршрут.";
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
        if(!story.Has("watch.taken")) return "Осмотри доску заказов на Старой площади и прими «Пропавший дозор». J — маршрут.";
        if(!story.Has("watch.paid"))
        {
            if(!story.Has("cave") && (story.Energy<25 || story.Name=="Друид" && story.BearHp<=0))
                return "Перед пещерой отдохни в своей постели в Велисе. Сон восстанавливает силы и лечит Мороша.";
            if(story.Has("watch.badge")) return "Отнеси жетон дозора в гильдию на Старой площади.";
            if(!story.Has("door")) return "Подними засов восточной заставы. J → Засов заставы.";
            return story.Has("cave") ? "Осмотри вещи в пещере звона и забери жетон." : "Войди в пещеру звона. Победи Восставшего и вынеси жетон через врата.";
        }
        if(story.Has("blade.paid"))
        {
            if(story.MayCertify && (!story.Has("parcel.taken") || story.Has("parcel.paid")))
                return "Вернись к Вельту в гильдию Велиса. Подтверди два заказа для ранга D и прохода в Ирден.";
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
            return;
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
            Origins();
            return;
        }
        switch(story.Name)
        {
            case "Мечник":
                Say("Пропал весь дозор. Я отпущу тебя на поиски, если отобьёшь мой удар. Защищайся!");
                Choice("Поднять щит",()=>PassTrial($"Щит • получено {CaveEncounter.GuardDamage(8)} вместо 8. В бою Q блокирует удар на один ход и наносит 12 в ответ."));
                Choice("Рискнуть и замахнуться",()=>FinishAction("Удар прошёл на 8. Попробуй встретить его щитом."));
                break;
            case "Друид":
                if(!story.Has("cub.fed")) Say("Сначала накорми медвежонка в своём уголке дома.");
                else
                {
                    Say("Колокол сбивает Мороша со следа. Дай короткий свист — пусть идёт на твой голос.");
                    Choice("Позвать Мороша свистом",()=>PassTrial("Q отзывает и возвращает Мороша. Повторный зов не лечит его."));
                }
                break;
            default:
                Say("Нужна мишень на прямой без стен. Подтяни её на шаг, до третьей клетки.");
                Choice("Цель за стеной",()=>HookTrial(new(5,1),true));
                Choice("Цель по диагонали",()=>HookTrial(new(4,2),false));
                Choice("Цель в четырёх клетках справа",()=>HookTrial(new(5,1),false));
                break;
        }
        Origins();
    }

    private void HookTrial(GridPosition target,bool wall)
    {
        var grid=new GridManager();
        if(wall) grid.Tiles[3,1].Type=TileType.Obstacle;
        var end=CaveEncounter.Pull(grid,new(1,1),target,Array.Empty<UnitBase>());
        if(end==new GridPosition(4,1)) PassTrial("Точно на метку. В бою нажми Q и выбери врага по прямой в 2–5 клетках.");
        else FinishAction("Трос не дошёл до цели. Попробуй снова.");
    }

    private void PassTrial(string result)
    {
        if(!story.LearnFirst()) return;
        gameAudio.PlayCue(story.Name switch {"Мечник"=>"shield","Друид"=>"bear-command",_=>"hook"});
        Sheet("Ранг E  ·  "+story.Technique,"Ты готов. Возьми «Пропавший дозор» на доске Старой площади.");
        Say(result);
        Options.Children.Add(Description(story.Name switch {"Мечник"=>HudArt.Shield,"Друид"=>HudArt.Paw,_=>HudArt.Hook},
            "Ранг E   ·   "+story.Technique,"Q   ·   Применить в бою",true));
        Choice("Иду к доске",()=>Approach("board"));
        Back();
        Conversation("mentor","Эйра");
    }

    private const string WatchTitle="Пропавший дозор";
    private string WatchStatus() => story.Has("watch.paid") ? "Сдан" : story.Has("watch.badge") ?
        "Жетон у тебя • вернись в гильдию" : story.Has("watch.taken") ? "В работе • найди жетон" : "Доступен";
    private void WatchCard()
    {
        if(story.Has("watch.paid"))return;
        Say(story.Has("watch.badge")?"Жетон найден. Отнеси его Вельту в гильдию на Старой площади.":
            "Найди жетон в Пещере звона за восточной заставой. Верни его Вельту в гильдию.");
        Say("Ур. 2   ·   Нужен первый приём   ·   Без срока и штрафов. Опыт +50, репутация +3.");
        if(!story.Has("watch.taken"))
            PriceTag(Choice("Принять заказ «Пропавший дозор»",()=>{
                if(story.TakeWatch()) FinishAction("Заказ принят. Отслеживай цель в журнале J.");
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
                Sheet("Жетон возвращён","Вельт · Царапины на жетоне складываются в слова «Мы слышим вас». На доске есть заказ Леты. Покажи его Торну.");
                CurrencyCard("Награда получена",Chronicle.WatchPay,"Репутация +3   ·   Опыт +50",true);
                if(!showing && !story.Has("map.crypt")) Say("Вельт · За мостом на Тарву от дороги уходит тропинка на север. В склепе у арки висели медные ленты. Погляди, чьи там имена.");
                if(showing) Say("Теперь через Esc можно выбрать эпизод «Три печати» или продолжить путь к кузнецу.");
                Choice("К доске за заказом Леты",()=>Approach("board"));
                Back();Conversation("guild","Вельт");
            });
    }
    private void JournalQuests()
    {
        NoticeJournal();
        Section("Поручения и открытия");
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
