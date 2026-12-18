using System.Windows;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private readonly record struct JourneyReadout(string District,int Minute,int Coins,int Energy,
        int Experience,int Points,int Rank,int Reputation,int BearHp,bool Riding,string? RouteTarget);
    private JourneyReadout? lastReadout;
    private string currentGoal="";

    // Camera motion and passing NPCs affect the F prompt every frame. Rebuilding
    // all text, item bonuses and the journal route only needs to happen on a
    // changed readout or upon returning from an interaction.
    private void RefreshWorldReadout()
    {
        var next=new JourneyReadout(District,story.Minutes,story.Coins,story.Energy,story.Experience,
            story.Points,story.Rank,story.Reputation,story.BearHp,story.Mounted,destination?.Id??(route.Count>0?"":null));
        if(next==lastReadout)return;
        UpdateJourneyHud(null);
        currentGoal=ShortDirection();
        lastReadout=next;
    }

    private string ShortDirection()
    {
        if(destination is {} target)return "Идём   ·   "+target.Title;
        if(story.Hall is {} passage)return CanProceed?"Пройди вправо   ·   "+passage.Label(story):"Вернись к левой арке   ·   Нужен отдых";
        var id=GoalPlace();
        if(story.CurrentJob()!=null || story.SeaGoal()!=null)return Goal();
        return id switch
        {
            "training" when story.Name=="Друид"=>"Покорми Мороша у стола справа",
            "street"=>"Выйди из дома   ·   Дверь внизу",
            "mentor" when !story.Has("awake")=>"Эйра ждёт у колодца   ·   Поговори с ней",
            "board" when !story.Has("watch.taken")=>"Возьми «Пропавший дозор» на доске",
            "door"=>"Подними засов на востоке Велиса",
            "cave" when !story.Has("cave")=>"Пещера звона   ·   Найди жетон дозора",
            "guild" when !story.Has("watch.paid")=>"Отнеси жетон Вельту в гильдию",
            "board" when !story.Has("blade.taken")=>"Заказ на доске   ·   «Клинок Леты»",
            "forge" when !story.Smith=>"Попроси Торна научить тебя ковке",
            "forge" when !story.Has("blade.paid")=>"Выкуй клинок Леты у Торна",
            "archive" when story.OrderBlade!=null=>"Отнеси клинок Лете в архив",
            "sleep"=>"Поспи до утра в своей постели",
            _=>Goal()
        };
    }

    private void UpdateJourneyHud(CaveEncounter? battle)
    {
        lastReadout=null;
        bool druid = story.Name == "Друид";
        bool fighting = battle != null;
        JourneyPortrait.Source=EquippedPortrait();
        JourneyName.Text = $"{story.Name}   ·   Ур. {story.Level}   ·   {story.Badge}";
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
        TravellerReadout.Text = $"{(fighting ? "Жизнь" : "Энергия")}   {TravellerMeter.Value:0} / {TravellerMeter.Maximum:0}";
        TrainingButton.Visibility=fighting ? Visibility.Collapsed:Visibility.Visible;
        TrainingButton.Content=story.Points>0 ? $"Развитие  +{story.Points}" : "Развитие  K";
        LocationTitle.Text = battle == null ? District+(story.Mounted?"   ·   Верхом":"") : battle.RoomName+
            (battle.Dungeon is {} site?$"   ·   {battle.State.Floor}/{story.RoomCount(site)}":"")+
            (battle.InMine ? $"   ·   {battle.State.MineDepth}/3":"")+(battle.State.Practice ? "   ·   Тренировка":"");
        string time = battle == null ? $"День {story.Day}   {story.Hour:00}:{story.Minutes%60:00}"
            : battle.Won ? "Зал зачищен" :
            battle.Incoming>0?$"Ход {battle.State.Turn+1}   ·   Враги {battle.Remaining}   ·   Подмога до {battle.ArrivalIn} х." : battle.Group?$"Ход {battle.State.Turn+1}   ·   Враги {battle.Remaining}/{battle.Foes.Count}   ·   Атака {battle.AttackRange} кл." : $"Ход {battle.State.Turn + 1}   ·   Атака до {battle.AttackRange} кл.";
        TimeText.Text = (showing ? "ПОКАЗ   ·   " : "") + time;
        var repair=story.WornForRepair;
        JourneyPack.Content=repair==null?"Инвентарь  I":"Инвентарь !  I";
        JourneyPack.Foreground=Ink(repair==null?"#FFE9B7":repair.Durability==0?"#FF8066":"#FFD280");
        JourneyPack.ToolTip=repair==null?"Карточка героя и снаряжение  ·  I":
            $"{repair.Name}   ·   {repair.Durability}/12\n"+(fighting?"Ремонт после боя":"I  ·  Открыть вещь");
        JourneyPack.BorderBrush=Ink(repair==null?"#46586A":repair.Durability==0?"#FF8066":"#E4AA4F");
        JourneyPurse.Value=story.Coins;
        JourneyPurse.Visibility=fighting?Visibility.Collapsed:Visibility.Visible;
        BattleMastery.Visibility=battle is {Won:false} && story.MasterRank>0?Visibility.Visible:Visibility.Collapsed;
        if (battle != null)
        {
            if(story.MasterRank>0)
            {
                BattleMastery.IsEnabled=battle.TurnsLeft==0;
                BattleMastery.Content=battle.TurnsLeft>0 ? $"E   ·   Ходов до приёма  {battle.TurnsLeft}" :
                    battle.SpecialAim ? "E   ·   Отменить" : "E   ·   "+story.Mastery;
                BattleMastery.ToolTip=story.MasterRule+$" Урон {story.MasterDamage}. Между применениями ходов — {story.MasterWait}.";
            }
            BattleSkill.Tag = story.Name switch { "Мечник" => HudArt.Shield, "Друид" => HudArt.Paw, _ => HudArt.Hook };
            BattleSkill.IsEnabled=!battle.State.HookBraced;
            BattleSkill.ToolTip=story.Name switch {
                "Крюкарь" when battle.State.HookBraced=>"Хранитель упёрся. Крюк вернётся через ход.",
                "Крюкарь" when battle.State.TowerDuel=>$"По прямой на 2–{story.HookReach} клеток. Урон {battle.HookDamage}. Прервёт замах. Повторный рывок через ход.",
                "Мечник" when battle.Group=>$"Щит действует весь ход. Ответный удар по каждому напавшему на тебя — {battle.CounterDamage}.",
                "Мечник" when battle.CounterRead=>$"Щит снизит урон до {battle.GuardLoss}. Айра ждёт контрудар. Шаг или атака вернут его.",
                "Мечник"=>$"Блок на один ход. При попадании получишь {battle.GuardLoss} урона вместо {battle.Enemy.EffectiveDamage:0}. Ответный удар нанесёт {battle.CounterDamage}.",
                "Крюкарь"=>$"Крюк по прямой на 2–{story.HookReach} клеток. Урон {battle.HookDamage}. Притянутый враг пропускает удар.",
                _=>"Отзови Мороша и сделай ещё один ход для нового призыва. Полученные раны останутся."
            };
            RouteButton.Visibility = Visibility.Collapsed;
        }
        else
        {
            string target = GoalPlace();
            bool walking = destination != null || route.Count != 0;
            RouteButton.Visibility = walking || target.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            RouteButton.Content = walking ? "Остановиться" : "К цели";
            RouteButton.ToolTip = walking ? "Отменить подход" : LocalPlaces().FirstOrDefault(p => p.Id == target)?.Title;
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
        string target = GoalPlace();
        if (LocalPlaces().Any(p => p.Id == target)) Approach(target);
    }
}
