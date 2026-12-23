using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private HeroBase? packOwner;
    private Item[] heroItems = [], bearItems = [];
    private List<string>? lastLog;
    private int logCount;
    private string? lastLogLine;

    private void UpdatePack(HeroBase hero)
    {
        var combat = runManager.Combat;
        DetailsFooter.Text = combat.Grid.Room.IsCleared
            ? "Зал зачищен   ·   Выход открыт"
            : "Бой продолжается   ·   Esc — пауза";
        HeroStatsText.Text = $"Урон {hero.EffectiveDamage:0.#}    ·    Дальность {hero.EffectiveAttackRange} кл.\n" +
            $"Броня {hero.EffectiveDamageReduction:P0}    ·    Скорость {combat.GetRealtimeMovementSpeed(hero):0.0} кл/с";
        HeroExtraStatusText.Text = hero switch
        {
            SwordsmanHero s => $"Щит ×{s.ShieldBlockCharges}    ·    Ударов {s.AttacksPerTurn}    ·    Дракон {s.DragonFormTurns} с",
            AbyssOracleHero o => $"{o.GetSpheresCode()}   ·   {SkillCatalog.GetOracleSpellTitle(o.GetCurrentSpell())}\n" +
                $"Доспех ×{o.MoltenArmorCharges}   ·   Ледяное касание {o.FrostTouchTurns} с",
            DruidHero d => combat.SelectedUnit == d.Bear ? "Выбран медведь   ·   Tab — к Друиду" :
                d.Bear.IsAlive ? "Выбран Друид   ·   Tab — к медведю" : "Выбран Друид",
            _ => ""
        };

        var bear = (hero as DruidHero)?.Bear;
        BearInventoryHeader.Visibility = BearPanel.Visibility = bear != null ? Visibility.Visible : Visibility.Collapsed;
        if (bear != null)
        {
            BearHpText.Text = bear.IsAlive ? $"Жизнь  {bear.CurrentHp:0.#} / {bear.EffectiveMaxHp:0.#}" :
                bear.RemainingLives == 0 ? "Жизни исчерпаны" :
                hero.GetSkillLevel("E") == 0 ? "Нужно изучить воскрешение" : "Повержен   ·   E — воскресить";
            BearHpBar.Maximum = Math.Max(1,bear.EffectiveMaxHp);
            BearHpBar.Value = Math.Clamp(bear.CurrentHp,0,BearHpBar.Maximum);
            BearStatsText.Text = $"Жизней {bear.RemainingLives}/3    ·    Скорость {combat.GetRealtimeMovementSpeed(bear):0.0} кл/с\n" +
                $"{(bear.IsAssaultMode ? "Атака" : "Охрана")}  ·  Урон {bear.EffectiveDamage:0.#}  ·  До стана {5 - bear.HitCounter % 5}";
            SwitchUnitButton.IsEnabled = bear.IsAlive;
            SwitchUnitButton.Content = combat.SelectedUnit == bear ? "К герою · Tab" : "К зверю · Tab";
        }

        // Не сбрасывать захват мыши, фокус и подсказки при каждом обновлении HP.
        if (packOwner != hero || !heroItems.SequenceEqual(hero.Inventory) ||
            bear != null && !bearItems.SequenceEqual(bear.Inventory))
        {
            packOwner = hero;
            heroItems = [..hero.Inventory];
            bearItems = bear == null ? [] : [..bear.Inventory];
            ShowPack(HeroInventoryPanel,HeroInventoryHeader,hero,bear);
            if (bear == null) BearInventoryPanel.Children.Clear();
            else ShowPack(BearInventoryPanel,BearInventoryHeader,bear,hero);
        }
        RefreshCombatLogList(combat.CombatLog);
    }

    private void RefreshCombatLogList(List<string> source)
    {
        const int limit = 72;
        if (lastLog == source && logCount == source.Count &&
            (source.Count == 0 || lastLogLine == source[^1])) return;
        var list = CombatLogList.Items;
        var view = CombatLogList.Template?.FindName("PART_ScrollViewer",CombatLogList) as ScrollViewer;
        bool append = source == lastLog && source.Count >= logCount &&
            (logCount == 0 || source[logCount-1] == lastLogLine);
        bool follow = !append || view == null || view.VerticalOffset >= view.ScrollableHeight - .1;
        if (!append) list.Clear();
        for (int i = Math.Max(append ? logCount : 0,source.Count - limit); i < source.Count; i++)
            list.Add(source[i]);
        while (list.Count > limit) list.RemoveAt(0);
        if (follow && list.Count > 0) CombatLogList.ScrollIntoView(list[^1]);
        lastLog = source;
        logCount = source.Count;
        lastLogLine = source.Count > 0 ? source[^1] : null;
    }

    private void ShowPack(StackPanel panel,TextBlock heading,UnitBase owner,UnitBase? other)
    {
        panel.Children.Clear();
        bool hero = owner == runManager.Hero;
        heading.Text = $"{(hero ? "Артефакты" : "У медведя")}   ·   {owner.Inventory.Count} из {owner.MaxInventorySlots}";
        for (int i=0;i<owner.Inventory.Count;i++)
        {
            int index=i;
            var item=owner.Inventory[index];
            var row=new DockPanel();
            row.Children.Add(BadgeImage(HudArt.Relic(item.Id),36));
            var lines=new StackPanel();
            lines.Children.Add(Line(item.Name,14,"#FFE3A6",true));
            lines.Children.Add(Line(item.Description,13));
            if (other!=null)
            {
                var move=new Button
                {
                    Content=other.CanAddItem() ? hero ? "Передать медведю" : "Передать Друиду" : "Нет места для передачи",
                    FontSize=13, Padding=new Thickness(9,3,9,3),Margin=new Thickness(0,5,0,0),
                    IsEnabled=other.CanAddItem(),HorizontalAlignment=HorizontalAlignment.Left,
                    Tag=item
                };
                move.Click+=(_,_) =>
                {
                    if (index >= owner.Inventory.Count || owner.Inventory[index] != item) return;
                    if (runManager.TryTransferDruidItem(index,hero,out var message)) gameAudio.PlayCue("equip");
                    runManager.Combat.CombatLog.Add(message);
                    RenderBattle();
                };
                lines.Children.Add(move);
            }
            row.Children.Add(lines);
            panel.Children.Add(Framed(row,padding:8));
        }
        if (owner.CanAddItem())
        {
            var slots=new StackPanel { Orientation=Orientation.Horizontal, Margin=new Thickness(0,2,0,2) };
            for (int n=owner.Inventory.Count;n<owner.MaxInventorySlots;n++)
            {
                var icon=BadgeImage(HudArt.Bag,23);
                icon.Margin=new Thickness(0);
                icon.Opacity=.4;
                slots.Children.Add(Framed(icon,padding:5));
            }
            slots.Children.Add(Line("Свободно",13,"#ADC5D3"));
            panel.Children.Add(slots);
        }
        AddForgeOptions(panel,owner);
    }

    private void AddForgeOptions(Panel panel,UnitBase owner)
    {
        foreach(var recipe in ItemCatalog.Recipes.Where(r=>r.CanCraft(owner)))
        {
            var forge=new StackPanel();
            var product=ItemCatalog.Create(recipe.Result);
            forge.Children.Add(Line($"{owner.Name}   ·   {recipe.Ingredients}",13));
            forge.Children.Add(Line(product.Description,13,"#AFF1D5"));
            var craft=new Button
            {
                Content=Line($"Создать «{recipe.Product}»",14,"#FFF0C6",true),
                ToolTip="Оба компонента заменятся одним артефактом",
                Padding=new Thickness(5), Margin=new Thickness(0,6,0,0), Tag=recipe
            };
            craft.Click+=(_,_) =>
            {
                if (!recipe.TryCraft(owner)) return;
                gameAudio.PlayCue("forge-3");
                gameAudio.PlayCue("equip",224);
                string message=$"{owner.Name} создал артефакт «{recipe.Product}».";
                runManager.Combat.CombatLog.Add(message);
                if (currentScreen == GameScreenState.Merchant)
                {
                    MerchantMessageText.Text=message;
                    RefreshMerchantItems();
                }
                else RenderBattle();
            };
            forge.Children.Add(craft);
            var pair=new DockPanel();
            pair.Children.Add(BadgeImage(HudArt.Relic(recipe.Result),36));
            pair.Children.Add(forge);
            panel.Children.Add(Framed(pair,"#163438","#4E8D83",8));
        }
    }
}

