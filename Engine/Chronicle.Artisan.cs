namespace LabyrinthOfAncients.Engine;

internal sealed record ArtisanTalent(string Key,string Basis,bool Rune,string Effect);

internal static class Artisan
{
    internal static readonly Landmark College=new("Долина",156,22,"masters","Ирден · Дом мастеров");
    internal const int Fee=45;
    internal static readonly ArtisanTalent[] Talents=[
        new("Клёпка","Техника",false,"Усиливает подкладку брони. За каждую ступень на вещи здоровье +3."),
        new("Высокая сталь","Точность",false,"Поднимает предел улучшения оружия у Торна и дома с +10 до +13."),
        new("Вязь","Огранка",true,"Вплетает руны в броню или талисман. Каждая грань даёт 2 здоровья или 3 энергии."),
        new("Глубина","Начертание",true,"Увеличивает силу руны для оружия Сены. Каждая ступень даёт +1 к новой гравировке.")
    ];
}

public sealed partial class Chronicle
{
    internal bool ArtisanLicense=>Smith && Has("smith.license") || Runist && Has("rune.license");
    internal bool AtCollege=>Rank>=2 && Region==Artisan.College.Region &&
        InReachOf(Artisan.College.Id,Artisan.College.X,Artisan.College.Y);
    internal int TemperLimit=>10+Get("Высокая сталь");
    internal bool RegisterSmith()
    {
        if(!AtCollege || !Smith || !Has("blade.paid") || Coins<Artisan.Fee || !Flags.Add("smith.license"))return false;
        Coins-=Artisan.Fee;
        return true;
    }

    internal bool CanTrainTalent(string id)
    {
        var talent=Artisan.Talents.FirstOrDefault(t=>t.Key==id);
        return talent!=null && AtCollege && ArtisanLicense && talent.Rune==Runist && Get(talent.Basis)>0 &&
            Get(id)<3 && CraftPoints>0;
    }

    // One session per game day, shared between both professions. The college
    // provides the working material, so retraining cannot lock out progression.
    internal bool CompletedPractice=>Get("college.day")==Day;
    internal int WorkGoal=>(Day%6) switch { 0=>9,1=>7,2=>8,3=>12,4=>10,_=>14 };
    internal int[] WorkMarks=>(Day%3) switch
    {
        0=>[2,3,5,7],
        1=>[2,4,5,8],
        _=>[1,3,5,9]
    };
    internal bool FinishPractice(int left,int right)
    {
        if(!AtCollege || !Smith && !Runist || CompletedPractice || left==right ||
            left is <0 or >3 || right is <0 or >3)return false;
        var marks=WorkMarks;
        if(marks[left]+marks[right]!=WorkGoal)return false;
        // Book the day on which work ends. Crossing midnight grants no second shift.
        Elapse(45);
        Values["college.day"]=Day;
        CraftPoints++;
        return true;
    }
    internal int StitchGrade=>Get(Smith?"Клёпка":"Вязь");
    internal int StitchUnits=>Smith?1:ShardCost;
    internal string StitchSupply=>Smith?"Железо":"Кварц";
    internal bool StitchCandidate(Gear item)=>ArtisanLicense && StitchGrade>0 && Outfitting.Wearable(item) &&
        item.Durability>0 && (Smith ? item.AllowsHeat && item.Slot==CoatSlot && item.Lining<StitchGrade :
            item.AllowsRune && item.Slot is CoatSlot or CharmSlot && item.Rune<StitchGrade);
    internal bool Stitch(Gear item)
    {
        if(!AtCollege || !Bag.Contains(item) || !StitchCandidate(item) || Get(StitchSupply)<StitchUnits)return false;
        Add(StitchSupply,-StitchUnits);
        if(Smith)item.Lining=StitchGrade;
        else item.Rune=StitchGrade;
        return true;
    }
}
