namespace LabyrinthOfAncients.Engine;

public sealed partial class Chronicle
{
    internal const int MineX=128,MineY=12,MineCost=40,MinePay=150;
    internal const string MineTitle="Второй голос";
    internal static readonly Building Adit=new(MineX,MineY-1,5,3);
    internal int MineProgress => Has("mine.3") ? 3 : Has("mine.2") ? 2 : Has("mine.1") ? 1 : 0;
    internal bool Investigating => Has("mine.taken") && !Has("mine.paid");
    internal bool NeedsRest => Name=="Друид" && BearHp<=0 || Has("spent") ||
        !Has("mine.pass") && Energy<MineCost;
    internal bool TakeMineOrder() => Battle==null && Has("blade.paid") && !Has("mine.paid") && Flags.Add("mine.taken");

    internal bool OpenMine()
    {
        if(!Investigating || Battle!=null || MineProgress>=3 || NeedsRest) return false;
        // A paid lift ticket covers every return to this expedition, including
        // a retreat or a restart. Leaving the room never charges energy.
        if(Flags.Add("mine.pass")) Energy-=MineCost;
        return true;
    }

    internal static (int Coins,int Xp) ChamberReward(int depth) => depth switch
    {
        1=>(20,45),2=>(25,60),3=>(40,110),_=>(0,0)
    };

    internal bool ClearShaft(int depth)
    {
        if(!Investigating || !Has("mine.pass") || depth is <1 or >3 || depth!=MineProgress+1 ||
           Battle is not { AllDefeated:true,Hp:>0,Practice:false } scene || scene.MineDepth!=depth ||
           !Flags.Add("mine."+depth)) return false;
        var reward=ChamberReward(depth);
        Coins+=reward.Coins;
        if(depth<3)Add("Шелуха кварца");
        Add("Кварц");
        Gain(reward.Xp);
        if(depth==3)
        {
            Flags.Add("spent");
            Stow(Treasury.MineBundle);
        }
        return true;
    }

    internal bool ReturnFragment()
    {
        if(!Investigating || Battle!=null || MineProgress!=3 || !Has("bell.fragment") || !Flags.Add("mine.paid"))
            return false;
        Reputation+=3;
        Coins+=MinePay;
        Points++;
        Gain(80);
        return true;
    }

    internal string HeroDiscipline => Name switch
    {
        "Мечник"=>"Ответный удар","Друид"=>"Связь с Морошем",_=>"Натяжение"
    };
    internal int TechniqueRank => Get(HeroDiscipline);
    internal int BattleHealth => 70+Level*3+5*Get("Стойкость")+EquippedStats.Health;
    internal static int NeedLevel(int current) => current switch {0=>2,1=>3,2=>5,_=>7};
    internal static int MaxRank(string id)=>id is "Сбор" or "Торг" or "Следопыт" || Advanced(id) ? 5:4;
    internal int StudyLevel(string id,int rank) => Advanced(id)?Math.Min(Cap,MasteryLevel(id,rank)):MaxRank(id)==4?NeedLevel(rank):rank switch
    {
        0=>3,1=>5,2=>8,3=>12,_=>16
    };
    private bool StudyBranch(string id)=>id==HeroDiscipline || id==Mastery || Passive(id) ||
        id is "Стойкость" or "Выносливость" or "Сбор" or "Торг" or "Следопыт";
    internal bool CanStudy(string id) => Battle==null && Has("awake") && Points>0 &&
        StudyBranch(id) && Get(id)<MaxRank(id) && Level>=StudyLevel(id,Get(id));
    internal bool Study(string id)
    {
        if(!CanStudy(id)) return false;
        Add(id);
        Points--;
        if(id=="Выносливость") Energy=Math.Min(MaxEnergy,Energy+10);
        return true;
    }
}
