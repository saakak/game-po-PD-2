using System.Windows;
using System.Windows.Media;
using LabyrinthOfAncients.Persistence;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private bool helpOpen;
    private string? shownTip;

    private string SteeringHelp=>settings.Walking switch
    {
        WalkingMode.Click=>"Нажми на землю для пути в точку.",
        WalkingMode.Hold=>"Удерживай ЛКМ и веди курсор.",
        _=>"Нажми на землю или зажми ЛКМ и веди курсор."
    };

    private string TechniqueHelp=>story.Name switch
    {
        "Мечник"=>"Под красным замахом нажми Q. Щит ослабит удар и ответит врагу.",
        "Крюкарь"=>"Нажми Q и выбери врага по прямой. Тяни его на шипы.",
        _=>"Морош атакует сам. Q отзывает и возвращает его. Раны лечит сон."
    };

    // A profile owns the tips it has dismissed. A new stage replaces the
    // previous card immediately, even when a save is loaded mid-combat.
    private string? TipKey()
    {
        if(showing || story.InPassage || story.Has("help.off"))return null;
        if(fight is {} f)
        {
            if(f.Won)return f.Dungeon!=null && !f.State.ChestTaken?"help.loot":"help.exit";
            if(f.WindingUp)return "help.threat";
            if(f.Group && f.State.Turn<2)return "help.group";
            return f.State.Turn<2?"help.battle":null;
        }
        if(story.Region=="Дом" && !story.Has("awake"))return story.Name=="Друид" && !story.Has("cub.fed")?"help.cub":"help.home";
        if(story.Overseas || story.InChambers)return null;
        if(!story.Has("awake"))return story.Name=="Друид" && !story.Has("cub.fed")?"help.return":"help.eira";
        if(!story.Has("watch.taken"))return "help.board";
        if(!story.Has("cave"))return "help.road";
        if(!story.Has("watch.paid"))return "help.guild";
        if(!story.Has("blade.taken"))return "help.level";
        if(!story.Has("blade.paid"))return story.OrderBlade==null ? "help.forge":"help.leta";
        if(story.Rank<2 && story.Region=="Долина" &&
            (story.X is >=33 and <55 || story.X is >=140 and <151))return "help.rank";
        return null;
    }

    private (ImageSource Icon,string Title,string Body) Tip(string key)=>key switch
    {
        "help.cub"=>(HudArt.Paw,"Морош голоден","Нажми «К цели». Выбери корм у миски."),
        "help.home"=>(HudArt.House,"Твой дом",SteeringHelp+"\nWASD   ·   Идти      F   ·   Действие"),
        "help.return"=>(HudArt.Paw,"Сначала к Морошу","Морош проголодался. Вернись в дом и покорми его в уголке героя."),
        "help.eira"=>(HudArt.Steps,"Первая встреча","Нажми на Эйру или «К цели»."),
        "help.board"=>(HudArt.Order,"Заказ гильдии","J   ·   Журнал и маршруты.\nПросмотр заказа бесплатный."),
        "help.road"=>(HudArt.Map,"Дорога к пещере","M   ·   Карта. Подними засов и выбирай пещеру."),
        "help.group"=>(HudArt.Sword,"Группа врагов","Наведи на врага или красную клетку. Победи всю группу."),
        "help.battle"=>(HudArt.Sword,"Твой ход","Белая точка   ·   Шаг\nВраг   ·   Удар\nКрасное   ·   Опасность"),
        "help.threat"=>(story.Name switch {"Мечник"=>HudArt.Shield,"Друид"=>HudArt.Paw,_=>HudArt.Hook},
            "Угроза",TechniqueHelp),
        "help.loot"=>(HudArt.Chest,"Находка","Нажми на сундук, затем F. Можно сразу к вратам."),
        "help.exit"=>(HudArt.Steps,"Открытые врата","Нажми на арку, затем F для выхода."),
        "help.guild"=>(HudArt.Coins,"Получи награду","Жетон у тебя. Вернись к Вельту в гильдию Велиса. Нажми J, чтобы узнать, где он сейчас."),
        "help.level"=>(HudArt.Rune,"Первое улучшение","В меню K выбери навык. Можно освоить его через упражнение. Следующий заказ на доске — «Клинок Леты»."),
        "help.forge"=>(HudArt.Forge,"У кузнеца","Торн живёт к востоку от колодца. Пройди его урок и выбери «Ритм кузницы» или обычную ковку."),
        "help.leta"=>(HudArt.Book,"Готовый клинок","Отнеси клинок Лете в архив. Личное оружие надевается через рюкзак I."),
        _=>(HudArt.Crown,"Ранг гильдии","Вельт в Велисе выдаст ранг D за два заказа. С ним пустят в Ирден.")
    };

    private void RefreshTip()
    {
        var key=TipKey();
        if(shownTip!=key)
        {
            if(shownTip!=null && !showing)story.Flags.Add(shownTip);
            shownTip=key;
            if(key!=null && !story.Has(key))
                (TipIcon.Source,TipTitle.Text,TipBody.Text)=Tip(key);
        }
        bool show=key!=null && !story.Has(key);
        double width=fight==null ? 264 : Math.Min(264,(Viewport.ActualWidth-Cell*12)/2-25);
        if(show && width>=202 && Viewport.ActualHeight>=370)
        {
            if(FirstSteps.MaxWidth!=width)FirstSteps.MaxWidth=width;
            FirstSteps.Visibility=Visibility.Visible;
        }
        else FirstSteps.Visibility=Visibility.Collapsed;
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
                Row("Ходьба   ·   мышь, WASD или стрелки",SteeringHelp+" Можно идти по диагонали. В меню Esc → «Звук и настройки» можно сменить режим мыши. Клавиши прерывают автоматический путь.");
                Row("F   ·   действие рядом","Щёлкни по человеку или двери для подхода либо подойди и нажми F. «К цели» ведёт к следующему шагу журнала. Во время движения та же кнопка останавливает героя.");
                Row("J   ·   заказы     /     M   ·   карта     /     L   ·   летопись","На карте выбери знак для маршрута или свободное место для своей метки. Ищи арки вдоль дорог. Для поездки за море иди на юг от рынка Тарвы к Таль.");
                break;
            case 1:
                Row("Шаг, удар или приём","Щёлкни по доступной точке или по врагу. Красная область предупреждает об ударе на следующем ходу. Шипы ранят и врагов.");
                Row("Q   ·   "+story.Technique,TechniqueHelp+" Сначала пройди испытание Эйры у колодца. С шестого уровня в K можно изучить приём E.");
                Row("После боя","Нажми на сундук или выход. Герой подойдёт за один клик. Рядом нажми F или выбери объект ещё раз. Если энергия закончилась, отдохни дома или на постоялом дворе.");
                break;
            case 2:
                Row("K   ·   очки развития","За уровень даётся очко. Выбери основы, тактику или путешествия. Упражнение и прямое изучение дают одну ступень за одно очко.");
                Row("I   ·   снаряжение и кошелёк","Надевай вещи из рюкзака. Повреждённую экипировку чинит Лиан в Тарве. Одна золотая стоит 10 серебряных или 300 медных.");
                Row("Ранг и доверие","Прими заказ на доске и сдай его указанному человеку. Просмотр безопасен. Два первых заказа подтверди у Вельта, чтобы получить ранг D.");
                break;
            default:
                Row("Велис   ·   Торн","Сначала встреться с Эйрой. Затем пройди урок кузнеца. В кузнице можно вручную выковать заказ и своё оружие или сразу оплатить обычную работу.");
                Row("Тарва и Ирден","После сдачи клинка и получения ранга D спроси о ремесле в лавке Миры, мастерской Лиана или у Сены. В книге мастеров есть путь к каждому наставнику.");
                Row("Смена профессии","Сделанные предметы останутся. Все свободные и вложенные очки ремесла делятся пополам с округлением вниз. Уровень и боевые приёмы сохраняются.");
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
