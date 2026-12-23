using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private static string IslandDistrict(Chronicle s) => (s.X,s.Y) switch
    {
        (>=32,<20) => "Лиор · Ракушечный мыс",
        (>=18,>=18) => "Лиор · Белые отмели",
        (>=18,_) => "Лиор · Северная веха",
        _ => "Лиор · Синяя гавань"
    };

    private void Embark(bool returning)
    {
        if(!story.Sail(returning)) { FinishAction("Шхуна ждёт у причала. Проверь стоимость проезда."); return; }
        PlaceTraveller(Traveller);
        gameAudio.PlayCue("threshold");
        FinishAction($"{District}   ·   {story.Hour:00}:{story.Minutes%60:00}   ·   В пути {Tideway.Hours} ч.");
    }

    private void Seaside(string id)
    {
        void SaltDirections()
        {
            var goal=story.SaltGoal();
            if(goal.Place=="salter")
            {
                if(id!="salter")Choice("К солевару Нису",()=>Approach("salter"));
                return;
            }
            if(goal.Place=="drift")
            {
                Choice("К сундуку отлива",()=>Approach("drift"));
                return;
            }
            Say($"Сундук пуст. Для Ниса осталось купить лунную соль ×{2-story.SaltCount} за {story.SaltShortfallCost} м. Кел торгует с 08:00 до 18:00.");
            if(goal.Place=="pier")
            {
                Say($"До Тарвы можно доплыть бесплатно в любое время. На новую поездку в Лиор отложи ещё {Tideway.Fare} м.");
                Choice("К шхуне в Тарву",()=>Approach("pier"));
            }
            if(id=="salter")
            {
                if(story.HoursOpen==0)
                {
                    Say("В Доме моряков можно бесплатно переночевать до открытия лавки.");
                    Choice("К Дому моряков",()=>Approach("bunk"));
                }
                else Choice("К лавке Кела",()=>Approach("shells"));
            }
        }

        void Complete(bool success,string line,string cue="gold")
        {
            if(!success) { FinishAction("Действие больше недоступно.");return; }
            gameAudio.PlayCue(cue);
            FinishAction(line);
        }
        switch(id)
        {
            case "seaway":
                Say("Южная улица ведёт прямо к воде. У старого причала Таль набирает пассажиров в Синюю гавань Лиора.");
                Say($"Переход занимает {Tideway.Hours} ч. Билет за одну серебряную включает обратный рейс.");
                if(story.SeaGoal() is {} voyage)
                {
                    Say(voyage.Task);
                    Choice("Идти к цели «Два огня»",()=>Approach(voyage.Place));
                }
                else if(!story.Has("harbour.paid")) Say("Сначала помоги Таль с огнями на берегу. Награды за работу хватит на билет.");
                Choice("Идти к причалу Таль",()=>Approach("harbour"));
                Choice("Открыть карту   ·   M",OpenAtlas);
                break;
            case "harbour":
                if(!story.Has("harbour.taken"))
                {
                    Say("Таль   ·   Глянь на запад. Видишь там серый столб? Утром я ещё видела два огня. Без второго в тумане напорюсь на камни.");
                    Say("Два огня   ·   Возьми стекло на складе к востоку, вставь в западный створ и вернись к Таль. Сигналы на этом берегу.");
                    Say("Ур. 1   ·   Без боя и срока   ·   1 с., 35 опыта, +1 к репутации и доступ к морскому пути.");
                    Choice("Взяться за огни",()=>Complete(story.HarbourAction(id),"Таль дала ключ от склада. От причала иди вправо.","page"));
                }
                else if(!story.Has("beacon"))
                {
                    bool lens=story.Has("lens");
                    Say(lens?"Таль   ·   У западного створа выемка под стекло. Поверни янтарной гранью к воде.":
                        "Таль   ·   Стёкла на складе под рыжим навесом, восточнее причала.");
                    Choice(lens?"К западному створу":"К складу сигнальных стёкол",()=>Approach(lens?"westLight":"float"));
                }
                else if(!story.Has("harbour.paid"))
                {
                    Say("Таль   ·   Ровно в киль! На первой же волне видны оба огня. А вот и серебро. Хочешь — плыви со мной в Лиор.");
                    PriceTag(Choice("Получить плату за огни",()=>Complete(story.HarbourAction(id),"Два огня   ·   +1 с.   ·   +35 опыта   ·   Репутация +1")),Tideway.Fare,HudArt.Ship,true);
                }
                else
                {
                    Say("Таль   ·   В Лиоре на одной улице сушат карты и рыбу. Спроси Ильту, какая там самая старая карта. Только не бери её в руки, пока не поешь.");
                    CurrencyCard("Кошелёк",story.Coins,$"Лиор   ·   {Tideway.Hours} ч в пути. Вернуться можно в любое время.");
                    DeadlineWarning(Tideway.Hours*60);
                    PriceTag(Choice("Отплыть в Лиор   ·   Туда и обратно",()=>Embark(false),story.Coins>=Tideway.Fare),Tideway.Fare,HudArt.Ship);
                    if(story.Coins<Tideway.Fare) Say("Нужна 1 серебряная. Продавцы и почта ждут на рынке Тарвы.");
                }
                break;
            case "float":
                Say("В ящике блестят медовые стёкла. У одного края стёрта краска. Целый месяц оно смотрело на море.");
                Choice("Взять янтарное стекло",()=>Complete(story.HarbourAction(id),"Теперь к западному створу. Иди влево вдоль берега.","equip"));
                break;
            case "westLight":
                Say("Меж двух латунных скоб остался острый осколок. В море белеет парус Таль.");
                Choice("Зажечь западный створ",()=>Complete(story.HarbourAction(id),"В воде дрогнула вторая дорожка света. Вернись к Таль.","resonance"));
                break;
            case "pier":
                WarmArrival(Tideway.LandingX,Tideway.LandingY);
                Say($"Таль   ·   На материк? Твой гамак всё ещё свободен.\nТарва   ·   Южный причал   ·   {Tideway.Hours} ч.   ·   Проезд оплачен.");
                DeadlineWarning(Tideway.Hours*60);
                Choice("Вернуться в Тарву",()=>Embark(true));
                break;
            case "chart":
                if(!story.Has("map.tideVault")) Say("Ильта · Восточнее мерного столба ступени уходят под воду. Сейчас отлив, видно арку храма. За оттисками туда лезть не придётся.");
                if(!story.Has("chart.taken"))
                {
                    Say("Ильта   ·   В архиве велели стереть имя утонувшего звонаря. А соль проступает на камне каждый раз, как звенит у вас под площадью. Поможешь сверить две надписи?");
                    Say("Стёртое имя   ·   Сними оттиски с северного столба и у восточного маяка в любом порядке. Вернись к Ильте в гавань.");
                    Say("Ур. 1   ·   Бумага у Ильты, без боя и срока   ·   2 с. 15 м., 90 опыта, репутация +2 и короткий мост на отмели.");
                    Choice("Взять бумагу для оттисков",()=>Complete(story.Survey(id),"Стёртое имя   ·   Северный столб и маяк на востоке.","page"));
                }
                else if(story.Has("chart.paid"))
                    Say("Ильта   ·   Вернула имя на карту. Видишь помост на юге? Нис спустил мостки прямо до отмелей. Покажи там наши оттиски.");
                else if(story.Readings==2)
                {
                    Say("Ильта   ·   «Савель, первый смотритель нижнего колокола». Он передал вахту за неделю до шторма. Зачем же в Велисе записали его утопленником?");
                    Choice("Передать оттиски Ильте",()=>Complete(story.Survey(id),"Мост к отмелям открыт   ·   +75 м.   ·   +90 опыта   ·   Репутация +2"));
                }
                else
                {
                    Say($"Ильта   ·   Оттиски {story.Readings}/2. Я подожду в гавани.");
                    if(!story.Has("chart.north"))Choice("К северному столбу",()=>Approach("tideMark"));
                    if(!story.Has("chart.east"))Choice("К восточному маяку",()=>Approach("fireglass"));
                }
                break;
            case "tideMark":
            case "fireglass":
                bool north=id=="tideMark";
                Say(north?"Под зелёной чертой прилива видны буквы «Савель». Вместо даты — знак маленького колокола.":
                    "На основании маяка выбито «Первый смотритель нижнего колокола». Камень цел. Имя кто-то соскоблил.");
                if(!story.Has("chart.taken"))Choice("Об этом стоит спросить Ильту",()=>Approach("chart"));
                else if(!story.Has(north?"chart.north":"chart.east"))
                    Choice("Снять оттиск",()=>{
                        bool ok=story.Survey(id);
                        Complete(ok,story.Readings==2?"Оба оттиска готовы. Отнеси их Ильте в гавань.":"Оттиск 1/2   ·   Второе место отмечено в журнале.","page");
                    });
                else Say("Надпись уже перенесена на бумагу.");
                break;
            case "salter":
                if(!story.Has("salt.taken"))
                {
                    Say("Нис   ·   Все уверены, что Савель утонул. А я сам отгрузил ему две бочки за три дня до звона. Попросил самую белую соль, из нижней чаши.");
                    Say("Белая вода   ·   Принеси Нису 2 мерки лунной соли. В сумке "+story.SaltCount+".");
                    if(story.SaltCount<2)Say(story.SaltGoal().Task);
                    Say("Ур. 1   ·   Без боя и срока   ·   45 м., 55 опыта, репутация +1 и две парусные нити.");
                    Choice("Взяться за соль",()=>Complete(story.SaltOrder(),story.SaltGoal().Task,"page"));
                }
                else if(story.Has("salt.paid"))
                    Say("Нис   ·   Бросил щепотку в котёл. Слышишь? У колокола тонкий голос. Тут, за морем, тоже слышно.");
                else
                {
                    Say($"Нис   ·   Две мерки, ни крупинки больше. Соль в сумке   {story.SaltCount}.");
                    Choice("Передать соль Нису",()=>Complete(story.SaltOrder(),"Нис дал две нити   ·   +45 м.   ·   +55 опыта   ·   Репутация +1"),story.SaltCount>=2);
                    SaltDirections();
                }
                break;
            case "drift":
                Say("От воды до крышки осталась ладонь. Солёные брызги сохнут серебром на петлях.");
                Choice("Открыть сундук отлива",()=>Complete(story.OpenDriftChest(),"Лунная соль ×3   ·   Перламутр ×2   ·   +30 опыта","gate"));
                break;
            case "bunk":
                Say("Над койкой свежая надпись. «Кто привёл шхуну в гавань, спит за счёт команды». Ночлег восстанавливает силы и здоровье спутника.");
                DeadlineWarning(story.Day*1440+480-story.Minutes);
                Choice("Спать до 08:00   ·   бесплатно",()=>{story.Rest();gameAudio.PlayCue("heal");FinishAction("Утро в Синей гавани. Кел открыл лавку.");});
                break;
            case "shells":
                if(story.Has("salt.taken") && !story.Has("salt.paid"))SaltDirections();
                if(story.HoursOpen==0)
                {
                    Say("Прилавок закрыт. Кел торгует с 08:00 до 18:00. В Доме моряков на юго-западе можно переночевать бесплатно.");
                    Choice("К Дому моряков",()=>Approach("bunk"));
                }
                else
                {
                    Say("Кел   ·   Отбираю всё, что не боится солёной воды. Открыто с 08:00 до 18:00.");
                    CurrencyCard("Кошелёк",story.Coins);
                    foreach(var offer in Chronicle.IslandStock)
                        PriceTag(Choice($"{offer.Name}   ·   В сумке {story.Get(offer.Name)}\n{offer.Purpose}",()=>{
                            if(story.BuyIslandGood(offer.Name)){ gameAudio.PlayCue("trade");Visit(Tideway.Sights.Single(p=>p.Id==id)); }
                        },story.Coins>=offer.Price),offer.Price,StockIcon(offer.Name));
                }
                break;
        }
        Back();
    }
}
