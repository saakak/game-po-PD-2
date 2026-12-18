namespace LabyrinthOfAncients.Engine;

// Medium is zero for v1 saves which had no difficulty field.
public enum JourneyDifficulty { Medium, Easy, Hard }

public sealed partial class Chronicle
{
    public JourneyDifficulty Difficulty {get;set;}
    internal string DifficultyName=>Difficulty switch
    {
        JourneyDifficulty.Easy=>"Лёгкий", JourneyDifficulty.Hard=>"Сложный", _=>"Средний"
    };
    // V1 campaigns already persist a unique party id. Derive a stable seed
    // when an older file predates WorldSeed, even before its next autosave.
    private int? worldSeed;
    public int WorldSeed
    {
        get=>worldSeed??=1+(int)(BitConverter.ToUInt32(BearId.ToByteArray())%(int.MaxValue-1u));
        set=>worldSeed=value;
    }
    // Reproducible across runs, CLR versions and save cycles.
    internal int DrawLot(int key,int limit)
    {
        uint h=unchecked((uint)WorldSeed+(uint)key*0x9E3779B9);
        h=(h^(h>>16))*0x7feb352d;
        h=(h^(h>>15))*0x846ca68b;
        return (int)((h^(h>>16))%(uint)limit);
    }
    internal int RoomCount(RoadDungeon site)=>site.Count(Difficulty);
    internal DungeonFloor RoomAt(RoadDungeon site,int number)=>site.FloorAt(number,Difficulty);
}
