namespace LabyrinthOfAncients.Engine;

// Clockwise ports N, E, S, W. Follow the actual connections rather than
// comparing each tile to a single solution. A straight tile has two poses.
internal sealed class RuneBoard
{
    internal const int Side=3, Count=Side*Side;
    private static readonly int[] Example=[10,10,12,6,10,9,3,10,10];
    private readonly int[] ports=new int[Count];
    internal int Mask(int i) => ports[i];
    internal bool Lit(int i) => (connected & (1<<i))!=0;
    internal bool Solved => connected==(1<<Count)-1 && (ports[^1]&2)!=0;
    internal int Progress => System.Numerics.BitOperations.PopCount((uint)connected);
    internal int Hint => Solved ? -1 : Enumerable.Range(0,Count).First(i=>ports[i]!=Example[i]);
    private int connected;

    internal RuneBoard() => Reset();

    internal void Reset()
    {
        Example.CopyTo(ports,0);
        foreach(int i in new[]{1,2,2,2,3,3,4,5,7}) Rotate(i);
        Trace();
    }
    private void Rotate(int i) => ports[i]=(ports[i]<<1 & 15) | (ports[i]>>3);
    internal void Turn(int i)
    {
        if(i<0 || i>=Count || Solved) return;
        Rotate(i);
        Trace();
    }
    internal void ShowSolution()
    {
        Example.CopyTo(ports,0);
        Trace();
    }
    private void Trace()
    {
        connected=0;
        int cell=0,entry=8;
        while(!Lit(cell) && (ports[cell]&entry)!=0)
        {
            connected|=1<<cell;
            int exit=ports[cell]^entry;
            int next=exit switch
            {
                1 when cell>=Side=>cell-Side,
                2 when cell%Side<Side-1=>cell+1,
                4 when cell<Count-Side=>cell+Side,
                8 when cell%Side>0=>cell-1,
                _=>-1
            };
            if(next<0) return;
            cell=next;
            entry=exit switch {1=>4,2=>8,4=>1,_=>2};
        }
    }
}
