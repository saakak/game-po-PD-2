namespace LabyrinthOfAncients.Engine;

public enum ChimeVoice { Clear, Roll, Hush }

internal static class Chimes
{
    internal static ChimeVoice Tune(this Highway leg)=>leg==Highway.Copper?ChimeVoice.Roll:ChimeVoice.Hush;
    internal static string Title(this ChimeVoice voice)=>voice switch
    {
        ChimeVoice.Roll=>"Раскат",ChimeVoice.Hush=>"Тишина",_=>"Чистый звон"
    };
    internal static string Rule(this ChimeVoice voice)=>voice switch
    {
        ChimeVoice.Roll=>"Удар заденет и соседей по кресту.",
        ChimeVoice.Hush=>"Сорвёт замах задетых врагов.",
        _=>"Сильный удар по пойманному узору."
    };
    internal static ReadOnlySpan<int> Notes(this ChimeVoice voice)=>voice switch
    {
        ChimeVoice.Roll=>[0,2,1,2],
        ChimeVoice.Hush=>[2,1,0,1,0],
        _=>[0,1,2]
    };
}

public sealed partial class Chronicle
{
    public ChimeVoice Voice {get;set;}
    internal bool Knows(ChimeVoice voice)=>voice switch
    {
        ChimeVoice.Clear=>true,ChimeVoice.Roll=>Has("chime.copper"),ChimeVoice.Hush=>Has("chime.rune"),_=>false
    };
    internal bool HasVoices=>Knows(ChimeVoice.Roll) || Knows(ChimeVoice.Hush);
    internal void CycleVoice()
    {
        do Voice=Voice==ChimeVoice.Hush?ChimeVoice.Clear:Voice+1;
        while(!Knows(Voice));
    }
}

// Practice is optional. Only a complete phrase at the actual bellpost
// changes a save. An interrupted or repeated lesson grants no resources.
internal sealed class ChimeLesson(TrailStop stop)
{
    internal ChimeVoice Voice=>stop.Leg.Tune();
    internal int Played {get;private set;}
    internal bool Complete=>Played==Voice.Notes().Length;
    internal bool Strike(Chronicle s,int note)
    {
        if(Complete || stop.Kind!=Wayside.Sign || s.Battle!=null || !stop.InRange(s))return false;
        if(note!=Voice.Notes()[Played]){Played=0;return false;}
        Played++;
        if(Complete)
        {
            s.Flags.Add(Voice==ChimeVoice.Roll?"chime.copper":"chime.rune");
            s.Voice=Voice;
        }
        return true;
    }
}
