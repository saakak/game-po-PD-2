using System.Text.Json.Serialization;

namespace LabyrinthOfAncients.Engine;

public sealed partial class Chronicle
{
    // Store missing life, not a second health bar that can go stale on level-up
    // or when removing a coat. The active encounter owns its own exact HP.
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)]
    public int Wounds {get;set;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)]
    public bool DressingSpent {get;set;}

    internal int JourneyHealth=>Math.Max(1,BattleHealth-Wounds);
    internal static int DressingSize(int maximum,int hp)=>Math.Min(maximum-hp,(maximum*2+4)/5);
    internal int TravelHeal=>DressingSpent || Battle!=null?0:DressingSize(BattleHealth,JourneyHealth);

    internal bool DressOnRoad()
    {
        int amount=TravelHeal;
        if(amount<=0)return false;
        Wounds=BattleHealth-JourneyHealth-amount;
        DressingSpent=true;
        return true;
    }

    internal void RememberHealth(CaveState room,bool cleared)
    {
        if(room.Practice)return;
        // A knockout gets the player back on their feet, never a full refill.
        Wounds=room.Hp>0 ? Math.Max(0,room.MaxHealth-room.Hp) : BattleHealth*3/5;
        if(cleared)DressingSpent=false;
    }
}

internal sealed partial class CaveEncounter
{
    internal bool DewActive=>!Won && hero.Pair==GearPair.Dew;
    internal int HealAmount=>State.Practice || State.Hp<=0 || hero.DressingSpent || hero.Battle!=State
        ? 0 : DewActive ? Math.Min(State.MaxHealth-State.Hp,(State.MaxHealth+1)/2)
        : Chronicle.DressingSize(State.MaxHealth,State.Hp);

    internal bool DressWound()
    {
        int amount=HealAmount;
        if(amount<=0)return false;
        hero.DressingSpent=true;
        State.Hp+=amount;
        Feedback=$"Перевязка   ·   +{amount} здоровья";
        if(Won)
        {
            hero.RememberHealth(State,false);
            return true;
        }

        TrailThisTurn.Clear();
        HitsThisTurn.Clear();
        Pulses.Clear();
        ClearedThisTurn=TrapFired=false;
        ResetChimeAim();
        Played=null;
        hookAim=SpecialAim=false;
        Preview=Executed=null;
        Sound="heal";
        HitsThisTurn.Add((pawn,HitSource.Restore,-amount,0));
        return EndTurn(false);
    }
}
