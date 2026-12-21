namespace LabyrinthOfAncients.Engine;

// Water has a 5-unit flask (left) and a 3-unit flask (right). Gears carry
// quarter-turn marks. A gear turns the neighbouring pinions in reverse.
internal sealed class WorkshopPuzzle
{
    internal bool Liquid {get;}
    internal int Goal {get;}
    internal int Recipe {get;}
    internal int ShiftDay {get;}
    internal bool Claimed {get;private set;}
    internal bool Claim()
    {
        if(!Complete || Claimed)return false;
        return Claimed=true;
    }
    internal int Position {get; private set;}
    internal int Moves {get; private set;}
    internal int Count=>Liquid?6:3;
    private readonly int start;
    internal WorkshopPuzzle(bool liquid,int recipe,int shiftDay=0)
    {
        Liquid=liquid;
        Recipe=Math.Clamp(recipe,0,3);
        // The introductory lesson and each recipe stay learnable. Work shifts
        // change daily and a restart cannot reroll the current assignment.
        ShiftDay=Recipe==0?Math.Max(0,shiftDay):0;
        int variant=ShiftDay==0?Recipe:ShiftDay%4;
        Goal=liquid ? new[]{2,4,3,1}[variant] : 0;
        start=liquid ? (ShiftDay==0?0:new[]{3,12,4,16}[variant]) : new[]{22,45,38,53}[variant];
        Position=start;
    }
    internal int Left=>Position/4;
    internal int Right=>Position%4;
    internal int Gear(int i)=>(Position>>(i*2))&3;
    internal bool Complete=>Solved(Position);
    private bool Solved(int p)=>Liquid?p/4==Goal:p==0;
    internal void Reset(){if(!Claimed){Position=start;Moves=0;}}

    private int Apply(int p,int key)
    {
        if(Liquid)
        {
            int a=p/4,b=p%4;
            int lr=Math.Min(a,3-b),rl=Math.Min(b,5-a);
            return key switch {0=>20+b,1=>a*4+3,2=>p-lr*3,3=>p+rl*3,4=>b,5=>a*4,_=>p};
        }
        int result=0;
        for(int i=0;i<3;i++)
        {
            int delta=Math.Abs(key-i) switch {0=>1,1=>-1,_=>0};
            result|=((((p>>(2*i))&3)+delta+4)%4)<<(2*i);
        }
        return result;
    }

    internal bool Available(int key)=>!Complete && key>=0 && key<Count && Apply(Position,key)!=Position;
    internal bool Move(int key)
    {
        if(!Available(key))return false;
        Position=Apply(Position,key);
        Moves++;
        return true;
    }

    // Breadth-first hints begin at the player's actual configuration, so
    // trying a wrong move never makes the instructions stale.
    internal int Hint()
    {
        if(Complete)return -1;
        var seen=new HashSet<int>{Position};
        var q=new Queue<(int Point,int First)>();
        q.Enqueue((Position,-1));
        while(q.TryDequeue(out var here))
        for(int key=0;key<Count;key++)
        {
            int next=Apply(here.Point,key);
            if(!seen.Add(next))continue;
            int first=here.First<0?key:here.First;
            if(Solved(next))return first;
            q.Enqueue((next,first));
        }
        throw new InvalidOperationException("Нет решения для мастерской.");
    }
}
