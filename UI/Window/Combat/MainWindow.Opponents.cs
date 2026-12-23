using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    // One identity for the portrait, a solo duel and every group slot.
    // Always use the actual actor (the leader may already be down).
    private BitmapSource OpponentFrame(CaveEncounter f,EnemyBase unit,int pose)
    {
        if(unit==f.Leader)
        {
            if(f.Trip is {} trip)return OutingFrame(trip,pose,f.Resonating);
            if(f.Trial!=null)return VaultFrame(f.State.Seal,pose,f.Resonating);
            if(f.InMine)return MineFrame(f.State.MineDepth,pose,f.Resonating);
        }
        return RosterFrame(unit,pose);
    }

    private BitmapSource OutingFrame(Excursion trip,int pose,bool phase=false) =>
        Art($"outing-pose/{trip.Id}/{pose}/{phase}",32,30,a=>a.RoadOpponent(trip,pose,phase));

    private BitmapSource VaultFrame(SealRoom seal,int pose,bool phase=false) =>
        Art($"vault-pose/{seal}/{pose}/{phase}",40,36,a=>a.VaultFoe(seal,pose,phase));

    private BitmapSource MineFrame(int depth,int pose,bool phase=false) =>
        Art($"shaft-pose/{depth}/{pose}/{phase}",depth==3?40:32,depth==3?34:28,
            a=>a.ShaftFoe(depth,pose,phase));

    private BitmapSource RosterFrame(EnemyBase unit,int pose)
    {
        if(pose==0)return renderer.Portrait(unit);
        string key=unit is BossBase boss ? $"chief-{(int)boss.BossKind}" : $"foe-{(int)unit.Kind}";
        return renderer.ExampleSprite(key,pose);
    }

    private void PaintOpponent(DrawingContext dc,CaveEncounter f,EnemyBase unit,Point centre,
        Point player,double px,double pulse,TurnMotion? m,double t,bool raised)
    {
        int pose=raised?3:0;
        var target=f.Intent(unit).Strike is {} warning?Arena(warning):player;
        if(m!=null)
        {
            var path=m.PathOf(unit);
            if(path.Moves && t<path.End)pose=1+path.Footfall(t)/4%2;
            for(int i=0;i<m.Replies.Length;i++)
            {
                var response=m.Replies[i];
                if(response.Source!=unit)continue;
                double lag=t-m.ReplyAt(i);
                if(lag<115)
                {
                    target=Arena(response.At);
                    // An arrow is already in flight before contact. Keep
                    // the drawn string only until the instant of release.
                    pose=lag<(CaveEncounter.Shoots(unit)?-148:-72)?3:4;
                }
                break;
            }
        }

        var sprite=OpponentFrame(f,unit,pose);
        bool leader=unit==f.Leader;
        bool floats=unit.Kind is EnemyType.EchoWraith or EnemyType.DuskSeraph or EnemyType.EmberImp;
        double height=leader && f.Trial!=null ? (f.IsKeeper?34:31) :
            leader && f.IsKeeper ? 33 : leader && f.Trip!=null ? 26 : 24;
        double sy=height/sprite.PixelHeight;
        double anchor=leader && f.Trip!=null?27:sprite.PixelHeight;
        var feet=centre+new Vector(0,px*(7-(floats?pulse*1.35:0)));
        double width=sprite.PixelWidth*sy*px;
        bool mirror=target.X<centre.X;
        if(mirror)dc.PushTransform(new ScaleTransform(-1,1,Math.Round(feet.X),0));
        dc.DrawImage(sprite,new Rect(Pixel(feet-new Vector(width*.5,anchor*sy*px)),new Size(Math.Round(width),Math.Round(height*px))));
        if(mirror)dc.Pop();
        if(pose==3 && (m==null || t>=m.ReadyAt) && raised && f.Technique(unit)!=null)
        {
            double side=mirror?1:-1;
            AttackGem(new MotionInk(dc,px),feet+new Vector(side*px*7,-px*(height-1+pulse)),px*2.35);
        }
    }
}
