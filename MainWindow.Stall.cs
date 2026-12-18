using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void RefreshMerchantItems()
    {
        var hero=runManager.Hero;
        var bear=(hero as DruidHero)?.Bear;
        MerchantGoldText.Text=$"{hero.Gold} зол.";
        MerchantSoulsButton.Visibility=hero.SoulsCount>0?Visibility.Visible:Visibility.Collapsed;
        MerchantSoulsButton.Content=$"Души ×{hero.SoulsCount}   →   {hero.SaleValue} зол.";
        MerchantCapacity.Text=$"Жизнь {hero.CurrentHp:0.#} / {hero.EffectiveMaxHp:0.#}     ·     Рюкзак {hero.Inventory.Count} из {hero.MaxInventorySlots}" +
            (bear==null ? "" : $"     ·     Медведь {bear.Inventory.Count} из {bear.MaxInventorySlots}");
        MerchantItemsPanel.Children.Clear();

        void Offer(ImageSource icon,string title,string body,int price,params Button[] actions)
        {
            var row=new DockPanel();
            var box=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
            DockPanel.SetDock(box,Dock.Right);
            foreach(var button in actions)
            {
                button.Margin=new Thickness(9,0,0,0);
                button.Padding=new Thickness(12,9,12,9);
                button.MinWidth=94;
                if (button.IsEnabled && hero.Gold<price)
                {
                    button.IsEnabled=false;
                    button.ToolTip=$"Не хватает {price - hero.Gold} зол.";
                }
                ToolTipService.SetShowOnDisabled(button,true);
                box.Children.Add(button);
            }
            row.Children.Add(box);
            row.Children.Add(BadgeImage(icon,46));
            var text=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            text.Children.Add(Line($"{title}   ·   {price} зол.",16,"#FFDC96",true));
            text.Children.Add(Line(body));
            row.Children.Add(text);
            MerchantItemsPanel.Children.Add(Framed(row,padding:10));
        }

        bool injured=hero.CurrentHp < hero.EffectiveMaxHp;
        var remedy=new Button{Content=injured?"Лечиться":"Здоров",IsEnabled=injured,Tag="heal"};
        remedy.Click+=(_,_)=>
        {
            if (runManager.TryReceiveTreatment(out string msg)) gameAudio.PlayCue("heal");
            MerchantMessageText.Text=msg;
            RefreshMerchantItems();
        };
        Offer(HudArt.Potion,"Лечение",injured ? $"Вернёт {Math.Min(hero.EffectiveMaxHp*.35, hero.EffectiveMaxHp-hero.CurrentHp):0.#} здоровья (до 35%)." :
            "У героя полное здоровье.",RunManager.HealingPrice,remedy);
        foreach (var item in runManager.MerchantAssortment)
        {
            Button Purchase(UnitBase recipient,bool companion)
            {
                bool room=recipient.CanAddItem();
                var buy=new Button
                {
                    Tag=item, Content=companion?"Медведю":bear==null?"Купить":"Герою",
                    ToolTip=room ? $"Передать в рюкзак · {recipient.Name}" : $"Нет места · {recipient.Name}",
                    IsEnabled=room
                };
                buy.Click+=(_,_)=>
                {
                    if (runManager.TryBuyMerchantItem(item,companion,out string msg))
                    {
                        gameAudio.PlayCue("trade");
                        runManager.Combat.CombatLog.Add(msg);
                    }
                    MerchantMessageText.Text=msg;
                    RefreshMerchantItems();
                };
                return buy;
            }
            var purchase=Purchase(hero,false);
            Offer(HudArt.Relic(item.Id),item.Name,item.Description,item.Price,
                bear==null ? [purchase] : [purchase,Purchase(bear,true)]);
        }
        AddForgeOptions(MerchantItemsPanel,hero);
        if (bear!=null) AddForgeOptions(MerchantItemsPanel,bear);
        if (runManager.MerchantAssortment.Count==0)
            MerchantItemsPanel.Children.Add(Description(HudArt.Chest,"Товары распроданы","Лечение всё ещё доступно."));
    }

    private void ShowRunResults(Panel panel,bool victory)
    {
        var run=runManager;
        panel.Children.Clear();
        var summary=new DockPanel{Margin=new Thickness(5,0,0,8)};
        summary.Children.Add(BadgeImage(renderer.Portrait(run.Hero),67,true));
        var lines=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        string kind=run.IsEndlessMode ? "Бесконечный цикл" : GetModeName(run.Mode)+" спуск";
        lines.Children.Add(Line($"{run.Hero.Name}   ·   {kind}",17,"#FFE6B9",true));
        lines.Children.Add(Line(run.GetCurrentBiomeTitle(),15));
        summary.Children.Add(lines);
        panel.Children.Add(summary);
        var cards=new UniformGrid{Columns=2};
        void Result(ImageSource icon,string title,string value)
        {
            var row=new DockPanel();
            row.Children.Add(BadgeImage(icon,40));
            var data=new StackPanel();
            data.Children.Add(Line(title,13,"#B9D2E0"));
            data.Children.Add(Line(value,20,"#FFE1A8",true));
            row.Children.Add(data);
            cards.Children.Add(Framed(row));
        }
        Result(HudArt.Steps,victory ? "Залов пройдено":"Последний зал",run.RoomNumber.ToString());
        Result(HudArt.Skull,"Побеждено врагов",run.TotalEnemiesKilled.ToString());
        Result(HudArt.Crown,"Повержено боссов",run.BossesDefeated.ToString());
        Result(HudArt.Coins,"Собрано золота",run.TotalGoldEarned.ToString());
        panel.Children.Add(cards);
        if (!victory || run.Mode==GameMode.Long)
        {
            var note=Line(victory ? "В цикле сохранятся герой, навыки и снаряжение." :
                "Снаряжение спуска остаётся в лабиринте. Кампания сохранена отдельно.",14,"#C5DAE6");
            note.Margin=new Thickness(5,8,7,0);
            note.TextAlignment=TextAlignment.Center;
            panel.Children.Add(note);
        }
    }
}
