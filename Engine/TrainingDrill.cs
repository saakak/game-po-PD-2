namespace LabyrinthOfAncients.Engine;

// An exercise is transient. Until the player confirms a correct run there
// is no spend, no reward and nothing to restore after cancelling it.
internal sealed class TrainingDrill
{
    internal int[] Pattern {get;}
    internal int Done {get;private set;}
    internal bool Revealed {get;private set;}=true;
    internal bool Running {get;private set;}
    internal bool Complete=>Round==Rounds && Done==Pattern.Length;
    internal int Round {get;private set;}=1;
    internal int Rounds {get;}
    internal int PreviousTraining {get;}
    private bool paid;
    private readonly Random dice;
    internal bool Claim()
    {
        if(paid || !Complete)return false;
        paid=true;
        return true;
    }
    internal bool Failed {get;private set;}
    internal TrainingDrill(int rank,Random random,Chronicle? boxing=null)
    {
        dice=random;
        Rounds=boxing?.BagRounds??1;
        PreviousTraining=boxing?.Training??-1;
        Pattern=new int[(boxing==null?3:4)+Math.Clamp(rank/2,0,2)];
        Deal();
    }
    private void Deal()
    {
        var random=dice;
        Pattern[0]=random.Next(3);
        for(int i=1;i<Pattern.Length;i++)
            Pattern[i]=(Pattern[i-1]+1+random.Next(2))%3;
        // Every series introduces all three actions.
        if(Pattern.Distinct().Count()<3)
            Pattern[^1]=3-Pattern[0]-Pattern[1];
    }
    internal void Begin(bool assisted)
    {
        if(Complete)return;
        Done=0;
        Running=true;
        Revealed=assisted;
        Failed=false;
    }
    internal bool Input(int action)
    {
        if(!Running || action is <0 or >2)return false;
        if(action!=Pattern[Done])
        {
            Revealed=Failed=true;Running=false;
            return false;
        }
        Done++;
        if(Done==Pattern.Length)
        {
            Running=false;Revealed=true;
            if(!Complete)
            {
                Round++;Done=0;
                Deal();
            }
        }
        return true;
    }
}
