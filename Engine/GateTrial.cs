using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine;

// Progress belongs to this gate, so closing the panel neither resets nor pays out.
public sealed class GateTrial
{
    internal const int Reward = 12;
    internal static ReadOnlySpan<int> Frieze => [1,2,0];
    private readonly int[] wheels;
    public bool IsSky { get; }
    public int Glyph(int i) => wheels[i];
    public int Count => wheels.Length;
    public string Title => IsSky ? "Замок небесной террасы" : "Клапаны Тартара";
    public string Rules => IsSky
        ? "Повтори узор над залом слева направо. Нажатие меняет одну руну. За солнцем идёт луна, затем звезда."
        : "Погаси все четыре огня. Поворот клапана меняет его огонь и огни ближайших соседей.";
    public string Hint => IsSky
        ? "На витраже слева направо — " + string.Join(", ", Frieze.ToArray().Select(i => Symbol(i).ToLowerInvariant())) + "."
        : "Сбрось клапаны, затем поверни первый и третий слева.";
    // Each valve is a toggle. Two turns commute and a double turn cancels,
    // so the shortest solution is one of just sixteen subsets.
    internal int NextTurn()
    {
        if(IsSky)return Enumerable.Range(0,Count).FirstOrDefault(i=>!Matched(i),-1);
        int current=0;
        for(int i=0;i<Count;i++)current|=wheels[i]<<i;
        for(int steps=1;steps<=Count;steps++)
        for(int mask=1;mask<(1<<Count);mask++)
        {
            if(System.Numerics.BitOperations.PopCount((uint)mask)!=steps)continue;
            int changed=(mask^(mask<<1)^(mask>>1))&((1<<Count)-1);
            if(changed==current)return System.Numerics.BitOperations.TrailingZeroCount((uint)mask);
        }
        return -1;
    }

    public string Reaction => IsSky ? "Витраж запел. В тайнике блеснули монеты." : "Давление упало. Из трубы выкатилась горсть монет.";
    public bool Solved => IsSky ? wheels.AsSpan().SequenceEqual(Frieze) : wheels.All(value => value == 0);
    public bool Claimed { get; internal set; }
    internal int[] SaveWheels() => wheels.ToArray();
    internal void Resume(int[] values, bool claimed)
    {
        if (values.Length != Count || values.Any(n => n < 0 || n > (IsSky ? 2 : 1)))
            throw new ArgumentException("Повреждено положение колёс.");
        values.CopyTo(wheels, 0);
        if (claimed != Solved) throw new ArgumentException("Не совпадает состояние механизма.");
        Claimed = claimed;
    }
    private static string Symbol(int i) => i switch { 0 => "Солнце", 1 => "Луна", _ => "Звезда" };
    public string Label(int i) => IsSky ? Symbol(wheels[i]) : wheels[i] == 0 ? "Погашен" : "Горит";
    public bool Matched(int i) => IsSky ? wheels[i] == Frieze[i] : wheels[i] == 0;

    internal GateTrial(BiomeType biome)
    {
        if (biome is not (BiomeType.HallOfTartarus or BiomeType.SunkenTemple)) throw new ArgumentOutOfRangeException(nameof(biome));
        IsSky = biome == BiomeType.SunkenTemple;
        wheels = new int[IsSky ? Frieze.Length : 4];
        Reset();
    }

    public void Turn(int index)
    {
        if (Claimed || index < 0 || index >= Count) return;
        if (IsSky)
        {
            wheels[index] = (wheels[index] + 1) % 3;
            return;
        }
        for (int i = Math.Max(0,index-1); i <= Math.Min(Count-1,index+1); i++)
            wheels[i] ^= 1;
    }

    public void Reset()
    {
        if (Claimed) return;
        Array.Clear(wheels);
        if (IsSky) return;
        Turn(0);
        Turn(2);
    }
}
