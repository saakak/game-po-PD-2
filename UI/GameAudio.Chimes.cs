namespace LabyrinthOfAncients.UI;

public sealed partial class GameAudio
{
    // Five small mono voices. D, F# and A are the three playable bells.
    // Slightly split partials let the strike soften into a slower beating
    // tail. No synthesizer or file IO runs in the mixer's callback.
    internal static float[] BellTone(double hz,double length,double weight)
    {
        var buffer=new float[(int)(Rate*length)];
        for(int i=0;i<buffer.Length;i++)
        {
            double t=i/(double)Rate;
            double a=hz*Math.Tau*t;
            double rim=(.38*Math.Sin(a*2.013)+.17*Math.Sin(a*3.94+1)+.09*Math.Sin(a*5.31))*Math.Exp(-14*t);
            double body=(.65*Math.Sin(a)+.21*Math.Sin(a*1.003)+.14*Math.Sin(a*.501))*Math.Exp(-5.3*t);
            double attack=1-Math.Exp(-730*t);
            double release=Math.Min(1,(buffer.Length-1-i)/(Rate*.045));
            buffer[i]=(float)((rim+body)*weight*attack*release);
        }
        return buffer;
    }

    private void LoadBells()
    {
        void Register(string key,double hz,double length,double level)
        {
            var clip=new Clip();
            clip.Takes.Add(BellTone(hz,length,level));
            bank[key]=clip;
        }
        Register("bell-0",293.665,.8,.42);
        Register("bell-1",369.994,.77,.39);
        Register("bell-2",440,.73,.37);
        Register("bell-catch",587.33,.55,.31);
        Register("bell-strike",146.83,.91,.47);
    }
}
