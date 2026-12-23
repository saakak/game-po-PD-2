using System.Windows;
using System.Windows.Media;
using static LabyrinthOfAncients.Engine.VelisQuarter;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private bool lookLeft,bearLeft;
    private double bearStride,plantTime;
    private bool bearWalking;

    private System.Windows.Media.Imaging.BitmapSource HeroBadge(string name,int stage,string weapon)=>
        Art($"equipped/{name}/{stage}/{weapon}",VelisArt.PortraitWidth,VelisArt.PortraitHeight,
            a=>a.Portrait(name,stage,weapon));
    private ImageSource EquippedPortrait()=>HeroBadge(story.Name,story.TrainingStage,story.WeaponArt);

    private static int IdleFrame(double seconds)
    {
        int phase=(int)(seconds*5)%21;
        return phase switch { <4=>0,<8=>2,<11=>4,16=>7,_=>6 };
    }

    private void PaintWalker(DrawingContext dc,bool moving)
    {
        // Round exactly once, in final screen pixels. Camera and feet share a
        // basis even on the home screen and the moving coastal camera.
        var feet=Pixel(Screen(story.X,story.Y))+new Vector(0,FeetPixels*Scale);
        if(story.Mounted)
        {
            int pose=moving ? 1+(int)(walkCycle*4)%2:0;
            string weapon=story.WeaponArt;
            var rider=Art($"rider/{story.Name}/{pose}/{story.TrainingStage}/{weapon}",43,40,
                a=>a.Rider(story.Name,pose,story.TrainingStage,weapon));
            dc.DrawEllipse(Ink("#452E342D"),null,feet,15*Scale,3*Scale);
            if(lookLeft)dc.PushTransform(new ScaleTransform(-1,1,feet.X,feet.Y));
            dc.DrawImage(rider,new Rect(feet.X-20*Scale,feet.Y-38*Scale,43*Scale,40*Scale));
            if(lookLeft)dc.Pop();
            return;
        }
        HeroAct gait=moving?HeroAct.Walk:plantTime>0?HeroAct.Plant:HeroAct.Rest;
        int frame=gait==HeroAct.Rest?IdleFrame(Seconds):(int)(walkCycle*8)%8;
        var sprite=VelisArt.Fighter(story.Name,story.TrainingStage,gait,frame,lookLeft,weapon:story.WeaponArt);
        dc.DrawEllipse(Ink("#50231723"),null,feet,8*Scale,2*Scale);
        dc.DrawImage(sprite,new Rect(feet.X-VelisArt.FootX*Scale,feet.Y-VelisArt.FootY*Scale,
            VelisArt.PoseWidth*Scale,VelisArt.PoseHeight*Scale));
    }

    private void PaintCompanion(DrawingContext dc)
    {
        int stage=story.BearStage,frame=bearWalking?VelisArt.BearStep((int)(bearStride*8)):IdleFrame(Seconds)==2?5:0;
        var (width,height)=VelisArt.BearSize(stage);
        var ground=Pixel(Screen(bearPosition.X,bearPosition.Y))+new Vector(0,FeetPixels*Scale);
        var sprite=Art($"morosh/{stage}/{frame}",width,height,a=>a.Morosh(stage,frame));
        dc.DrawEllipse(Ink("#57231520"),null,ground,width*Scale*.4,Scale*(2+stage*.4));
        int rise=bearWalking?(int)Math.Round(Math.Abs(Math.Sin(Math.Tau*bearStride))*Scale):0;
        if(bearLeft)dc.PushTransform(new ScaleTransform(-1,1,ground.X,ground.Y));
        dc.DrawImage(sprite,new Rect(ground.X-width/2*Scale,ground.Y-(height-1)*Scale-rise,width*Scale,height*Scale));
        if(bearLeft)dc.Pop();
    }

    private void Travellers(DrawingContext dc,bool moving,Action<double,Action> layer)
    {
        if(story.Name=="Друид")layer(BearDepth,()=>PaintCompanion(dc));
        layer(story.Y,()=>PaintWalker(dc,moving));
    }
}
