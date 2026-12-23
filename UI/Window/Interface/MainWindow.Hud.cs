using System.Windows;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private readonly record struct JourneyReadout(string District,int Minute,int Coins,int Energy,
        int Experience,int Points,int Rank,int Reputation,int BearHp,int Wounds,bool DressingSpent,bool Riding,string? RouteTarget);
    private JourneyReadout? lastReadout;
    private string currentGoal="";

    // Camera motion and passing NPCs affect the F prompt every frame. Rebuilding
    // all text, item bonuses and the journal route only needs to happen on a
    // changed readout or upon returning from an interaction.
    private void RefreshWorldReadout()
    {
        var next=new JourneyReadout(District,story.Minutes,story.Coins,story.Energy,story.Experience,
            story.Points,story.Rank,story.Reputation,story.BearHp,story.Wounds,story.DressingSpent,story.Mounted,destination?.Id??ActivePin?.Id??(route.Count>0?"":null));
        if(next==lastReadout)return;
        UpdateJourneyHud(null);
        currentGoal=ShortDirection();
        var detail=story.Road is {} leg ? leg.Title+"   ·   "+leg.West+" ↔ "+leg.East+"   ·   M  Карта" : Goal();
        GoalFrame.ToolTip=string.IsNullOrEmpty(detail) || detail==currentGoal?null:detail;
        lastReadout=next;
    }

    private string ShortDirection()
    {
        if(story.Road is {} road)
        {
            var next=destination??ActivePin??suggestedStop;
            if(next==null)return $"←  {road.West}    ·    M  Карта    ·    {road.East}  →";
            bool east=story.GroundX(next.X)>=story.GroundX(story.X);
            int section=road.Part(story.X)+1;
            if(next.OnRoad)return "Остановка   ·   "+next.Title;
            string name=next.Id switch
            {
                "courier" when story.Has("parcel.signed") && !story.Has("parcel.paid")=>"Расписка   ·   Рен в Тарве",
                "courier"=>"Почта Рен   ·   Тарва",
                "forge" when story.Has("parcel.taken") && !story.Has("parcel.signed")=>"Посылка   ·   Торн в Велисе",
                "tutor"=>"Сена   ·   Ирден",
                _=>MarkerName(next)
            };
            return $"{section}/{RoadChart.Parts}   ·   {(east?name+"  →":"←  "+name)}";
        }
        if((destination??ActivePin) is {} target)return "Идём   ·   "+MarkerName(target);
        if(suggestedStop is {} via && via.Id!=GoalPlace())
            return via.Id=="street"?"Выйди из дома":via.Id=="door"?"Открой восточную заставу":"Вход в Ирден   ·   Нужен ранг D";
        if(story.Hall is {} passage)return CanProceed?"Пройди вправо   ·   "+passage.Label(story):"Вернись к левой арке   ·   Нужен отдых";
        var id=GoalPlace();
        if(story.CurrentJob() is {} order)return OrderDirection(id,order.Task);
        if(story.SeaGoal() is {} sea)return id switch
        {
            "float"=>"Забери стекло на складе у причала",
            "westLight"=>"Вставь стекло в западный створ",
            "harbour"=>"За наградой к Таль на причал",
            "chart" when story.Has("chart.east")=>"Верни оттиски Ильте",
            "chart"=>"Найди Ильту у синей крыши",
            "tideMark"=>"Сними оттиск у северного моста",
            "fireglass"=>"Прочти надпись у восточного маяка",
            "drift"=>"Проверь сундук у солеварни",
            "bunk"=>"Переночуй бесплатно   ·   Кел откроется в 08:00",
            "shells"=>$"Купи соль у Кела   ·   {story.SaltShortfallCost} м.",
            "salter" when story.Has("salt.taken")=>"Отдай Нису две мерки соли",
            "salter"=>"Зайди к Нису на солеварню",
            "pier" when story.Has("salt.taken") && !story.Has("salt.paid")=>
                $"На соль не хватает {story.SaltShortfallCost-story.Coins} м.   ·   В Тарву",
            "pier"=>"Возвращайся в Тарву   ·   Проезд оплачен",
            _=>sea.Task
        };
        if(id=="forge" && story.Has("parcel.taken") && !story.Has("parcel.signed"))return "Доставь посылку Торну в Велис";
        return id switch
        {
            "training" when story.Name=="Друид"=>"Покорми Мороша у миски",
            "home" when story.Name=="Друид" && !story.Has("cub.fed")=>"Вернись домой и покорми Мороша",
            "home"=>"Вернись домой отдохнуть",
            "street"=>"Выйди на улицу",
            "mentor" when !story.Has("awake")=>story.Name switch
            {
                "Друид"=>"У Эйры научись звать Мороша",
                "Крюкарь"=>"Испытай крюк с Эйрой у колодца",
                _=>"Освой блок с Эйрой у колодца"
            },
            "board" when !story.Has("watch.taken")=>"Возьми «Пропавший дозор» на доске",
            "door"=>"Открой восточную заставу",
            "cave" when !story.Has("cave")=>"Победи Восставшего в Пещере звона",
            "cave" when story.Has("watch.taken") && !story.Has("watch.paid")=>"Забери жетон у входа в пещеру",
            "guild" when !story.Has("watch.paid")=>"Отнеси жетон Вельту в гильдию",
            "board" when !story.Has("blade.taken")=>"Возьми «Клинок Леты» на доске",
            "forge" when !story.Smith=>"Попроси Торна научить тебя ковке",
            "forge" when story.Has("blade.paid")=>"Выкуй своё оружие для гравировки у Сены",
            "forge" when !story.Has("blade.paid")=>"Выкуй клинок Леты у Торна",
            "archive" when story.OrderBlade!=null=>"Отнеси клинок Лете в архив",
            "guild" when story.MayCertify=>"Подтверди ранг у Вельта",
            "courier" when story.Has("parcel.signed")=>"Верни расписку Рен в Тарву",
            "courier"=>"Забери посылку на почте Тарвы",
            "atelier" when story.Service!=null=>"Забери заказ у Лиана   ·   Ящик открыт и ночью",
            "tutor"=>"Покажи Сене оружие   ·   Первая руна бесплатно",
            "archive" when story.Has("bell.fragment") && story.Investigating=>"Верни осколок Лете в архив",
            "archive" when !story.Has("mine.taken")=>"Узнай у Леты о шахте",
            "archive" when story.Has("nera.spoke") && !story.Has("bell.restored")=>"Восстанови колокол у Леты в архиве",
            "cave" when story.Has("bell.restored")=>"Печать камня   ·   Вторая дверь в пещере",
            "stair" when !story.Has("stair.open")=>"Позвони в колокол у лестницы Ирдена",
            "stair"=>"Взойди по лестнице в Рай",
            "mine" when story.Has("bell.restored")=>story.Has("lift.open")?"Спустись в Ад на подъёмнике":"Почини подъёмник ключом Этта",
            "rift" when story.Seals==3=>"Спустись в святилище под площадью",
            "heart" when story.Has("ancient.free")=>"Реши судьбу Сердца у северной двери",
            "mine" when story.Investigating=>$"Найди осколок в штольне   ·   Зал {story.MineProgress+1} из 3",
            "inn"=>"Отдохни на постоялом дворе",
            "sleep"=>"Поспи до утра в своей постели",
            _=>Goal()
        };
    }

    private string OrderDirection(string id,string detail)
    {
        if(story.FollowingLetter)return id switch
        {
            "street"=>"Выйди на улицу",
            "pier"=>"На шхуне в Тарву   ·   Проезд оплачен",
            "harbour"=>story.Coins<Tideway.Fare?"Заработай на билет в Лиор   ·   1 с.":"Из Тарвы в Лиор   ·   1 с.",
            "mailNorth"=>"Проверь почтовые рожки у северного лаза",
            "chart"=>"Покажи конверт Ильте на пристани",
            "mailSouth"=>"Найди Тессу у южного хода почты",
            _=>detail
        };
        var job=Notice.ByKey(story.Tracking);
        string text=id switch
        {
            "street"=>"Выйди на улицу",
            "door"=>"Подними засов у заставы",
            "pier"=>"На шхуне в Тарву   ·   Проезд оплачен",
            "sleep"=>"Отдохни до утра",
            "garden"=>"Проверь грядку в доме",
            "home" when job.Key=="hunt"=>"Переночуй дома до следующей охоты",
            "home"=>"Вернись домой до следующего сбора",
            "warnEast"=>"Подними восточный флажок на площади",
            "warnWest"=>"Позвони в колокол у мастерских",
            "mentor"=>"Отдай лекарство Эйре у колодца",
            "tracks"=>"Осмотри сломанный указатель у рынка",
            "tessa"=>"Найди Тессу у северного моста",
            "markWest"=>"Прочти западную метку перед мостом",
            "markEast"=>"Прочти восточную метку за мостом",
            "lookout"=>"Одолей стрелка на Дозорной гряде",
            "hunting"=>"Победи гончую на южной тропе",
            "grocer" when job.Key=="passage"=>"Купи янтарь у Миры   ·   08:00–18:00",
            "grocer"=>"Докупи один звездолист у Миры",
            "irdenBoard" when !story.Ready(job)=>"Восстанови третью грань у доски",
            _ when story.Ready(job)=>"За наградой   ·   "+job.TownBoard,
            _ when job.Key=="greens"=>$"Собери свежий звездолист   ·   {story.InkLeaves}/2",
            _ when job.Key=="kindness"=>$"Собери ягоды   ·   {story.Get("Ягоды")}/2",
            _=>detail
        };
        return story.Job(job.Key) is {Deadline:>0} contract
            ? $"{text}   ·   {Math.Max(0,contract.Deadline-story.Minutes)} мин.":text;
    }

    private void UpdateVitalsText(bool fighting)
    {
        TravellerReadout.Text = $"{TravellerMeter.Value:0} / {TravellerMeter.Maximum:0}";
        TravellerReadout.ToolTip=(fighting?"Здоровье":"Энергия")+"   "+TravellerReadout.Text;
        MeterIcon.ToolTip=TravellerReadout.ToolTip;
        System.Windows.Automation.AutomationProperties.SetName(TravellerMeter,(string)TravellerReadout.ToolTip);
    }

    private void UpdateJourneyHud(CaveEncounter? battle)
    {
        lastReadout=null;
        bool druid = story.Name == "Друид";
        bool fighting = battle != null;
        if(fighting)GoalFrame.ToolTip=null;
        JourneyPortrait.Source=EquippedPortrait();
        JourneyName.Text = $"{story.Name}   ·   Ур. {story.Level}";
        JourneyName.ToolTip = $"Уровень {story.Level} из {story.Cap}   ·   Ранг гильдии {story.Badge}   ·   Репутация {story.Reputation}";
        JourneyExperience.Visibility=fighting?Visibility.Collapsed:Visibility.Visible;
        JourneyExperience.Value=story.Level>=story.Cap ? 80:story.Experience%80;
        JourneyExperience.ToolTip=story.Level>=story.Cap ? "Максимальный уровень" :
            $"Опыт   {story.Experience%80} / 80    ·    Ещё {80-story.Experience%80} до следующего уровня";
        TacticalCards.Visibility=fighting ? Visibility.Visible:Visibility.Collapsed;
        CompanionChip.Visibility = druid ? Visibility.Visible : Visibility.Collapsed;
        if (druid)
        {
            CompanionChip.ToolTip = $"Морош, {story.BearTitle}   ·   Стадия {story.BearStage+1} из 4";
            CompanionMeter.Maximum = story.BearMax;
            CompanionMeter.Value = story.BearHp;
            CompanionReadout.Text = story.BearHp <= 0 ? "Ранен" :
                battle is { Deployed: false, Won: false } ? "Отозван" : $"{story.BearHp} / {story.BearMax}";
        }
        MeterIcon.Source = fighting ? HudArt.Heart : HudArt.Energy;
        TravellerMeter.Foreground = Ink(fighting ? "#BC4046" : "#12786B");
        TravellerMeter.Maximum = battle?.State.MaxHealth ?? story.MaxEnergy;
        TravellerMeter.Value = battle?.State.Hp ?? story.Energy;
        UpdateVitalsText(fighting);
        ShowDressing(battle);
        TrainingButton.Visibility=fighting ? Visibility.Collapsed:Visibility.Visible;
        TrainingButton.Content=story.Points>0 ? $"Развитие  +{story.Points}  ·  K" : "Развитие  ·  K";
        TrainingButton.ToolTip=TrainingButton.Content;
        SkillBadge.Visibility=!fighting && story.Points>0?Visibility.Visible:Visibility.Collapsed;
        JourneyPointsText.Text="+"+story.Points;
        LocationTitle.Text = battle == null ? District+(story.Mounted?"   ·   Верхом":"") : battle.RoomName+
            (battle.Dungeon is {} site?$"   ·   {battle.State.Floor}/{story.RoomCount(site)}":"")+
            (battle.InMine ? $"   ·   {battle.State.MineDepth}/3":"")+(battle.State.Practice ? "   ·   Тренировка":"");
        string time = battle == null ? $"День {story.Day}   {story.Hour:00}:{story.Minutes%60:00}"
            : battle.Won ? "Зал зачищен" :
            battle.Incoming>0?$"Ход {battle.State.Turn+1}   ·   Враги {battle.Remaining}   ·   Подмога до {battle.ArrivalIn} х." : battle.Group?$"Ход {battle.State.Turn+1}   ·   Враги {battle.Remaining}/{battle.Foes.Count}   ·   Атака {battle.AttackRange} кл." : $"Ход {battle.State.Turn + 1}   ·   Атака до {battle.AttackRange} кл.";
        JourneyClock.Source=battle==null && LightPhase==SkyTone.Night ?
            Art("clock/night",15,15,a=>a.NightClock()):HudArt.Clock;
        TimeText.Text = (showing ? "ПОКАЗ   ·   " : "") + time;
        var repair=story.WornForRepair;
        JourneyPack.Content=repair==null?"Инвентарь  I":"Инвентарь !  I";
        RepairBadge.Visibility=repair==null?Visibility.Collapsed:Visibility.Visible;
        JourneyPack.ToolTip=repair==null?"Инвентарь и герой  ·  I":
            $"{repair.Name}   ·   {repair.Durability}/12\n"+(fighting?"Ремонт после боя":"I  ·  Открыть вещь");
        JourneyPurse.Value=story.Coins;
        JourneyPurse.Visibility=fighting?Visibility.Collapsed:Visibility.Visible;
        BattleMastery.Visibility=battle is {Won:false} && story.MasterRank>0?Visibility.Visible:Visibility.Collapsed;
        if (battle != null)
        {
            if(story.MasterRank>0)
            {
                bool absent=battle.Bear!=null && !battle.Deployed;
                BattleMastery.IsEnabled=battle.TurnsLeft==0 && !absent;
                if(battle.BearDown)BattleMastery.Visibility=Visibility.Collapsed;
                BattleMastery.Content=absent?"E  ·  Нужен Морош":battle.TurnsLeft>0 ? $"E  ·  {battle.TurnsLeft} {(battle.TurnsLeft==1?"ход":battle.TurnsLeft<5?"хода":"ходов")}" :
                    battle.SpecialAim ? "E   ·   Отменить" : "E   ·   "+story.Mastery;
                BattleMastery.ToolTip=story.MasterRule+$" Урон {story.MasterDamage}. Между применениями ходов — {story.MasterWait}.";
            }
            BattleSkill.Tag = story.Name switch { "Мечник" => HudArt.Shield, "Друид" => HudArt.Paw, _ => HudArt.Hook };
            BattleSkill.IsEnabled=!battle.State.HookBraced && !battle.BearDown && !battle.WaitingForBear;
            BattleSkill.ToolTip=story.Name switch {
                "Друид" when battle.BearDown=>"Нужен отдых. Продолжай бой или вернись к ночлегу.",
                "Друид" when battle.WaitingForBear=>"Сделай ход, затем позови Мороша на Q.",
                "Крюкарь" when battle.State.HookBraced=>"Хранитель упёрся. Крюк вернётся через ход.",
                "Крюкарь" when battle.State.TowerDuel=>$"По прямой на 2–{story.HookReach} клеток. Урон {battle.HookDamage}. Прервёт замах. Повторный рывок через ход.",
                "Мечник" when battle.State.GuardSpent=>"Повторный блок пропускает две трети урона. Сделай шаг или атакуй, чтобы восстановить щит.",
            "Мечник" when battle.Group=>"Защита на весь ход. Ответ мечом только по соседним врагам. После блока смени действие.",
                "Мечник" when battle.State.OpenAfterGuard=>$"Повторный блок защитит без контрудара. Нажми на Восставшего, пока он открыт. Урон {battle.AttackDamage}.",
                "Мечник" when battle.CounterRead=>$"Щит снизит урон до {battle.GuardLoss}. Айра ждёт контрудар. Шаг или атака вернут его.",
                "Мечник" when battle.CounterDamage==0=>$"Щит снизит урон до {battle.GuardLoss}. Для ответа подойди вплотную.",
            "Мечник"=>$"Блок на один ход. При попадании получишь {battle.GuardLoss} урона вместо {battle.IncomingDamage(battle.Enemy,battle.Player)}. Ответный удар нанесёт {battle.CounterDamage}.",
                "Крюкарь"=>$"Крюк по прямой на 2–{story.HookReach} клеток. Урон {battle.HookDamage}. Притянутый враг пропускает удар.",
                _=>"Отзови Мороша и сделай ещё один ход для нового призыва. Полученные раны останутся."
            };
            HideDirections();
            GoalGlyph.Source=battle.Won?HudArt.Chest:HudArt.Sword;
            StatusLine.FontSize=15;
            RouteButton.Visibility = Visibility.Collapsed;
        }
        else
        {
            suggestedStop=CurrentStop();
            bool walking=destination!=null || route.Count!=0;
            StatusLine.FontSize=16;
            GoalGlyph.Source=suggestedStop is {} target?PlaceBadge(target.Id):HudArt.Map;
            RouteButton.Visibility=walking || suggestedStop!=null ? Visibility.Visible:Visibility.Collapsed;
            RouteButton.Content=walking?"Остановиться":WalkLabel(suggestedStop);
            RouteButton.ToolTip=walking?"Отменить подход":suggestedStop?.Title;
        }
    }

    private void RouteButton_Click(object sender, RoutedEventArgs e)
    {
        if (fight != null || Shade.IsVisible) return;
        if (destination != null || route.Count != 0)
        {
            route.Clear();
            destination = null;
            return;
        }
        if(CurrentStop() is not {} target)return;
        if(Nearby()==target)Visit(target);
        else Approach(target.Id);
    }
}
