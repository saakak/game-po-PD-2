#nullable disable
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using LabyrinthOfAncients;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;

internal sealed partial class FieldChecks
{
    // Test-only preparations. Always run with the isolated launcher.
    private void PracticeFight(string name,int level=12)
    {
        State.Name=name;
        State.Region="Долина";
        State.Rank=3;
        State.Experience=(level-1)*80;
        State.Flags.Add("awake");
        State.Battle=null;
        State.BearHp=State.BearMax;
        State.Add(State.HeroDiscipline,3-State.TechniqueRank);
        State.Add(State.Mastery,3-State.MasterRank);
        call("PlaceTraveller",new Point(177,26));
        var f=State.BeginExcursion(Excursion.ById(EncounterId.Challenge));
        if(f==null)throw new Exception("Unavailable practice");
        w.GetType().GetField("fight",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(w,f);
        call("DrawFight");tick(2);
    }

    private void FrameCost(string title)
    {
        const int n=240;
        var times=new double[n];
        tick(35);
        long bytes=GC.GetAllocatedBytesForCurrentThread();
        for(int i=0;i<n;i++)
        {
            long start=Stopwatch.GetTimestamp();
            tick(1);
            times[i]=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        }
        bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
        Array.Sort(times);
        Console.WriteLine($"{title} UI median {times[n/2]:F3} ms p95 {times[n*95/100]:F3} ms avg {times.Average():F3} ms • {bytes/n} bytes/frame");
    }

    // A cold palette switch is a single frame, easy to miss in a p95.
    // Time the first update separately from the warmed-up neighbourhood.
    private void LightingCost()
    {
        w.Width=1920;w.Height=1080;w.UpdateLayout();
        Walk(15,25);tick(15);
        var terrain=(MeadowCache)get("meadow");
        void First(string title,Action change)
        {
            int cold=terrain.DrawMisses;
            long bytes=GC.GetAllocatedBytesForCurrentThread(),start=Stopwatch.GetTimestamp();
            change();
            double elapsed=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
            Console.WriteLine($"{title} first {elapsed:F3} ms • {bytes} bytes • cold {terrain.DrawMisses-cold}");
        }
        State.Minutes=17*60+59;
        tick(35);
        First("Zoom 100",()=>key(Key.Subtract));
        tick(35);
        First("Zoom 67",()=>key(Key.Subtract));
        FrameCost("Wide day");
        First("Sunset",()=>{State.Minutes=18*60;tick(1);});
        State.Minutes=18*60+59;
        FrameCost("Wide sunset");
        First("Night",()=>{State.Minutes=19*60;tick(1);});
        FrameCost("Wide night");
        First("Dawn",()=>{State.Minutes=1440+6*60;tick(1);});
        First("Sunrise",()=>{State.Minutes=1440+7*60;tick(1);});
        Test(terrain.Count<=terrain.Limit && State.Hour==7,"daylight restored and bounded terrain cache");
        w.Width=1280;w.Height=800;w.UpdateLayout();
        KeyPress(Key.D0);
    }

    private void Motion()
    {
        w.Width=1280;w.Height=800;w.UpdateLayout();
        New("Мечник");Go("Выйти на улицу");
        FrameCost("Velis");
        LightingCost();
        PracticeFight("Крюкарь");
        FrameCost("Challenge");
        foreach(int level in new[]{12,25,40})
        foreach(string role in new[]{"Крюкарь","Мечник"})
        {
            PracticeFight(role,level);
            var f=Combat;
            int start=f.State.Hp,enemy=f.State.EnemyHp;
            int turn=-1;
            for(int i=0;i<60 && f.State.Hp>0 && !f.Won && turn!=f.State.Turn;i++)
            {
                turn=f.State.Turn;
                if(role=="Крюкарь")Tile(f.Enemy.Position);else KeyPress(Key.Q);
            }
            Test(!f.Won && f.State.Hp<=0,"predictable action cannot win alone");
            Console.WriteLine($"Trial {role} Lv{level}: same action ×{f.State.Turn}, enemy {enemy}→{f.State.EnemyHp}, hero {start}→{f.State.Hp}, won {f.Won}");
        }
    }
}
