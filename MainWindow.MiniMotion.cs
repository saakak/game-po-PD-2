using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    // One active board per overlay. Logical actions commit immediately.
    // Leaving the sheet cancels only the painting, never the player's move.
    private Action<double>? miniFrame;
    private void PlayMini(double duration,int frames,Action<double> paint,bool linear=false)
    {
        // Use the same capped frame delta as walking. A delayed WPF paint
        // or a minimized window should not consume an entire short action.
        double elapsed=0;
        int previous=-1;
        miniFrame=dt=>{
            elapsed+=dt;
            int frame=elapsed>=duration?frames:(int)(elapsed*frames/duration);
            if(frame==previous)return;
            previous=frame;
            double fraction=frame/(double)frames;
            if(frame==frames)miniFrame=null; // A completion can start the next beat.
            paint(linear?fraction:fraction*fraction*(3-2*fraction));
        };
        miniFrame(0);
    }

    private static DoubleAnimation Settle(double from,double to,int duration=196)=>new(from,to,
        TimeSpan.FromMilliseconds(duration)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop};

    private static void SpinTile(FrameworkElement tile)
    {
        var rotation=new RotateTransform();
        tile.RenderTransformOrigin=new Point(.5,.5);
        tile.RenderTransform=rotation;
        rotation.BeginAnimation(RotateTransform.AngleProperty,Settle(-90,0,162));
    }

    private static void Flutter(FrameworkElement item,bool picked)
    {
        item.RenderTransformOrigin=new Point(.5,.85);
        var rotation=new RotateTransform();
        var recoil=new TranslateTransform();
        item.RenderTransform=new TransformGroup{Children={rotation,recoil}};
        rotation.BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimationUsingKeyFrames{
            FillBehavior=FillBehavior.Stop,
            KeyFrames={
                new LinearDoubleKeyFrame(0,TimeSpan.Zero),
                new LinearDoubleKeyFrame(picked?10:-12,TimeSpan.FromMilliseconds(58)),
                new LinearDoubleKeyFrame(picked?-4:7,TimeSpan.FromMilliseconds(130)),
                new LinearDoubleKeyFrame(0,TimeSpan.FromMilliseconds(245))
            }});
        if(picked)recoil.BeginAnimation(TranslateTransform.YProperty,Settle(-10,0));
    }

    private static void SwapPieces(FrameworkElement a,FrameworkElement b,int dst,int src)
    {
        double dx=(src%3-dst%3)*96,dy=(src/3-dst/3)*96;
        void Slide(FrameworkElement tile,double x,double y)
        {
            var move=new TranslateTransform();
            tile.RenderTransform=move;
            move.BeginAnimation(TranslateTransform.XProperty,Settle(x,0));
            move.BeginAnimation(TranslateTransform.YProperty,Settle(y,0));
        }
        Slide(a,dx,dy);Slide(b,-dx,-dy);
    }
}
