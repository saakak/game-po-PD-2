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
        Say(story.OrderBlade==null?"Выкуй меч у Торна и отнеси в архив. Лета уже всё оплатила.":"Передай готовый клинок Лете в архиве.");
        Say("Ур. 2   ·   Кузнец   ·   Без срока и штрафов\nОпыт +70   ·   Репутация +2   ·   Ремесло +1");
        if(!story.Has("blade.taken"))
            PriceTag(Choice("Принять заказ «Клинок Леты»",()=>{
                if(!story.TakeOrder())return;
                story.FollowJob("");
                FinishAction("Заготовка в сумке. Отправляйся к Торну.");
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
        Say(story.Has("blade.paid") ? "Торн · Лета уже прислала благодарность за клинок." : story.Has("watch.paid") ? "Торн · Лета узнала зарубки на жетоне. Видел её заказ?" :
            "Торн · Молот лежит, а стук идёт из шахты под площадью.");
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
        var trade=Choice("Продать трофеи и вещи",()=>BrowseGoods(true,thorn:true));
        int bid=story.TrophyPurse();
        if(bid>0)
        {
            PriceTag(trade,bid,HudArt.Coins,true);
            trade.ToolTip="За все трофеи   ·   "+Chronicle.Money(bid);
        }
        else Illustrated(trade,HudArt.Coins);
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
            0=>"Сначала нагрей железо до красна.",
            1=>"Теперь придай форму молотом.",
            _=>"Остуди кромку в масле."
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
                else if(story.JoinSmiths()) Workshop("Урок пройден. Железо ×2, уголь ×2.");
            });
        Back();
    }

    private void OfferStock(bool mira)
    {
        var offer=story.SupplyOffer;
        string label=mira?"Железо и уголь":"Купить железо и уголь";
        string next=offer.Next==offer.Price?"до завтра цена та же":$"следующий набор {Chronicle.Money(offer.Next)}";
        var button=PriceTag(Choice(label+(offer.Bought>0?"   ·   Допоставка":""),()=>{
            if(mira && story.HoursOpen==0 || !story.BuySupplies(offer))return;
            if(mira)FinishAction("Мира выдала железо и уголь.");
            else Workshop("Железо +1, уголь +1.");
        },story.Smith && story.Coins>=offer.Price),offer.Price,HudArt.Forge);
        button.ToolTip=$"У Торна и Миры общий запас, {next}. Утром снова {Chronicle.Money(Chronicle.SupplyPrice)}";
        System.Windows.Controls.ToolTipService.SetShowOnDisabled(button,true);
    }

    private void Workshop(string feedback="",string? finished=null)
    {
        bool home=story.Region=="Дом" && story.HomeForge;
        Sheet(home?"Домашняя кузница":"Кузница Торна");
        if(finished!=null)ShowPiece(finished);
        if(feedback.Length>0)Options.Children.Add(Line(feedback,16,"#FFE6A5",true));
        if(!home && story.OrderBlade!=null)
            Illustrated(Choice("Отнести клинок Лете",()=>Approach("archive")),HudArt.Book);
        CurrencyCard($"Железо ×{story.Get("Железо")}    Уголь ×{story.Get("Уголь")}",story.Coins,
            $"Ковка   ·   {Chronicle.SmithMinutes} мин.    Аренда   ·   "+(home?"бесплатно":Chronicle.Money(story.ForgeFee)));
        DeadlineWarning(Chronicle.SmithMinutes);
        if(!home && story.Get("Заготовка Леты")>0)
        {
            Section("Клинок Леты   ·   заготовка и аренда оплачены");
            var order=Illustrated(Choice("Ритм кузницы   ·   Клинок Леты   ·   +1 уголь",()=>BeginRhythm(false)),ToolArt("leta"));
            order.Background=Ink("#255C45");
            Choice("Выковать клинок Леты   ·   без игры",ForgeWithoutRhythm);
        }
        Section("Личное оружие   ·   1 железо + 1 уголь");
        bool stock=story.HasStock && story.Coins>=story.ForgeFee;
        if(!stock)
        {
            var reason=!story.HasStock?"Нужен комплект сырья":"Не хватает денег на аренду";
            Options.Children.Add(Line(reason+(home?"   ·   Обратись к Торну в Велисе":""),14,"#FFBC8A",true));
        }
        if(!home && !stock)BuyStock();
        void MakeOwn(Metalwork grade)
        {
            if(!story.ForgePersonal(grade)){Workshop("Проверь запас железа, угля и кошелёк.");return;}
            if(grade==Metalwork.Standard)gameAudio.PlayCue("forge-2");
            var weapon=story.Bag[^1];
            string result=grade switch
            {
                Metalwork.Masterful=>"Мастерская работа! +1 к силе, уголь сохранён.",
                Metalwork.Accurate=>"Уголь сохранён.",
                _=>"Надень через I."
            };
            Workshop($"{weapon.Name}   ·   Атака +{weapon.Power}   ·   "+result,"basic");
        }
        Illustrated(Choice($"Ковать вручную   ·   {story.PersonalWeapon}   ·   до +{story.WeaponPower+1}",()=>
            ForgeRound(new SmithJob("basic",story.PersonalWeapon,
                $"1 железо + 1 уголь, аренда {story.ForgeFee} м. Успех сохраняет уголь. 3 ★ дают +1 к силе.",MakeOwn,()=>Workshop())),stock),
            ToolArt("basic"));
        Choice($"Выковать • {story.PersonalWeapon}   +{story.WeaponPower}   ·   без игры",()=>MakeOwn(Metalwork.Standard),stock);
        var item=story.Bag.Find(g=>g.Worn && g.Slot=="Оружие");
        if(item is {Durability:>0,AllowsHeat:true} && item.Power<story.HeatLimit(item))
        {
            Section("Закалка   ·   1 железо + 1 уголь");
            Options.Children.Add(Line("Промах по шкале бесплатный. При неудачной закалке теряешь уголь"+(home?".":" и аренду."),14,"#FFDCAA"));
            string design=item.Blueprint??"basic";
            void Improve(Metalwork grade)
            {
                if(!story.Temper(item,Random.Shared,out var success,grade)){Workshop("Проверь снаряжение и материалы.");return;}
                gameAudio.PlayCue(success?"forge-2":"wood");
                Workshop(success?$"Закалено   ·   {item.Name}   +{item.Power}":"Неудача. Железо и оружие целы.",design);
            }
            int chance=story.HeatChance(Metalwork.Accurate),stars=ForgeBeat.StarsFor(design,true);
            Illustrated(Choice($"Закалить вручную   ·   {chance}%   ·   {stars} ★ дают 100%",()=>
                ForgeRound(new SmithJob(design,"Закалка",
                    $"1 железо + 1 уголь, аренда {story.ForgeFee} м. Успех {chance}%, за {stars} ★ — 100%. При неудаче сгорит уголь, аренда не вернётся.",Improve,()=>Workshop(),Tempering:true)),stock),ToolArt(design));
            Choice($"Улучшить {item.Name}   +{item.Power} → +{Math.Min(story.HeatLimit(item),item.Power+2)}   ·   {story.TemperChance}%   ·   без игры",()=>Improve(Metalwork.Standard),stock);
        }
        if(!home && stock)BuyStock();
        void BuyStock()=>OfferStock(false);
        Illustrated(Choice("Книга кузнеца   ·   Рецепты",DesignIndex),HudArt.Book);
        if(!home)Choice("Домашняя кузница   ·   Печь и наковальня",Fixtures);
        if(!home && story.Rank>=2)Choice("Дом мастеров в Ирдене   ·   Клеймо и подкладки",()=>Approach("masters"));
        Section("Очки ремесла   ·   "+story.CraftPoints);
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
            bool damaged=story.Bag.Any(g=>g.Slot==Chronicle.WeaponSlot && g.Durability==0 && g.Rune==0);
            Say(damaged?"Сначала нужен ремонт у Лиана в Тарве.":"Руны держатся с эпического качества.");
            if(damaged && story.Service==null)Choice("К Лиану на ремонт",()=>Approach("atelier"));
            if(story.Service!=null) Choice("Забрать заказ Лиана в Тарве",()=>Approach("atelier"));
            else if(story.Smith) Choice("В кузницу Торна",()=>Approach("forge"));
            if(story.Has("blade.paid") && !story.Has("mine.taken"))
                Choice("К Лете   ·   Продолжить без руны",()=>Approach("archive"));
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
