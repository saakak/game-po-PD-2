#nullable disable
using System.Windows;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

internal sealed partial class FieldChecks
{
    private void Dusk()
    {
        void At(int hour){State.Minutes=hour*60;tick(8);}
        foreach(var role in new[]{"Мечник","Крюкарь","Друид"})
        {
            New(role);
            var nav=(WorldNavigation)get("navigation");
            Test(!nav.CanStand(State,new(4,5)) && !nav.CanStand(State,new(13,5)) &&
                !nav.CanStand(State,new(15,7)) && nav.CanStand(State,new(9,7)),role+" home solids");
            At(8);Shot("fireside-"+role);At(21);Shot("evening-"+role);
            Go("Угол героя");
            if(role=="Друид")Pick("Покормить");else Back();
            Go("Постель");Pick("Спать до");Test(State.Hour==8,"sleep");
            Go("Выйти на улицу");Teach();
            if(role=="Мечник")
            {
                Walk(15,25);At(10);Shot("new-street");At(18);Shot("dusk-street");At(22);Shot("night-street");
                Walk(8,24);Shot("night-cottage");
                Walk(24,22);Shot("night-smith");
                Go("Кузница Торна");Pick("Стать учеником");Pick("Разогреть");Pick("Придать форму");Pick("Закалить");
                Pick("Выковать •");Back();
                int power=State.Bag.Single().Power,before=State.Coins,fee=State.SmithFee;
                Go("Кузница Торна");CheckPrice("Заказать закалку",fee);Pick("Заказать закалку");
                CheckPrice("Дозорный меч",fee);Shot("coins-temper");
                Test(State.Coins==before,"no charge to inspect heat");
                Pick("Дозорный меч");
                Test(State.Bag.Single().Power==power+1 && State.Coins==before-fee,"paid temper on rare sword");
                At(12);Walk(22,11);Shot("arboretum");
                State.Flags.Add("door");State.Rank=2;
                Walk(42,25);At(21);Shot("night-square");Walk(100,25);Shot("night-tarva");
                Walk(165,25);Shot("night-irden");
                State.Region=Tideway.Isle;
                call("PlaceTraveller",new Point(9,21));At(22);Shot("night-coast");
            }
            Exit();
        }
    }
}
