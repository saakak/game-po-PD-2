namespace LabyrinthOfAncients.Engine;

// The optional return routes are separate from the seal gates. Only the
// progress counter is saved. An old campaign starts with both bridges folded.
internal sealed class BridgeTrial
{
    internal static ReadOnlySpan<int> Melody=>[0,2,1,2];
    internal const int Target=7,Capacity=9,Experience=15;
    internal bool Sky {get;}
    internal int Value {get;private set;}
    internal bool Solved=>Value==(Sky?Melody.Length:Target);
    internal int Hint=>Sky ? (Solved?-1:Melody[Value]) : Value<Target && Value<=Capacity-3 ? 0 : 1;
    internal BridgeTrial(bool sky,int value=0)
    {
        Sky=sky;
        int goal=sky?Melody.Length:Target;
        Value=value>=0 && value<=(sky?goal-1:Capacity) && value!=goal ? value:0;
    }
    internal bool TryMove(int i)
    {
        if(Solved || i<0 || i>=(Sky?3:2))return false;
        if(Sky)
        {
            if(i!=Hint){ Value=0;return false; }
            Value++;
            return true;
        }
        int next=Value+(i==0?3:-2);
        if(next is <0 or >Capacity)return false;
        Value=next;
        return true;
    }
    internal void Reset()=>Value=0;
}

public sealed partial class Chronicle
{
    private string BridgeKey=>Region==SealMap.Sky?"span.wind":"span.iron";
    internal BridgeTrial? OperateSpan()
    {
        if(Battle!=null || SealMap.Extended(this) || SealMap.Station(Region) is not {} post ||
            SealMap.Locked(this,post.X,post.Y) || !SealMap.AtControls(post,X,Y))return null;
        return new BridgeTrial(Region==SealMap.Sky,Get(BridgeKey+".progress"));
    }

    internal bool SetSpan(BridgeTrial trial,bool help=false)
    {
        if(OperateSpan() is not {} current || trial.Sky!=current.Sky)return false;
        string key=BridgeKey;
        if(!help && !trial.Solved)
        {
            Values[key+".progress"]=trial.Value;
            return false;
        }
        if(!Flags.Add(key))return false;
        Values.Remove(key+".progress");
        if(!help)Gain(BridgeTrial.Experience);
        return true;
    }
}
