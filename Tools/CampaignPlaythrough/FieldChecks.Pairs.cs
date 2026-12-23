#nullable disable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;

internal sealed partial class FieldChecks
{
    private static IEnumerable<T> Under<T>(DependencyObject root) where T:DependencyObject
    {
        foreach(var node in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
        {
            if(node is T match)yield return match;
            foreach(var next in Under<T>(node))yield return next;
        }
    }

    private void CheckPackHealth()
    {
        int max=Combat?.State.MaxHealth??State.BattleHealth,hp=Combat?.State.Hp??State.JourneyHealth;
        var life=Under<ProgressBar>(Options).First();
        Test(life.Maximum==max && life.Value==hp && Under<TextBlock>(Options).Any(x=>x.Text==$"Здоровье  {hp}/{max}"),
            $"pack shows actual health {hp}/{max}");
    }

    private void GearPairs()
    {
        w.Width=w.MinWidth;w.Height=w.MinHeight;w.UpdateLayout();
        New("Мечник");
        State.Flags.UnionWith(["awake","door","watch.paid","watch.taken","cave","blade.paid"]);
        Go("Выйти на улицу");
        Go("Тарва · Мастерская");
        State.Coins=240;State.Wounds=31;
        var counter=State.Coins;
        Pick("Лавка Лиана");
        Pick("Кольчуга дозора");Pick("Медный колокольчик");Pick("Клык с тракта");
        Test(State.Coins==counter-142 && State.Pair==null && State.Bag.Count==3,"three purchases, no passive in bag "+State.Coins);
        Back();Reload();KeyPress(Key.I);
        var scroll=(ScrollViewer)w.FindName("SheetScroll");
        void Apply(Button button)
        {
            w.UpdateLayout();
            Test(button!=null && button.IsEnabled && button.IsVisible &&
                new Rect(scroll.RenderSize).Contains(button.TransformToAncestor(scroll).TransformBounds(new Rect(button.RenderSize))),
                "usable button in minimum viewport "+button?.Tag);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));tick(3);
        }
        CheckPackHealth();
        Apply(BagActions.Select(Options,"Надеть   ·   Кольчуга дозора"));
        CheckPackHealth();
        Test(State.Pair==null && State.Wounds==31,"single coat");
        Apply(Under<Button>(Options).Single(b=>Equals(b.Tag,"pair.partner")));
        Test(Under<TextBlock>(Options).Any(t=>Equals(t.Tag,"pair.ready")) && State.Pair==null,"linked preview, free inspection");
        Shot("watch-ready");
        Apply(Under<Button>(Options).Single(b=>Equals(b.Tag,"use")));
        Test(State.Pair==GearPair.Watch && Under<TextBlock>(Options).Any(t=>Equals(t.Tag,"pair.active")) &&
            Under<TextBlock>(Options).Any(t=>Equals(t.Tag,"pair.worn")),"bonus on both strip and item");
        CheckPackHealth();Shot("watch-equipped");
        Back();Reload();KeyPress(Key.I);CheckPackHealth();
        var swap=BagActions.Select(Options,"Надеть   ·   Клык с тракта");
        Test(State.Pair==GearPair.Watch && Under<TextBlock>(Options).Any(x=>x.Text.Contains("Пропадёт пара")),
            "warning before breaking a set");
        Shot("watch-change");Apply(swap);
        Test(State.Pair==null && !Under<TextBlock>(Options).Any(t=>Equals(t.Tag,"pair.worn")),"bonus removed");
        CheckPackHealth();
        Back();Reload();KeyPress(Key.I);CheckPackHealth();
        Test(State.Pair==null && State.Coins==counter-142 && State.Wounds==31,"swap saved, wounds preserved");
        Back();State.Wounds=State.BattleHealth-1;
        Reload();KeyPress(Key.I);
        void Mail()
        {
            var armor=BagActions.Select(Options,"Ячейка   ·   "+Chronicle.CoatSlot);
            armor.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));tick(2);
            CheckPackHealth();
        }
        Mail();
        Test(!Under<Button>(Options).Any(b=>Equals(b.Tag,"use")) &&
            Under<TextBlock>(Options).Any(t=>t.Text==State.VitalGearHelp),"fatal removal explains how to recover");
        Shot("watch-one-hp");
        Back();tick(2);KeyPress(Key.T);KeyPress(Key.I);Mail();
        Apply(Under<Button>(Options).Single(b=>Equals(b.Tag,"use")));
        Test(!State.Bag.Any(g=>g.Slot==Chronicle.CoatSlot && g.Worn) && State.JourneyHealth>1,
            "removal after dressing");
        Back();Exit();
    }
}
