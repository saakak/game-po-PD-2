namespace LabyrinthOfAncients.Engine;

internal static class Trail
{
    internal static readonly Landmark[] Shrubs=[
        new("Долина",61,27,"briar.west","Куст у заставы"),
        new("Долина",76,24,"briar.mill","Заросли за мостом"),
        new("Долина",121,27,"briar.mine","Куст рудокопа"),
        new("Долина",143,24,"briar.rune","Листья у рунного моста"),NorthBank.Orchard];
    internal static readonly Landmark[] Anchors=[
        new("Долина",67,20,"rope.west","Утёс у пещеры"),
        new("Долина",73,20,"rope.east","Восточный утёс")];
    internal static bool RopeSpan(int x,int y)=>x is >=68 and <=72 && y==20;
    internal static bool Approach(int x,int y)=>Shrubs.Concat(Anchors).Any(s=>s.X==x && s.Y==y);
    internal static bool Nearby(Chronicle s,Landmark place) => s.Battle==null && s.Region==place.Region &&
        (s.X-place.X)*(s.X-place.X)+(s.Y-place.Y)*(s.Y-place.Y)<1.9*1.9;
}

public sealed partial class Chronicle
{
    internal bool Garden=>Name=="Друид" && Battle==null && Region=="Дом";
    internal bool Sprouting=>Has("plant");
    internal int Ripens=>Get("garden.ready");
    internal bool Watered=>Ripens>0;
    internal bool Ripe=>Sprouting && Watered && Minutes>=Ripens;
    internal int GardenStage=>!Sprouting?0:!Watered?1:Ripe?3:2;
    internal int HarvestCount=>Has("garden.rich")?4:2;
    internal bool StartGarden()
    {
        if(!Garden || !Flags.Add("garden.gift"))return false;
        Add("Семена",2);Add("Перегной");
        return true;
    }
    internal bool Sow()
    {
        if(!Garden || Sprouting || Get("Семена")<=0)return false;
        Add("Семена",-1);Flags.Add("plant");
        return true;
    }
    internal bool Water()
    {
        if(!Garden || !Sprouting || Watered)return false;
        Values["garden.ready"]=Minutes+180;
        return true;
    }
    internal bool Fertilise()
    {
        if(!Garden || !Sprouting || Ripe || Get("Перегной")<=0 || !Flags.Add("garden.rich"))return false;
        Add("Перегной",-1);
        return true;
    }
    internal bool Harvest()
    {
        if(!Garden || !Ripe)return false;
        Add("Звездолист",HarvestCount);Add("Ягоды",2);Add("Семена");
        Flags.Remove("plant");Flags.Remove("garden.rich");Values.Remove("garden.ready");
        if(Flags.Add("harvest.first"))Gain(30);
        return true;
    }
    internal bool FeedBear(string food)
    {
        if(!Garden || !Has("cub.fed") || Get("fed.day")==Day || food is not ("Спелые ягоды" or "Звездолист") ||
            Get(food)<1 || BearHp<=0 || Get("fed.count")>=3 && BearHp>=BearMax)return false;
        Add(food,-1);
        Values["fed.day"]=Day;
        if(Get("fed.count")<3){Add("fed.count");BearGrowth++;}
        BearHp=Math.Min(BearMax,BearHp+10);
        return true;
    }

    internal int Quality(Landmark plant) => (Day+Array.IndexOf(Trail.Shrubs,plant)+1)%3;
    internal bool Picked(Landmark plant)=>Get("picked."+plant.Id)==Day;
    internal int GatheringYield=>2+(Wears("gather")?1:0)+Get("Сбор")/2;
    internal bool Gather(Landmark plant)
    {
        if(!Trail.Shrubs.Contains(plant) || !Trail.Nearby(this,plant) || Picked(plant))return false;
        Values["picked."+plant.Id]=Day;
        Add("Ягоды",GatheringYield);
        if(Quality(plant)==2 || Get("Сбор")>=3) Add("Звездолист",Wears("silk") ? 2:1);
        if(Quality(plant)>0 || Get("Сбор")>=1) Add("Спелые ягоды");
        if(Get("Сбор")>=5)Add("Спелые ягоды");
        if(Flags.Add("found."+plant.Id)) Gain(15);
        return true;
    }

    internal bool HookBench=>Name=="Крюкарь" && Has("awake") && Region=="Дом" && Battle==null;
    internal int HookReach=>Name=="Крюкарь" && Has("hook.reel")?6:5;
    internal int BoltBonus=>Name=="Крюкарь" && Has("hook.bolts")?2:0;
    internal bool HookLesson()
    {
        if(!HookBench || !Flags.Add("hook.practice"))return false;
        Gain(20);
        return true;
    }
    internal bool TuneHook(bool reel)
    {
        string resource=reel?"Медный лом":"Янтарь";
        int units=reel?2:1;
        if(!HookBench || !Has("hook.practice") || Get(resource)<units || Get("Железо")<1 ||
            !Flags.Add(reel?"hook.reel":"hook.bolts"))return false;
        Add(resource,-units);Add("Железо",-1);
        return true;
    }
    internal bool SetRope()
    {
        if(HookReach<6 || !Trail.Anchors.Any(p=>Trail.Nearby(this,p)) || !Flags.Add("rope.bridge"))return false;
        Gain(35);
        return true;
    }
}
