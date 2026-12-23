using System.Windows;

namespace LabyrinthOfAncients.Engine;

// Reopen the map without surveying two entire highways again. Only the
// geometry is reusable. Recompute the ETA, fare and hire expiry every time.
// A walk order or a paid departure always uses fresh live navigation.
internal sealed class SurveyRoutes
{
    private readonly WorldNavigation navigation=new();
    private readonly Dictionary<(Point End,bool Interact),IReadOnlyCollection<Point>?> paths=new();
    private readonly record struct Origin(int WorldSeed,Point From,bool Door,bool East,bool Rope,bool Tide,
        bool CopperOpen,bool CopperFoot,bool RuneOpen,bool RuneFoot);
    private Origin? origin;
    internal IReadOnlyCollection<Point>? Preview(Chronicle hero,Point from,Point end,bool interact=false)
    {
        if(!hero.Overland)return navigation.TravelPath(hero,from,end,interact);
        var here=new Origin(hero.WorldSeed,from,hero.Has("door"),hero.Rank>=2,hero.Has("rope.bridge"),hero.Has("causeway"),
            Byways.Open(hero,Byways.Copper),Byways.Footpaths(hero,Byways.Copper),
            Byways.Open(hero,Byways.Rune),Byways.Footpaths(hero,Byways.Rune));
        if(origin!=here)
        {
            paths.Clear();
            origin=here;
        }
        var key=(end,interact);
        if(paths.TryGetValue(key,out var hit))return hit;
        if(paths.Count>=24)paths.Clear();
        var route=navigation.TravelPath(hero,from,end,interact);
        return paths[key]=route==null?null:Array.AsReadOnly(route.ToArray());
    }
}
