using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.UI;

public partial class IsometricRenderer
{
    private static readonly RadialGradientBrush GroundShadow = MakeGroundShadow();

    private static RadialGradientBrush MakeGroundShadow()
    {
        var brush = new RadialGradientBrush();
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(175, 8, 6, 12), 0));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(105, 8, 6, 12), .5));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 8, 6, 12), 1));
        brush.Freeze();
        return brush;
    }

    private static void ContactShadow(DrawingContext dc, Point feet, double width) =>
        dc.DrawEllipse(GroundShadow,null,feet+new Vector(width*.08,width*.045),width*.5,width*.215);
    private BitmapSource Art(string key)
    {
        if (dungeonSprites.TryGetValue(key, out var cached) && cached != null) return cached;
        return dungeonSprites[key] = VelisArt.Descent(key)
            ?? throw new ArgumentOutOfRangeException(nameof(key), key, "Unknown descent sprite");
    }

    internal BitmapSource Portrait(UnitBase unit) => Art(ActorSprite(unit));
    internal BitmapSource ExampleSprite(string key,int pose=0) => Art(pose==0?key:$"{key}-pose-{pose-1}");

    private static string ActorSprite(UnitBase unit)
    {
        if (unit is BossBase boss) return $"chief-{(int)boss.BossKind}";
        if (unit is EnemyBase enemy) return $"foe-{(int)enemy.Kind}";
        return unit switch { SwordsmanHero => "party-0", DruidHero => "party-1", BearUnit bear => $"companion-{bear.VisualStage}", _ => "party-2" };
    }

    private void Stamp(DrawingContext dc,string key,double x,double feet,double height,double alpha=1,
        bool flip=false,double lean=0,double stretch=1)
    {
        if(alpha<=0)return;
        var source=Art(key);
        double h=height*stretch,w=height*source.PixelWidth/source.PixelHeight/stretch;
        if(alpha<1)dc.PushOpacity(alpha);
        if(flip)dc.PushTransform(new ScaleTransform(-1,1,x,feet));
        if(lean!=0)dc.PushTransform(new RotateTransform(flip?-lean:lean,x,feet));
        dc.DrawImage(source,new Rect(x-w/2,feet-h,w,h));
        if(lean!=0)dc.Pop();
        if(flip)dc.Pop();
        if(alpha<1)dc.Pop();
    }

    // The pixel gate's feet are (4,32) and (29,32) on a 33 x 34 canvas.
    // The same basis drives placement, picking and the camera's safe area.
    internal static Matrix GateTransform(GridManager grid, GridPosition cell, double open)
    {
        var normal=cell==grid.Room.Exit ? grid.Room.ExitNormal:new GridPosition(-1,0);
        Point middle=grid.GridToScreen(cell.X+normal.X*.5,cell.Y+normal.Y*.5);
        double width=grid.TileWidth*.5*33/25;
        double height=width*34/33;
        double shear=-grid.TileHeight*.5*33/25;
        if(normal.Y!=0) width=-width;
        return new Matrix(width,shear,0,height,middle.X-width*.5,
            middle.Y-shear*.5-height*32/34-Math.Sin(open*Math.PI)*grid.TileHeight*.13);
    }

    private readonly Dictionary<Guid,Pose> poses = new();
    private RoomScene? poseRoom;
    private readonly List<(double Depth,Action Paint)> depthList=new(32);
    private sealed class Pose
    {
        public Point Last,Shown;
        public double Hp;
        public double Stride;
        public long HitUntil;
        public long WalkUntil;
        public long DragStarted;
        public Vector Drag;
        public long Died;
    }

    private void DrawRoomActors(DrawingContext layer,CombatEngine combat,BiomeType biome,IReadOnlyList<ActiveVisualEffect> fx,double pulse,bool labels)
    {
        var g=combat.Grid; var room=g.Room;
        if(poseRoom!=room){poses.Clear();poseRoom=room;}
        long now=Environment.TickCount64;
        var actors=depthList;
        actors.Clear();
        void Prop(GridPosition? pos,string key,double scale,double opacity=1,double lift=0)
        {
            if(pos is not {} cell||opacity<=0||!combat.IsPositionVisible(cell))return;
            var p=g.GridToScreen(cell.X,cell.Y);
            actors.Add((p.Y,()=>{
                if (opacity >= .5) ContactShadow(layer,p,g.TileWidth*scale*.85);
                Stamp(layer,key,p.X,p.Y-lift,g.TileWidth*scale,opacity);
            }));
        }
        string fixture=biome switch
        {
            BiomeType.CrystalMine => "quartz-",
            BiomeType.HallOfTartarus => "vent-",
            BiomeType.SunkenTemple => "lamp-",
            _ => "torch-"
        };
        for(int x=0;x<g.Width;x++)for(int y=0;y<g.Height;y++)
            if(g.IsPillar(x,y)) Prop(new GridPosition(x,y),fixture+(now/138+x+y)%4,.60);
        void Gate(GridPosition cell, double open)
        {
            if (!combat.IsPositionVisible(cell)) return;
            var transform = GateTransform(g, cell, open);
            var foot = transform.Transform(new Point(.5, .95));
            actors.Add((foot.Y, () => {
                // Use the sprite's real pixel extent to keep nearest-neighbour scaling.
                var basis=new Matrix(transform.M11/33,transform.M12/33,0,transform.M22/34,transform.OffsetX,transform.OffsetY);
                layer.PushTransform(new MatrixTransform(basis));
                layer.DrawImage(Art(open<.5?"props-2":"props-3"),new Rect(0,0,33,34));
                layer.Pop();
            }));
        }
        Gate(room.Exit, room.GateOpenProgress);
        Gate(room.Entrance, 1-room.EntranceCloseProgress);
        Prop(room.Chest,room.ChestOpenProgress<.5 ? "props-0" : "props-1",.35,
            lift:Math.Sin(room.ChestOpenProgress*Math.PI)*g.TileHeight*.07);
        Prop(room.Merchant,"party-4",.78);
        foreach(var unit in combat.Units)
        {
            if(!unit.IsPlayerTeam && !combat.IsPositionVisible(unit.Position))
            {
                poses.Remove(unit.Id);
                continue;
            }
            var here=new Point(unit.WorldX,unit.WorldY);
            if(!poses.TryGetValue(unit.Id,out var pose))
                poses[unit.Id]=pose=new Pose { Last=here, Hp=unit.CurrentHp };
            double distance=(here-pose.Last).Length;
            ActiveVisualEffect? attack=null;
            bool forced=false;
            double pendingDamage=0,recentHit=0;
            for(int i=fx.Count-1;i>=0;i--)
            {
                var clip=fx[i];
                if(clip.Event.TargetId==unit.Id && clip.Event.Damage>0)
                {
                    if(clip.FrameAge<0)pendingDamage+=clip.Event.Damage;
                    else recentHit=Math.Max(recentHit,1-clip.FrameAge/155);
                }
                if(!clip.Active)continue;
                if(clip.Spell is OracleSpell.WWW_VoidSphere or OracleSpell.WWE_StormSurge && clip.FrameAge<230)forced=true;
                if(attack!=null)continue;
                var e=clip.Event;
                if(unit is BearUnit && clip.Action is HeroAct.Call or HeroAct.Roar or HeroAct.Rise or HeroAct.Rush)
                    attack=clip;
                else if(e.SourceId==unit.Id && (clip.Action.HasValue || e.Kind is VisualEventKind.Slash or VisualEventKind.Projectile))
                    attack=clip;
            }
            // Only a spell's sudden displacement gets a short follow-through.
            // Pathfinding and the continuous simulation are never interpolated twice.
            if(distance>.72 && forced && unit is EnemyBase)
            {
                pose.Drag=pose.Last-here;
                pose.DragStarted=now;
            }
            pose.Last=here;
            if(distance is >.0001 and <.72)
            {
                pose.Stride+=distance;
                pose.WalkUntil=now+50;
            }
            // A hit is resolved immediately in the engine. Visually wait for
            // the projectile (or second slash) before changing vitals and pose.
            double shownHp=unit.CurrentHp;
            if(pendingDamage>0)shownHp=Math.Max(shownHp,Math.Min(pose.Hp,Math.Round(shownHp+pendingDamage,1)));
            if(shownHp<pose.Hp && recentHit==0)pose.HitUntil=now+155;
            pose.Hp=shownHp;
            if(now-pose.DragStarted<215)here+=pose.Drag*(1-TurnMotion.Smooth((now-pose.DragStarted)/215d));
            pose.Shown=here;
            if(!unit.IsAlive && shownHp<=0)
            {
                if(pose.Died==0)pose.Died=now;
                double opacity=1-(now-pose.Died)/460d;
                if(opacity>0)
                {
                    var at=g.GridToScreen(here.X,here.Y);
                    string art=ActorSprite(unit);
                    actors.Add((at.Y,()=>Stamp(layer,art,at.X,at.Y,g.TileWidth*(.4+.34*opacity),opacity)));
                }
                continue;
            }
            pose.Died=0;
            var p=g.GridToScreen(here.X,here.Y);
            double recoil=Math.Max(recentHit,Math.Clamp((pose.HitUntil-now)/155d,0,1));
            bool walking=now<pose.WalkUntil;
            int order=actors.Count;
            actors.Add((p.Y+order*.000001,()=>DrawUnit(layer,g,unit,p,combat.SelectedUnit==unit,
                combat.ActiveActingUnit==unit,pulse,labels,attack,walking,pose.Stride,recoil,shownHp)));
        }
        actors.Sort(static (a,b)=>a.Depth.CompareTo(b.Depth));
        foreach(var actor in actors)actor.Paint();
        actors.Clear();
    }
}
