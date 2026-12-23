namespace LabyrinthOfAncients.Engine;

// A pair belongs to two slots, never to the save file. The same match is
// used by the fitting preview, by the battle and after loading a broken coat.
internal sealed record GearPair(string Name,string Coat,string Charm,string Effect)
{
    internal const int Guard=3, Ring=6, ScoutTurns=2;
    internal static readonly GearPair Watch=new("Дозор","guard","bell",
        $"Гасит до {Guard} урона от первого удара без блока.");
    internal static readonly GearPair Scout=new("Следопыт","fleece","claw",
        $"+1 клетка шага в первые {ScoutTurns} хода.");
    internal static readonly GearPair Tide=new("Прибой","shell","crest",
        $"Перезвон R наносит ещё {Ring} урона каждой цели.");
    internal static readonly GearPair Dew=new("Живая роса","silk","leaves",
        "В бою бинт лечит до 50% вместо 40%.");
    internal static readonly GearPair[] All=[Watch,Scout,Tide,Dew];

    internal static GearPair? For(string? id)
    {
        if(id!=null)
            foreach(var pair in All)
                if(id==pair.Coat || id==pair.Charm)return pair;
        return null;
    }

    internal Blueprint Partner(string id)=>Outfitting.Find(id==Coat?Charm:Coat)!;
    internal string Hint(string id)=>$"{Name}   ·   В паре с «{Partner(id).Title}»\n{Effect}";
}

public sealed partial class Chronicle
{
    internal GearPair? Pair=>PairWith(null);

    // Replacing a piece of equipment must not silently count the old piece
    // too. Durability, slot and exact blueprint all matter, including on load.
    internal GearPair? PairWith(Gear? replacement)
    {
        Gear? coat=null,charm=null;
        foreach(var g in Bag)
        {
            if(!g.Worn || g.Slot==replacement?.Slot)continue;
            if(g.Slot==CoatSlot)coat=g;
            else if(g.Slot==CharmSlot)charm=g;
        }
        if(replacement is {Slot:CoatSlot})coat=replacement;
        if(replacement is {Slot:CharmSlot})charm=replacement;
        if(coat is not {Durability:>0} || charm is not {Durability:>0})return null;
        var pair=GearPair.For(coat.Blueprint);
        return pair!=null && coat.Blueprint==pair.Coat && charm.Blueprint==pair.Charm?pair:null;
    }
}
