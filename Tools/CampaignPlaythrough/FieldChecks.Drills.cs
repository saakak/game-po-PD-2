#nullable disable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;

internal sealed partial class FieldChecks
{
    private void PlaySeries(string photo=null)
    {
        var series=(TrainingDrill)get("drill");
        int spare=State.Points;
        Test(series.Pattern.Length is >=3 and <=5 && series.Pattern.Distinct().Count()==3,"all three actions in the exercise");
        if(photo!=null)Shot(photo);
        Pick("Начать по памяти");
        KeyPress((Key)((int)Key.D1+(series.Pattern[0]+1)%3));
        Test(series.Failed && State.Points==spare,"mistake does not spend a point");
        for(int round=1;round<=series.Rounds;round++)
        {
        Test(series.Round==round && series.Done==0 && !series.Complete,"next set on the bag");
        Pick("С подсказкой");
        var bar=Options.Children.OfType<UniformGrid>().Last();
        for(int i=0;i<series.Pattern.Length;i++)
        {
            int k=series.Pattern[i];
            if(i%2==0)KeyPress((Key)((int)Key.D1+k));
            else ((Button)bar.Children[k]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if(i==1 && round==1 && photo!=null){System.Threading.Thread.Sleep(166);Shot(photo+"-action");}
        }
        }
        Test(series.Complete && State.Points==spare,"mouse + keyboard, pending confirmation");
    }

    private void TrainingGames()
    {
        foreach(string role in new[]{"Мечник","Друид","Крюкарь"})
        {
            New(role);Guid pet=State.BearId;
            if(role=="Мечник")
            {
                Go("Угол героя");Pick("Серия на груше");PlaySeries("lesson-bag");Pick("Зачесть тренировку");
                Test(State.Training==2 && State.Points==0,"punchbag uses no skill points");
            }
            if(role=="Друид")
            {
                Test((string)get("shownTip")=="help.cub","hungry cub prompt");
                Go("Угол героя");Pick("Игра с Морошем");PlaySeries("lesson-cub");Pick("Покормить и перевязать");
                Test((string)get("shownTip")=="help.home","updated door prompt after feeding");
                Test(State.BearId==pet && State.Has("cub.fed") && State.Get("Ягоды")==1,"same fed cub");
            }
            Go("Выйти на улицу");Teach();
            Go("Доска заказов");Pick("Принять заказ");
            Go("Засов заставы");Pick("Поднять засов");Go("Пещера звона");Pick("Войти в пещеру");
            for(int i=0;i<50 && Combat!=null && !Combat.Won;i++)FightTurn(Combat);
            Test(Combat?.Won==true,"first battle "+role);
            if(!Combat.CanExit)Tile(Combat.Grid.Room.Exit);
            KeyPress(Key.F);Go("Гильдия");Pick("Сдать жетон");Back();
            int spare=State.Points,energy=State.Energy;
            Test(spare>0 && energy<100,"natural study point and energy cost");
            KeyPress(Key.K);Pick("Освоить через");Pick("Упражнение   ·   "+State.HeroDiscipline);
            KeyPress(Key.Escape);
            Test(State.Points==spare && get("drill")==null,"exit exercise no spend");
            Pick("Упражнение   ·   "+State.HeroDiscipline);
            PlaySeries("lesson-"+role);Pick("Освоить   ·   ");
            Test(State.Points==spare-1 && State.TechniqueRank==1 && State.Energy==energy+5,"one point and energy "+role);
            Back();Reload();Test(State.BearId==pet && State.TechniqueRank==1,"practised skill stored");
            // Prepared late-game ranks only for testing five inputs and the two other tabs.
            State.Gain(80*24);
            KeyPress(Key.K);Pick("Освоить через");Tab("Тактика");Pick("Упражнение   ·   "+State.Mastery);
            PlaySeries();Pick("Освоить   ·   ");
            Tab("Путешествия");
            for(int n=0;n<4;n++){Pick("Способ   ·   С упражнением");Pick("Улучшить   ·   Сбор");Pick("Освоить через");}
            Pick("Упражнение   ·   Сбор");PlaySeries(role=="Крюкарь"?"lesson-five":null);Pick("Освоить   ·   ");
            Test(State.MasterRank==1 && State.Get("Сбор")==5,"tactical and travel tabs "+role);
            Back();Exit();
        }
    }
}
