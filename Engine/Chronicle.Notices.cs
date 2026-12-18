namespace LabyrinthOfAncients.Engine;

public enum JobState { Active, Paid, Failed }
public sealed class GuildJob
{
    public JobState State {get;set;}
    public int Deadline {get;set;}
    public int ResolvedDay {get;set;}
    public int Stage {get;set;}
    public int Wins {get;set;}
    public int Failures {get;set;}
}

internal sealed record Notice(string Key,string Board,string Title,string Author,string Request,string Reaction,
    int Level,string Equipment,int Money,int Xp,int Trust,int Limit=0,int MinRank=0,int MinTrust=int.MinValue,bool Daily=false)
{
    internal string Location => Board switch {"board"=>"Велис","tarvaBoard"=>"Тарва",_=>"Ирден"};
    internal string TownBoard => Board=="board"?"доска заказов Велиса":"доска "+(Board=="tarvaBoard"?"Тарвы":"Ирдена");
    internal string Prize=>$"{Chronicle.Money(Money)}   ·   +{Xp} опыта   ·   Репутация +{Trust}";
    internal int Penalty=>Key=="kindness"?0:Limit>0?2:1;
    internal static readonly Notice[] All=[
        new("kindness","board","Обед для караула","Повар Дей",
            "Принеси две обычные ягоды с Медного тракта. Я сам занесу их караульным. Оставь у доски на Старой площади.",
            "Дей   ·   В котле два десятка порций. Скажу дозору, кто выручил нас сегодня.",
            1,"Без боя, снаряжение не требуется",12,25,2,Daily:true),
        new("alarm","board","Тревога после звона","Нэра",
            "Нижний колокол разбудил квартал. Предупреди жильцов на западе и подними рыжий флажок на востоке. Вернись к доске до смены караула.",
            "Нэра   ·   Обе заставы ответили. Там, где мы подняли флаг, сегодня не пропал ни один человек.",
            5,"Без боя, пригодится навык следопыта",95,90,3,Limit:90),
        new("letter","tarvaBoard","Лекарство к рассвету","Аптекарь Веся",
            "Забери запечатанный свёрток с доски и передай Эйре у колодца Велиса. Подтверждение оставь здесь. Срок включает дорогу обратно.",
            "Веся   ·   Узел Эйры! Распустишь его — и весь квартал запахнет мятой. Спасибо, что донёс вовремя.",
            2,"Без боя. Успеешь пешком по главной дороге",65,60,2,Limit:260),
        new("search","tarvaBoard","Девушка с синим шарфом","Переплётчик Иво",
            "Моя дочь Тесса несла почту из Тарвы. Последнее письмо нашли у сломанного указателя к западу от рынка. Проверь след и вернись к доске с вестью.",
            "Иво   ·   Пишет, что досчитает уцелевшие письма и вернётся. Она всегда начинает письмо с погоды. Значит, уже не боится.",
            2,"Поиск на Медном тракте, бой не обязателен",70,80,2),
        new("greens","tarvaBoard","Зелёные чернила","Мира",
            "Нужны два звездолиста с кустов у дороги. Подойдут и домашние. Принеси их сюда, пока я не испортила ещё одну партию этикеток.",
            "Мира   ·   Теперь и в темноте видно, где соль, а где сахар. А с тебя сегодня ни одной медной за пробу.",
            3,"Навык сбора поможет найти редкие листья",43,44,1,MinTrust:1,Daily:true),
        new("hunt","board","Тень на привале","Старший патруля",
            "Останови гончую на южной тропе за первым мостом. Требуется собственная победа после принятия заказа. Вернись к доске Велиса.",
            "Патруль   ·   Только что с юга пришла повозка без охраны. Эти колёса звучат лучше всякой музыки.",
            4,"Прочная куртка и личное оружие. Гончая достаёт вблизи",58,70,2,MinRank:1,MinTrust:1,Daily:true),
        new("passage","irdenBoard","Одинокий огонёк","Фонарщик Орс",
            "На Дозорной гряде стрелок гасит дорожные огни. Прими заказ, победи его у северной тропы и доставь янтарную бусину к доске Ирдена.",
            "Орс   ·   Каждый фонарь горит в память о вернувшемся путнике. Я поставил твой на повороте к мосту.",
            12,"Нужны ранг C, броня и оружие с руной. Держись в тени камней",86,110,3,MinRank:3,MinTrust:6,Daily:true),
        new("facets","irdenBoard","Три грани","Рунница Сена",
            "Изучи две старые метки у рунного моста. Впиши пропущенную третью грань в Ирдене. Разберём оттиски у доски.",
            "Сена   ·   Верно. На обеих табличках один знак, повёрнутый к реке. В башне об этом давно спорили.",
            7,"Два берега, без боя. Снаряжение не требуется",104,100,3,MinRank:2,MinTrust:4)
    ];
    internal static Notice ByKey(string key)=>All.First(n=>n.Key==key);
    internal static readonly Landmark[] Places=[
        new("Долина",98,27,"tarvaBoard","Тарва · Доска гильдии"),
        new("Долина",171,25,"irdenBoard","Ирден · Доска гильдии"),
        new("Долина",81,25,"tracks","Сломанный указатель"),
        new("Долина",78,15,"tessa","Почтальон Тесса"),
        new("Долина",30,24,"warnWest","Колокол ремесленного квартала"),
        new("Долина",51,27,"warnEast","Сигнальный флажок"),
        new("Долина",129,24,"markWest","Западная метка на камне"),
        new("Долина",138,26,"markEast","Восточная метка на камне")
    ];
    internal static bool IsSite(int x,int y)=>Places.Any(p=>p.X==x && p.Y==y);
}

public sealed partial class Chronicle
{
    public Dictionary<string,GuildJob> Contracts {get;set;}=new();
    public string Tracking {get;set;}="";
    internal string? TimeNotice {get;set;}
    internal GuildJob? Job(string key)=>Contracts.GetValueOrDefault(key);
    internal bool OnJob(string key)=>Job(key)?.State==JobState.Active;
    internal int StepOf(string key)=>OnJob(key)?Job(key)!.Stage:-1;
    internal static string ClockTime(int minutes)=>$"день {minutes/1440+1}, {minutes/60%24:00}:{minutes%60:00}";
    internal void Elapse(int minutes)
    {
        if(minutes<0)throw new ArgumentOutOfRangeException(nameof(minutes));
        Minutes=checked(Minutes+minutes);
        SettleDeadlines();
    }
    internal void SettleDeadlines()
    {
        if(Contracts.Count==0)return;
        foreach(var (id,job) in Contracts)
        {
            if(job.State!=JobState.Active || job.Deadline==0 || Minutes<job.Deadline)continue;
            var order=Notice.ByKey(id);
            if(Fail(order))
                TimeNotice=string.IsNullOrEmpty(TimeNotice)?$"Срок «{order.Title}» истёк. Репутация −{order.Penalty}.":
                    $"Истекли сроки заказов. Подробности в журнале. Репутация {Reputation}.";
        }
    }

    private bool Fail(Notice order)
    {
        if(!OnJob(order.Key))return false;
        var job=Job(order.Key)!;
        job.State=JobState.Failed;
        job.ResolvedDay=Day;
        job.Failures++;
        Reputation-=order.Penalty;
        if(Tracking==order.Key)Tracking="";
        return true;
    }

    internal bool Decline(Notice order) => Battle==null && Notice.All.Contains(order) && Fail(order);

    internal string? Unavailable(Notice n)
    {
        if(n.MinRank>Rank)return "Требуется ранг "+(n.MinRank switch {3=>"C",2=>"D",_=>"E"});
        if(n.MinTrust>Reputation)return $"Нужна репутация {n.MinTrust}. Помоги караулу в Велисе.";
        if(n.Key=="alarm" && !HeardCall)return "Велис поднимет тревогу после сигнала под площадью";
        if(n.Key=="passage" && Get("victory.Lookout")==Day)return "На гряде сегодня тихо. Следующая смена завтра";
        if(n.Key=="hunt" && Get("victory.Hound")==Day)return "Гончая уже повержена. Новая охота завтра";
        if(Job(n.Key) is {} job)
        {
            if(job.State==JobState.Active)return "Уже в работе";
            if(job.State==JobState.Paid && !n.Daily)return "Заказ сдан";
            if(job.ResolvedDay>=Day)return "Следующая заявка завтра";
        }
        return null;
    }
    private bool AtBoard(Notice n)
    {
        var p=n.Board=="board"?new Landmark("Долина",46,22,"board","Доска заказов"):Notice.Places.Single(p=>p.Id==n.Board);
        return Trail.Nearby(this,p);
    }

    internal int JobMinutes(Notice order)=>order.Limit<=0 ? 0:order.Limit+(Wears("hourglass")?30:0);
    internal bool Sign(Notice order)
    {
        if(!Notice.All.Contains(order) || !AtBoard(order) || Unavailable(order)!=null)return false;
        var prev=Job(order.Key);
        Contracts[order.Key]=new GuildJob
        {
            Deadline=order.Limit==0?0:Minutes+JobMinutes(order),
            Wins=prev?.Wins??0,Failures=prev?.Failures??0
        };
        Tracking=order.Key;
        return true;
    }
    internal bool GiveLetter(System.Windows.Point eira)
    {
        SettleDeadlines();
        if(Battle!=null || Region!="Долина" || StepOf("letter")!=0 ||
            (new System.Windows.Point(X,Y)-eira).Length>=1.9 || eira.X is <3 or >16 || eira.Y is <16 or >27)return false;
        Job("letter")!.Stage=1;
        return true;
    }
    internal bool RecordStep(string key,string target)
    {
        SettleDeadlines();
        if(Battle!=null || !OnJob(key) || Region!="Долина")return false;
        var job=Job(key)!;
        if(!Notice.Places.Any(p=>p.Id==target && InReachOf(p.Id,p.X,p.Y)))return false;
        int next=(key,target,job.Stage) switch
        {
            ("search","tracks",0)=>1,("search","tessa",1)=>2,
            ("alarm","warnWest",_)=>job.Stage|1,("alarm","warnEast",_)=>job.Stage|2,
            ("facets","markWest",_)=>job.Stage|1,("facets","markEast",_)=>job.Stage|2,
            ("facets","irdenBoard",3)=>4,
            _=>job.Stage
        };
        if(next==job.Stage)return false;
        job.Stage=next;
        return true;
    }
    internal bool Ready(Notice n) => OnJob(n.Key) && n.Key switch
    {
        "kindness"=>Get("Ягоды")>=2, "greens"=>Get("Звездолист")>=2,
        "passage"=>StepOf(n.Key)==1 && Get("Янтарь")>0,
        "letter" or "hunt"=>StepOf(n.Key)==1,"search"=>StepOf(n.Key)==2,
        "alarm"=>StepOf(n.Key)==3,"facets"=>StepOf(n.Key)==4,_=>false
    };
    internal bool PayJob(Notice order)
    {
        SettleDeadlines();
        if(!Notice.All.Contains(order) || !AtBoard(order) || !Ready(order))return false;
        var job=Job(order.Key)!;
        if(order.Key=="passage")Add("Янтарь",-1);
        if(order.Key=="kindness")Add("Ягоды",-2);
        if(order.Key=="greens"){Add("Звездолист",-2);Add("Вяленые груши");}
        job.State=JobState.Paid;
        job.ResolvedDay=Day;
        job.Wins++;
        Reputation+=order.Trust;
        Coins+=order.Money;
        Gain(order.Xp);
        if(order.Key=="facets"){Add("Кварц",2);CraftPoints++;}
        if(Tracking==order.Key)Tracking="";
        return true;
    }
}
