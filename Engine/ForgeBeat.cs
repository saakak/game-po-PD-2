namespace LabyrinthOfAncients.Engine;

internal enum Metalwork { Standard, Accurate, Masterful }

internal sealed class ForgeBeat
{
    internal const int Required=4;
    internal double Bullseye=>precision switch {0=>.043,1=>.036,_=>.030};
    internal int StarsNeeded=>Stars(precision);
    private readonly int precision;
    private static readonly double[] Windows=[.114,.091,.080,.076];
    private static readonly double[] Zones=[.66,.35,.72,.44];
    private readonly double shift;
    private int lastBeat=-1;
    internal double Period {get;private set;}
    internal int Hits {get;private set;}
    internal int Centres {get;private set;}
    internal double LastPhase {get;private set;}
    internal double TimingError {get;private set;}
    internal bool Centred(int stage)=>stage>=0 && stage<Hits && (stars&(1<<stage))!=0;
    private int stars;
    internal bool Failed {get;private set;}
    internal bool Complete=>Hits==Required;
    internal int Stage=>Math.Min(Hits,Required-1);
    internal double Window=>Windows[Stage]*(1-.13*precision);
    internal double Target=>Zones[Stage]+(Stage is 1 or 3?-shift:shift);
    internal Metalwork Grade=>!Complete?Metalwork.Standard:Centres>=StarsNeeded?Metalwork.Masterful:Metalwork.Accurate;
    internal bool Cooling=>Stage==3;
    internal bool Ready(double seconds)=>!Complete && !Failed && (int)(seconds/Period)>lastBeat;
    // A commission remains approachable. Finer edges need a narrower, fully
    // centred quench for a guaranteed upgrade, even at the slower tempo.
    private static int Precision(string design,bool tempering)
    {
        int tier=Outfitting.Find(design)?.Tier??1;
        return Math.Clamp(tier-1+(tempering?1:0),0,2);
    }
    private static int Stars(int level)=>level==2?4:3;
    internal static int StarsFor(string design,bool tempering)=>Stars(Precision(design,tempering));
    internal ForgeBeat(bool slow,string design="basic",bool tempering=false)
    {
        precision=Precision(design,tempering);
        shift=design switch {"basic"=>0,"leta"=>-.045,"ore"=>.052,"steel"=>-.072,"echo"=>.108,
            "dawn"=>-.107,"twin"=>.068,_=>.024};
        SetSpeed(slow);
    }
    internal void SetSpeed(bool slow)=>Period=slow?2.45:1.55;
    internal double Phase(double seconds)
    {
        double advance=seconds/Period%1;
        return Cooling?1-advance:advance;
    }
    internal bool Strike(double seconds)
    {
        if(!Ready(seconds))return false;
        lastBeat=(int)(seconds/Period);
        LastPhase=Phase(seconds);
        TimingError=(LastPhase-Target)*(Cooling?-1:1);
        double error=Math.Abs(TimingError);
        if(error>Window){Failed=true;return false;}
        if(error<=Bullseye){stars|=1<<Hits;Centres++;}
        Hits++;
        return true;
    }
}
