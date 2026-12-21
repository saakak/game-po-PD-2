using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine;

// Values are part of the v1 save schema. A missing value denotes the main story.
public enum EncounterId { None=0,Hound=1,Lookout=2,Festival=3,Postern=4,Challenge=5,Cartguard=6,Windwatch=7,CopperThieves=8,RuneThieves=9 }
internal sealed record Excursion(EncounterId Id,string Name,string Foe,EnemyType Kind,string Advice,int Level,
    int Cost,int Health,int Attack,int Range,int Layout,bool Flip,int Purse,int Xp,string Spoils)
{
    internal static readonly Excursion[] Events=[
        new(EncounterId.Hound,"Южный привал","Гончая оврага",EnemyType.ShadowHound,
            "После прыжка гончая бьёт одну клетку. Возьми лёгкую броню. Для обхода держись центрального моста.",4,12,98,12,1,1,false,20,55,"Волчий клык"),
        new(EncounterId.Lookout,"Дозорная гряда","Стрелок без тени",EnemyType.ChthonicArcher,
            "Стрела летит поперёк тропы. Камни спасают от выстрела. Возьми оружие дозора. Свободный обход по главному тракту.",7,18,139,14,4,2,true,27,70,"Янтарь"),
        new(EncounterId.Festival,"Круг Велиса","Капитан Ланн",EnemyType.BoneHoplite,
            "Учебный поединок. Ланн предупреждает о взмахе посохом. Уйди с красной полосы или защити клетку. Прочность снаряжения сохранится.",2,0,85,9,2,0,false,15,42,"Медный лом"),
        new(EncounterId.Postern,"Затерянная почта","Собиратель писем",EnemyType.OssuaryCaller,
            "Знаки печатей расходятся крестом. После половины здоровья сторожа берегись всех соседних клеток. Надень кольчугу. С собой нужен свет.",6,25,176,15,3,3,false,65,112,"Парусная нить"),
        new(EncounterId.Challenge,"Зал испытаний","Айра, эхо рун",EnemyType.DuskSeraph,
            "Айра предугадывает повтор. Следующий выстрел впятеро слабее, второй блок подряд не даёт контрудара. Смени приём или шагни. Возьми броню и оружие с руной. Айра растёт вместе с твоим уровнем.",12,24,205,18,3,2,false,44,130,"Кварц"),
        new(EncounterId.Cartguard,"Разбитый обоз","Рыцарь без герба",EnemyType.CursedKnight,
            "Двое у повозки. Отведи рыцаря от стрелка, камни прикроют от стрел.",4,10,84,10,1,1,false,17,50,"Железо"),
        new(EncounterId.Windwatch,"Караул ветров","Эхо дозорного",EnemyType.EchoWraith,
            "Латник прикрывает духа. Уйди с линии выстрела и обойди его за камнями.",7,14,109,13,3,2,true,23,70,"Кварц"),
        new(EncounterId.CopperThieves,"Разбойники у костра","Вожак в красном",EnemyType.Highwayman,
            "Вожак с саблей идёт первым. За ним стрелок. Прячься за валунами или обойди стоянку.",4,11,81,12,1,1,true,19,57,"Кожа"),
        new(EncounterId.RuneThieves,"Засада на тракте","Серая Тетива",EnemyType.Poacher,
            "Сначала сбей прицел лучнице. Её напарник у моста опасен вблизи. Можно пройти мимо.",7,15,94,14,5,2,false,24,76,"Железо")
    ];
    internal static readonly Landmark[] Places=[
        new("Долина",77,34,"hunting","Южный привал · Гончая"),
        new("Долина",142,14,"lookout","Дозорная гряда"),
        new("Долина",39,28,"festival","Турнир на Старой площади"),
        new("Долина",83,14,"mailNorth","Тайная почта · Северный лаз"),
        new("Долина",83,36,"mailSouth","Тайная почта · Южный ход"),
        new("Долина",177,26,"challenge","Ирден · Зал испытаний")
    ];
    internal static EncounterId ForSite(string id) => id switch
    {
        "hunting"=>EncounterId.Hound, "lookout"=>EncounterId.Lookout, "festival"=>EncounterId.Festival,
        "mailNorth" or "mailSouth"=>EncounterId.Postern, "challenge"=>EncounterId.Challenge,
        _ when id.StartsWith("trail.",StringComparison.Ordinal) && RoadThreat.ById.TryGetValue(id,out var camp)=>camp.Event,
        _=>EncounterId.None
    };
    internal static Excursion ById(EncounterId id)=>Events.Single(e=>e.Id==id);
    internal bool OnHighway=>Id is EncounterId.Cartguard or EncounterId.Windwatch or EncounterId.CopperThieves or EncounterId.RuneThieves;
    internal bool IsOutdoor=>OnHighway || Id is EncounterId.Hound or EncounterId.Lookout or EncounterId.Festival;
    internal bool Boss=>Id is EncounterId.Challenge or EncounterId.Postern;
    internal bool Repeatable=>!OnHighway && Id!=EncounterId.Postern;
    internal static bool IsClearing(int x,int y)=>x is >=76 and <=78 && y is >=33 and <=36 ||
        x is >=82 and <=84 && y is 14 or 15 or 35 or 36 || x is >=141 and <=143 && y is >=13 and <=15;
    internal EnemyBase CreateEnemy(int level)
    {
        var opponent=EnemyFactory.CreateMob(Kind,0);
        opponent.Name=Foe;
        int mastery=Math.Max(0,level-Level);
        opponent.BaseStats.MaxHp=Health+mastery*(Id==EncounterId.Challenge?8:Id==EncounterId.Festival?4:2);
        opponent.BaseStats.Damage=Attack+mastery/(Id==EncounterId.Challenge?3:6);
        opponent.BaseStats.AttackRange=Range;
        opponent.CurrentHp=opponent.EffectiveMaxHp;
        return opponent;
    }
}

public sealed partial class Chronicle
{
    internal bool ExcursionVisible(string place) => place switch
    {
        "mailNorth"=>Job("search")?.Wins>0 || Has("postern.open"),
        "mailSouth"=>Has("postern.open"),
        _=>true
    };
    internal bool Completed(Excursion e)=>Get("victory."+e.Id)>0;
    internal bool Closed(Excursion e) => e.Repeatable ? Get("victory."+e.Id)==Day:Completed(e);
    internal int EntryPrice(Excursion e)=>Get("ticket."+e.Id)==Day?0:ExpeditionCost(e.Cost);
    internal string? Refusal(Excursion e)
    {
        if(Battle!=null)return "Сначала закончи предыдущий бой.";
        if(!Has("awake"))return "Пройди испытание Эйры у колодца Велиса.";
        if(e.OnHighway && Closed(e))return "Стоянка в безопасности. Награда уже получена.";
        if(Closed(e))return e.Repeatable?"Победа сегодня уже засчитана. Следующая встреча завтра.":"Подземелье пройдено. Южный ход открыт.";
        if(e.Id==EncounterId.Festival && Hour is <8 or >=18)return "Сегодняшняя смена закрыта. Турнир проходит ежедневно с 08:00 до 18:00.";
        if(e.Id==EncounterId.Postern && Job("search")?.Wins is not >0)return "Тесса знает, где спрятан фонарь. Выполни её поручение в Тарве.";
        if(e.Id==EncounterId.Challenge && Rank<3)return "Нужен подтверждённый ранг C. Спроси Вельта в Велисе.";
        if(Name=="Друид" && BearHp<=0)return "Морош ранен. Отдохни в постели или на постоялом дворе.";
        if(e.Cost>0 && (Has("spent") || Energy<EntryPrice(e)))return "Перед вылазкой нужен сон. Рядом есть постоялый двор, дома можно поспать бесплатно.";
        return null;
    }
    private bool NearEvent(Excursion e)=>e.OnHighway ?
        Road is {} road && RoadThreat.VisibleCamps(this,road).Any(camp=>camp.Event==e.Id && camp.Nearby(this)) :
        Excursion.Places.Any(p=>Excursion.ForSite(p.Id)==e.Id && ExcursionVisible(p.Id) && Trail.Nearby(this,p));
    internal CaveEncounter? BeginExcursion(Excursion e)
    {
        if(!Excursion.Events.Contains(e) || !NearEvent(e) || Refusal(e)!=null)return null;
        int cost=EntryPrice(e);
        var encounter=new CaveEncounter(this,trip:e.Id);
        Values["ticket."+e.Id]=Day;
        Energy-=cost;
        return encounter;
    }

    internal bool FinishExcursion(CaveEncounter f)
    {
        if(!ReferenceEquals(Battle,f.State) || f.Trip is not {} e || !f.CanExit ||
            Battle.Hp<=0 || !Battle.AllDefeated || Closed(e) || Get("ticket."+e.Id)!=Day)return false;
        Values["victory."+e.Id]=Day;
        Add("wins."+e.Id);
        Coins+=e.Purse;
        Gain(e.Xp);
        Add(e.Spoils);
        if(e.Id!=EncounterId.Festival)WearOut();
        if(e.Id==EncounterId.Lookout && OnJob("passage"))Job("passage")!.Stage=1;
        if(e.Id==EncounterId.Hound && OnJob("hunt"))Job("hunt")!.Stage=1;
        if(e.Id==EncounterId.Festival && Get("wins.Festival")==1)Reputation++;
        if(e.Id==EncounterId.Postern)
        {
            Flags.Add("postern.open");
            Add("Перламутр");
        }
        if(e.Id==EncounterId.Challenge)CraftPoints++;
        return true;
    }

    internal bool ThroughPost(string source)
    {
        string dest=source=="mailNorth"?"mailSouth":"mailNorth";
        if(!Has("postern.open") || source is not ("mailNorth" or "mailSouth") ||
            !Trail.Nearby(this,Excursion.Places.Single(p=>p.Id==source)))return false;
        var target=Excursion.Places.Single(p=>p.Id==dest);
        X=target.X;Y=target.Y+(dest=="mailSouth"?-1:1);
        Elapse(6);
        return true;
    }

    internal bool Promote(int expected)
    {
        if(Battle!=null || Rank!=expected || !NextBadge().Ready || Region!="Долина" ||
            !InReachOf("guild",42,27))return false;
        Rank++;
        return true;
    }
}
