#nullable disable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

internal sealed partial class FieldChecks
{
    private void EiraPractice()
    {
        Canvas Stage()=>Options.Children.OfType<Canvas>().Single(c=>c.Tag is EiraLesson);
        EiraLesson Board()=>(EiraLesson)Stage().Tag;
        void Hit(GridPosition p)
        {
            var stage=Stage();
            var b=stage.Children.OfType<Button>().Single(btn=>Equals(btn.Tag,p));
            bool old=w.IsHitTestVisible;
            try
            {
                w.IsHitTestVisible=true;
                var point=b.TranslatePoint(new Point(b.ActualWidth/2,b.ActualHeight/2),stage);
                var hit=stage.InputHitTest(point) as DependencyObject;
                Test(b.IsVisible && b.IsEnabled && hit!=null && (hit==b || b.IsAncestorOf(hit)),"visible target "+p);
            }
            finally{w.IsHitTestVisible=old;}
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));tick(2);
        }
        foreach(string role in new[]{"Мечник","Друид","Крюкарь"})
        {
            w.Width=w.MinWidth;w.Height=w.MinHeight;w.UpdateLayout();
            New(role);
            if(role=="Друид")
            {
                Go("Выйти на улицу");Go("Наставница Эйра");
                Test(!Option("Начать урок"),"cub needs food");Pick("Пойти домой");
                int limit=450;
                while(get("destination")!=null && limit-->0)tick(1);
                Test(State.Region=="Дом","return to care");
                Go("Угол героя");Pick("Покормить Мороша");
            }
            Go("Выйти на улицу");
            Go("Наставница Эйра");Pick("Начать урок");
            int xp=State.Experience,energy=State.Energy,bear=State.BearHp;
            var id=State.BearId;
            var old=Board();
            var scroll=(ScrollViewer)w.FindName("SheetScroll");
            Test(scroll.ScrollableHeight==0 && scroll.ScrollableWidth==0 && !State.Has("awake") && State.Battle==null,"fits min window "+role);
            KeyPress(role=="Мечник"?Key.D1:Key.Q);KeyPress(Key.Escape);tick(25);
            Test(!State.Has("awake") && get("lessonKey")==null && get("miniFrame")==null && State.Experience==xp,"cancel without XP "+role);
            Reload();Go("Наставница Эйра");Pick("Начать урок");
            var a=Board();
            Test(!a.Second && !ReferenceEquals(a,old) && State.Battle==null && !State.Has("awake"),"fresh practice after loading");
            if(a.Sword)
            {
                KeyPress(Key.Q);Test(a.Room.State.Turn==0,"no early shield");
                Hit(EiraLesson.Step);tick(10);Hit(a.Target);tick(15);
                Test(a.Retry && !State.Has("awake") && a.Room.Replies[0].Lost==8,"hit without shield");
                Shot("eira-retry");
                KeyPress(Key.R);a=Board();
                Hit(EiraLesson.Step);tick(10);Test(a.Room.Marked(a.Room.Player),"target windup");
                Shot("eira-shield");Pick("Блок щитом");
            }
            else if(a.Hook)
            {
                KeyPress(Key.Q);KeyPress(Key.Q);Test(!a.Room.Aiming,"cancel aim");
                Pick("Боевой крюк");Hit(EiraLesson.BehindWall);
                Test(a.Room.Aiming && a.Room.State.Turn==0 && a.Note.Contains("Стена"),"wall");
                Hit(EiraLesson.Diagonal);
                Test(a.Room.State.Turn==0 && a.Note.Contains("диагонали") && !State.Has("awake"),"off axis");
                Shot("eira-hook");Hit(a.Target);
            }
            else
            {
                Pick("Позвать Мороша");tick(10);KeyPress(Key.Q);
                Test(a.Room.Deployed && a.Room.Bear.Id==id && a.Room.Bear.CurrentHp==bear && !State.Has("awake"),"same companion and health");
                Shot("eira-morosh");Hit(a.Target);
            }
            tick(6);capture("eira-hit-"+role);tick(20);
            Test(a.Finished && State.Has("awake") && State.Rank==1 && State.Get(State.Technique)==1 &&
                State.Experience==xp+80 && State.Energy==energy && State.BearHp==bear &&
                State.Battle==null && !State.Has("cave") && Option("Иду к доске"),"real technique once "+role);
            Back();Reload();
            Test(State.Has("awake") && State.BearId==id && (string)call("GoalPlace")=="board","board after restart "+role);
            Go("Наставница Эйра");Pick("Повторить урок");CampaignPlaythrough.Practice(role,key,tick);
            Test(Option("Ещё раз") && !Option("Иду к доске") && State.Get(State.Technique)==1 && State.Experience==xp+80 && State.BearHp==bear,"repeat without farm "+role);
            Back();Go("Доска заказов");Pick("Принять заказ");Test(State.Has("watch.taken"),"first order "+role);Exit();
        }
    }
}
