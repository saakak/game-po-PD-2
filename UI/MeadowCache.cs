using System.Windows.Media.Imaging;
using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients.UI;

// Only immutable ground art lives here. The province remains authoritative
// for collisions, while gates, actors and player discoveries are separate layers.
internal sealed class MeadowCache
{
    internal const int Block=128;
    private readonly object sync=new();
    private readonly Dictionary<(int X,int Y),(BitmapSource Image,long Use)> cache=new();
    private readonly Queue<(int X,int Y)> pending=new();
    private long serial;
    private int limit=52;
    private bool working;
    private (int X,int Y,int Right,int Bottom)? requested;
    internal int DrawMisses {get;private set;}
    internal int Count { get { lock(sync)return cache.Count; } }
    internal int Limit { get { lock(sync)return limit; } }

    private static BitmapSource Render((int X,int Y) at)
    {
        var art=new VelisArt(Block,Block);
        if(Highway.At(at.X*8) is {} road)art.TrailGround(road,at.X*8,at.Y*8);
        else art.Ground(at.X*Block,at.Y*Block);
        return art.Image(); // Frozen by VelisArt.Image before sharing across threads.
    }

    private void Trim()
    {
        while(cache.Count>limit)
            cache.Remove(cache.MinBy(pair=>pair.Value.Use).Key);
    }

    // Do not wait for a worker on a teleport, a window resize or a cold start.
    // The fallback builds the same pixels. The cache lock never covers painting.
    internal BitmapSource Draw(int x,int y)
    {
        var at=(x,y);
        lock(sync)
        {
            if(cache.TryGetValue(at,out var entry))
            {
                cache[at]=(entry.Image,++serial);
                return entry.Image;
            }
        }
        DrawMisses++;
        var result=Render(at);
        lock(sync)
        {
            cache[at]=(result,++serial);
            Trim();
        }
        return result;
    }

    // One worker per window. Movement replaces the queue, so a carriage ride
    // can't leave a long trail of obsolete work ahead of the visible blocks.
    internal void Warm(int x,int y,int right,int bottom)
    {
        var bounds=(x,y,right,bottom);
        if(requested==bounds)return;
        requested=bounds;
        lock(sync)
        {
            pending.Clear();
            limit=Math.Max(52,(right-x+1)*(bottom-y+1)+8);
            for(int i=x;i<=right;i++)
            for(int j=y;j<=bottom;j++)
            {
                var key=(i,j);
                if(cache.TryGetValue(key,out var current))cache[key]=(current.Image,++serial);
                else pending.Enqueue(key);
            }
            Trim();
            if(working || pending.Count==0)return;
            working=true;
        }
        _=Task.Run(Prepare);
    }

    private void Prepare()
    {
        while(true)
        {
            (int X,int Y) next;
            lock(sync)
            {
                if(!pending.TryDequeue(out next)){working=false;return;}
                if(cache.ContainsKey(next))continue;
            }
            try
            {
                var result=Render(next);
                lock(sync)
                {
                    if(cache.TryAdd(next,(result,++serial)))Trim();
                }
            }
            catch(Exception e) when(e is InvalidOperationException or NotSupportedException)
            {
                // A restricted WPF host can still construct images on its STA thread.
                System.Diagnostics.Trace.WriteLine(e);
                lock(sync){pending.Clear();working=false;}
                return;
            }
        }
    }
}
