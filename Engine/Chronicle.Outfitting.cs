namespace LabyrinthOfAncients.Engine;

// Only data in the bag, flags and resource ledger is persisted. Recipes are
// looked up by stable id. A confirmation holds exact item IDs, never list indices.
internal sealed record Blueprint(string Id,string Title,string Slot,int Tier,int Power,
    (string Item,int Count)[] Materials,string[] Parts,int Attack=0,int Health=0,int Energy=0,
    int Price=0,bool Rune=false,bool Unique=false,string Requires="")
{
    internal string? ReturnMaterial=>Slot!=Chronicle.WeaponSlot || Materials.Length==0?null:
        Materials.Any(m=>m.Item=="Уголь")?"Уголь":Materials[^1].Item;

    internal string Effects()
    {
        int attack=Attack+(Slot==Chronicle.WeaponSlot?Power:0),life=Health+(Slot==Chronicle.CoatSlot?Power:0);
        var effects=new List<string>();
        if(attack>0)effects.Add($"Урон +{attack}");
        if(life>0)effects.Add($"Здоровье +{life}");
        if(Energy>0)effects.Add($"Запас энергии +{Energy}");
        if(Extra.Length>0)effects.Add(Extra);
        return string.Join("   ·   ",effects);
    }
    internal string Extra=>Id switch
    {
        "gather"=>"Дополнительная ягода при сборе",
        "bell"=>"Скидка ещё 5% на товары Миры",
        "fleece"=>"Шипы наносят на 3 урона меньше герою и Морошу",
        "plate"=>"Первый удар без блока слабее на 3",
        "twin"=>"Урон приёма E +8",
        "hourglass"=>"На 30 минут больше для срочных поручений при подписании",
        "glow"=>"Перезарядка E короче на ход, минимум один ход",
        "silk"=>"Дополнительный звездолист при удачном сборе",
        _=>Legend.Rule(Id)
    };
    internal string NameFor(Chronicle hero) => Slot==Chronicle.WeaponSlot?Title+" · "+hero.PersonalWeapon:Title;
}

// The combat model and the bag preview count the same modifiers, including
// the rune on the actual instance. Comparing items must not mutate the hero.
internal readonly record struct GearStats(int Attack,int Health,int Energy)
{
    internal static GearStats Of(Gear? item)
    {
        if(item is not {Durability:>0})return default;
        var plan=Outfitting.Profile(item);
        if(plan?.Slot!=item.Slot)plan=null;
        int attack=plan?.Attack??0,hp=plan?.Health??0,energy=plan?.Energy??0;
        switch(item.Slot)
        {
            case Chronicle.WeaponSlot:attack+=item.Bonus;break;
            case Chronicle.CoatSlot:hp+=(plan?.Power??0)+3*item.Lining+2*item.Rune;break;
            case Chronicle.CharmSlot:energy+=3*item.Rune;break;
        }
        return new(attack,hp,energy);
    }
    public static GearStats operator +(GearStats a,GearStats b)=>new(a.Attack+b.Attack,a.Health+b.Health,a.Energy+b.Energy);
    public static GearStats operator -(GearStats a,GearStats b)=>new(a.Attack-b.Attack,a.Health-b.Health,a.Energy-b.Energy);
}

internal static class Outfitting
{
    internal static readonly Blueprint[] Plans=[
        new("quilt","Стёганка возчика",Chronicle.CoatSlot,1,7,[("Полотно",2),("Кожа",1)],[],Price:46),
        new("guard","Кольчуга дозора",Chronicle.CoatSlot,1,11,[("Железо",2),("Уголь",1),("Кожа",1)],[],Price:60),
        new("sail","Куртка лоцмана",Chronicle.CoatSlot,2,12,[("Парусная нить",2),("Полотно",1)],["quilt"],Energy:12),
        new("shell","Панцирь отлива",Chronicle.CoatSlot,2,18,[("Перламутр",2),("Лунная соль",1)],["guard"],Requires:"chart.paid"),
        new("ember","Кираса литейщика",Chronicle.CoatSlot,2,16,[("Железо",2),("Кварц",2)],["guard"],Attack:2,Requires:"mine.paid"),
        new("mantle","Мантия двух берегов",Chronicle.CoatSlot,3,24,[("Кварц",2),("Лунная соль",1)],["sail","shell"],Attack:2,Energy:15,Unique:true,Requires:"chart.paid"),
        new("gather","Лист крушины",Chronicle.CharmSlot,1,0,[("Янтарь",1),("Полотно",1)],[],Energy:6,Price:38),
        new("bell","Медный колокольчик",Chronicle.CharmSlot,1,0,[("Уголь",1),("Медный лом",2)],[],Health:5,Price:30),
        new("claw","Клык с тракта",Chronicle.CharmSlot,1,0,[("Волчий клык",1),("Кожа",1)],[],Attack:2,Price:52),
        new("coil","Катушка штурмана",Chronicle.CharmSlot,2,0,[("Парусная нить",2),("Кварц",1)],["bell"],Attack:1,Energy:16),
        new("leaves","Ветвь рассвета",Chronicle.CharmSlot,2,0,[("Кварц",2),("Звездолист",2)],["gather"],Health:14,Energy:8,Rune:true),
        new("crest","Печать прилива",Chronicle.CharmSlot,3,0,[("Перламутр",1),("Лунная соль",1)],["coil","claw"],Attack:4,Health:8,Energy:15,Unique:true,Requires:"salt.paid"),
        new("atlas","Компас Савеля",Chronicle.CharmSlot,3,0,[("Кварц",2),("Перламутр",2)],["bell","gather"],Attack:3,Health:10,Energy:18,Rune:true,Unique:true,Requires:"chart.paid"),
        new("ore","Воронёный сплав",Chronicle.WeaponSlot,2,8,[("Железо",2),("Уголь",2),("Янтарь",1)],[],Requires:"blade.paid"),
        new("steel","Поющая сталь",Chronicle.WeaponSlot,2,10,[("Кварц",2),("Уголь",1),("Железо",1)],[],Requires:"mine.paid"),
        new("echo","Голос прибоя",Chronicle.WeaponSlot,3,13,[("Лунная соль",1),("Парусная нить",1)],["ore","steel"],Health:5,Unique:true,Requires:"mine.paid"),
        new("fleece","Полушубок егеря",Chronicle.CoatSlot,2,14,[("Волчий клык",1),("Кожа",2)],["quilt"],Requires:"smith.license"),
        new("plate","Нагрудник часового",Chronicle.CoatSlot,3,27,[("Железо",2),("Кварц",2)],["fleece","guard"],Unique:true,Requires:"smith.license"),
        new("dawn","Медный отлив",Chronicle.WeaponSlot,2,9,[("Медный лом",2),("Железо",1),("Уголь",1)],[],Health:6,Requires:"smith.license"),
        new("twin","Отзыв горна",Chronicle.WeaponSlot,3,12,[("Уголь",1),("Янтарь",2)],["dawn","steel"],Energy:9,Unique:true,Requires:"smith.license"),
        new("hourglass","Часы гонца",Chronicle.CharmSlot,2,0,[("Кварц",1),("Янтарь",1)],["bell"],Energy:10,Rune:true,Requires:"rune.license"),
        new("silk","Плащ росы",Chronicle.CoatSlot,2,13,[("Кварц",2),("Звездолист",1)],["quilt"],Energy:8,Rune:true,Requires:"rune.license"),
        new("glow","Лампа Тессы",Chronicle.CharmSlot,3,0,[("Парусная нить",1),("Кварц",2)],["hourglass","claw"],Attack:3,Energy:15,Rune:true,Unique:true,Requires:"rune.license"),
        new("clouds","Облачное полотно",Chronicle.CoatSlot,3,20,[("Парусная нить",2),("Кварц",3)],["silk","leaves"],Energy:25,Rune:true,Unique:true,Requires:"rune.license")
    ];
    private static readonly Dictionary<string,Blueprint> Lookup=Plans.Concat(Treasury.Legends).ToDictionary(p=>p.Id);
    internal static Blueprint? Find(string id) => Lookup.GetValueOrDefault(id);
    internal static string Key(Gear item)=>item.Blueprint??"";
    internal static Blueprint? Profile(Gear item)=>Find(Key(item));
    internal static bool Wearable(Gear item) => item.Slot==Chronicle.WeaponSlot ||
        item.Slot is Chronicle.CoatSlot or Chronicle.CharmSlot && Profile(item)?.Slot==item.Slot;
    internal static string MaterialHelp(string id)=>id switch
    {
        "Парусная нить" or "Лунная соль" or "Перламутр"=>"Лиор, Кел",
        "Кварц"=>"Лиан в Тарве или Сена в Ирдене",
        "Звездолист"=>"Заросли вдоль тракта или грядка Друида",
        "Волчий клык"=>"Дорожная охота или прилавок Миры",
        "Железо" or "Уголь"=>"Торн в Велисе",
        _=>"Лавка Миры в Тарве"
    };
    internal static string Condition(string flag) => flag switch
    {
        "blade.paid"=>"Сдать клинок Лете",
        "mine.paid"=>"Вернуть осколок Лете",
        "chart.paid"=>"Завершить «Стёртое имя» в Лиоре",
        "salt.paid"=>"Завершить «Белую воду» в Лиоре",
        "smith.license"=>"Получить клеймо кузнеца у Руты в Доме мастеров Ирдена",
        "rune.license"=>"Пройти урок Сены в Ирдене и получить лицензию рунника",
        _=>""
    };
}

public sealed partial class Chronicle
{
    internal const string WeaponSlot="Оружие",CoatSlot="Броня",CharmSlot="Талисман";
    internal bool HomeForge => Has("home.furnace") && Has("home.anvil");
    internal int ForgeFee => Region=="Дом" && HomeForge ? 0 : Rent;
    internal int FixturePrice(string key) => key switch {"home.furnace"=>55,"home.anvil"=>40,_=>0};
    internal bool BuyFixture(string key)
    {
        int price=FixturePrice(key);
        if(!Smith || Battle!=null || price<=0 || Coins<price || !Flags.Add(key))return false;
        Coins-=price;
        return true;
    }
    internal bool Wears(string id)=>Bag.Any(g=>g.Worn && g.Durability>0 && Outfitting.Key(g)==id);
    internal GearStats EquippedStats
    {
        get
        {
            GearStats total=default;
            foreach(var item in Bag)
                if(item.Worn)total+=GearStats.Of(item);
            return total;
        }
    }
    internal GearStats CompareWithWorn(Gear target)=>
        GearStats.Of(target)-GearStats.Of(Bag.FirstOrDefault(e=>e.Worn && e.Slot==target.Slot));
    // At 1 HP a smaller maximum used to be clamped up to 1 again on
    // entering a room. The next harmless step then erased those wounds.
    // Only reject a voluntary loss of life that would be fatal. Broken
    // pieces, repairs and swaps with equal or higher health stay usable.
    internal bool WouldLoseLastHp(Gear item)
    {
        if(Wounds<=0)return false;
        int loss=item.Worn?GearStats.Of(item).Health:-CompareWithWorn(item).Health;
        return loss>0 && loss>=JourneyHealth;
    }

    internal string VitalGearHelp=>TravelHeal>0?
        "Не хватит здоровья. Сначала перевяжись на T.":"Не хватит здоровья. Сначала отдохни.";
    internal bool Unequip(Gear item)
    {
        if(Battle!=null || !Bag.Contains(item) || !Outfitting.Wearable(item) || !item.Worn || WouldLoseLastHp(item))return false;
        item.Worn=false;
        Energy=Math.Min(Energy,MaxEnergy);
        return true;
    }
    internal void WearOut()
    {
        foreach(var g in Bag)
            if(g.Worn && g.Durability>0 && g.Slot is WeaponSlot or CoatSlot)g.Durability--;
        Energy=Math.Min(Energy,MaxEnergy);
    }
    internal bool HasDesign(Blueprint p) => !p.Unique || !Has("unique."+p.Id);
    internal bool DesignKnown(Blueprint p) => p.Tier<4 && (p.Requires.Length==0 || Has(p.Requires)) && HasDesign(p);
    internal IEnumerable<Gear> Components(string id)=>Bag.Where(g=>!g.Worn && g.Durability>0 &&
        g.Lining==0 && g.Rune==0 && Outfitting.Key(g)==id && Outfitting.Profile(g) is {} p && p.Power==g.Power &&
        p.Slot==g.Slot && !p.Unique && g.Quality==CraftedQuality(p));
    internal bool CanMake(Blueprint p,IReadOnlyList<Guid> inputs)
    {
        if(Battle!=null || !ReferenceEquals(Outfitting.Find(p.Id),p) || !DesignKnown(p) ||
            !(p.Rune?Runist:Smith) || !p.Rune && Coins<ForgeFee || p.Parts.Length!=inputs.Count ||
            inputs.Distinct().Count()!=inputs.Count || p.Materials.Any(m=>Get(m.Item)<m.Count))return false;
        for(int i=0;i<inputs.Count;i++)
            if(!Components(p.Parts[i]).Any(g=>g.Id==inputs[i]))return false;
        return true;
    }
    private Gear NewGear(Blueprint p)=>new(){Blueprint=p.Id,Name=p.NameFor(this),Slot=p.Slot,Power=p.Power,Quality=CraftedQuality(p)};
    internal bool Make(Blueprint p,IReadOnlyList<Guid> inputs,Metalwork grade=Metalwork.Standard)
    {
        if(!CanMake(p,inputs))return false;
        if(!p.Rune){Coins-=ForgeFee;Elapse(SmithMinutes);}
        foreach(var (id,n) in p.Materials)Add(id,-n);
        if(grade==Metalwork.Masterful && p.ReturnMaterial is {} saved)Add(saved);
        Bag.RemoveAll(g=>inputs.Contains(g.Id));
        Bag.Add(NewGear(p));
        if(p.Unique)Flags.Add("unique."+p.Id);
        if(Flags.Add("made."+p.Id))
        {
            Gain(p.Tier*10);
            if(p.Tier>=2)CraftPoints++;
        }
        return true;
    }
    internal bool BuyStockGear(string id)
    {
        var p=Outfitting.Find(id);
        if(Battle!=null || HoursOpen==0 || p==null || p.Price<=0 || Coins<p.Price)return false;
        Coins-=p.Price;
        Bag.Add(NewGear(p));
        return true;
    }
}
