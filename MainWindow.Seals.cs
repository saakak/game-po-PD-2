using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void RestoreAtArchive()
    {
        if(story.Ended)
        {
            Say(story.Beating ? "Лета · Вторая книга у меня вся в детских подписях. Каждый хочет первым позвонить." :
                "Лета · Орен научил меня чинить часы без магии. Эта пружина переживёт нас обоих.");
            return;
        }
        if(!story.SeekingSeals)
        {
            Say("Лета · В записке есть ответ на приказ о взрыве. Если Орен до сих пор держит дверь, то чья подпись проступила в книге?");
            Say("В архиве сохранилась форма малого колокола. Твоего осколка хватит, чтобы вернуть ему голос. За трещиной откроется лестница в святилище.");
            Choice("Восстановить малый колокол   ·   осколок из штольни",()=>{
                if(!story.RestoreBell()) return;
                gameAudio.PlayCue("resonance");
                Sheet("Дверь Орена","Лета · Видишь три гнезда? Камень, свет, огонь. Пока они пусты, под площадью слышны только чужие голоса.");
                Say("Найди Этта в Пещере звона. Он хранит печать камня и ключ от нижней клети. Малый колокол отнеси в Ирден, к белой лестнице. Там его услышат в Раю.");
                Say("Каждую печать можно вынести только через открытые врата зала. Путь к святилищу уже открыт через трещину на площади.");
                Choice("Открыть журнал",OpenJournal);
                Back();
            });
            return;
        }
        Say("Лета · У каждой печати своя память. Лишь живой может помнить разом, куда шёл, как его зовут и каково это — дышать.");
        Say(story.SealStatus+".");
    }

    private void Stairway()
    {
        if(story.Rank<2) { Say("К звоннице допускают с ранга D. Подтверди два заказа у Вельта.");return; }
        if(!story.Has("stair.open"))
        {
            Say("На нижней ступени выбито «Тот, кто услышит своё имя, пусть не отвечает». Дальше только облака.");
            Choice("Позвонить в малый колокол",()=>{
                if(!story.OpenSky()) return;
                gameAudio.PlayCue("resonance");
                Sheet("Лестница в Рай","Один удар. Из утренней дымки проступает белая дорога. Теперь ступени останутся на месте.");
                Stairway();Back();
            });
            return;
        }
        Say("Белая лестница   ·   Рай   ·   Рекомендуется ур. 10 и оружие с руной. Дальний бой, лучи по диагонали.");
        Say($"Ступени свободны. Энергия за оба боя при входе в Галерею ветра — {story.JourneyPrice(SealRoom.Choir)}.");
        Choice("Подняться в Рай",()=>Travel(SealMap.Sky,6,15));
    }

    private void LowerLift()
    {
        if(!story.Has("lift.open"))
        {
            Say("Нижняя клеть   ·   Ад. Сорван стопор. Ключ у Этта в Пещере звона.");
            if(story.Has("seal.stone"))
                Choice("Установить ключ Этта и закрепить стопор",()=>{
                    if(!story.MendLift()) return;
                    gameAudio.PlayCue("valve");
                    Sheet("Нижняя клеть","Подъёмник снова ходит. На нижней площадке кто-то недавно заменил канат.");
                    LowerLift();Back();
                });
            return;
        }
        Say($"Нижняя клеть   ·   Ад   ·   Рекомендуется ур. 10 и исправное оружие. Вспышки по площади. В Литейной за два боя — {story.JourneyPrice(SealRoom.Foundry)} энергии.");
        Choice("Спуститься в Ад",()=>Travel(SealMap.Forge,22,14));
    }

    private void UnderSquare()
    {
        Say(story.Ended ? "Камни остыли. Вниз ведут сухие ступени." :
            "Колокол отозвался. Рядом с решёткой открылась узкая лестница под площадь. Войти можно сразу, восстановить круг — после трёх печатей.");
        if(!story.Ended) Say(story.SealStatus+".");
        Choice("Спуститься в святилище под площадью",()=>Travel(Chronicle.Sanctuary,14,15));
    }

    private void SealFight(SealRoom room)
    {
        var zone=SealArena.For(room);
        if(story.HasWon(room))
        {
            Say(room switch{
                SealRoom.Stone=>"В карауле пусто. Ключ нижней клети и печать камня у тебя.",
                SealRoom.Choir=>"Певчая Иль · На витраже луна, звезда, солнце. Путь лежит по белым камням.",
                SealRoom.Foundry=>"Смотритель · Огонь слева и справа связан. Сначала первый клапан, затем третий.",
                SealRoom.Prism=>"В стёклах отражается одно знакомое лицо. Печать света у тебя.",
                _=>"Жерло остыло. Печать огня у тебя."
            });
            return;
        }
        Say(zone.Guardian+"   ·   "+zone.Hint);
        if(room==SealRoom.Choir)Say("Врагов двое. Страж преграждает путь к лучнице. Держись за колоннами.");
        if(room==SealRoom.Foundry)Say("Врагов двое. Бес бьёт по столбцу, смотритель по ряду. Следи за пересечением.");
        int level=room switch {SealRoom.Stone=>8, SealRoom.Ancient=>14,_=>10};
        Say($"Рекомендуется ур. {level} и исправное оружие с руной. Энергия {story.Energy}/{story.MaxEnergy}. Вход — {story.JourneyPrice(room)}. Повторный вход после отступления бесплатный.");
        Say($"У открытых врат   ·   {Chronicle.Money(zone.Coins)}   ·   Опыт +{zone.Xp}.");
        if(!story.MayEnter(room))
        {
            if(story.Tired || story.Energy<story.JourneyPrice(room))
                Say("Нужен сон. Вернись домой или в постоялый двор Тарвы. Пройденные залы сохранятся.");
            else Say("Зал закрыт. "+Goal());
            return;
        }
        BattleChoice("Войти   ·   "+zone.Title,()=>{
            if(story.CrossThreshold(room) is not { } encounter) return;
            fight=encounter;
            gameAudio.SetBiome(fight.Ambience,fight.IsKeeper);
            gameAudio.PlayCue("threshold");
            CloseSheet();DrawFight();
        });
    }

    private void SealLanding(SealRoom room)
    {
        var arena=SealArena.For(room);
        var (label,reply)=room switch
        {
            SealRoom.Stone=>("Печать камня и ключ","Этт бросает к твоим ногам ключ. «Мой приказ носил голос Эйры. Я узнал подделку, только когда она прибежала на шум». Этим ключом можно починить нижнюю клеть в штольне."),
            SealRoom.Choir=>("Белый мост","Иль выпускает тетиву. «Древний поёт голосами пропавших. Мы собираем их имена, пока он не забыл вернуть хоть одно». Впереди замок витража."),
            SealRoom.Prism=>("Печать света","Лиара стирает иней с последнего стекла. На месте имени Орена вырезано «Жду». Она протягивает тебе прозрачную печать."),
            SealRoom.Foundry=>("Переход остыл","Смотритель опускает мост. «От четырёх клапанов одна труба. Погаси огни, и проход к Жерлу остынет»."),
            SealRoom.Ember=>("Печать огня","Из трёх пастей вырывается один человеческий вздох. Воздух идёт из-под Велиса. За дверью ещё дышат."),
            _=>("Наконец тишина","Орен выталкивает последний голос в пустой колокол и задвигает засов. «Там, снаружи, Вельт ещё пьёт чай с солью?» Он впервые за семь лет смеётся. Сердце ждёт твоего решения.")
        };
        gameAudio.PlayCue("resonance");
        Sheet(label,reply);
        CurrencyCard("Получено",arena.Coins,$"Опыт +{arena.Xp}   ·   {story.SealStatus}",true);
        TrophyReceipt(Treasury.KeeperBundle(room));
        if(room==SealRoom.Ancient) Choice("Подойти к Сердцу",()=>Approach("heart"));
        if(story.Has("spent")) Say("Перед следующей вылазкой нужен сон. Выход свободен.");
        Back();
    }

    private void ChamberVisit(string id)
    {
        switch(id)
        {
            case "stair": Stairway();break;
            case "skyBack":
                Say("Белые ступени ведут на площадь Ирдена.");
                Choice("Спуститься в Ирден",()=>Travel("Долина",168,25));break;
            case "fireBack":
                Say("Подъёмник вернёт тебя на Дорогу рун.");
                Choice("Подняться в штольню",()=>Travel("Долина",128,13));break;
            case "belowBack":
                Choice("Подняться на Старую площадь",()=>Travel("Долина",48,25));break;
            case "choir": SealFight(SealRoom.Choir);break;
            case "prism": SealFight(SealRoom.Prism);break;
            case "kiln": SealFight(SealRoom.Foundry);break;
            case "ember": SealFight(SealRoom.Ember);break;
            case "harp":case "winch": SpanPuzzle();break;
            case "glass":case "valves":
                bool sky=id=="glass";
                if(story.Has(sky?"glass.open":"valves.open")) Say(sky?"Витраж сияет. Сад призм открыт.":"Стрелки на нуле. Путь к Жерлу свободен.");
                else PassagePuzzle(story.ResumeTrial(sky));
                break;
            case "watchman":
                if(story.Has("ancient.free")) Say("На медной дужке тёплые отпечатки пальцев. Орен вернулся к свету.");
                else
                {
                    if(story.Flags.Add("watchman.met")) gameAudio.PlayCue("watch-call");
                    Say("Орен · Я семь лет стою за дверью. Ты ведь спросишь, откуда тебе знать, кто я? Лучше скажи, ты сегодня завтракал?");
                    Say("Голос откашливается. «Не отвечай тому, кто повторит за мной. Дождись, пока я постучу. Три удара, пауза, два».");
                }
                break;
            case "circle":
                Say(story.SealStatus+".");
                if(story.Has("circle.ready")) Say("Дверь Сердца открыта к северу отсюда.");
                else if(story.Seals==3)
                    Choice("Вложить три печати и восстановить круг",()=>{
                        if(!story.SetCircle()) return;
                        gameAudio.PlayCue("resonance");
                        FinishAction("Круг зажёгся. В северной стене открылась дверь.");
                    });
                else Choice("К выходу на площадь",()=>Approach("belowBack"));
                break;
            case "heart":
                if(story.Ended) Say("История завершена   ·   "+story.EndingName+". Орен на площади с братом.");
                else if(story.Has("ancient.free")) OfferEnding();
                else SealFight(SealRoom.Ancient);
                break;
        }
    }

    private void OfferEnding()
    {
        Say("Древний заперт. Исчезновения прекратились. Сердце всё ещё тянет искры из города. Смотритель показал, как обратить тягу. Можно и вовсе разомкнуть круг.");
        void Confirm(bool keep)
        {
            Sheet(keep?"Вернуть городу звон?":"Остановить Сердце?",keep ?
                "В Велис вернётся часть магии. Дозор останется у двух колоколов навсегда." :
                "Город будет жить при свете обычных фонарей. Под площадью больше никто не услышит чужих голосов.");
            Say("Решение останется в этой истории. Снаряжение и приёмы сохранятся, можно продолжать путешествие.");
            Choice("Подтвердить решение",()=>{
                if(!story.DecideHeart(keep)) return;
                gameAudio.PlayCue(keep?"resonance":"page");
                Sheet(story.EndingName,keep ?
                    "Звон с башни будит торговую площадь. По камням бегут голубые искры. Нэра первой идёт в ночной дозор." :
                    "Засов закрылся без звука. К утру над трещиной поставили клумбу. Дети уже знают, что там первым зацветёт шафран.");
                Say("Опыт +140   ·   Репутация +5. Орен поднялся наверх. Вельт ждёт тебя в гильдии.");
                Choice("К лестнице на площадь",()=>Approach("belowBack"));
                Back();
            });
            Choice("Обдумать ещё раз",()=>{Sheet("Сердце Разлома");OfferEnding();Back();});
        }
        Choice("Обратить тягу и вернуть городу звон",()=>Confirm(true));
        Choice("Разомкнуть круг и остановить Сердце",()=>Confirm(false));
    }
}
