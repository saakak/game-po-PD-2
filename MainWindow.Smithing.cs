using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private string BladeStatus() => BladeStage(story);
    private static string BladeStage(Chronicle story) => story.Has("blade.paid") ? "Сдан" : story.OrderBlade!=null ?
        "Отнеси клинок Лете в архив" : story.Has("blade.taken") ? "Выкуй клинок у Торна" : "Доступен";
    private void BladeCard()
    {
        if(story.Has("blade.paid")) return;
        Say(story.OrderBlade==null?"Выкуй тонкий меч у Торна. Лета ждёт в архиве. Материалы и аренда оплачены.":"Передай готовый клинок Лете в архиве.");
        Say("Ур. 2   ·   Кузнец   ·   Без срока и штрафов. Опыт +70, репутация +2, ремесло +1.");
        if(!story.Has("blade.taken"))
            PriceTag(Choice("Принять заказ «Клинок Леты»",()=>{
                if(story.TakeOrder()) FinishAction("Заготовка в сумке. Отправляйся к Торну.");
            }),Chronicle.CommissionPay,ToolArt("leta"),true);
    }
    private void Archive()
    {
        if(story.JoinedBellNotes)
        {
            Say("Лета · На ленте и на слепке одна и та же зарубка. Дай-ка сюда запись с маяка. Смотреть надо на промежутки между ударами!");
            Choice("Сверить три записи из подземелий",()=>ReadLeaves("vault.chime"));
        }
        if(story.Has("nera.spoke")) { RestoreAtArchive();return; }
        if(story.Has("blade.paid"))
        {
            Say("Лета · Под сургучом оказалась запись. В день взрыва колокол звонил ещё до того, как треснуло Сердце.");
            MineOrder();
        }
        else if(story.OrderBlade!=null)
        {
            Say("Лета · Вот он, тонкий, как лист бумаги. Теперь я смогу вскрыть печать.");
            Choice("Передать заказной клинок Лете",()=>{
                if(!story.DeliverOrder()) return;
                gameAudio.PlayCue("gold");
                Sheet("Печать вскрыта","Лета · Странно. В журнале сказано, что колокол звонил ещё до взрыва. Эйра помнит всё иначе.");
                CurrencyCard("Клинок Леты",Chronicle.CommissionPay,"Репутация +2   ·   Опыт +70   ·   Ремесло +1",true);
                if(story.Name=="Друид") Say("Лета · Как вырос твой спутник! Теперь у тебя настоящий защитник.");
                if(!showing && !story.Has("map.kilnRoad"))Say("Лета · А это счёт за второй язык колокола. Его отливали в Угольных сводах. Если пойдёшь из Тарвы в Ирден, сверни перед рунным мостом.");
                if(story.MayCertify) Say("Покажи Вельту обе записи в гильдии, чтобы получить ранг D.");
                Choice("Узнать о втором голосе",()=>{Sheet("Архив Леты");MineOrder();Back();Conversation("archive","Лета");});
                Back();Conversation("archive","Лета");
            });
        }
        else Say(story.Has("blade.taken") ? "Лета · Торн держит горн горячим. Отнеси ему мою заготовку." :
            "Лета · В старой книге запечатаны имена пропавших. Сначала узнай, что стало с дозором.");
    }
    private void Smith()
    {
        if(story.Has("parcel.taken") && !story.Has("parcel.signed"))
        {
            Say("Торн · Клейма из Тарвы? Рен ждёт подтверждения.");
            Choice("Отдать посылку и получить расписку",()=>{
                if(story.HandParcel()) FinishAction("Торн · Ставлю оттиск на бумаге. Верни её Рен на почте Тарвы.");
            });
        }
        Say(story.Has("blade.paid") ? "Торн · Лета уже прислала благодарность за клинок." : story.Has("watch.paid") ? "Торн · Эти зарубки на жетоне оставил кто-то из наших. Лета нашла их в книге. Для неё на доске есть заказ." :
            "Торн · Слышишь стук? Я уже отложил молот. Это под площадью, в старой шахте.");
        if(!story.Has("awake"))
        {
            Choice("Где мне научиться драться?",()=>{
                Sheet("У колодца","Спроси Эйру. К её щиту даже мой молот не подберётся.");
                Choice("Покажи дорогу к Эйре",()=>Approach("mentor"));
                Choice("Хочу спросить ещё",()=>Visit(places.Single(p=>p.Id=="forge")));
                Back();Conversation("forge","Торн");
            });
        }
        else if(story.ApprenticeEligible) Choice("Стать учеником кузнеца",()=>SmithLesson(0));
        else if(story.Smith) Choice("Открыть кузницу",()=>Workshop());
        else if(story.Runist || story.FieldArtisan) Choice("Вернуться к кузнечному делу",()=>ConfirmProfession(Chronicle.SmithName));
        if(story.Bag.Any(story.AcceptHeat))
            PriceTag(Choice("Заказать закалку",()=>{
                Sheet("Закалка у Торна","Выбери оружие. Мои материалы. Без риска. Полчаса работы.");
                DeadlineWarning(30);
                foreach(var item in story.Bag.Where(story.AcceptHeat).OrderByDescending(g=>g.Worn))
                {
                    int before=item.Power;
                    PriceTag(Choice($"{item.Name}   ·   +{before} → +{before+1}"+(item.Worn?"   ·   Надето":""),()=>{
                        if(!story.OrderHeat(item,before))return;
                        gameAudio.PlayCue("forge-2");
                        FinishAction($"{item.Name}   ·   Урон +{item.Power}");
                    },story.Coins>=story.SmithFee),story.SmithFee,ToolArt(item.Blueprint??"basic"));
                }
                Back();
            }),story.SmithFee,HudArt.Forge);
        if(!story.Has("watch.taken") && story.Has("awake"))Choice("Сначала возьму заказ",()=>Approach("board"));
        Choice("Что за стук под площадью?",()=>{
            Sheet("Эхо кузницы","Когда стучу я, снизу отвечают трижды. Вчера я молчал. Они всё равно стучали.");
            Say("Лета сверяет ритм с записями дозора. Найдёшь её в архиве.");
            Choice("Схожу к Лете",()=>Approach("archive"));
            Choice("Вернёмся к молоту",()=>Visit(places.Single(p=>p.Id=="forge")));
            Back();Conversation("forge","Торн");
        });
        if(story.Has("awake"))Choice("Книга мастеров   ·   Другие ремёсла",TradeBook);
    }
    private void SmithLesson(int step)
    {
        string[] actions=["Разогреть железо","Придать форму молотом","Закалить в масле"];
        Sheet("Урок Торна  ·  "+(step+1)+" из 3",step switch
        {
            0=>"Торн · Холодная полоса треснет под молотом. Доведи её до вишнёвого цвета.",
            1=>"Заготовка светится. Вытяни из неё ровную полосу, пока металл податлив.",
            _=>"Торн · Кромка готова. Теперь пора охладить металл."
        });
        var station=PixelScene(Anvil("basic",step,2,step==1?1:0),648,192);
        PlayMini(.58,12,t=>station.Source=Anvil("basic",step,(int)(t*10)%6,
            step==1?t<.24?0:t<.56?1:t<.81?2:0:0));
        foreach(string action in actions)
            Choice(action,()=>{
                if(action!=actions[step])
                {
                    SmithLesson(step);
                    Say("Торн перехватил твою руку. Попробуй ещё раз. Материалы целы.");
                }
                else if(step<2){gameAudio.PlayCue(step==0?"forge-1":"forge-2");SmithLesson(step+1);}
                else if(story.JoinSmiths()) Workshop("Ты теперь кузнец. Торн выдал три комплекта железа и угля.");
            });
        Back();
    }

    private string Stock() => $"Железо ×{story.Get("Железо")}    Уголь ×{story.Get("Уголь")}    Кошелёк • {Chronicle.Money(story.Coins)}";
    private void Workshop(string feedback="",string? finished=null)
    {
        bool home=story.Region=="Дом" && story.HomeForge;
        Sheet(home?"Домашняя кузница":"Кузница Торна",Stock());
        if(finished!=null)ShowPiece(finished);
        if(feedback.Length>0)Say(feedback);
        if(!home && story.Get("Заготовка Леты")>0)
        {
            Illustrated(Choice("Ритм кузницы   ·   Клинок Леты и +1 уголь   ·   1 заготовка",()=>BeginRhythm(false)),ToolArt("leta"));
            Choice("Выковать клинок Леты   ·   1 заготовка   ·   100%   ·   оплачено",ForgeWithoutRhythm);
        }
        Choice("Книга кузнеца   ·   Броня, талисманы и сплавы",DesignIndex);
        if(!home)Choice("Домашняя кузница   ·   Печь и наковальня",Fixtures);
        Say(home?"Домашняя ковка   ·   1 железо и 1 уголь. Без платы за аренду.":
            $"Обычная ковка • 1 железо, 1 уголь, аренда {story.ForgeFee} медных. При репутации 3 и выше аренда вдвое дешевле.");
        bool stock=story.HasStock && story.Coins>=story.ForgeFee;
        void MakeOwn(bool rhythmBonus)
        {
            if(!story.ForgePersonal()){Workshop("Проверь запас железа, угля и кошелёк.");return;}
            if(rhythmBonus)story.Add("Уголь");
            else gameAudio.PlayCue("forge-2");
            Workshop(story.PersonalWeapon+" в сумке. Надень через I."+(rhythmBonus?" Сэкономлена мера угля.":""),"basic");
        }
        Illustrated(Choice($"Ковать вручную   ·   {story.PersonalWeapon}   ·   Ритм экономит уголь",()=>
            ForgeRound(new SmithJob("basic",story.PersonalWeapon,
                $"Железо ×1, уголь ×1, плата {story.ForgeFee} м. Точность сбережёт уголь.",MakeOwn,()=>Workshop())),stock),
            ToolArt("basic"));
        Choice($"Выковать • {story.PersonalWeapon}   +{story.WeaponPower} к атаке   ·   100%",()=>MakeOwn(false),stock);
        var item=story.Bag.Find(g=>g.Worn && g.Slot=="Оружие");
        if(item is {Durability:>0,AllowsHeat:true} && item.Power<story.HeatLimit(item))
        {
            Say(home?"Улучшение   ·   Те же материалы. При неудаче сгорит только уголь.":
                "Улучшение • те же материалы и аренда. При неудаче сгорят только уголь и плата за аренду. Оружие сохранится.");
            string design=item.Blueprint??"basic";
            void Improve(bool rhythmBonus)
            {
                if(!story.Temper(item,Random.Shared,out var success)){ Workshop("Проверь снаряжение и материалы.");return; }
                if(rhythmBonus)story.Add("Уголь");
                gameAudio.PlayCue(success?"forge-2":"wood");
                Workshop((success?$"Новая сила оружия +{item.Power}.":"Неудача. Железо и оружие целы.")+
                    (rhythmBonus?" Уголь сохранён.":""),design);
            }
            Choice($"Улучшить {item.Name}   +{item.Power} → +{Math.Min(story.HeatLimit(item),item.Power+2)}   ·   {story.TemperChance}%",()=>Improve(false),stock);
            Choice($"Закалить вручную   ·   шанс {story.TemperChance}%   ·   сберечь уголь",()=>
                ForgeRound(new SmithJob(design,"Закалка",
                    $"Железо ×1, уголь ×1, плата {story.ForgeFee} м. Шанс улучшения {story.TemperChance}%. Ритм сбережёт уголь даже при неудаче.",Improve,()=>Workshop())),stock);
        }
        if(!home)PriceTag(Choice("Купить железо и уголь",()=>{
            if(story.Supplies()) Workshop("Приобретено по одной мере железа и угля.");
        },story.Coins>=Chronicle.SupplyPrice),Chronicle.SupplyPrice,HudArt.Forge);
        if(!home && story.Rank>=2)Choice("Дом мастеров в Ирдене   ·   Клеймо и подкладки",()=>Approach("masters"));
        Say("Очки ремесла • "+story.CraftPoints);
        foreach(var skill in new[]{"Техника","Точность"})
        {
            string bonus=skill=="Техника" ? "+10 п. п. к шансу улучшения" : "минимум +5 / +6 к атаке при ковке";
            Choice($"{skill}   {story.Get(skill)}/2   ·   {bonus}",()=>{
                if(story.Practice(skill)) Workshop("Изучено • "+skill);
            },story.CraftPoints>0 && story.Get(skill)<2);
        }
        Back();
    }

    private void PolishOptions(Action back,bool armour=false)
    {
        if(story.Rank<2)return;
        foreach(var piece in story.Bag.Where(g=>g.Quality==GearQuality.Rare && g.Durability>0 &&
            (armour?g.Slot is Chronicle.CoatSlot or Chronicle.CharmSlot:g.Slot==Chronicle.WeaponSlot)))
        {
            bool free=story.GuildPolish;
            string price=free?"Дар гильдии":"Кварц ×1";
            string caption=$"До эпического   ·   {piece.Name}   ·   {price}";
            var action=Choice(caption,()=>{
                if(story.GuildPolish!=free || !story.Polish(piece))return;
                gameAudio.PlayCue("resonance");
                back();
            },story.CanPolish(piece));
            if(free)Illustrated(action,GearIcon(piece.Slot));
            else PriceTag(action,Chronicle.PolishPrice,GearIcon(piece.Slot));
        }
    }

    private void Inlay()
    {
        if(story.Rank<2) { Say("В башню рунников пускают с ранга D.");return; }
        PolishOptions(()=>Visit(places.Single(p=>p.Id=="tutor")));
        if(story.Runist) Choice("Открыть рунную мастерскую",()=>RuneWorkshop());
        else if(story.TradeAccess)
        {
            if(!story.Has("rune.lesson"))
                Choice("Урок Сены   ·   Путь искры",()=>RunicLesson(new RuneBoard()));
            else Choice("Стать магом-рунником",()=>ConfirmProfession(Chronicle.Runecrafter));
        }
        if(story.Has("inlay"))
        {
            Say("Сена · Видишь голубую искру на клейме? Руна держится. В бою она прибавляет единицу к урону.");
            return;
        }
        Say("Сена · Первая работа за счёт гильдии. Выбери одно личное оружие. Руна прибавит 1 к урону, перенести её потом нельзя.");
        var gear=story.Bag.Where(item=>item.Slot=="Оружие" && item.AllowsRune && item.Rune==0 && item.Durability>0).ToArray();
        if(gear.Length==0)
        {
            Say("Редкому оружию сперва подними качество. Руны держатся с эпического.");
            if(story.Service!=null) Choice("Забрать заказ Лиана в Тарве",()=>Approach("atelier"));
            else if(story.Smith) Choice("В кузницу Торна",()=>Approach("forge"));
        }
        foreach(var item in gear)
            Choice($"Нанести руну   ·   {item.Name}  +{item.Bonus} → +{item.Bonus+1}"+(item.Worn ? "   ·   Надето":""),()=>{
                if(!story.Engrave(item)) return;
                gameAudio.PlayCue("heal");
                Sheet("Руна начертана","Сена · Прислушайся. В этом звоне нет ни капли страха.");
                Say($"{item.Name}   •   Урон +{item.Bonus}   •   Гравировка гильдии использована.");
                Back();
            });
    }

}
