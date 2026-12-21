namespace LabyrinthOfAncients.Engine;

internal sealed record BenchRecipe(string Trade,int Pattern,string Product,string Effect,
    string Main,int Units,string Extra,int Extras,bool Unique=false)
{
    internal int MainCount(Chronicle s)=>Pattern==1?Units-s.Get(Trade==Chronicle.Alchemist?"Фильтрация":"Раскрой"):Units;
    internal int Needed=>Pattern-1;
    internal string Skill=>Trade==Chronicle.Alchemist?"Перегонка":"Подгонка";
}

public sealed partial class Chronicle
{
    internal const string Alchemist="Алхимик", Mechanic="Механик";
    internal const string Tonic="Ягодный тоник",Balm="Живица",Flask="Янтарная фляга";
    internal const string RepairKit="Полевой ремкомплект",Spring="Страховочная пружина",Stirrups="Лёгкие стремена";
    internal static readonly BenchRecipe[] BenchRecipes=[
        new(Alchemist,1,Tonic,"Восстанавливает 30 энергии. Усталость снимает только сон.","Ягоды",3,"Вяленые груши",1),
        new(Alchemist,2,Balm,"Перед вылазкой выпей, чтобы получить +12 здоровья на один бой.","Звездолист",1,"Ягоды",2),
        new(Alchemist,3,Flask,"Постоянно даёт ещё 5 энергии от еды и настоев из рюкзака.","Янтарь",2,"Кварц",2,true),
        new(Mechanic,1,RepairKit,"Чинит оружие или броню в пути на 6 делений из 12.","Медный лом",3,"Полотно",1),
        new(Mechanic,2,Spring,"Установи в рюкзаке. Защитит тебя или Мороша от одной ловушки.","Кварц",1,"Медный лом",2),
        new(Mechanic,3,Stirrups,"Навсегда прибавляют единицу к скорости верхом на тракте.","Кожа",2,"Медный лом",3,true)
    ];
    internal bool FieldArtisan=>Trade is Alchemist or Mechanic;
    internal bool TradeAccess=>Battle==null && Rank>=2 && Has("blade.paid") && (Smith || Runist || FieldArtisan);
    internal static string TradeMark(string trade)=>trade switch {Alchemist=>"alch",Mechanic=>"mech",Runecrafter=>"rune",_=>"smith"};
    internal bool AtBench(string trade)=>TradeAccess && HoursOpen!=0 && trade is Alchemist or Mechanic &&
        Trail.Nearby(this,trade==Alchemist ? Market.Mira:Market.Lian);
    internal int TradeCost(string trade)=>trade switch
    {
        Runecrafter=>LicenseFee, Alchemist or Mechanic when !Has(TradeMark(trade)+".license")=>45,_=>0
    };

    internal bool LearnBench(string trade,WorkshopPuzzle puzzle) =>
        AtBench(trade) && puzzle.Recipe==0 && puzzle.ShiftDay==0 && puzzle.Liquid==(trade==Alchemist) &&
        !Has(TradeMark(trade)+".lesson") && puzzle.Claim() && Flags.Add(TradeMark(trade)+".lesson");

    internal bool CanLearnField(string skill)
    {
        if(!FieldArtisan || !AtBench(Trade) || CraftPoints<1 || Get(skill)>=2)return false;
        int idx=Array.IndexOf(FieldSkills,skill);
        return idx>=0 && idx/2==(Trade==Alchemist?0:1) && (idx%2==0 || Get(FieldSkills[idx-1])>0);
    }

    internal bool CanMakeAtBench(BenchRecipe recipe)=>BenchRecipes.Contains(recipe) &&
        Trade==recipe.Trade && AtBench(Trade) && Get(recipe.Skill)>=recipe.Needed &&
        (!recipe.Unique || Get(recipe.Product)==0) && Get(recipe.Main)>=recipe.MainCount(this) && Get(recipe.Extra)>=recipe.Extras;

    internal bool BenchCraft(BenchRecipe recipe,WorkshopPuzzle? puzzle=null)
    {
        if(!CanMakeAtBench(recipe))return false;
        if(puzzle!=null && (puzzle.Liquid!=(Trade==Alchemist) || puzzle.Recipe!=recipe.Pattern || !puzzle.Claim()))return false;
        Add(recipe.Main,-recipe.MainCount(this));
        Add(recipe.Extra,-recipe.Extras+(puzzle==null?0:1));
        Add(recipe.Product);
        if(Flags.Add("bench.made."+recipe.Product))
        {
            Gain(15*recipe.Pattern);
            CraftPoints++;
        }
        return true;
    }

    internal bool BenchPractice(WorkshopPuzzle puzzle)
    {
        if(!FieldArtisan || !AtBench(Trade) || CompletedPractice || puzzle.Recipe!=0 || puzzle.ShiftDay!=Day ||
            puzzle.Liquid!=(Trade==Alchemist) || !puzzle.Claim())return false;
        Elapse(45);
        Values["college.day"]=Day;
        CraftPoints++;
        return true;
    }

    internal bool MendOnRoad(Gear item)
    {
        if(Battle!=null || Get(RepairKit)<1 || !Bag.Contains(item) || !Outfitting.Wearable(item) ||
            item.Slot==CharmSlot || item.Durability>=12)return false;
        Add(RepairKit,-1);
        item.Durability=Math.Min(12,item.Durability+6);
        return true;
    }

    internal bool PrepareForFight(string item)
    {
        if(Battle!=null || item is not (Balm or Spring) || Get(item)<1 || !Flags.Add("ready."+item))return false;
        Add(item,-1);
        return true;
    }

    internal int SnackStrength(int amount)=>amount>0 && Get(Flask)>0 ? amount+5 : amount;
}
