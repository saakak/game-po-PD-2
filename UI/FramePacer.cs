using System.Diagnostics;

namespace LabyrinthOfAncients.UI;

// Rendering normally follows the compositor. On some WPF desktops it
// temporarily drops to one callback per two dispatcher timer ticks.
internal struct FramePacer
{
    private long lastRender,slowUntil;
    private bool timerFrame;
    internal long Last { get; private set; }

    internal bool Accept(long now,bool timer)
    {
        if(!timer)
        {
            if(lastRender!=0 && Stopwatch.GetElapsedTime(lastRender,now).TotalMilliseconds>23)
                slowUntil=now+Stopwatch.Frequency/3;
            lastRender=now;
        }
        // Keep normal vsync in charge. A timer frame can fill a slow interval,
        // but a rendering callback right behind it must not advance twice.
        double minimum=timer?(now<slowUntil?14:24):timerFrame?9:4;
        if(Last!=0 && Stopwatch.GetElapsedTime(Last,now).TotalMilliseconds<minimum)return false;
        timerFrame=timer;
        Last=now;
        return true;
    }
}
