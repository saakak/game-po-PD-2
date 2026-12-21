namespace LabyrinthOfAncients.Engine;

public sealed partial class Chronicle
{
    internal string TrustGreeting=>Reputation switch
    {
        <0=>"Вельт   ·   Слово дал, а караул прождал. Отнеси ребятам ягоды, они это запомнят.",
        >=10=>"Вельт   ·   Тебе уже оставляют записки по имени. Проверь новые печати.",
        >=3=>"Вельт   ·   Хорошо, когда на поручение идёт знакомый человек.",
        _=>"У доски можно читать все объявления. Срок и ответственность начинаются после подписи."
    };
    internal bool FollowJob(string key)
    {
        if(Battle!=null || key.Length!=0 && !OnJob(key) && !(key==LetterId && LetterAvailable && !LetterDone))return false;
        Tracking=key;
        return true;
    }
    internal bool SiteVisible(string id)=>id switch
    {
        "tracks"=>StepOf("search")==0,
        "tessa"=>StepOf("search")==1,
        "warnWest"=>StepOf("alarm") is 0 or 2,
        "warnEast"=>StepOf("alarm") is 0 or 1,
        "markWest"=>StepOf("facets") is 0 or 2,
        "markEast"=>StepOf("facets") is 0 or 1,
        _=>true
    };
    internal (string Place,string Task) Assignment(Notice n)
    {
        if(Ready(n))return (n.Board,$"Забери награду. Место сдачи — {n.TownBoard}.");
        int stage=StepOf(n.Key);
        switch(n.Key)
        {
            case "alarm":return (stage==1?"warnEast":"warnWest",stage==1?"Подними флажок на востоке Старой площади.":"Раскачай колокол на границе ремесленных рядов.");
            case "letter":return ("mentor","Доставь лекарство Эйре у колодца Велиса. Подтверждение отнеси в Тарву.");
            case "search":return stage==0?("tracks","Осмотри сломанный указатель к западу от рынка Тарвы."):
                ("tessa","Найди Тессу у северного моста на Медном тракте.");
            case "facets":return stage==3 ? ("irdenBoard","Восстанови третью грань у доски Ирдена."):
                stage==1?("markEast","Прочти восточную метку за рунным мостом."):("markWest","Прочти западную метку перед рунным мостом.");
            case "passage":return stage==0?("lookout","Сверни к северному мосту, одолей стрелка на Дозорной гряде."):
                ("grocer","Верни янтарь в сумку. Спросить у Миры в Тарве, 08:00–18:00.");
            case "hunt":return Get("victory.Hound")==Day?("home","Охота возобновится завтра. Переночуй дома.") :
                ("hunting","Южная тропа за медным мостом. Победи гончую и выйди через ворота.");
            case "kindness":
            case "greens":
                bool herb=n.Key=="greens";
                string material=herb && FreshLeaves==0?"Свежий звездолист":herb?Starleaf:"Ягоды";
                int have=herb?InkLeaves:Get("Ягоды");
                var plant=Trail.Shrubs.Where(p=>!Picked(p) && (!herb || Quality(p)==2 || Get("Сбор")>=3))
                    .MinBy(p=>Math.Abs(p.X-X)+Math.Abs(p.Y-Y));
                if(plant!=null)
                    return (plant.Id,$"{plant.Title}   ·   {material}. Для заказа {have}/2.");
                if(herb && Name=="Друид")return ("home","Выращивай звездолист на грядке дома. Ещё можно дождаться нового урожая на тракте.");
                if(herb && FreshLeaves>0 && MarketDay && HoursOpen==1 && Coins>=Offer(Goods.Single(c=>c.Name==Starleaf)))
                    return ("grocer","Докупи один лист у Миры или переночуй до нового урожая.");
                return ("home","Сегодня эти кусты пусты. Переночуй дома, чтобы собрать новый урожай.");
        }
        return (n.Board,n.Request);
    }
    internal (string Place,string Task)? CurrentJob()
    {
        if(FollowingLetter && LetterRoute() is {} trail)return (trail.Place,LetterTitle+"   ·   "+trail.Task);
        if(Tracking.Length==0 || !OnJob(Tracking) || InChambers)return null;
        if(Overseas)return ("pier",Notice.ByKey(Tracking).Title+"   ·   Вернись в Тарву на шхуне у западного пирса.");
        Notice job=Notice.ByKey(Tracking);
        var (place,task)=Assignment(job);
        if(Region=="Дом")
        {
            if(place=="home")return job.Key=="greens" && Garden && (!Watered || Ripe)
                ? ("garden","Зелёные чернила   ·   Загляни на грядку в своём доме.")
                :("sleep","Отдохни до утра. Сроки других заказов продолжают идти.");
            return ("street","Выйди из дома   ·   "+job.Title);
        }
        if(!Has("door") && X<56 && (place.StartsWith("briar.",StringComparison.Ordinal) || place=="hunting"))
            return ("door","Подними засов у восточной заставы Велиса.");
        int deadline=Job(job.Key)!.Deadline;
        string time=deadline>0?$"   ·   {Math.Max(0,deadline-Minutes)} мин.":"";
        return (place,job.Title+time+"   ·   "+task);
    }
    internal IEnumerable<Notice> Expiring(int delta)
    {
        foreach(var n in Notice.All)
            if(Job(n.Key) is { State:JobState.Active,Deadline:>0 } job && job.Deadline<=Minutes+delta)yield return n;
    }
}
