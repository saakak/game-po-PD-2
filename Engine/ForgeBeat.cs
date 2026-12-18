namespace LabyrinthOfAncients.Engine;

internal sealed class ForgeBeat
{
    internal const int Required=3;
    internal const double Window=.15;
    internal double Period {get;private set;}
    internal int Hits {get; private set;}
    internal bool Failed {get; private set;}
    internal bool Complete => Hits==Required;
    private int lastBeat=-1;
    internal ForgeBeat(bool slow) => SetSpeed(slow);
    internal void SetSpeed(bool slow) => Period=slow?2.3:1.45;

    internal double Phase(double seconds) => (seconds/Period)%1;
    internal bool Strike(double seconds)
    {
        int beat=(int)(seconds/Period);
        if(Complete || Failed || lastBeat==beat) return false;
        lastBeat=beat;
        if(Math.Abs(Phase(seconds)-.5)>Window) { Failed=true;return false; }
        Hits++;
        return true;
    }
}
