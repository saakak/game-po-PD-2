using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using LabyrinthOfAncients;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;
using NAudio.Wave;

namespace LabyrinthOfAncients.UI
{
    public sealed partial class GameAudio
    {
        private float[]? capture;
        private int cursor;
        internal Action<int>? CaptureUpdated;
        private static readonly bool Quiet = Environment.GetEnvironmentVariable("LOA_QA_QUIET") == "1";
        partial void OnMixed(float[] buffer,int offset,int count)
        {
            if(capture!=null)
            {
                int n=Math.Min(count,capture.Length-cursor);
                Array.Copy(buffer,offset,capture,cursor,n);
                cursor+=n;
                CaptureUpdated?.Invoke(cursor/2);
            }
            // Optional for unattended QA. Inspect the same final PCM but avoid
            // leaving a background game playing through the user's speakers.
            if(Quiet) Array.Clear(buffer,offset,count);
        }
        internal int CaptureFrames { get { lock(sync)return cursor/2; } }

        internal void BeginCapture(int seconds)
        {
            lock(sync)
            {
                capture=new float[seconds*2*Rate];
                cursor=0;
            }
        }
        internal (float[] Data,int Size) EndCapture()
        {
            lock(sync)
            {
                float[] pcm=capture!;
                capture=null;
                return (pcm,cursor);
            }
        }
        internal void ValidateClips()
        {
            foreach(var kind in Enum.GetNames<EnemyType>().Concat(Enum.GetNames<BossType>().Except(["None"])))
                if(!bank.ContainsKey(kind+"-attack"))throw new Exception(kind);
            foreach(string k in Enum.GetNames<OracleSpell>().Concat(new[]{"sword","critical","guard","shield","counter",
                "hook","bolt","trap","thorn","claw","maul","bear-command","bear-return","bash","rush","spring-bolt","roar","teleport","dragon",
                "dragon-breath","orb-shot","frost","lightning","fire","phantom-strike","intent","impact","miss",
                "Belfry","Belfry-phase","Ett","Ett-phase","Ile","Liara","Liara-phase","Gorn","Gorn-phase",
                "Charcoal","Ancient","Ancient-phase","watch-call","level","death","victory","forge-3","hooves","step","stone"}))
                if(!bank.ContainsKey(k))throw new Exception(k);
            Console.WriteLine($"Loaded {bank.Count} cues / {bank.Sum(p=>p.Value.Takes.Count)} samples");
        }
        internal void VerifyVariants()
        {
            lock(sync)
            {
                foreach(string k in new[]{"sword","critical","impact","impact-iron","impact-rock","impact-bone","impact-echo",
                    "hook","shield","claw","bolt","thorn","orb-shot","step","bash","rush","spring-bolt"})
                    if(bank[k].Takes.Count<2 || bank[k].Takes[0].SequenceEqual(bank[k].Takes[1]))
                        throw new Exception("No variation for "+k);
                var rng=new Random(412);
                foreach(var (name,original) in bank)
                {
                    if(original.Takes.Count<2)continue;
                    var clip=new Clip();
                    clip.Takes.AddRange(original.Takes);
                    float[]? previous=null;
                    for(int i=0;i<20;i++)
                    {
                        var cycle=new HashSet<float[]>();
                        for(int t=0;t<clip.Takes.Count;t++)
                        {
                            var current=clip.Draw(rng);
                            if(previous==current || !cycle.Add(current))throw new Exception("Repeated take "+name);
                            previous=current;
                        }
                    }
                }
                Console.WriteLine("Every multi-take event shuffled without adjacent repeats across 20 cycles.");
            }
        }
        internal void VerifyLoops()
        {
            foreach(var (folder,streams) in new[]{("Score",score),("Ambience",beds)})
            {
                var files=Directory.GetFiles(Path.Combine(Root,folder),"*.ogg")
                    .Select(file=>Path.GetFileNameWithoutExtension(file)).ToHashSet(StringComparer.Ordinal);
                if(!files.SetEquals(streams.Keys)) throw new Exception($"Files and active streams differ in {folder}");
            }
            if(!score.ContainsKey(Port) || !beds.ContainsKey("surf"))throw new Exception("Missing coast audio");
            foreach(var track in score.Values.Concat(beds.Values))
            {
                if(track.StarvedFrames!=0 || track.Failed || track.Frames<Rate*2)
                    throw new Exception("Stream did not play cleanly "+track.Key);
                Console.WriteLine($"{track.Key}   {track.Frames} frames   0 missed");
            }
        }
    }
}

internal static class AudioChecks
{
    // Drive the same streaming decoder faster than wall time, with odd-sized
    // packets so both a packet and the circular buffer split a musical phrase.
    private static void VerifyWraps()
    {
        foreach (var group in new[] { "Score", "Ambience" })
        {
            string root=Path.Combine(AppContext.BaseDirectory, "Assets", "Audio", group);
            foreach(string file in Directory.GetFiles(root,"*.ogg"))
            {
                string key=Path.GetFileNameWithoutExtension(file);
                using var decoder=new NVorbis.VorbisReader(file);
                long frames=decoder.TotalSamples;
                using var stream=new ScoreStream(root,key,1);
                var b=new float[1726];
                double seam=0;
                long limit=frames*2+128;
                var timeout=Stopwatch.StartNew();
                while(stream.Frames<limit)
                {
                    if(stream.Failed || timeout.Elapsed.TotalSeconds>25) throw new Exception("Stalled "+key);
                    if(!stream.Ready || stream.BufferedSamples<b.Length)
                    {
                        Thread.Sleep(1);
                        continue;
                    }
                    long start=stream.Frames;
                    Array.Clear(b);
                    stream.Mix(b,0,b.Length,true,1);
                    for(int turn=1;turn<=2;turn++)
                    {
                        long at=frames*turn;
                        if(at<start || at>stream.Frames) continue;
                        for(long f=Math.Max(at-1,start); f<Math.Min(at+1,stream.Frames);f++)
                        {
                            int i=(int)((f-start)*2);
                            seam=Math.Max(seam,Math.Max(Math.Abs(b[i]),Math.Abs(b[i+1])));
                        }
                    }
                }
                if(stream.Loops!=2 || stream.StarvedFrames!=0 || !double.IsFinite(seam) || seam>1e-6)
                    throw new Exception($"Loop edge {key}: {stream.Loops} wraps, peak {seam}");
                Console.WriteLine($"{key} 2 exact wraps, {frames} frames each, endpoint {seam}.");
            }
        }
    }

    internal static void Run(MainWindow w,string output)
    {
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var mix=(GameAudio)typeof(MainWindow).GetField("gameAudio",flags)!.GetValue(w)!;
        void Wait(int ms)
        {
            var frame=new DispatcherFrame();
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};
            timer.Tick+=(_,_)=>{timer.Stop();frame.Continue=false;};
            timer.Start();Dispatcher.PushFrame(frame);
        }
        void Click(string name)
        {
            var b=(Button)w.FindName(name);
            if(!b.IsVisible || !b.IsEnabled)throw new Exception(name);
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            w.UpdateLayout();
        }
        void Level(string name,double value)=>((Slider)w.FindName(name+"VolumeSlider")).Value=value;
        void Write(string file)
        {
            var (pcm,n)=mix.EndCapture();
            if(n<44100)throw new Exception("No PCM on audio device");
            double sum=0;float peak=0;
            for(int i=0;i<n;i++)
            {
                float s=pcm[i];
                peak=Math.Max(peak,Math.Abs(s));sum+=s*s;
            }
            double rms=Math.Sqrt(sum/n);
            if(peak>.962 || !double.IsFinite(sum) || rms<.004)throw new Exception("Clipped or silent: "+file);
            using var writer=new WaveFileWriter(Path.Combine(output,file+".wav"),new WaveFormat(44100,16,2));
            writer.WriteSamples(pcm,0,n);
            Console.WriteLine($"{file}   {n/88200d:0.00} s   peak {20*Math.Log10(peak):0.0} dB   RMS {20*Math.Log10(rms):0.0} dB");
        }
        mix.ValidateClips();mix.VerifyVariants();
        Wait(1120);
        Click("SettingsButton");
        Level("Music",0);Level("Ambient",0);
        Wait(200);
        mix.BeginCapture(14);
        foreach(var b in new[]{"DemoSword","DemoSword","DemoShield","DemoHook","DemoDruid","DemoKeeper","DemoKeeper","DemoKeeper","DemoBoss"})
        {
            Click(b);Wait(b switch{"DemoSword"=>545,"DemoShield" or "DemoHook"=>924,_=>1198});
        }
        foreach(string key in new[]{"sword","shield","counter","hook","trap","thorn","maul","AbyssMinotaur-attack","Cerberus-attack","GorgonEuryale-attack","Ancient-phase"})
            if(mix.Heard(key)==0)throw new Exception("No audio "+key);
        Write("velis-actions");
        mix.BeginCapture(8);
        foreach(var (button,cue) in new[]{("DemoBash","bash"),("DemoRush","rush"),("DemoSpring","spring-bolt")})
        {
            int before=mix.Heard(cue);
            Click(button);Wait(840);Click(button);Wait(1080);
            if(mix.Heard(cue)!=before+2)throw new Exception("Missing special action "+cue);
        }
        Write("velis-mastery");
        Level("Master",0);
        Wait(265);mix.BeginCapture(1);Click("DemoDruid");Wait(419);
        var silence=mix.EndCapture();
        if(silence.Size<2048||silence.Data.Any(v=>v!=0))throw new Exception("Master mute");
        Level("Master",.8);Level("Music",.45);Level("Effects",.7);
        mix.BeginCapture(45);
        foreach(string key in new[]{GameAudio.Title,GameAudio.Velis,GameAudio.Road,GameAudio.Port,GameAudio.Night,GameAudio.Encounter,GameAudio.Foundry,GameAudio.Keeper})
        {
            if(key!=GameAudio.Title) Click("MusicNext");
            Wait(1460);
            if(mix.Monitor().Track!=key)throw new Exception("No music "+key);
            if(key==GameAudio.Encounter)
            {
                Click("DemoSword");Wait(780);Click("DemoShield");Wait(1150);Click("DemoHook");Wait(790);
            }
            if(key==GameAudio.Foundry){ Click("DemoDruid");Wait(790);Click("DemoKeeper"); }
            if(key==GameAudio.Keeper){ Click("DemoBoss");Wait(860);Click("DemoShield"); }
            Wait(2620);
        }
        Write("velis-mix");
        Click("MusicPrevious");Wait(1190);
        if(mix.Monitor().Track!=GameAudio.Foundry)throw new Exception("Previous track");
        Level("Music",0);Click("SettingsBack");Wait(1275);
        if(mix.Monitor().Track!=GameAudio.Title)throw new Exception("Theme rollback");
        // Exercise the same area routing method called by movement and rest in WPF.
        var story=(Chronicle)typeof(MainWindow).GetField("story",flags)!.GetValue(w)!;
        var scene=typeof(MainWindow).GetMethod("WorldAmbience",flags)!;
        void Valley(int x,int y,int hour,string theme)
        {
            story.Region="Долина";
            story.X=x;story.Y=y;story.Minutes=hour*60;
            scene.Invoke(w,null);
            Wait(1450);
            if(mix.Monitor().Track!=theme)throw new Exception("Valley sound at "+x);
            mix.SmithAtWork();
            Wait(1400);
        }
        mix.SetVolumes(.85,0,0,.8);
        mix.BeginCapture(42);
        Valley(14,25,9,GameAudio.Velis);
        Valley(24,22,10,GameAudio.Velis);
        if(mix.Heard("forge-1")==0)throw new Exception("Smith not heard in ambient channel");
        Valley(70,25,13,GameAudio.Road);
        Valley(92,23,18,GameAudio.Night);
        Valley(92,23,8,GameAudio.Road);
        Valley(100,43,15,GameAudio.Road);
        story.Region=Tideway.Isle;story.X=8;story.Y=21;scene.Invoke(w,null);Wait(3200);
        if(mix.Monitor().Track!=GameAudio.Port)throw new Exception("Ship theme");
        foreach(var biome in new[]{BiomeType.ForgottenCatacombs,BiomeType.CrystalMine,BiomeType.HallOfTartarus,BiomeType.SunkenTemple})
        {
            mix.SetBiome(biome);
            Wait(3050);
        }
        Write("velis-ambience");
        mix.SetVolumes(.8,.45,.7,.45);
        Valley(49,26,18,GameAudio.Night);
        mix.BeginCapture(7);mix.PlayCue("watch-call");Wait(5150);
        Write("velis-code");
        mix.VerifyLoops();
        mix.BeginCapture(3);
        for(int i=0;i<13;i++)
        {
            foreach(var enemy in Enum.GetNames<EnemyType>())mix.PlayCue(enemy+"-attack");
            mix.PlayCue("shield");mix.PlayCue("impact");
            Wait(96);
        }
        Wait(500);Write("audio-stress");
        VerifyWraps();
        Console.WriteLine("Passed WinMM, preview, transitions, layering, mute and two wraps of every stream");
    }
}
