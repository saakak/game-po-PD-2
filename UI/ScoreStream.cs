using System.IO;
using NVorbis;

namespace LabyrinthOfAncients.UI;

// A single decoder writes ahead of the sound device. If a cue changes, the
// previous stream waits, preserving its position for the return journey.
// Files are stereo 44.1 kHz. No disk reads or Vorbis decoding in the audio callback.
internal sealed class ScoreStream : IDisposable
{
    internal const int Rate = 44100;
    private const int Block = 4096;
    private readonly float[] ring = new float[Block * 48];
    private readonly SemaphoreSlim refill = new(0, 1);
    private readonly Task worker;
    private long written;
    private long read;
    private volatile bool stopping;
    internal volatile bool Failed;
    internal long StarvedFrames { get; private set; }
    internal long Frames => Volatile.Read(ref read) / 2;
    internal int BufferedSamples => (int)(Volatile.Read(ref written) - Volatile.Read(ref read));
    internal bool Ready => Frames > 0 || BufferedSamples >= 4 * Block;
    internal float Gain { get; private set; }
    internal float Level { get; }
    internal float Volume { get; set; }=1;
    internal float Pan { get; set; }
    internal string Key { get; }
    internal int Loops { get; private set; }
    internal ScoreStream(string directory, string key, float level)
    {
        Key = key;
        Level = level;
        worker = Task.Run(() => Decode(Path.Combine(directory, key + ".ogg")));
    }

    private async Task Decode(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            using var decoder = new VorbisReader(stream, false);
            if (decoder.SampleRate != Rate || decoder.Channels != 2 || decoder.TotalSamples < Block)
                throw new InvalidDataException(path);
            long length = decoder.TotalSamples;
            long position = 0;
            while (!stopping)
            {
                if (written - Volatile.Read(ref read) > ring.Length - Block)
                {
                    await refill.WaitAsync().ConfigureAwait(false);
                    continue;
                }
                int offset = (int)(written % ring.Length);
                int capacity = Math.Min(Block, ring.Length - offset);
                int count = decoder.ReadSamples(ring, offset, capacity);
                if (count == 0)
                {
                    // Wrap inside the ahead buffer, never from a UI timer or MediaEnded event.
                    decoder.SamplePosition = 0;
                    position = 0;
                    count = decoder.ReadSamples(ring, offset, capacity);
                    if (count == 0) throw new InvalidDataException(path);
                    Loops++;
                }
                // Ogg endpoints need not be at zero, even on music loops cut exactly
                // to the beat. Taper 1.45 ms on either side without dropping samples.
                const int edge = 64;
                long end = position + count / 2;
                if (position < edge || end > length - edge)
                {
                    for (int i = 0; i < count; i += 2)
                    {
                        long frame = position + i / 2;
                        long distance = Math.Min(frame, length - 1 - frame);
                        if (distance >= edge) continue;
                        float t = Math.Max(0, distance) / (float)edge;
                        float gain = t * t * (3 - 2 * t);
                        ring[offset + i] *= gain;
                        ring[offset + i + 1] *= gain;
                    }
                }
                position = end;
                Volatile.Write(ref written, written + count);
            }
        }
        catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException or
            InvalidOperationException or UnauthorizedAccessException or NotSupportedException)
        {
            Failed = true;
            System.Diagnostics.Trace.WriteLine($"Музыка {Key}: {e.Message}");
        }
    }

    private float previousLeft, previousRight;
    internal void Mix(float[] target, int offset, int count, bool active, float level, float pan=0)
    {
        if (!Ready || (!active && Gain <= 0)) return;
        long cursor = read;
        int available = Math.Min(count, BufferedSamples);
        if (available < count) StarvedFrames += (count-available)/2;
        float delta = (active ? 1f : -1f) / (Rate * .84f);
        float envelope = Gain;
        int index = (int)(cursor % ring.Length);
        // Ramp even the distance and pan controls across the hardware packet.
        float left=Level*level*MathF.Sqrt(1-pan),right=Level*level*MathF.Sqrt(1+pan);
        float startL=previousLeft,startR=previousRight;
        float stepL=(left-startL)*2/count,stepR=(right-startR)*2/count;
        previousLeft=left;
        previousRight=right;
        for (int i=0; i<available; i+=2)
        {
            envelope = Math.Clamp(envelope + delta, 0, 1);
            // Equal-power crossfade between unrelated arrangements.
            float gain = MathF.Sqrt(envelope);
            startL+=stepL; startR+=stepR;
            target[offset+i] += ring[index++] * gain * startL;
            target[offset+i+1] += ring[index++] * gain * startR;
            if (index == ring.Length) index=0;
        }
        Gain = envelope;
        Volatile.Write(ref read, cursor + available);
        if (Volatile.Read(ref written) - read < ring.Length - 8 * Block && refill.CurrentCount == 0)
            refill.Release();
    }

    public void Dispose()
    {
        stopping = true;
        if (refill.CurrentCount == 0) refill.Release();
        // An outstanding decoder may still be closing its file.
        _ = worker.ContinueWith(_ => refill.Dispose(), TaskScheduler.Default);
    }
}
