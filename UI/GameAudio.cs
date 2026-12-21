using System.IO;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.Persistence;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace LabyrinthOfAncients.UI;

// One short-buffer output for music, the environment and simultaneous actions.
// Sounds are selected by gameplay events, independent of the UI language and colours.
public sealed partial class GameAudio : ISampleProvider, IDisposable
{
    internal const string Title = "fairy-adventure";
    internal const string Velis = "mystical-rpg-maker-town-theme";
    internal const string Road = "bards-tale";
    internal const string Port = "port-town";
    internal const string Night = "forest-whisper";
    internal const string Encounter = "fairy-battles";
    internal const string Foundry = "heat-battle";
    internal const string Keeper = "fairy-boss-battles";
    private const int Rate = ScoreStream.Rate;
    private const int VoiceLimit = 24;
    private static readonly string Root = Path.Combine(AppContext.BaseDirectory, "Assets", "Audio");
    private readonly object sync = new();
    private readonly Dictionary<string, ScoreStream> score = new();
    private readonly Dictionary<string, Clip> bank = new();
    private readonly List<Voice> voices = new(VoiceLimit);
    private readonly Dictionary<string, ScoreStream> beds = new();
    private readonly Random variation = new();
    private WaveOutEvent? output;
    private ScoreStream? requested, playing;
    private string? environment, local;
    private float localGain, localPan;
    private long nextAnvil;
    private bool disposed;
    private float effectsVolume, musicVolume, ambientVolume, musicTrim=1, duck=1;
    private int duckFrames;
    private long clock, lastStep = -Rate, lastAttempt;
    public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(Rate, 2);

    private sealed class Clip
    {
        internal readonly List<float[]> Takes = new();
        internal long Last = -10 * Rate;
        private int[] order = [];
        private int cursor;

        internal float[] Draw(Random random)
        {
            if (Takes.Count == 1) return Takes[0];
            if (cursor >= order.Length)
            {
                int previous = cursor > 0 ? order[^1] : -1;
                if (order.Length == 0) order = Enumerable.Range(0, Takes.Count).ToArray();
                random.Shuffle(order);
                if (order[0] == previous)
                {
                    int other = random.Next(1, order.Length);
                    (order[other], order[0]) = (order[0], order[other]);
                }
                cursor = 0;
            }
            return Takes[order[cursor++]];
        }
        internal int Rendered;
    }
    private sealed class Voice(float[] samples, Clip owner, float volume, float balance, int delay, int priority,bool ambient)
    {
        internal readonly bool Ambient = ambient;
        internal readonly Clip Owner = owner;
        internal readonly int Priority = priority;
        internal readonly float[] Data = samples;
        internal readonly float Left = volume * MathF.Sqrt(1-balance);
        internal readonly float Right = volume * MathF.Sqrt(1+balance);
        internal int Position = -delay;
        internal bool Started;
    }

    public void Start(GameSettings settings)
    {
        SetVolumes(settings);
        string folder = Path.Combine(Root, "Foley");
        if (Directory.Exists(folder))
            foreach (string file in Directory.EnumerateFiles(folder, "*.wav").OrderBy(p=>p))
                LoadClip(Path.GetFileNameWithoutExtension(file).Split('.')[0], file);
        // The small harp plays a consonant triad from the same glass chime
        // as the lock. Separate keys also allow the notes to ring together.
        string chime=Path.Combine(folder,"resonance.wav");
        LoadClip("harp-0",chime,.75);
        LoadClip("harp-1",chime,.9375);
        LoadClip("harp-2",chime,1.125);
        // Shorter sabre and heavier hunting bow, with two distinct takes
        // each. The source recordings ship with the other weapon sounds.
        foreach(string take in new[]{".wav",".2.wav"})
        {
            LoadClip("Highwayman-attack",Path.Combine(folder,"sword"+take),1.16);
            LoadClip("Poacher-attack",Path.Combine(folder,"ChthonicArcher-attack"+take),.86);
        }
        LoadBells();
        SetBiome(null);
        TryOutput();
    }

    private void TryOutput()
    {
        lastAttempt = Environment.TickCount64;
        try
        {
            output?.Dispose();
            output = new WaveOutEvent { DesiredLatency=48, NumberOfBuffers=3 };
            output.Init(new SampleToWaveProvider16(this));
            output.Play();
        }
        catch (Exception ex) when (ex is NAudio.MmException or InvalidOperationException or ArgumentException)
        {
            // Headless machines and hot-unplugged devices must still allow play.
            System.Diagnostics.Trace.WriteLine("Звуковой выход: "+ex.Message);
            output?.Dispose();
            output = null;
        }
    }

    private void LoadClip(string cue,string path,double pitch=1)
    {
        try
        {
            if (!File.Exists(path)) return;
            using var wav = new WaveFileReader(path);
            var format = wav.WaveFormat;
            if (format.BitsPerSample!=16 || format.Channels is <1 or >2 ||
                format.Encoding != WaveFormatEncoding.Pcm || wav.Length>8_000_000 || wav.SampleCount<2) return;
            byte[] data = new byte[wav.Length];
            wav.ReadExactly(data);
            int stride = format.BlockAlign;
            double step = pitch*format.SampleRate / Rate;
            var samples = new float[(int)(wav.SampleCount / step)];
            float Sample(int i)
            {
                int offset=i*stride;
                int left=BitConverter.ToInt16(data,offset);
                return stride==2 ? left/32768f : (left+BitConverter.ToInt16(data,offset+2))/65536f;
            }
            for (int i=0;i<samples.Length;i++)
            {
                double position=i*step;
                int index=(int)position;
                float a=Sample(index);
                samples[i]=index+1>=wav.SampleCount ? a : a+(Sample(index+1)-a)*(float)(position-index);
            }
            if (!bank.TryGetValue(cue,out var clip)) bank[cue]=clip=new Clip();
            clip.Takes.Add(samples);
        }
        catch(Exception ex) when(ex is IOException or InvalidDataException or FormatException or UnauthorizedAccessException)
        {
            System.Diagnostics.Trace.WriteLine($"Звук {cue}: {ex.Message}");
        }
    }

    public void SetVolumes(GameSettings settings) =>
        SetVolumes(settings.MasterVolume,settings.MusicVolume,settings.EffectsVolume,settings.AmbientVolume);

    internal void SetVolumes(double master,double music,double effects,double ambient)
    {
        static float Unit(double v) => double.IsFinite(v) ? (float)Math.Clamp(v,0,1) : 0;
        lock(sync)
        {
            musicVolume=Unit(master)*Unit(music);
            ambientVolume=Unit(master)*Unit(ambient);
            effectsVolume=Unit(master)*Unit(effects);
        }
    }

    public void SetBiome(BiomeType? biome, bool boss=false, bool safe=false)
    {
        string theme=biome==null ? Title : safe ? Night : boss ? Keeper :
            biome==BiomeType.HallOfTartarus ? Foundry : Encounter;
        string? air = biome switch
        {
            null => null,
            BiomeType.CrystalMine => "shaft",
            BiomeType.HallOfTartarus => "furnace",
            BiomeType.SunkenTemple => "heights",
            _ => "crypt"
        };
        Scene(theme,air,safe ? .8f : 1);
    }

    // Only physical distance in world cells matters, regardless of camera position.
    internal void SetValley(bool indoors,bool night,bool road,string? near=null,float gain=0,float pan=0)
    {
        Scene(night ? Night : road ? Road : Velis, indoors ? null : night ? "night" : "grove",
            indoors ? .86f : 1,near,gain,pan);
    }

    internal void SetShore(bool overseas,bool night,float gain)
    {
        if(overseas) Scene(night?Night:Port,"surf",night?.84f:.88f);
        else Scene(night?Night:Road,night?"night":"grove",1,"surf",gain,.13f);
    }

    internal void SmithAtWork()
    {
        float pan,gain;
        lock(sync)
        {
            if(local!="hearth" || localGain<.12f || clock<nextAnvil)return;
            nextAnvil=clock+variation.Next(3*Rate,7*Rate);
            pan=localPan;
            gain=localGain;
        }
        PlayCue("forge-1",0,pan,gain*.23f,ambient:true);
        PlayCue("forge-2",361,pan,gain*.19f,ambient:true);
    }

    internal void PreviewMusic(string key) => Scene(key,null,1);
    internal string? CurrentTheme { get { lock(sync)return requested?.Key; } }
    internal void Calm() { lock(sync) musicTrim=.56f; }

    private void Scene(string theme, string? ambience, float trim,
        string? near=null, float gain=0, float pan=0)
    {
        lock(sync)
        {
            if(disposed) return;
            // Reference levels measured per recording, before the user's volume controls.
            float level=theme switch
            {
                Velis=>.76f, Title=>.41f, Road=>.49f, Port=>.435f, Night=>3.16f,
                Encounter=>.316f, Keeper=>.355f, Foundry=>.47f, _=>0
            };
            if(level==0) return;
            if(!score.TryGetValue(theme,out requested))
                score[theme]=requested=new ScoreStream(Path.Combine(Root,"Score"),theme,level);
            musicTrim=trim;
            localGain=Math.Clamp(gain,0,1);
            localPan=Math.Clamp(pan,-.48f,.48f);
            if(environment==ambience && local==near)return;
            environment=ambience;
            local=near;
            nextAnvil=clock+Rate;
            AddLoop(ambience);
            AddLoop(near);
        }
    }

    private void AddLoop(string? key)
    {
        if(key==null || beds.ContainsKey(key))return;
        float level=key switch
        {
            "grove"=>.46f, "night"=>.40f, "surf"=>.58f, "river"=>.93f, "hearth"=>.86f,
            "furnace"=>.69f, "shaft"=>.62f, "heights"=>.57f, _=>.56f
        };
        beds.Add(key,new ScoreStream(Path.Combine(Root,"Ambience"),key,level));
    }

    internal void PlayStep(string cue="stone")
    {
        if(clock-lastStep < Rate*(cue=="hooves" ? .19:.123)) return;
        lastStep=clock;
        PlayCue(cue);
    }

    public void PlayCue(string? cue,int delayMs=0,float pan=0,float gain=1,bool ambient=false)
    {
        if(disposed || string.IsNullOrEmpty(cue))return;
        if(output?.PlaybackState!=PlaybackState.Playing && Environment.TickCount64-lastAttempt>3000) TryOutput();
        lock(sync)
        {
            if((ambient ? ambientVolume : effectsVolume)<=0 || !bank.TryGetValue(cue,out var clip))return;
            bool enemy=cue.EndsWith("-attack",StringComparison.Ordinal);
            // Apply one contact policy to all material variants.
            string family=cue.StartsWith("impact-",StringComparison.Ordinal) ? "impact" : cue;
            int separation=family switch
            {
                "watch-call"=>3120, "heal"=>640, "burn"=>440,"intent"=>350,"gold"=>185,
                "impact" or "miss" or "shield"=>72, "ui" or "page"=>48,
                _=>enemy?92:33
            };
            // One cue per area cast instead of one copy per victim.
            long when=clock+Math.Max(0,delayMs)*Rate/1000;
            if(!ambient && when-clip.Last<Rate*separation/1000)return;
            int priority=family switch
            {
                "step" or "floorboards" or "stone" or "hooves" or "ui" or "page"=>0,
                "heal" or "burn" or "impact" or "gold"=>1,
                _=>enemy?1:2
            };
            if(voices.Count==VoiceLimit)
            {
                int index=voices.FindIndex(v=>v.Priority<priority);
                if(index<0)return;
                voices.RemoveAt(index);
            }
            if(!ambient)clip.Last=when;
            float trim=family switch
            {
                "step" or "floorboards" or "stone"=>.31f,
                "hooves"=>.39f, "ui" or "page" or "intent" or "burn"=>.43f,
                "gold" or "heal" or "pouch" or "guard"=>.56f,
                "impact" or "miss" or "gate" or "transition" or "trade"=>.70f,
                "watch-call"=>1.08f,
                _=>enemy?.62f:.89f
            };
            trim*=gain*(.97f+.06f*variation.NextSingle());
            voices.Add(new Voice(clip.Draw(variation),clip,trim,Math.Clamp(pan,-.48f,.48f),(int)(when-clock),ambient ? 0 : priority,ambient));
            if(cue is "watch-call" or "victory" or "death" or "shield" or "critical" or "trap" or "Ancient-phase")
                duckFrames=Math.Max(duckFrames,cue=="watch-call" ? Rate*4 : Rate/4);
        }
    }

    private float musicGain;
    // Leave headroom for several overlapping attacks. Soft knee only near full scale.
    private static float Limit(float s)
    {
        float a=MathF.Abs(s);
        if(a<=.72f)return s;
        return MathF.CopySign(.72f+.24f*(a-.72f)/(a-.48f),s);
    }

    public int Read(float[] buffer,int offset,int count)
    {
        Array.Clear(buffer,offset,count);
        lock(sync)
        {
            if(disposed)return 0;
            int frames=count/2;
            if(requested is {Ready:true,Failed:false}) playing=requested;
            float target=duckFrames>0 ? (duckFrames>Rate?.42f:.72f) : 1;
            duckFrames=Math.Max(0,duckFrames-frames);
            duck+=(target-duck)*Math.Min(1,frames/(Rate*(target<duck?.039f:.34f)));
            musicGain+=(musicTrim-musicGain)*Math.Min(1,frames/(Rate*.21f));
            foreach(var loop in score.Values)
                loop.Mix(buffer,offset,count,loop==playing,musicVolume*musicGain*duck);
            foreach(var loop in beds.Values)
            {
                bool close=local==loop.Key;
                bool baseLayer=environment==loop.Key;
                // Preserve outgoing volume for the tail of the crossfade.
                if (baseLayer || close)
                {
                    loop.Volume=close ? localGain : 1-localGain*.54f;
                    loop.Pan=close ? localPan : 0;
                }
                loop.Mix(buffer,offset,count,baseLayer||close,ambientVolume*loop.Volume,loop.Pan);
            }
            for(int i=voices.Count-1;i>=0;i--)
            {
                var v=voices[i];
                int first=Math.Max(0,-v.Position);
                int end=Math.Min(frames,v.Data.Length-v.Position);
                if(end>first && !v.Started)
                {
                    v.Owner.Rendered++;
                    v.Started=true;
                }
                float volume=v.Ambient ? ambientVolume : effectsVolume;
                for(int frame=first;frame<end;frame++)
                {
                    float sample=v.Data[v.Position+frame]*volume;
                    buffer[offset+frame*2]+=sample*v.Left;
                    buffer[offset+frame*2+1]+=sample*v.Right;
                }
                v.Position+=frames;
                if(v.Position>=v.Data.Length)voices.RemoveAt(i);
            }
            for(int i=offset;i<offset+count;i++)buffer[i]=Limit(buffer[i]);
            OnMixed(buffer,offset,count);
            clock+=frames;
            return count;
        }
    }

    // The test build can inspect the game's own mix without recording the desktop.
    partial void OnMixed(float[] buffer,int offset,int count);

    // Counters refer to PCM actually consumed by the device, never just queued requests.
    internal int Heard(string cue) { lock(sync) return bank.GetValueOrDefault(cue)?.Rendered ?? 0; }
    internal (string? Track,long Frames,long Starved) Monitor()
    {
        lock(sync)return (playing?.Key,playing?.Frames??0,playing?.StarvedFrames??0);
    }

    public void Dispose()
    {
        if(disposed)return;
        disposed=true;
        output?.Dispose();
        lock(sync)
        {
            foreach(var stream in score.Values)stream.Dispose();
            foreach(var bed in beds.Values)bed.Dispose();
            voices.Clear();
        }
    }
}
