#nullable disable
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using LabyrinthOfAncients;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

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
        Console.WriteLine($"{title} UI median {times[n/2]:F3} ms p95 {times[n*95/100]:F3} ms • {bytes/n} bytes/frame");
    }

    private void Motion()
    {
        w.Width=1280;w.Height=800;w.UpdateLayout();
        New("Мечник");Go("Выйти на улицу");
        FrameCost("Velis");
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
