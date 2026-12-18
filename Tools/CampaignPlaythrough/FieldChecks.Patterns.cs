#nullable disable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;

internal sealed partial class FieldChecks
{
    private void SolvePattern(string name)
    {
        Pick("Собрать по образцу");
        var panel=Options.Children.OfType<StackPanel>().Single();
        var tiles=panel.Children.OfType<UniformGrid>().Single();
        var status=panel.Children.OfType<StackPanel>().Single().Children.OfType<TextBlock>().Single();
        Test(tiles.Children.Count==9,"nine real parts");
        int attempts=0;
        while(!status.Text.StartsWith("Готово") && ++attempts<=9)
        {
            Pick("Подсказка");
            if(attempts==2 && name!=null)Shot("pattern-"+name);
            int next=int.Parse(status.Text.Split(' ').Last())-1;
            var button=(Button)tiles.Children[next];
            // The whole off-screen QA window ignores physical desktop clicks.
            Test(button.IsVisible && button.IsEnabled && Equals(button.ReadLocalValue(UIElement.IsHitTestVisibleProperty),true)
                && button.IsTabStop,"suggested part available");
            var badge=((Grid)button.Content).Children.OfType<Border>().Single();
            Test(badge.IsVisible && ((TextBlock)badge.Child).Text==(next+1).ToString(),"visible number on hinted piece");
            if(attempts%3==0)button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            else KeyPress((Key)((int)(attempts%3==1?Key.D1:Key.NumPad1)+next));
        }
        Test(status.Text.StartsWith("Готово"),"assembled in "+attempts);
        Pick("Подтвердить сборку");
    }

    private void Patterns()
    {
        Apprentice();
        Go("Тарва · Лавка");Pick("Сырьё и еда");
        Pick("Полотно");Pick("Купить ×5");Pick("Кожа");Pick("Купить ×2");Pick("Янтарь");Pick("Купить ×1");Back();
        Go("Кузница Торна");Pick("Открыть кузницу");Pick("Выковать •");Pick("Книга кузнеца");Pick("Броня");
        int xp=State.Experience,count=State.Get("Полотно");
        Pick("Стёганка возчика");Pick("Собрать по образцу");Pick("Вернуться к материалам");
        Test(State.Get("Полотно")==count && State.Experience==xp,"cancel puzzle");
        SolvePattern("armour");
        Test(State.Get("Полотно")==count-2 && State.Experience==xp+20,"first manual + normal xp");
        Pick("Стёганка возчика");SolvePattern(null);
        Test(State.Experience==xp+20 && State.Get("Полотно")==count-4,"no duplicate xp");
        Pick("Другие рецепты");Pick("Талисман");Pick("Лист крушины");SolvePattern("leaf");
        Back();Reload();KeyPress(Key.I);Pick("Надеть   ·   Лист крушины");Back();
        Test(State.Wears("gather") && State.Bag.Count==4,"talismans in bag");
        Go("Рунница Сена");Pick("До эпического");Pick("Урок Сены");Pick("Попросить Сену");Pick("Завершить урок");Pick("Подтвердить смену");
        int shards=State.Shards;xp=State.Experience;
        Pick("Провести искру вручную");Pick("К рунам без затрат");
        Test(State.Shards==shards,"rune cancelled");
        Pick("Провести искру вручную");Pick("Подсказка");Shot("pattern-rune");
        Pick("Попросить Сену");Pick("Закрепить узор");Back();Reload();
        Test(State.Get("Кварц")==shards-2 && State.Experience==xp+10 &&
            State.Bag.Single(x=>x.Slot==Chronicle.WeaponSlot).Rune==2,"manual enchantment once");
        Exit();
    }
}
