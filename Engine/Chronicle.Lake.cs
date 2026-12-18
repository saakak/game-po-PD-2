namespace LabyrinthOfAncients.Engine;

public sealed partial class Chronicle
{
    internal bool FishedToday=>Get("lake.day")==Day;

    internal bool LandPerch()
    {
        if(FishedToday || !Trail.Nearby(this,NorthBank.Fishing))return false;
        Values["lake.day"]=Day;
        Add(NorthBank.Perch);
        return true;
    }

    internal bool Bake(string food)
    {
        if(!Trail.Nearby(this,NorthBank.Bakery) || food is not (NorthBank.FishPie or NorthBank.Bun))return false;
        bool fish=food==NorthBank.FishPie;
        var name=fish?NorthBank.Perch:"Ягоды";
        int units=fish?1:2;
        if(Get(name)<units)return false;
        Add(name,-units);
        Add(food);
        return true;
    }
}
