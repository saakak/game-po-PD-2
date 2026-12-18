using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Globalization;
using System.Windows.Media.Imaging;

using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.UI
{
    public class ActiveVisualEffect
    {
        public BattleVisualEvent Event { get; }
        private readonly long started=System.Diagnostics.Stopwatch.GetTimestamp();
        private readonly int delay;
        public double DurationMs { get; }
        internal readonly OracleSpell? Spell;
        internal readonly HeroAct? Action;
        internal readonly int Contact;
        internal readonly bool Second;
        internal double TextLift;
        internal Point? Origin,Impact; // World coordinates, independent of camera or zoom.
        internal double Age=>System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds-delay;
        internal double FrameAge { get; private set; }
        internal double Phase=>Math.Clamp(FrameAge/DurationMs,0,1);
        internal bool Active=>FrameAge>=0 && FrameAge<DurationMs;
        internal void Sample()=>FrameAge=Age;

        public ActiveVisualEffect(BattleVisualEvent evt,int delayMs=0,bool second=false)
        {
            Event=evt;
            delay=delayMs;
            Second=second;
            if(evt.Kind==VisualEventKind.Burst && Enum.TryParse<OracleSpell>(evt.Sound,out var spell))Spell=spell;
            Action=evt.Kind==VisualEventKind.FloatingText?null:Spell.HasValue?HeroAct.Spell:evt.Sound switch
            {
                "sword" or "critical"=>HeroAct.Slash,"guard"=>HeroAct.Guard,
                "dragon"=>HeroAct.Dragon,"dragon-breath"=>HeroAct.Breath,
                "teleport"=>HeroAct.Call,"roar"=>HeroAct.Roar,"bear-command"=>HeroAct.Rush,
                "bear-return"=>HeroAct.Rise,"thorn"=>HeroAct.Thorn,"orb-shot" or "phantom-strike"=>HeroAct.Orb,
                "frost"=>HeroAct.Frost,"lightning"=>HeroAct.Volt,"fire"=>HeroAct.Fire,_=>null
            };
            Contact=evt.Kind switch
            {
                VisualEventKind.Slash=>78,VisualEventKind.Projectile=>166,
                VisualEventKind.Burst=>Spell==OracleSpell.WEE_HeavenlyWrath?234:155,_=>0
            };
            DurationMs=evt.Kind switch
            {
                VisualEventKind.FloatingText=>1020,VisualEventKind.Slash=>288,
                VisualEventKind.Projectile=>354,_=>Spell.HasValue?661:464
            };
        }

        public double Progress => Math.Clamp(Age/DurationMs,0,1);
        public bool IsFinished => Age>=DurationMs;
    }

    public partial class IsometricRenderer
    {
        private BitmapSource? terrainBitmap;
        private string? terrainCacheKey;
        private RoomScene? paintedRoom;
        private readonly Dictionary<string, BitmapSource?> dungeonSprites = new(StringComparer.OrdinalIgnoreCase);


        public double Zoom { get; private set; } = 1.0;
        public double PanX { get; private set; }
        public double PanY { get; private set; }

        public void ZoomBy(double amount) => Zoom = Math.Clamp(Zoom + amount, 0.72, 1.55);
        public void ResetPan() { PanX = PanY = 0; }
        public void PanBy(double dx, double dy) { PanX = Math.Clamp(PanX + dx, -500, 500); PanY = Math.Clamp(PanY + dy, -500, 500); }

        public void UpdateOrigin(GridManager grid, double canvasWidth, double canvasHeight, UnitBase? focus=null)
        {
            if (canvasWidth <= 0 || canvasHeight <= 0) return;

            double baseW = 72.0;
            double baseH = 36.0;
            double totalIsoWidth = (grid.Width + grid.Height) * (baseW / 2.0);
            double totalIsoHeight = (grid.Width + grid.Height) * (baseH / 2.0);

            double scaleW = (canvasWidth - 60.0) / totalIsoWidth;
            double scaleH = (canvasHeight - 130.0) / totalIsoHeight;
            double scale = Math.Clamp(Math.Min(scaleW, scaleH), 0.48, 2.1) * Zoom;

            grid.TileWidth = Math.Round(baseW * scale, 1);
            grid.TileHeight = grid.TileWidth / 2;

            double scaledH = (grid.Width + grid.Height) * (grid.TileHeight / 2.0);
            grid.OriginX = canvasWidth / 2.0 + PanX;
            grid.OriginY = (canvasHeight - scaledH) / 2.0 + 38.0 + PanY;
            if(focus==null) return;

            // A fixed pan limit in pixels can push the entire hall off a small
            // window. Bound only the excess drag, without changing simulation
            // coordinates or recentring the camera after every mouse movement.
            var feet=grid.GridToScreen(focus.WorldX,focus.WorldY);
            double side=Math.Min(canvasWidth*.22,grid.TileWidth*1.05);
            double top=Math.Min(canvasHeight*.35,grid.TileHeight*1.95+32);
            double bottom=Math.Min(canvasHeight*.3,grid.TileHeight+55);
            double dx=Math.Clamp(feet.X,side,canvasWidth-side)-feet.X;
            double dy=Math.Clamp(feet.Y,top,canvasHeight-bottom)-feet.Y;
            if(dx==0 && dy==0) return;
            PanX+=dx; PanY+=dy;
            grid.OriginX+=dx; grid.OriginY+=dy;
        }

        // One non-interactive visual per board. Re-record the changing drawing
        // commands without removing and measuring a tree of controls every tick.
        private sealed class BoardLayer : FrameworkElement
        {
            private readonly DrawingVisual visual = new();
            internal BoardLayer()
            {
                IsHitTestVisible=false;
                AddVisualChild(visual);
                RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.NearestNeighbor);
            }
            protected override int VisualChildrenCount=>1;
            protected override Visual GetVisualChild(int index)=>index==0?visual:throw new ArgumentOutOfRangeException(nameof(index));
            internal DrawingContext Open()=>visual.RenderOpen();
        }
        private BoardLayer? board;

        public void Render(
            Canvas canvas,
            CombatEngine combat,
            BiomeType biome,
            GridPosition? hoveredCell,
            GridPosition? targetedCell,
            GridPosition? tutorialPulseCell,
            IReadOnlyList<ActiveVisualEffect> activeEffects,
            bool showCoords,
            bool showStatusLabels)
        {
            if(board==null || board.Parent!=canvas)
            {
                board=new BoardLayer();
                canvas.Children.Add(board);
            }
            if(board.Width!=canvas.ActualWidth)board.Width=canvas.ActualWidth;
            if(board.Height!=canvas.ActualHeight)board.Height=canvas.ActualHeight;
            var grid = combat.Grid;
            EnsureTerrainCache(canvas, grid, biome);
            double sx = grid.TileWidth / 32, sy = grid.TileHeight / 16;
            for(int i=0;i<activeEffects.Count;i++)activeEffects[i].Sample();
            using var dc=board.Open();
            dc.DrawImage(terrainBitmap,new Rect(grid.OriginX-terrainOriginX*sx,
                grid.OriginY-terrainOriginY*sy,terrainBitmap!.PixelWidth*sx,terrainBitmap.PixelHeight*sy));
            barBounds.Clear();

            var hoveredEnemy = hoveredCell.HasValue
                ? combat.Units.OfType<EnemyBase>().FirstOrDefault(e => e.IsAlive && e.GridX == hoveredCell.Value.X && e.GridY == hoveredCell.Value.Y && combat.IsPositionVisible(e.Position))
                : null;

            HashSet<GridPosition>? enemyRangePreview = null;
            if (hoveredEnemy != null)
            {
                enemyRangePreview = new HashSet<GridPosition>(
                    grid.GetCellsInRadius(hoveredEnemy.GridX, hoveredEnemy.GridY, hoveredEnemy.EffectiveAttackRange, includeCenter: false));
            }


            double now=System.Diagnostics.Stopwatch.GetTimestamp()/(double)System.Diagnostics.Stopwatch.Frequency;
            double pulse=.5+.5*Math.Sin(now*6.25);
            dc.PushClip(SurfaceClip(grid));
            DrawLanternLight(dc,grid,combat.Hero,pulse);
            int maxSum = grid.Width + grid.Height - 2;
            for (int sum = 0; sum <= maxSum; sum++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    int y = sum - x;
                    if (!grid.HasSurface(x,y)) continue;

                    var tile = grid.Tiles[x, y];
                    bool inEnemyPreview = enemyRangePreview != null && enemyRangePreview.Contains(new GridPosition(x, y));
                    bool isTutorialTarget = tutorialPulseCell.HasValue && tutorialPulseCell.Value.X == x && tutorialPulseCell.Value.Y == y;

                    DrawTileOverlay(dc, grid, tile, hoveredCell, targetedCell, inEnemyPreview, isTutorialTarget, pulse, showCoords);

                }
            }

            DrawFogOverlay(dc,grid,combat);
            dc.Pop();
            DrawRoomActors(dc, combat, biome, activeEffects, pulse, showStatusLabels);
            DrawAtmosphericParticles(dc,canvas.RenderSize,biome,now);
            DrawVisualEffects(dc,combat,activeEffects);
        }

        private int terrainOriginX, terrainOriginY;
        private RoomScene? clipRoom;
        private StreamGeometry? surfaceClip;
        private (double x,double y,double tile) clipProjection;

        internal StreamGeometry SurfaceClip(GridManager grid)
        {
            var camera=(grid.OriginX,grid.OriginY,grid.TileWidth);
            if(surfaceClip!=null && clipRoom==grid.Room && clipProjection==camera) return surfaceClip;
            var area=new StreamGeometry { FillRule=FillRule.Nonzero };
            // Merge each contiguous row, including the floor under pillars.
            // Missing cells and recessed corners stay outside the light and previews.
            using(var g=area.Open())
            for(int y=0;y<grid.Height;y++)
            for(int x=0;x<grid.Width;x++)
            {
                if(!grid.HasSurface(x,y)) continue;
                int first=x;
                while(grid.HasSurface(x+1,y)) x++;
                g.BeginFigure(grid.GridToScreen(first-.5,y-.5),true,true);
                g.LineTo(grid.GridToScreen(x+.5,y-.5),true,false);
                g.LineTo(grid.GridToScreen(x+.5,y+.5),true,false);
                g.LineTo(grid.GridToScreen(first-.5,y+.5),true,false);
            }
            area.Freeze();
            clipRoom=grid.Room;
            clipProjection=camera;
            return surfaceClip=area;
        }

        private static readonly RadialGradientBrush Lantern=LanternBrush();
        private static RadialGradientBrush LanternBrush()
        {
            var brush=new RadialGradientBrush(Color.FromArgb(78,255,194,92),Color.FromArgb(0,255,151,46));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(35,255,178,65),.45));
            brush.Freeze();
            return brush;
        }

        private static void DrawLanternLight(DrawingContext dc,GridManager grid,HeroBase hero,double pulse)
        {
            var at=grid.GridToScreen(hero.WorldX,hero.WorldY);
            double r=grid.TileWidth*(1.22+.04*pulse);
            dc.DrawEllipse(Lantern,null,at,r,r*.61);
        }

        private void EnsureTerrainCache(Canvas canvas, GridManager grid, BiomeType biome)
        {
            // Reserve a margin for smooth tracking. A pan inside it moves one image
            // rather than rasterising all tiles and props on every pointer event.
            const int pad = 64;
            double sx = grid.TileWidth / 32, sy = grid.TileHeight / 16;
            int width = (int)Math.Ceiling(canvas.ActualWidth / sx);
            int height = (int)Math.Ceiling(canvas.ActualHeight / sy);
            int x = (int)Math.Round(grid.OriginX / sx), y = (int)Math.Round(grid.OriginY / sy);
            string key = $"{biome}:{grid.TerrainVersion}:{width}:{height}";
            if (terrainBitmap != null && paintedRoom == grid.Room && terrainCacheKey == key &&
                Math.Abs(terrainOriginX - x - pad) < pad - 1 && Math.Abs(terrainOriginY - y - pad) < pad - 1) return;
            var art = new VelisArt(width + 2 * pad, height + 2 * pad);
            terrainOriginX = x + pad;
            terrainOriginY = y + pad;
            art.Hall(grid, biome, terrainOriginX, terrainOriginY);
            terrainBitmap = art.Image();
            terrainCacheKey = key;
            paintedRoom = grid.Room;
        }

        private static readonly Dictionary<Color,SolidColorBrush> tints=new();
        private static SolidColorBrush Tint(Color color)
        {
            if(tints.TryGetValue(color,out var brush))return brush;
            brush=new SolidColorBrush(color);brush.Freeze();
            return tints[color]=brush;
        }

        private void DrawAtmosphericParticles(DrawingContext dc,Size sizeOnScreen,BiomeType biome,double seconds)
        {
            if (biome == BiomeType.Training) return;
            double width = Math.Max(1, sizeOnScreen.Width);
            double height = Math.Max(1, sizeOnScreen.Height);
            Color color = biome switch
            {
                BiomeType.SunkenTemple => Color.FromRgb(100, 225, 240),
                BiomeType.HallOfTartarus => Color.FromRgb(255, 145, 66),
                _ => Color.FromRgb(194, 177, 146)
            };

            for (int i = 0; i < 16; i++)
            {
                double speed = biome == BiomeType.HallOfTartarus ? 13 : 5;
                double x = ((i * 83 + seconds * speed) % (width + 24)) - 12;
                double y = (i * 47 + Math.Sin(seconds * 0.7 + i) * 16 + height * 0.24) % height;
                double pulse = 0.5 + 0.5 * Math.Sin(seconds * 1.4 + i * 2.2);
                double size = biome == BiomeType.HallOfTartarus ? 2.0 + pulse * 1.5 : 1.4 + pulse;
                dc.DrawEllipse(Tint(Color.FromArgb((byte)(45+pulse*75),color.R,color.G,color.B)),null,
                    new Point(x+size*.5,y+size*.5),size*.5,size*.5);
            }
        }

        private static void DrawFogOverlay(DrawingContext dc,GridManager grid,CombatEngine combat)
        {
            // Compress adjacent diamonds into bands, preserving the two opacity levels.
            for(int pass=0;pass<2;pass++)
            {
                var fog=new StreamGeometry { FillRule=FillRule.Nonzero };
                bool covered=false;
                using(var ctx=fog.Open())
                for(int y=0;y<grid.Height;y++)
                {
                    int start=-1;
                    for(int x=0;x<=grid.Width;x++)
                    {
                        var key=new GridPosition(x,y);
                        if(x<grid.Width && grid.HasSurface(x,y) && !combat.IsPositionVisible(key) &&
                            combat.IsPositionExplored(key)==(pass==0))
                        {
                            if(start<0)start=x;
                            continue;
                        }
                        if(start<0)continue;
                        ctx.BeginFigure(grid.GridToScreen(start-.5,y-.5),true,true);
                        ctx.LineTo(grid.GridToScreen(x-.5,y-.5),true,false);
                        ctx.LineTo(grid.GridToScreen(x-.5,y+.5),true,false);
                        ctx.LineTo(grid.GridToScreen(start-.5,y+.5),true,false);
                        covered=true;start=-1;
                    }
                }
                if(!covered)continue;
                fog.Freeze();
                dc.DrawGeometry(BrushFromHex(pass==0?"#900F0D1A":"#E00F0D1A"),null,fog);
            }
        }

        private readonly Dictionary<(string,int,Brush),DrawingGroup> labels=new();
        private static readonly Typeface ReadoutFont=new("Segoe UI Semibold");
        private DrawingGroup Readout(string text,int size,Brush ink)
        {
            var key=(text,size,ink);
            if(!labels.TryGetValue(key,out var drawing))
            {
                var line=new FormattedText(text,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,ReadoutFont,size,ink,1);
                drawing=new DrawingGroup();
                using(var marker=drawing.Open())
                    marker.DrawText(line,new Point(0,0));
                drawing.Freeze();
                if(labels.Count>=512)labels.Clear();
                labels.Add(key,drawing);
            }
            return drawing;
        }
        private void Label(DrawingContext dc,string text,Point center,int size,Brush ink)
        {
            var drawing=Readout(text,size,ink);
            var b=drawing.Bounds;
            dc.PushTransform(new TranslateTransform(Math.Round(center.X-b.Left-b.Width/2),Math.Round(center.Y-b.Top-b.Height/2)));
            dc.DrawDrawing(drawing);dc.Pop();
        }

        private static readonly Dictionary<(Brush,double),Pen> lines=new();
        private static Pen LinePen(Brush color,double width)
        {
            width=Math.Round(width*10)*.1;
            if(lines.TryGetValue((color,width),out var pen))return pen;
            pen=new Pen(color,width);pen.Freeze();
            return lines[(color,width)]=pen;
        }

        private void DrawTileOverlay(
            DrawingContext dc,
            GridManager grid,
            GridTile tile,
            GridPosition? hoveredCell,
            GridPosition? targetedCell,
            bool inEnemyPreview,
            bool isTutorialTarget,
            double pulse,
            bool showCoords)
        {
            bool hovered = hoveredCell is { } h && h.X == tile.X && h.Y == tile.Y;
            bool targeted = targetedCell is { } t && t.X == tile.X && t.Y == tile.Y;
            if (!tile.IsMoveHighlighted && !tile.IsDangerHighlighted && !tile.IsAttackHighlighted && !inEnemyPreview && !isTutorialTarget && !hovered && !targeted && !(showCoords && tile.Type == TileType.Floor))
                return;

            Point center = grid.GridToScreen(tile.X, tile.Y);

            Color? overlayColor = null;
            if (tile.IsMoveHighlighted) overlayColor = Color.FromArgb(44, 70, 255, 135);
            if (inEnemyPreview) overlayColor = Color.FromArgb(58, 255, 68, 68);
            if (tile.IsDangerHighlighted) overlayColor = Color.FromArgb((byte)(122+pulse*55), 215, 30, 35);
            if (isTutorialTarget) overlayColor = Color.FromArgb((byte)(40 + 45 * pulse), 255, 213, 79);

            Brush stroke = Brushes.Transparent;
            double thickness = 0;
            if (tile.IsAttackHighlighted) { stroke = BrushFromHex("#FFD54F"); thickness = 2.0; }
            if (tile.IsDangerHighlighted) { stroke = BrushFromHex("#FF5252"); thickness = 2.1; }
            if (targeted) { stroke = BrushFromHex("#E040FB"); thickness = 2.4; }
            if (hovered) { stroke = Brushes.White; thickness = 2.3; }

            var diamond=new StreamGeometry();
            using(var g=diamond.Open())
            {
                var hSpan=new Vector(grid.TileWidth/2,0);
                var vSpan=new Vector(0,grid.TileHeight/2);
                g.BeginFigure(center-vSpan,true,true);
                g.LineTo(center+hSpan,true,false);
                g.LineTo(center+vSpan,true,false);
                g.LineTo(center-hSpan,true,false);
            }
            diamond.Freeze();
            dc.DrawGeometry(overlayColor.HasValue?Tint(overlayColor.Value):null,
                thickness>0?LinePen(stroke,thickness):null,diamond);
            if(tile.IsDangerHighlighted && !string.IsNullOrEmpty(tile.DangerLabel))
            {
                dc.DrawRectangle(BrushFromHex("#DB781B25"),null,new Rect(center.X-7,center.Y-8,14,16));
                Label(dc,"!",center,12,Brushes.White);
            }
            else if(showCoords && tile.Type==TileType.Floor)
                Label(dc,$"{tile.X},{tile.Y}",center,8,BrushFromHex("#90A4AE"));
        }

        private readonly List<Rect> barBounds=new();
        private void DrawUnit(DrawingContext dc,GridManager grid,UnitBase unit,Point c,bool selected,
            bool acting,double pulse,bool status,ActiveVisualEffect? attack,bool walking,double stride,double recoil,double shownHp)
        {
            double scale=unit is BearUnit bear?1+bear.VisualStage*.18:unit.IsBoss?1.28:unit.IsHero?1.08:.95;
            double opacity=unit.Statuses.ShadowShroudTurns>0?.5:unit is PhantomUnit?.68:1;
            double stature=grid.TileWidth*(unit.IsBoss?1.04:unit switch
            {
                BearUnit {VisualStage:3}=>1.13,BearUnit {VisualStage:2}=>.91,BearUnit=>.61,_=>.79
            });
            ContactShadow(dc,c,grid.TileWidth*.52*scale);
            Brush rim=BrushFromHex(acting?"#FF5252":selected?"#FFD54F":unit.IsPlayerTeam?"#4CAF50":"#B71C1C");
            dc.DrawEllipse(BrushFromHex(acting?"#4BFFFFFF":"#1CFFFFFF"),LinePen(rim,selected||acting?2.6+pulse*.8:1.4),
                c+new Vector(0,1),19*scale,9.5*scale);
            bool flip=unit.Facing is FacingDirection.West or FacingDirection.South;
            double time=attack?.FrameAge??0;
            if(attack is {} source && source.Event.From!=source.Event.To && unit is not BearUnit)
            {
                var to=source.Event.To;
                double facingX=grid.GridToScreen(to.X,to.Y).X-c.X;
                if(Math.Abs(facingX)>1)flip=facingX<0;
            }
            double direction=flip?-1:1;
            double lift=walking?Math.Abs(Math.Sin(stride*Math.Tau))*stature*.04:0;
            double swing=attack==null?0:TurnMotion.Arc((time-attack.Contact+60)/154);
            double beat=System.Diagnostics.Stopwatch.GetTimestamp()/(double)System.Diagnostics.Stopwatch.Frequency;
            if(unit is HeroBase or PhantomUnit)
            {
                var action=walking?HeroAct.Walk:HeroAct.Rest;
                int frame=walking?(int)(stride*8)%8:((int)(beat*4)%18) switch {<5=>0,<11=>3,15=>7,_=>6};
                double offset=0;
                if(attack?.Action is {} cast && time<attack.Contact+208)
                {
                    action=cast;
                    frame=TurnMotion.Frame(time,attack.Contact);
                    offset=(cast==HeroAct.Slash?.135:.052)*swing-.047*TurnMotion.Arc(time/attack.Contact);
                    if(cast is HeroAct.Spell or HeroAct.Rise or HeroAct.Dragon)lift+=swing*stature*.074;
                }
                else if(recoil>0)
                {
                    action=HeroAct.Hurt;
                    frame=(int)((1-recoil)*8);
                }
                else if(!walking && unit is SwordsmanHero {ShieldBlockCharges:>0})
                {
                    action=HeroAct.Guard;frame=5;
                }
                string role=unit is SwordsmanHero?"Мечник":unit is DruidHero?"Друид":"Оракул";
                var sprite=VelisArt.Fighter(role,0,action,frame,flip,unit is SwordsmanHero{IsDragonForm:true});
                double px=stature/25;
                var feet=c+new Vector(direction*(offset*stature-recoil*4),2-lift);
                if(opacity<1)dc.PushOpacity(opacity);
                dc.DrawImage(sprite,new Rect(feet.X-VelisArt.FootX*px,feet.Y-VelisArt.FootY*px,
                    VelisArt.PoseWidth*px,VelisArt.PoseHeight*px));
                if(opacity<1)dc.Pop();
                if(unit is AbyssOracleHero oracle)DrawOrbits(dc,oracle,feet,stature,beat);
            }
            else
            {
                int frame=walking?((int)(stride*2)%2):-1;
                if(attack!=null && time<attack.Contact+161)frame=time<attack.Contact?2:3;
                else if(frame<0 && unit is BearUnit {VisualStage:>=2} && (int)(beat*1.6)%3==1)frame=4;
                if(unit is BearUnit)
                {
                    if(attack?.Action is HeroAct.Rise or HeroAct.Call)
                    {
                        opacity*=TurnMotion.Smooth(time/146);
                        lift+=stature*.12*TurnMotion.Arc(time/281);
                    }
                    if(attack?.Action==HeroAct.Rush)lift+=stature*.09*TurnMotion.Arc(time/221);
                }
                var art=ActorSprite(unit);
                if(frame>=0)art+=$"-pose-{frame}";
                double bob=Math.Sin(beat*2.7+unit.WorldX*1.7+unit.WorldY*2.3)*.65;
                Stamp(dc,art,c.X+direction*(swing*stature*.16-recoil*5),c.Y+2-lift,
                    stature+bob,opacity*(1-.25*recoil),flip,
                    direction*(swing*10-recoil*14+lift*.8),1+swing*.04-lift*.004-recoil*.07);
            }
            DrawVitals(dc,c,stature,unit,status,shownHp);
        }

        private static void DrawOrbits(DrawingContext dc,AbyssOracleHero oracle,Point p,double height,double seconds)
        {
            for(int i=0;i<oracle.ActiveSpheres.Count;i++)
            {
                double angle=seconds*1.8+i*Math.Tau/3;
                var at=p+new Vector(Math.Cos(angle)*height*.42,(-.63+Math.Sin(angle)*.14)*height);
                var color=oracle.ActiveSpheres[i] switch
                {
                    ElementSphere.Q_Frost=>"#5DDDFF",ElementSphere.W_Lightning=>"#D69BFF",_=>"#FF8D40"
                };
                double r=height*(.068+Math.Sin(angle)*.01);
                dc.DrawEllipse(BrushFromHex(color),LinePen(BrushFromHex("#30233A"),1),at,r,r);
                dc.DrawEllipse(Brushes.White,null,at-new Vector(r*.24,r*.23),r*.42,r*.42);
            }
        }

        // Names and numbers are screen-space labels. Two adjacent world cells
        // can project to the same strip at small zoom. Reserve the entire badge,
        // including status, before painting. Keep a floating hit on its lane
        // when an older label expires instead of snapping it down a row.
        internal static Rect PlaceReadout(List<Rect> occupied,Rect requested,double width)
        {
            var box=requested;
            double right=Math.Max(1,width-box.Width-1);
            box.X=Math.Clamp(box.X,1,right);
            for(int i=0;i<occupied.Count;i++)
            {
                if(!box.IntersectsWith(occupied[i]))continue;
                box.Y=occupied[i].Y-box.Height-2;
                i=-1;
            }
            if(box.Y<1)
            {
                // At the top edge use an adjacent horizontal lane first.
                box.Y=1;
                double left=box.X;
                for(int n=0;n<occupied.Count*2+1;n++)
                {
                    int sign=(n&1)==0?1:-1;
                    box.X=Math.Clamp(left+sign*((n+1)/2)*(box.Width+3),1,right);
                    int i=0;
                    while(i<occupied.Count && !box.IntersectsWith(occupied[i]))i++;
                    if(i==occupied.Count)return box;
                }
                box.X=left;
                for(int i=0;i<occupied.Count;i++)
                {
                    if(!box.IntersectsWith(occupied[i]))continue;
                    box.Y=occupied[i].Bottom+2;
                    i=-1;
                }
            }
            return box;
        }

        private void DrawVitals(DrawingContext dc,Point c,double stature,UnitBase unit,bool status,double shownHp)
        {
            double width=unit.IsBoss?62:36;
            if(c.X<0 || c.X>board!.Width || c.Y<0 || c.Y-stature>board.Height)return;
            bool windup=unit is EnemyBase foe && foe.HasPendingTelegraph;
            string badges="";
            if(status)
            {
                if(unit.Statuses.StunTurns>0)badges+="ОЦП ";
                if(unit.Statuses.FreezeTurns>0)badges+="ЛЕД ";
                if(unit.Statuses.PetrifyTurns>0)badges+="КМН ";
                if(unit.Statuses.FearTurns>0)badges+="СТР ";
                if(unit.Statuses.SilenceTurns>0)badges+="НЕМ ";
                if(unit is SwordsmanHero s && s.ShieldBlockCharges>0)badges+=$"Щ:{s.ShieldBlockCharges} ";
                if(unit is AbyssOracleHero o && o.MoltenArmorCharges>0)badges+=$"Д:{o.MoltenArmorCharges} ";
            }
            double extra=badges.Length>0?12:0;
            double w=Math.Max(width,badges.Length*6+5);
            var box=PlaceReadout(barBounds,new Rect(c.X-w/2,c.Y-stature-20-extra,w,21+extra),board.Width);
            barBounds.Add(box);
            double center=box.X+w/2;
            var rect=new Rect(center-width/2,box.Y+extra,width,21);
            var hp=Math.Clamp(shownHp/Math.Max(1,unit.EffectiveMaxHp),0,1);
            dc.DrawRoundedRectangle(BrushFromHex("#1A212B"),LinePen(Brushes.Black,.8),new Rect(rect.X,rect.Y+15,width,4),2,2);
            dc.DrawRoundedRectangle(BrushFromHex(unit.IsPlayerTeam?"#66BB6A":unit.IsBoss?"#FF1744":"#EF5350"),
                null,new Rect(rect.X+1,rect.Y+16,(width-2)*hp,2),1.5,1.5);
            dc.DrawRectangle(BrushFromHex(windup?"#A6292A":"#DF241E33"),null,new Rect(rect.X,rect.Y,width,14));
            Label(dc,(windup?"! ":"")+$"{Math.Ceiling(shownHp)}",new Point(center,rect.Y+7),11,Brushes.White);
            if(extra==0)return;
            dc.DrawRectangle(BrushFromHex("#C80F1219"),null,new Rect(box.X,box.Y,w,12));
            Label(dc,badges,new Point(center,box.Y+6),9,BrushFromHex("#FFF59D"));
        }

        private static readonly Dictionary<string,SolidColorBrush> palette = new(StringComparer.OrdinalIgnoreCase);
        private static SolidColorBrush BrushFromHex(string hex)
        {
            if (palette.TryGetValue(hex,out var brush)) return brush;
            brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            return palette[hex] = brush;
        }
    }
}
