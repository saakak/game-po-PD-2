#nullable disable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;

internal sealed partial class FieldChecks
{
    private bool Option(string line)=>Options.Children.OfType<Button>().Any(b=>b.IsEnabled &&
        b.Content is TextBlock value && value.Text.Contains(line));

    private void Duty(string id,bool accept=true)
    {
        var n=Notice.ByKey(id);
        Go(n.Board=="board"?"Доска заказов":n.Board=="tarvaBoard"?"Тарва · Доска гильдии":"Ирден · Доска гильдии");
        Pick(n.Title);
        if(accept){Pick("Подписать поручение");Test(State.OnJob(id) && State.Tracking==id,"signed "+id);}
    }

    private void TurnIn(string id)
    {
        var n=Notice.ByKey(id);
        int pay=State.Coins,rep=State.Reputation,xp=State.Experience;
        Duty(id,false);
        Pick("Сдать поручение");
        Test(State.Job(id).State==JobState.Paid && State.Coins==pay+n.Money &&
             State.Reputation==rep+n.Trust && State.Experience==xp+n.Xp,"payment "+id);
        Back();Reload();Duty(id,false);
        Test(!Option("Сдать поручение") && !Option("Подписать поручение") &&
             State.Coins==pay+n.Money && State.Reputation==rep+n.Trust,"single reward "+id);
        Back();
    }

    private void Boards()
    {
        New("Мечник");Go("Выйти на улицу");Teach();
        Go("Засов заставы");Pick("Поднять засов");
        Duty("letter",false);
        Shot("guild-preview");Back();
        Test(State.Contracts.Count==0 && State.Reputation==0,"read without signing");
        Duty("letter");int due=State.Job("letter").Deadline;
        KeyPress(Key.J);Shot("guild-tracking");
        Pick("Вернуться к сюжету");
        Test(State.CurrentJob()==null && State.OnJob("letter") && State.Job("letter").Deadline==due &&
            State.Reputation==0,"switch does not stop deadline or penalise");
        Pick("Лекарство к рассвету");Pick("Отслеживать это поручение");KeyPress(Key.J);
        Pick("Лекарство к рассвету");Pick("Отказаться от поручения");Pick("Оставить в работе");Back();
        Reload();
        Test(State.Job("letter").Deadline==due && State.Reputation==0 && State.OnJob("letter"),"timer survives menu and reload");
        Go("Тарва · Постоялый двор");Shot("guild-inn");Pick("Спать до");Reload();
        Test(!State.OnJob("letter") && State.Reputation==-2 && State.Job("letter").Failures==1,"one missed deadline");
        Duty("search");KeyPress(Key.J);Pick("Девушка с синим шарфом");Pick("Отказаться от поручения");Pick("Подтвердить отказ");
        Reload();Test(State.Reputation==-3 && State.Job("search").Failures==1,"single penalty after accepted cancellation");
        Duty("greens",false);Test(!Option("Подписать поручение"),"negative trust requirement");Back();
        Duty("kindness");
        Go("Куст у заставы");Pick("Собрать ягоды");TurnIn("kindness");
        Test(State.Reputation==-1,"repair trust at zero cost");
        Go("Личный дом");Go("Постель");Pick("Спать до");Go("Выйти на улицу");
        Duty("kindness");Go("Заросли за мостом");Pick("Собрать ягоды");TurnIn("kindness");
        Test(State.Reputation==1 && State.Job("kindness").Wins==2,"trust recovered");
        Duty("letter");Go("Наставница Эйра");Pick("Передать лекарство");Reload();
        Test(State.StepOf("letter")==1 && State.CurrentJob()?.Place=="tarvaBoard","signature after reload");
        TurnIn("letter");
        Duty("search");Go("Сломанный указатель");Pick("Осмотреть следы");Reload();
        Test(State.CurrentJob()?.Place=="tessa","search clue after reload");
        Go("Почтальон Тесса");Shot("guild-tessa");Pick("Взять записку");TurnIn("search");
        Duty("greens");
        int tries=0;
        while(!State.Ready(Notice.ByKey("greens")) && ++tries<=6)
        {
            var target=State.CurrentJob()?.Place;
            if(target=="home"){Go("Личный дом");Go("Постель");Pick("Спать до");Go("Выйти на улицу");}
            else if(target=="grocer")
            {
                Go("Тарва · Лавка");Pick("Сырьё и еда");Pick("Звездолист");Pick("Купить ×2");Back();
            }
            else
            {
                Go(Trail.Shrubs.Single(p=>p.Id==target).Title);Pick("Собрать ягоды");
            }
        }
        TurnIn("greens");Exit();

        New("Друид");
        State.Flags.UnionWith(["door","awake","cub.fed"]);
        State.Reputation=6;
        Go("Постель");Pick("Спать до");Go("Выйти на улицу");
        Duty("greens");
        int cash=State.Coins,xp=State.Experience;
        Go("Тарва · Лавка");Pick("Сырьё и еда");Pick("Звездолист");Pick("Купить ×2");Back();
        Reload();
        Duty("greens",false);
        Test(!Option("Сдать поручение") && State.InkLeaves==1 && State.FreshLeaves==0 &&
            State.Coins==cash-40 && State.Reputation==6 && State.Experience==xp,"no purchase-only ink payout after reload");
        Shot("ink-fresh");Back();
        var wild=Trail.Shrubs.Single(s=>s.Id==State.CurrentJob()?.Place);
        Go(wild.Title);Pick("Собрать ягоды");
        Test(State.FreshLeaves==1 && State.InkLeaves==2,"one hand-picked leaf unlocks trade");
        TurnIn("greens");
        Test(State.Get(Chronicle.Starleaf)==1 && State.FreshLeaves==0,"dried spare stays dried");
        Exit();

        // Isolated late-game fixture. No live campaign files are accessed.
        New("Крюкарь");
        State.Flags.UnionWith(["door","mine.paid","rift.heard","awake","blade.paid","watch.paid"]);
        State.Reputation=6;State.Rank=2;
        Go("Выйти на улицу");
        Duty("alarm");Go("Сигнальный флажок");Pick("Поднять рыжий флаг");
        Go("Колокол ремесленного");Pick("Предупредить жителей");TurnIn("alarm");
        Duty("facets");Go("Восточная метка");Pick("Зарисовать восточную");
        Go("Западная метка");Pick("Зарисовать западную");
        Duty("facets",false);Pick("Вписать третью грань");Pick("На север");
        Test(State.StepOf("facets")==3,"wrong answer is retryable");Shot("guild-facets");Pick("На юг");Back();
        TurnIn("facets");Test(State.CraftPoints==3 && State.Shards==2,"artisan bonus once");Exit();
    }
}
