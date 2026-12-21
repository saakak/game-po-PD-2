namespace LabyrinthOfAncients.Engine;

internal enum Wayside { Sign, Cache, Trade, Mill, Camp, Spring, Cairn, Boat, Beacon }

internal sealed record TrailStop(Highway Leg,int Part,Wayside Kind,Landmark Place)
{
    internal static readonly TrailStop[] All=Highway.Both.SelectMany(Stops).ToArray();
    internal static readonly Dictionary<string,TrailStop> ById=All.ToDictionary(p=>p.Place.Id);

    private static IEnumerable<TrailStop> Stops(Highway road)
    {
        Wayside[] sequence=road==Highway.Copper
            ? [Wayside.Sign,Wayside.Cache,Wayside.Trade,Wayside.Mill,
               Wayside.Camp,Wayside.Cache,Wayside.Spring,Wayside.Trade,
               Wayside.Camp,Wayside.Boat,Wayside.Cache,Wayside.Spring,
               Wayside.Mill,Wayside.Cache,Wayside.Trade,Wayside.Sign]
            : [Wayside.Sign,Wayside.Spring,Wayside.Cache,Wayside.Cairn,
               Wayside.Trade,Wayside.Boat,Wayside.Beacon,Wayside.Camp,
               Wayside.Cache,Wayside.Spring,Wayside.Trade,Wayside.Cache,
               Wayside.Cairn,Wayside.Cache,Wayside.Camp,Wayside.Sign];
        for(int i=0;i<sequence.Length;i++)
        {
            var kind=sequence[i];
            int x=road.First+Highway.MarkX(i);
            int y=(kind==Wayside.Cache?road.Fork(x):road.Centre(x))-1;
            string label=kind switch
            {
                Wayside.Cache=>"Дорожный тайник",Wayside.Mill=>"Походная мельница",
                Wayside.Camp=>"Привал у костра",Wayside.Trade=>"Обоз Сайры",
                Wayside.Spring=>"Родник",Wayside.Cairn=>"Каменная чаша",
                Wayside.Beacon=>"Сигнальная башня",Wayside.Boat=>"Лодка на берегу",
                _=>"Дорожная звонница"
            };
            yield return new(road,i,kind,new("Долина",x,y,$"trail.{road.Index}.{i}",label,"road"));
        }
    }

    internal bool InRange(Chronicle s)=>s.Road==Leg && Trail.Nearby(s,Place);
    internal bool Collected(Chronicle s)=>s.Has(Place.Id);
    internal bool HasPrize=>Kind is not (Wayside.Sign or Wayside.Trade);
    internal string? Item=>Kind switch
    {
        Wayside.Cache=>Leg==Highway.Copper?(Part<8?"Янтарь":"Железо"):(Part<8?"Кварц":"Кожа"),
        Wayside.Mill=>"Вяленые груши",Wayside.Cairn=>"Кварц",Wayside.Beacon=>"Уголь",
        Wayside.Boat=>"Полотно",_=>null
    };
    internal int Rest=>Kind==Wayside.Camp?12:Kind==Wayside.Spring?6:0;
    internal bool Use(Chronicle s)
    {
        if(!InRange(s) || !HasPrize || Rest>0 && s.Energy>=s.MaxEnergy || !s.Flags.Add(Place.Id))return false;
        if(Rest>0)s.Energy=Math.Min(s.MaxEnergy,s.Energy+Rest);
        else if(Item!=null)s.Add(Item);
        return true;
    }
}
