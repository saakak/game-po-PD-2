using System.Windows;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Persistence;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private bool helpOpen;
    private string? shownTip;
    private PatrolMove? shownMove;

    private string SteeringHelp=>settings.Walking switch
    {
        WalkingMode.Click=>"Нажми на землю для пути.",
        WalkingMode.Hold=>"Удерживай левую кнопку мыши.",
        _=>"Кликни или зажми ЛКМ."
    };

    private string TechniqueHelp=>story.Name switch
    {
        "Мечник"=>"Q — щит. Ответ мечом только вблизи. После блока смени действие.",
        "Крюкарь"=>"Q → враг по прямой. Тяни на шипы.",
        _=>"Морош бьёт сам. Q зовёт и отзывает. Сон лечит."
    };

    // A profile owns the tips it has dismissed. A new stage replaces the
    // previous card immediately, even when a save is loaded mid-combat.
    private string? TipKey()
    {
        if(showing || story.InPassage || story.Road!=null || story.Has("help.off"))return null;
        if(fight is {} f)
        {
            // The right-hand card already owns the active threat or the exit.
            if(f.Won || f.WindingUp)return null;
            if(f.Group && f.State.Turn<2)return "help.group";
            if(f.State.BellCave && !f.State.Practice && f.State.Turn<2)return "help.patrol";
            return f.State.Turn<2?"help.battle":null;
        }
        if(story.Region=="Дом" && !story.Has("awake"))return story.Name=="Друид" && !story.Has("cub.fed")?"help.cub":"help.home";
        if(story.Overseas || story.InChambers)return null;
        if(story.Tracking.Length!=0 && (story.OnJob(story.Tracking) || story.FollowingLetter))return "help.tracking";
        if(!story.Has("awake"))return story.Name=="Друид" && !story.Has("cub.fed")?"help.return":"help.eira";
        if(!story.Has("watch.taken"))return "help.board";
        if(!story.Has("cave") && (story.Energy<25 || story.Name=="Друид" && story.BearHp<=0))return "help.rest";
        if(!story.Has("cave"))return "help.road";
        if(!story.Has("watch.paid"))return story.Has("watch.badge")?"help.guild":null;
        if(!story.Has("blade.taken"))return story.Get("Бронзовая бляха")>0?"help.sell":story.Points>0?"help.level":null;
        if(!story.Has("blade.paid"))return story.OrderBlade!=null?"help.leta":story.Smith?"help.blank":"help.forge";
        if(ParcelRide() is {} ride)return ride.From==PostHouse.Stops[1]?"help.rideBack":"help.rideReceipt";
        if(story.Rank<2 && story.Region=="Долина" &&
            (story.X is >=33 and <55 || story.X is >=140 and <151))return "help.rank";
        return null;
    }

    private (ImageSource Icon,string Title,string Body) Tip(string key)=>key switch
    {
        "help.cub"=>(HudArt.Paw,"Морош голоден","Нажми на метку у миски."),
        "help.home"=>(HudArt.Steps,"Ходьба   ·   WASD",SteeringHelp),
        "help.return"=>(HudArt.Paw,"Сначала к Морошу","Покорми его дома."),
        "help.eira"=>(HudArt.Steps,"Эйра у колодца","Нажми на метку или F рядом."),
        "help.tracking"=>(HudArt.Book,"Поручение","К сюжету можно вернуться в журнале J."),
        "help.rest"=>(HudArt.Steps,"Восстанови силы","Поспи дома до утра. Это бесплатно."),
        "help.board"=>(HudArt.Order,"Журнал   ·   J","На доске выбери «Принять»."),
        "help.road"=>(HudArt.Map,"Карта   ·   M","Иди по золотым точкам."),
        "help.group"=>(HudArt.Sword,"Группа врагов","Наведи на врага или красную клетку."),
        "help.patrol" when patrolKey=>(BattleSkill.Tag as ImageSource??HudArt.Sword,"Приём героя","Нажми Q или золотую кнопку внизу."),
        "help.patrol" when shownMove==PatrolMove.AimHook=>(HudArt.Hook,"Крюк готов","ЛКМ по врагу. Q отменит прицел."),
        "help.patrol" when shownMove==PatrolMove.Attack=>(HudArt.Sword,"Твой удар","Нажми на врага в золотой рамке."),
        "help.patrol"=>(HudArt.Steps,"Твой шаг","Точки — куда можно идти. Золото — совет."),
        "help.battle"=>(HudArt.Sword,"Клетки поля","Точка — ход\nКрасное — угроза"),
        "help.guild"=>(HudArt.Order,"Жетон у тебя","Выбери «Сдать жетон» в гильдии."),
        "help.sell"=>(HudArt.Coins,"Продать трофеи","В сумке I нажми «Продать». Герой сам дойдёт до лавки."),
        "help.level"=>(HudArt.Rune,"Навыки   ·   K","Выбери улучшение героя."),
        "help.forge"=>(HudArt.Forge,"Кузница","Выбери «Стать учеником кузнеца»."),
        "help.blank"=>(HudArt.Forge,"Лета уже заплатила","Выбери её клинок. Сырьё покупать не нужно."),
        "help.leta"=>(HudArt.Book,"Клинок готов","Лета ждёт в архиве."),
        "help.rideBack" or "help.rideReceipt"=>(HudArt.Map,"Повозка   ·   J","Путь открыт. В журнале выбери «К станции»."),
        _=>(HudArt.Crown,"Вход в Ирден","Сдай два заказа и получи D.")
    };

    private void RefreshTip()
    {
        ShowBellInvite();
        var key=TipKey();
        var move=key=="help.patrol"?patrolHint?.Move:null;
        if(shownTip!=key || shownMove!=move)
        {
            if(shownTip!=null && shownTip!=key && !showing)story.Flags.Add(shownTip);
            shownTip=key;
            shownMove=move;
            if(key!=null && !story.Has(key))
                (TipIcon.Source,TipTitle.Text,TipBody.Text)=Tip(key);
        }
        bool show=key!=null && !story.Has(key) && (fight!=null || destination==null);
        double width=fight==null ? 245 : Math.Min(245,(Viewport.ActualWidth-Cell*12)/2-25);
        if(show && width>=202 && Viewport.ActualHeight>=370)
        {
            if(FirstSteps.MaxWidth!=width)FirstSteps.MaxWidth=width;
            FirstSteps.Visibility=Visibility.Visible;
        }
        else FirstSteps.Visibility=Visibility.Collapsed;
        // Leave the hint and zoom buttons clickable beside an auto-sized goal.
        double side=fight!=null?12:FirstSteps.IsVisible?267:136;
        if(ActionDock.Margin.Left!=side)ActionDock.Margin=new Thickness(side,4,side,11);
    }

    private void GotIt_Click(object sender,RoutedEventArgs e)
    {
        if(shownTip!=null)story.Flags.Add(shownTip);
        FirstSteps.Visibility=Visibility.Collapsed;
        Field.Focus();
        SaveJourney();
    }

    private void Guide_Click(object sender,RoutedEventArgs e)=>Guide();
    private void Guide(int tab=-1)
    {
        if(tab<0)tab=fight!=null?1:0;
        Sheet("Как играть   ·   "+story.Name);
        helpOpen=true;
        var tabs=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Columns=4};
        string[] labels=["Путь","Бой","Развитие","Ремёсла"];
        for(int i=0;i<labels.Length;i++)
        {
            int target=i;
            var button=Choice(labels[i],()=>Guide(target));
            button.HorizontalContentAlignment=HorizontalAlignment.Center;
            if(tab==i){button.Background=Ink("#184645");button.BorderBrush=Ink("#72DFBC");}
            Options.Children.Remove(button);
            tabs.Children.Add(button);
        }
        Options.Children.Add(tabs);
        void Row(string title,string body){Section(title);Say(body);}
        switch(tab)
        {
            case 0:
                Row("Ходьба   ·   мышь, WASD или стрелки",SteeringHelp+" WASD прерывает маршрут. Режим мыши меняется через Esc → «Звук и настройки».");
                Row("F   ·   действие рядом","Нажми на золотую метку или кнопку рядом с целью внизу. Повторный клик по кнопке остановит героя.");
                Row("Портрет или I   ·   инвентарь","«Продать» ведёт к Торну или Мире. Выбери товар и подтверди цену.");
                Row("J   ·   журнал     /     M   ·   карта     /     L   ·   летопись","В журнале выбирай сюжет или поручение. На карте можно поставить свою метку.");
                break;
            case 1:
                Row("Шаг, удар или приём","Точка — шаг, враг — удар. Красное — куда ударят в следующий ход. Шипы ранят всех.");
                Row("Q   ·   "+story.Technique,TechniqueHelp+" Q изучи у Эйры. С ур. 6 открой E в меню K.");
                Row("T   ·   Перевязка",(story.Pair==GearPair.Dew?"С «Живой росой» до 50% в бою и 40% в пути. ":"До 40% здоровья за ход. Можно лечиться и в пути. ")+"Раны сохраняются между залами. Победа или сон вернут бинт.");
                Row("R   ·   Перезвон","Увернись от удара. Нажми R и верни узор по подсвеченным клеткам. Один раз за бой. Повторное R отменит прицел.");
                Row("Напевы трактов","Ищи звонницы на карте M. Выученные напевы меняются в прицеле клавишей Tab.");
                Row("После боя","Кликни по сундуку или выходу, затем нажми F. Силы вернёт сон дома или на постоялом дворе.");
                break;
            case 2:
                Row("K   ·   очки развития","Уровень даёт одно очко. Упражнение и прямое изучение стоят одинаково.");
                Row("I   ·   снаряжение и кошелёк","За ремонтом иди к Лиану в Тарве. 1 золотая = 10 серебряных = 300 медных.");
                Row("Ранг и доверие","Смотреть заказы безопасно. Сдай жетон Вельту и клинок Лете, затем подтверди у Вельта ранг D.");
                break;
            default:
                Row("Велис   ·   Торн","После Эйры пройди урок кузнеца. Куй вручную или оплати обычную работу.");
                Row("Тарва и Ирден","Ранг D открывает уроки Миры, Лиана и Сены. Маршруты есть в книге мастеров.");
                Row("Смена профессии","Останется половина всех очков ремесла с округлением вниз. Вещи, уровень и приёмы сохранятся.");
                break;
        }
        if(!showing)
        {
            bool off=story.Has("help.off");
            Choice(off?"Включить подсказки заново":"Выключить подсказки в этой истории",()=>{
                if(off)story.Flags.RemoveWhere(k=>k.StartsWith("help.",StringComparison.Ordinal));
                else story.Flags.Add("help.off");
                shownTip=null;
                CloseSheet();
            });
        }
        Back();
    }
}
