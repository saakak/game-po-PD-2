namespace LabyrinthOfAncients.Engine;

public sealed partial class Chronicle
{
    // Distance (including fractions of a tile) survives saves. Pausing, closing
    // menus or starting a new path never grants a free minute of travel.
    internal const int WalkPerMinute=5;
    public double WalkRemainder {get;set;}
    internal void WalkTime(double tiles)
    {
        if(!double.IsFinite(tiles) || tiles<0)throw new ArgumentOutOfRangeException(nameof(tiles));
        WalkRemainder+=tiles;
        int minutes=(int)(WalkRemainder/WalkPerMinute);
        if(minutes==0)return;
        WalkRemainder-=minutes*WalkPerMinute;
        Elapse(minutes);
    }

    internal const int BagLimit=3;
    internal int BagSessions=>Get("bag.day")==Day?Get("bag.sessions"):0;
    internal int BagDuration=>40+10*BagSessions;
    internal int BagRounds=>Training>=50?3:2;
    internal int BagReward=>Math.Min(100-Training,Training>=50?4:Training>=10?3:2);
    internal bool CanBox=>Name=="Мечник" && Region=="Дом" && Battle==null && Training<100 && BagSessions<BagLimit;

    internal bool FinishBoxing(TrainingDrill? exercise,bool showcase)
    {
        if(!CanBox || !showcase && (exercise==null || !exercise.Complete || exercise.Rounds!=BagRounds ||
            exercise.PreviousTraining!=Training || !exercise.Claim()))return false;
        int visits=BagSessions,duration=BagDuration;
        Training=Math.Min(100,Training+(showcase?50:BagReward));
        Values["bag.day"]=Day;
        Values["bag.sessions"]=visits+1;
        Elapse(showcase?5:duration);
        return true;
    }
}
