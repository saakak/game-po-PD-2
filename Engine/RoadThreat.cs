namespace LabyrinthOfAncients.Engine;

// Each road has a guard post and a separate, optional bandit camp. A
// campaign seed chooses one of three sites for each, without changing
// collisions. Unused sites hold rocks of the same size.
internal sealed record RoadThreat(Highway Road,int Variant,EncounterId Event,Landmark Place)
{
    internal static readonly RoadThreat[] All=Highway.Both.SelectMany(Candidates).ToArray();
    internal static readonly Dictionary<string,RoadThreat> ById=All.ToDictionary(p=>p.Place.Id);
    internal static bool IsSite(int d)=>d%Highway.Stage==28 && d/Highway.Stage is 3 or 6 or 9 ||
        d%Highway.Stage==22 && d/Highway.Stage is 2 or 7 or 12;
    internal bool Bandits=>Event is EncounterId.CopperThieves or EncounterId.RuneThieves;
    private static IEnumerable<RoadThreat> Candidates(Highway road)
    {
        bool copper=road==Highway.Copper;
        for(int variant=0;variant<3;variant++)
        {
            int x=road.First+Highway.Stage*(3+3*variant)+28;
            var id=copper?EncounterId.Cartguard:EncounterId.Windwatch;
            yield return new(road,variant,id,new("Долина",x,road.Centre(x)-1,
                $"trail.guard.{road.Index}.{variant}",Excursion.ById(id).Name,"road.fight"));
        }
        for(int variant=0;variant<3;variant++)
        {
            int x=road.First+Highway.Stage*(2+5*variant)+22;
            var id=copper?EncounterId.CopperThieves:EncounterId.RuneThieves;
            yield return new(road,variant,id,new("Долина",x,road.Centre(x)-1,
                $"trail.bandits.{road.Index}.{variant}",Excursion.ById(id).Name,"road.fight"));
        }
    }

    internal static RoadThreat Active(Chronicle s,Highway road)
    {
        int variant=Highway.Noise(s.WorldSeed,road.Index+1)%3;
        return All[road.Index*6+variant];
    }
    internal static RoadThreat Raiders(Chronicle s,Highway road)=>
        All[road.Index*6+3+Highway.Noise(s.WorldSeed,road.Index+91)%3];
    internal static IEnumerable<RoadThreat> VisibleCamps(Chronicle s,Highway road)
    {
        if(!s.Overland)yield break;
        yield return Active(s,road);
        yield return Raiders(s,road);
    }
    internal bool Visible(Chronicle s)=>s.Overland && (Bandits?Raiders(s,Road):Active(s,Road))==this;
    internal bool Nearby(Chronicle s)=>Visible(s) && Trail.Nearby(s,Place);
    internal Excursion Trip=>Excursion.ById(Event);
    internal string Discovery=>Place.Id+".seen";
}
