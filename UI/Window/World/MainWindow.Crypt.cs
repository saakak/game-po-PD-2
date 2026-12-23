using System.Windows;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private Point ProjectStep(Point cell)=>CaveCentre+new Vector((cell.X-5.5)*Cell,(cell.Y-5.5)*Cell);
    private static Point Pixel(Point p) => new(Math.Round(p.X),Math.Round(p.Y));

    private DrawingGroup? arenaBase;
    private Size baseSize;
    private CaveEncounter? baseRoom;
    private double baseCell,basePan;
    private int baseVersion;
    private readonly Dictionary<string,RadialGradientBrush> dungeonLights=new();

    private void BuildArenaFloor(DrawingContext dc,CaveEncounter f)
    {
        int depth=f.State.MineDepth;
        var c=Cell;
        double scale=c/20;
        var center=Arena(new GridPosition(0,0));
        Point At(int x,int y) => Pixel(center+new Vector(x*c,y*c));
        void Sprite(string key,int w,int h,Action<VelisArt> render,Point at,double dx,double dy)
        {
            var a=Pixel(at+new Vector(scale*dx,scale*dy));
            dc.DrawImage(Art(key,w,h,render),new Rect(a.X,a.Y,Math.Round(w*scale),Math.Round(h*scale)));
        }
        bool Floor(int x,int y) => f.Grid.IsInBounds(x,y) && (f.Grid.Tiles[x,y].IsWalkable || f.Grid.Room.Chest==new GridPosition(x,y));
        var decor=f.Dungeon?.Rock(f.State.Floor)??f.State.Seal;
        bool tide=f.Dungeon?.Climate(f.State.Floor)==BiomeType.SunkenTemple;
        int scene=1+(f.State.Floor-1)%3;
        if(tide)Sprite("nave/"+scene,576,288,a=>a.TideNave(scene),CaveCentre,-288,-144);
        else if(f.Trip is {} eventRoom)Sprite("outing-vista/"+eventRoom.Id,576,288,a=>a.OutingBackdrop(eventRoom.Id),CaveCentre,-288,-144);
        else if(decor!=SealRoom.None) Sprite("vault/"+decor,576,288,a=>a.VaultVista(decor),CaveCentre,-288,-144);
        else if(f.InMine) Sprite("shaft"+depth,576,288,a=>a.Gallery(depth),CaveCentre,-288,-144);
        else Sprite("belfry",576,288,a=>a.Belfry(),CaveCentre,-288,-144);
        for(int x=0;x<f.Grid.Width;x++)
        for(int y=0;y<f.Grid.Height;y++)
        {
            if(f.Grid.Room.InExitWall(x,y))continue;
            var p=At(x,y);
            int kind=(x*37+y*17+x*y*3+x*x+y*y*2)%11;
            if(Floor(x,y))
            {
                bool rail=depth==2 && x==f.Grid.Room.Exit.X;
                if(tide)Sprite("nave-tile/"+kind,20,20,a=>a.TideMasonry(kind,false,false),p,-10,-10);
                else if(f.Trip is {} ground)Sprite($"outing-tile/{ground.Id}/{kind}",20,20,a=>a.OutingTile(ground.Id,kind,false,false),p,-10,-10);
                else if(decor!=SealRoom.None) Sprite($"seal-floor/{decor}/{kind}",20,20,a=>a.VaultTile(decor,kind,false,false),p,-10,-10);
                else if(f.InMine) Sprite($"mine-floor/{kind}/{rail}",20,20,a=>a.MineStone(kind,rail),p,-10,-10);
                else Sprite("slab"+kind,20,20,a=>a.Slab(kind),p,-10,-10);
                if(!Floor(x,y-1)) dc.DrawRectangle(Ink("#4B312439"),null,new Rect(p.X-c/2,p.Y-c/2,c,scale*3));
                if(!Floor(x-1,y)) dc.DrawRectangle(Ink("#45312439"),null,new Rect(p.X-c/2,p.Y-c/2,scale*2,c));
                continue;
            }
            bool up=Floor(x,y-1),down=Floor(x,y+1),left=Floor(x-1,y),right=Floor(x+1,y);
            if(!up && !down && !left && !right && !Floor(x+1,y+1) && !Floor(x-1,y+1) && !Floor(x-1,y-1) && !Floor(x+1,y-1)) continue;
            bool column=f.Grid.IsPillar(x,y) || (left||right) && (up||down);
            if(tide)Sprite($"nave-edge/{kind}/{column}",20,20,a=>a.TideMasonry(kind,true,column),p,-10,-10);
            else if(f.Trip is {} edge)Sprite($"outing-edge/{edge.Id}/{kind}/{column}",20,20,a=>a.OutingTile(edge.Id,kind,true,column),p,-10,-10);
            else if(decor!=SealRoom.None) Sprite($"seal-wall/{decor}/{kind}/{column}",20,20,a=>a.VaultTile(decor,kind,true,column),p,-10,-10);
            else if(f.InMine) Sprite($"mine-wall/{kind}/{column}",20,20,a=>a.ShaftWall(column,kind),p,-10,-10);
            else if(column)
                Sprite("column",20,20,a=>a.Column(),p,-10,-10);
            else Sprite("brick"+kind,20,20,a=>a.Masonry(kind),p,-10,-10);
        }
    }

    private void PaintCrypt(DrawingContext dc,CaveEncounter f)
    {
        gateSign=Rect.Empty;
        gateOffscreen=false;
        if(!ReferenceEquals(guideRoom,f)){guideRoom=null;gateRoute=null;}
        RenderOptions.SetBitmapScalingMode(Field,BitmapScalingMode.NearestNeighbor);
        var c=Cell;
        double scale=c/20;
        var center=Arena(new GridPosition(0,0));
        Point At(int x,int y) => Pixel(center+new Vector(x*c,y*c));
        void Sprite(string key,int w,int h,Action<VelisArt> render,Point at,double dx,double dy)
        {
            var a=Pixel(at+new Vector(scale*dx,scale*dy));
            dc.DrawImage(Art(key,w,h,render),new Rect(a.X,a.Y,Math.Round(w*scale),Math.Round(h*scale)));
        }
        void Light(Point at,double radius,string color)
        {
            if(!dungeonLights.TryGetValue(color,out var glow))
            {
                var tint=((SolidColorBrush)Ink(color)).Color;
                glow=new RadialGradientBrush(tint,Color.FromArgb(0,tint.R,tint.G,tint.B));
                glow.Freeze();
                dungeonLights[color]=glow;
            }
            dc.DrawEllipse(glow,null,at,radius,radius);
        }
        bool Floor(int x,int y) => f.Grid.IsInBounds(x,y) && f.Grid.Tiles[x,y].IsWalkable;
        int phase=(int)(Seconds*7)%4;
        void Flame(Point at)
        {
            Sprite("brazier"+phase,16,22,a=>a.Torch(phase),at,-8,-16);
            Light(at,c*(1.68+.06*phase),"#65ff962b");
        }
        dc.DrawRectangle(Ink("#0F0C17"),null,new Rect(Viewport.RenderSize));
        int depth=f.State.MineDepth;
        if(arenaBase==null || baseRoom!=f || baseSize!=Viewport.RenderSize || baseCell!=c || baseVersion!=f.Grid.TerrainVersion)
        {
            var backing=new DrawingGroup();
            using(var floor=backing.Open())
            {
                BuildArenaFloor(floor,f);
            }
            backing.Freeze();
            arenaBase=backing;
            basePan=Math.Round(battlePan);
            baseSize=Viewport.RenderSize; baseRoom=f; baseCell=c; baseVersion=f.Grid.TerrainVersion;
        }
        double shift=Math.Round(battlePan)-basePan;
        if(shift!=0)dc.PushTransform(new TranslateTransform(0,shift));
        dc.DrawDrawing(arenaBase);
        if(shift!=0)dc.Pop();
        if(f.Dungeon?.Climate(f.State.Floor)==BiomeType.SunkenTemple)
        {
            foreach(int wing in new[]{-1,1})
            {
                int bubbles=((int)(Seconds*6)+wing*4+4)%16;
                Sprite("air/"+bubbles,20,54,a=>a.TideBubbles(bubbles),CaveCentre,wing*138-8,-3+(f.State.Floor-1)%3*7);
                Light(CaveCentre+new Vector(wing*166*scale,-58*scale),c*2,"#4873F4E2");
            }
        }
        foreach(int x in new[]{2,f.Grid.Width-3})
        foreach(int y in new[]{4,f.Grid.Height-4})
            if(!Floor(x,y) && (Floor(x,y-1)||Floor(x,y+1)))
            {
                if(f.Trip?.IsOutdoor==true)continue;
                if(f.Trip?.Id==EncounterId.Challenge)
                {
                    Sprite("mine-lamp"+phase,16,22,a=>a.CrystalLight(phase),At(x,y),-8,-15);
                    Light(At(x,y),c*1.6,"#578FE8FF");
                }
                else if(f.Trial!=null || f.Dungeon!=null)
                {
                    var decor=f.Dungeon?.Rock(f.State.Floor)??f.State.Seal;
                    Sprite($"vault-fire/{decor}/{phase}",16,22,a=>a.VaultLamp(decor,phase),At(x,y),-8,-15);
                    Light(At(x,y),c*(1.68+.06*phase),f.Ambience==BiomeType.HallOfTartarus?"#66FF622B":"#52A6F8FF");
                }
                else if(f.InMine)
                {
                    Sprite("mine-lamp"+phase,16,22,a=>a.CrystalLight(phase),At(x,y),-8,-15);
                    Light(At(x,y),c*(1.85+phase*.04),"#5775E8FF");
                }
                else Flame(At(x,y));
            }
        Point gate=Arena(f.Grid.Room.Exit);
        var motion=turnMotion?.Owner==f?turnMotion:null;
        double age=motion?.Age??0;
        if(motion!=null)
        {
            ShowTurnVitals(f,motion,age);
            if(age>=motion.Duration)motion=turnMotion=null;
        }
        var panel=GatePanel(f);
        double opened=motion is {Clearing:true}?TurnMotion.Smooth((age-motion.KillAt-108)/224):f.Won?1:0;
        // The last hit and the moving gate are still on screen after Won.
        // Show the exit instruction with the opening without delaying input.
        ActionBox.Opacity=f.Won && !f.CanLoot?opened:1;
        int lift=(int)Math.Round(opened*4),side=f.Grid.Room.ExitNormal.Y;
        var stone=f.Dungeon?.Rock(f.State.Floor)??(f.InMine?SealRoom.None:f.Trip?.Id==EncounterId.Challenge?SealRoom.Prism:
            f.State.Seal==SealRoom.None?SealRoom.Stone:f.State.Seal);
        if(f.Ambience==BiomeType.SunkenTemple)stone=SealRoom.Prism;
        bool timber=f.Trip?.IsOutdoor==true;
        dc.DrawImage(Art($"battle-gate/{stone}/{timber}/{side}/{lift}",side==0?20:60,side==0?60:20,
            a=>a.BattleGate(stone,timber,side,lift)),panel);
        Light(motion==null?Arena(f.Player):ProjectStep(motion.Hero.At(age)),c*2.35,"#44ffb364");
        if(opened>0)Light(gate,c*(1.1+.5*opened),"#7098FFAC");

        var pulse=.5+.5*Math.Sin(Seconds*9);
        var aim=Aim(cursor);
        // Keep the committed footprint until impact. The solver already
        // knows next turn, but the player is still watching this one.
        bool signatureTurn=motion!=null && (motion.SignatureReply>=0 || f.Signature!=0) && age<motion.ReadyAt;
        bool oldStamp=motion is {SignatureReply:>=0} && age<motion.ReplyAt(motion.SignatureReply);
        var specialSource=f.SpecialAttacker;
        // The next turn is solved before the animation starts. Hold the
        // actual fired cells until contact, including in a mixed volley.
        GridPosition[]? fired=null;
        if(motion!=null && age<motion.ReadyAt)
        {
            int i=motion.TechniqueReply;
            if(i>=0 && age<motion.ReplyAt(i))fired=motion.Replies[i].Cells;
            specialSource=null;
        }
        var inspected=f.Group && f.WindingUp ? f.OpponentAt(aim):null;
        var landing=f.SpecialAim ? f.Preview?.Landing:f.Aiming && !f.ChimeAim ? f.Landing : null;
        foreach(var tile in f.Grid.Tiles)
        {
            if(!tile.IsWalkable) continue;
            var pos=new GridPosition(tile.X,tile.Y);
            var p=At(tile.X,tile.Y);
            var rect=new Rect(p.X-c/2+1,p.Y-c/2+1,c-2,c-2);
            if(f.Threat(pos) && f.OpponentAt(pos)==null)
                dc.DrawRectangle(Ink("#53DE3F32"),null,rect);
            if(pos==CaveEncounter.Trap && (f.State.TrapArmed || motion is {TrapFired:true} && age<motion.TrapAt))
                Sprite("spikes",20,16,a=>a.Spikes(),p,-10,-8);
            else if(!f.Won && !f.Aiming && reachable.ContainsKey(pos) && !f.Marked(pos) && pos!=f.Grid.Room.Exit)
            {
                double size=walkPreview.Contains(pos)?scale*3:scale*2;
                dc.DrawRectangle(Ink("#8521273C"),null,new Rect(Pixel(p-new Vector(size*.5,size*.5-1)),new Size(size,size)));
                dc.DrawRectangle(Ink(walkPreview.Contains(pos)?"#91FFDC":"#BAFFF8DA"),null,
                    new Rect(Pixel(p-new Vector(size*.5,size*.5)),new Size(size,size)));
            }
            if(walkPreview.Contains(pos))
                dc.DrawRectangle(null,new Pen(Ink(pos==CaveEncounter.Trap && f.State.TrapArmed && f.AllySpikeDamage>0 || f.Marked(pos) ? "#FFAA62":"#83F3DA"),2),rect);
            if(pos==aim) dc.DrawRectangle(Ink("#38FFED96"),new Pen(Ink("#FFF2AE"),2),rect);
            bool previous=oldStamp && motion!.From.Footprint!.Contains(pos);
            bool techniqueCell=fired!=null?fired.Contains(pos):specialSource!=null && f.Affects(specialSource,pos);
            if(fired!=null?techniqueCell:signatureTurn?previous:f.Marked(pos))
            {
                dc.PushOpacity(.68+.32*pulse);
                bool echo=!previous && f.EchoAt(pos);
                int pattern=previous?motion!.From.Signature:f.SignatureAt(pos)?f.Signature:0;
                dc.DrawRectangle(Ink(echo?"#C29D3253":"#BCDA302D"),new Pen(Ink(echo?"#FFB2D2":"#FFAE64"),4),rect);
                if(pattern!=0)SignatureMark(dc,p,scale,pattern,pulse);
                else if(!previous && techniqueCell)
                    AttackGem(new MotionInk(dc,scale),p+new Vector(-c*.28,c*.23),scale*1.85);
                else if(echo)
                {
                    var line=new Pen(Ink("#FFDEEF"),Math.Max(2,scale));
                    double half=Math.Round(c*.16);
                    for(int i=-1;i<=1;i+=2)
                    {
                        dc.DrawLine(line,p+new Vector(i*half,0),p+new Vector(0,-half));
                        dc.DrawLine(line,p+new Vector(i*half,0),p+new Vector(0,half));
                    }
                }
                dc.Pop();
                bool selected=inspected!=null && f.Affects(inspected,pos);
                dc.DrawRectangle(Ink(selected?"#FFFFCD":"#FFDA78"),null,new Rect(rect.X+5,rect.Bottom-6,rect.Width-10,3));
                // Gold corners link just this attack to the focused enemy.
                // Keep all other red cells visible, including overlaps.
                if(selected)AimCorners(dc,p,c,.36,"#FFFFBD");
                for(int i=0;pattern==0 && i<3;i++)
                {
                    double y=rect.Bottom+Math.Round(3+pulse*5)+i*scale;
                    dc.DrawRectangle(Ink("#FF643B"),null,new Rect(p.X-scale*(i+1),y,scale*2*(i+1),scale));
                }
            }
            if(f.SpecialAim && f.Preview is {} move && move.Path.Contains(pos))
                dc.DrawRectangle(null,new Pen(Ink(f.State.TrapArmed && pos==CaveEncounter.Trap && story.Name!="Мечник" && f.AllySpikeDamage>0 ? "#FFB665":"#84F4FA"),2),rect);
            if(pos==landing)
            {
                bool danger=f.SpecialAim && f.Preview?.Warning==true;
                dc.DrawRectangle(Ink(danger?"#45FD872A":"#395DECC4"),new Pen(Ink(danger?"#FFDB78":"#64FFE6"),4),rect);
            }
        }

        if(motion is {SignatureReply:>=0})PaintSignature(dc,motion,age,scale);
        if(!signatureTurn && !f.Aiming && signatureStep is {} safe && !story.Has("help.off"))
            PaintEscape(dc,Arena(safe),c,pulse);
        if(f.ChimeAim)PaintChimeAim(dc,f,c,pulse);

        if(f.Grid.Room.Chest is {} chest)
        {
            var at=Arena(chest);
            Sprite("passage-chest/"+f.State.ChestTaken,22,18,a=>a.VaultChest(f.State.ChestTaken),at,-11,-10);
            if(f.Won && !f.State.ChestTaken)
            {
                Light(at,c*.91,"#77FFCC63");
                if(f.CanLoot && !walkingToAction)Caption(dc,"F · Сундук",at-new Vector(0,c*.66+16));
            }
        }
        if(f.Incoming>0)
        {
            var arch=Arena(f.Grid.Room.Exit);
            Light(arch,c*(1.14+.09*pulse),"#BEF47648");
            var at=new Point(arch.X,Math.Max(5,arch.Y-c*.96-19));
            Caption(dc,$"Подмога   ·   до {f.ArrivalIn} х.",at,"#FFBC79");
        }
        DrawTrialWarning(dc,f);
        Point player=motion==null?Arena(f.Player):ProjectStep(motion.Hero.At(age));
        if(f.Group)
        {
            DrawGroup(dc,f,motion,age,player,scale,pulse,Light);
            if(!f.Aiming && !Resolving(f) && aim==f.Enemy.Position && f.LegendBonus>0 && f.AttackProblem==null)
                foreach(var hit in f.Splash())AimCorners(dc,Arena(hit.Foe.Position),c,.43,"#FFE584");
            PaintChimeTargets(dc,f);
            return;
        }
        Point enemy=motion==null?Arena(f.Enemy.Position):ProjectStep(motion.Enemy.At(age));
        double vanish=motion is { Clearing:true } ? TurnMotion.Smooth((age-motion.KillAt)/223) : 0;
        bool enemyVisible=!f.Won || motion is {Clearing:true} && vanish<1;
        bool impact=motion is {Result:not StrikeResult.None} && age>=motion.ReturnHit;
        bool raised=f.State.Strike.HasValue && (motion==null || age>=motion.ReturnHit+119 || f.Aiming);
        var dir=MotionInk.Direction(player,enemy);
        var towards=motion is {Result:not StrikeResult.None} ? MotionInk.Direction(enemy,Arena(motion.Impact)):-dir;
        double clash=motion is {Result:not StrikeResult.None} ? age-motion.ReturnHit:double.MaxValue;
        double swing=CaveEncounter.Shoots(f.Enemy)?0:TurnMotion.Arc((clash+87)/175);
        enemy+=towards*(scale*(swing*3.4-TurnMotion.Arc((clash+152)/65)));
        if(motion!=null)
        {
            enemy+=dir*(scale*2.7*motion.Recoil(f.Enemy,age));
            enemy+=new Vector(0,vanish*scale*4);
        }
        void ActorShadow(Point p)=>dc.DrawEllipse(Ink("#8332253A"),null,p+new Vector(0,scale*6),scale*8,scale*2);
        Point? cub=CompanionPosition(f,motion,age);
        bool hasBear=cub.HasValue;
        var paw=cub.GetValueOrDefault();
        void Hero()=>PaintHeroAction(dc,f,motion,age,player,dir,scale);
        void Companion()=>PaintBearAction(dc,f,motion,age,paw,enemy,scale);
        void Opponent()
        {
            if(!enemyVisible)return;
            if(vanish>0)dc.PushOpacity(1-vanish);
            ActorShadow(enemy);
            if(f.Resonating || f.InMine && f.IsKeeper)
                Light(enemy,c*1.5,f.Trip!=null?"#5F82CFFF":f.InMine && !f.Resonating?"#404CEADB":
                    f.State.Seal==SealRoom.Ancient?"#8888F6FF":"#80FF5824");
            PaintOpponent(dc,f,f.Enemy,enemy,player,scale,pulse,motion,age,raised);
            if(vanish>0)dc.Pop();
        }
        // Sort by the interpolated feet, including the frame when a cub
        // is summoned or the last target falls.
        if(hasBear && paw.Y<=player.Y && paw.Y<=enemy.Y)Companion();
        if(enemy.Y<=player.Y)Opponent();
        if(hasBear && paw.Y<=player.Y && paw.Y>enemy.Y)Companion();
        Hero();
        if(hasBear && paw.Y>player.Y && paw.Y<=enemy.Y)Companion();
        if(enemy.Y>player.Y)Opponent();
        if(hasBear && paw.Y>player.Y && paw.Y>enemy.Y)Companion();
        if(motion!=null)PaintContact(dc,f,motion,age,player,enemy,cub,scale);
        PaintChimeTargets(dc,f);
        if(f.Won && !enemyVisible)PaintExitGuide(dc,f);
        if(patrolCell is {} suggested)PaintPatrolMark(dc,suggested,c);
        if(raised && f.State.Strike is GridPosition marked)
        {
            var at=Arena(marked);
            bool guardian=f.Bear is {VisualStage:>=2} && marked==f.State.Cub;
            var sign=guardian ? at+new Vector(at.X<=enemy.X ? -c*.42:c*.42,-c*1.53-20) :
                at+new Vector(at.X<=enemy.X ? -c*.68:c*.68,-c*.72);
            if(sign.Y<32) sign=at+new Vector(0,c*.63);
            // The guardian's paws can cover a whole tile. Keep the two
            // lower corners of the threatened cell visible above the sprite.
            if(guardian)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    var corner=at+new Vector(s*(c/2-2),c/2-2);
                    var pen=new Pen(Ink("#FF9A4E"),3);
                    dc.DrawLine(pen,corner,corner+new Vector(-s*c*.23,0));
                    dc.DrawLine(pen,corner,corner+new Vector(0,-c*.18));
                }
            }
            Caption(dc,"!",sign,"#FF8D55");
        }
        if(impact && motion!=null)
        {
            double t=TurnMotion.Unit(clash/510);
            if(t<1)
            {
                var (word,color)=motion.Result switch
                {
                    StrikeResult.Block=>("Блок","#FFDA78"),
                    StrikeResult.Miss=>("Мимо","#9AE8F8"),
                    _=>("Удар","#FF947A")
                };
                dc.PushOpacity(Math.Min(1,(1-t)*3));
                Caption(dc,word,Arena(motion.Impact)-new Vector(0,c*(.85+.5*t)),color);
                dc.Pop();
            }
        }
    }
}
