namespace LabyrinthOfAncients.Engine;

public sealed partial class Chronicle
{
    public CaveState? Battle { get; set; }
    internal int BasicDamage => 24+Level*2+BoltBonus+EquippedStats.Attack;
    public int BearMax => 36 + BearGrowth*2 + (Name=="Друид"?6*(Get("floor.spire")/5):0);
    // Appearance is derived from completed milestones, including for existing
    // saves. Changing a sprite must never replace, heal or level the companion.
    [System.Text.Json.Serialization.JsonIgnore]
    public int BearStage => Name!="Друид" ? 0 : Has("inlay") || Has("parcel.paid") || Has("mine.paid") ? 3 :
        Has("blade.paid") || Get("fed.count")>=3 ? 2 : BearGrowth>0 || Has("cave") ? 1 : 0;
    [System.Text.Json.Serialization.JsonIgnore]
    public string BearTitle => BearStage switch { 0=>"медвежонок",1=>"следопыт",2=>"защитник",_=>"страж чащи" };
    public string Technique => Name switch
    {
        "Мечник"=>"Блок щитом",
        "Друид"=>"Зов медвежонка",
        _=>"Боевой крюк"
    };

    public bool LearnFirst()
    {
        if(Name=="Друид" && !Has("cub.fed")) return false;
        if(!Flags.Add("awake")) return false;
        Gain(80);
        Rank=Math.Max(1,Rank);
        Add(Technique);
        return true;
    }

    public const int WatchPay=90;
    public bool TakeWatch() => !Has("watch.paid") && Flags.Add("watch.taken");
    public bool CollectBadge() => Has("watch.taken") && Has("cave") && Battle==null &&
        !Has("watch.paid") && Flags.Add("watch.badge");
    public bool DeliverBadge()
    {
        if(!Has("watch.taken") || !Has("watch.badge") || !Flags.Add("watch.paid")) return false;
        Flags.Remove("watch.badge");
        Coins+=WatchPay;
        Reputation+=3;
        Gain(50);
        return true;
    }

    public bool MayCertify => Rank==1 && Has("awake") && Has("watch.paid") && Has("blade.paid");

    public bool Certify()
    {
        if(!MayCertify) return false;
        Rank=2;
        return true;
    }

    public bool Engrave(Gear gear)
    {
        if(Rank<2 || !OwnWeapon(gear) || !gear.AllowsRune || gear.Durability<=0 ||
           gear.Rune!=0 || !Flags.Add("inlay")) return false;
        gear.Rune=1;
        return true;
    }

    public bool ReportVictory()
    {
        if(!Flags.Add("cave")) return false;
        Gain(120);
        Coins+=65;
        Add("Бронзовая бляха");Add("Медный лом",2);
        Energy-=25;
        if(Name=="Друид") BearGrowth++;
        return true;
    }
}
