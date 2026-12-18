#nullable disable
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

internal static class BagActions
{
    // Use the visible tile, then its actual action in the inspection pane.
    internal static Button Select(StackPanel menu,string label)
    {
        if(menu.Children.OfType<Grid>().SingleOrDefault(g=>Equals(g.Tag,"rucksack")) is not {} bag)return null;
        static IEnumerable<Button> Buttons(DependencyObject node)
        {
            if(node is Button b){yield return b;yield break;}
            foreach(var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>())
                foreach(var next in Buttons(child))yield return next;
        }
        var pick=Buttons(bag).FirstOrDefault(b=>b.IsVisible && b.IsEnabled &&
            AutomationProperties.GetName(b).Contains(label));
        if(pick==null || !Equals(pick.Tag,"pocket"))return pick;
        pick.BringIntoView();menu.UpdateLayout();
        pick.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        menu.UpdateLayout();
        return Buttons(bag).SingleOrDefault(b=>Equals(b.Tag,"use") && b.IsEnabled && b.IsVisible &&
            AutomationProperties.GetName(b).Contains(label));
    }
}
