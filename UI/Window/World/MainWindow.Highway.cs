using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;
using static LabyrinthOfAncients.Engine.VelisQuarter;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private Landmark? ResumeRoad => story.Road!=null && story.RoadDestination is {} id &&
        places.Find(p=>p.Id==id && !p.OnRoad && IsLocal(p)) is {} target?target:null;

    private static ImageSource StopIcon(TrailStop stop)=>stop.Kind switch
    {
        Wayside.Trade=>HudArt.Coins,Wayside.Camp or Wayside.Spring=>HudArt.Potion,
        Wayside.Sign=>HudArt.Bell,_=>HudArt.Chest
    };

    private void ResumeLink()
    {
        if(ResumeRoad is {} target)
            Illustrated(Choice("Продолжить путь   ·   "+MarkerName(target),()=>Approach(NextOnFoot(target.Id))),HudArt.Steps);
    }

    private void VisitTrail(TrailStop stop,string result="")
    {
        if(!stop.InRange(story)){Tell("Подойди ближе.");return;}
        if(stop.Kind==Wayside.Trade){WaysideShop();return;}
        var p=stop.Place;
        bool used=stop.Collected(story);
        string info=result.Length>0?result:used?stop.Rest>0?"Ты уже отдохнул здесь.":"Припасы забраны.":
            stop.Kind switch
            {
                Wayside.Camp=>"Здесь можно перевести дух. После тяжёлого боя всё равно нужен сон.",
                Wayside.Spring=>"Чистая вода в каменной чаше.",
                Wayside.Beacon=>"На ступенях сторож оставил мешок с углём.",
                Wayside.Boat=>"В промасленном свёртке у весла осталось сухое полотно.",
                Wayside.Mill=>"У мельника остались груши с осенней ярмарки.",
                Wayside.Cairn=>"В чаше блестит осколок кварца.",
                Wayside.Cache=>"Под дощечкой лежит дорожный запас.",
                _=>$"←  {stop.Leg.West}       ·       {stop.Leg.East}  →"
            };
        Sheet(p.Title,info);
        if(stop.Kind==Wayside.Sign)
        {
            var voice=stop.Leg.Tune();
            string title=story.Knows(voice)?"Сыграть снова":"Выучить напев";
            Illustrated(Choice($"{title} «{voice.Title()}»   ·   "+voice.Rule(),()=>BellLesson(stop)),BellIcon((int)voice));
        }
        if(stop.HasPrize && !used)
        {
            int amount=Math.Min(stop.Rest,story.MaxEnergy-story.Energy);
            string label=stop.Rest>0?amount<=0?"Энергия полная":
                (stop.Kind==Wayside.Camp?"Отдохнуть":"Напиться")+$"   ·   +{amount} энергии":
                $"Забрать   ·   {stop.Item}   +1";
            Illustrated(Choice(label,()=>{
                if(!stop.Use(story))return;
                gameAudio.PlayCue(stop.Rest>0?"resonance":"chest");
                VisitTrail(stop,stop.Rest>0?$"Энергия +{amount}   ·   {story.Energy}/{story.MaxEnergy}":$"{stop.Item}   +1   ·   В сумке");
            },stop.Rest==0 || amount>0),StopIcon(stop));
        }
        ResumeLink();
        if(stop.Kind==Wayside.Sign || ResumeRoad==null)
        {
            var a=PostHouse.Stops[stop.Leg.Index];
            var b=PostHouse.Stops[stop.Leg.Index+1];
            Choice("←   "+a.Town,()=>Approach(a.Id));
            Choice(b.Town+"   →"+(b==PostHouse.Stops[2] && story.Rank<2?"   ·   до ворот, нужен D":""),
                ()=>Approach(NextOnFoot(b.Id)));
        }
        Back();
    }

    private readonly MeadowCache trailCache=new();

    private BitmapSource SeatedSprite(int style,int phase)=>Art($"riverside/{style}/{phase}",32,25,
        a=>a.RiversideReader(style,phase));

    private BitmapSource StoneSprite(int x,int y)
    {
        int kind=(Highway.Noise(y+113,x+17)>>5)%6;
        return Art($"river-stone/{kind}",24,20,a=>a.RiverStone(kind));
    }

    private void WarmBridge(Highway road,bool west,int y)
    {
        int first=west?road.First/8:road.Last/8-4;
        trailCache.Warm(first,Math.Max(0,y/8-2),first+4,Math.Min(8,y/8+2));
    }

    private void PaintHighway(DrawingContext dc,Highway leg,double eye,bool moving,bool drawHero)
    {
        int ox=(int)Math.Round(Viewport.ActualWidth*.5-eye*TileSize);
        int oy=(int)Math.Round(ViewCentreY-camera.Y*TileSize);
        double width=Viewport.ActualWidth,height=Viewport.ActualHeight;
        int left=Math.Max(0,(int)Math.Floor((-ox+8*Scale)/TileSize)-3);
        int right=Math.Min(Highway.Length-1,(int)Math.Ceiling((width-ox)/TileSize)+3);
        int top=Math.Max(0,(int)Math.Floor(-oy/TileSize)-2);
        int bottom=Math.Min(69,(int)Math.Ceiling((height-oy)/TileSize)+6);
        int baseCol=leg.First/8,col1=baseCol+left/8,col2=baseCol+right/8;
        int tick=(int)(Seconds*6),frame=tick%4;
        bool copper=leg==Highway.Copper;
        var watch=RoadThreat.Active(story,leg);
        var thieves=RoadThreat.Raiders(story,leg);
        var tone=LightPhase;
        void Paint(BitmapSource image,int x,int y,NightDetail detail=NightDetail.None)
        {
            double u=ox+x*Scale,v=oy+y*Scale;
            if(u>width || v>height || u+image.PixelWidth*Scale<0 || v+image.PixelHeight*Scale<0)return;
            dc.DrawImage(DuskPalette.For(image,tone,detail),new Rect(u,v,image.PixelWidth*Scale,image.PixelHeight*Scale));
        }
        void Shade(int x,int y,int radius)=>dc.DrawEllipse(Ink("#452E342D"),null,
            new Point(ox+x*Scale,oy+(y+4)*Scale),radius*Scale,4*Scale);

        trailCache.Warm(Math.Max(baseCol,col1-2),Math.Max(0,top/8-1),
            Math.Min(leg.Last/8,col2+2),Math.Min(8,bottom/8+1));
        for(int i=col1;i<=col2;i++)
        for(int j=top/8;j<=bottom/8;j++)
        {
            // The permanent meadow cache never depends on a save. Only
            // four ground blocks can have the unlocked shortcut.
            bool approach=copper && j==2 && (i<baseCol+2 || i>=leg.Last/8-1) && story.Has("rope.bridge");
            var block=approach?Art("ropebank/"+i,MeadowCache.Block,MeadowCache.Block,
                a=>a.TrailGround(leg,i*8,j*8,true)):trailCache.Draw(i,j);
            Paint(block,(i-baseCol)*MeadowCache.Block-8,j*MeadowCache.Block-8);
        }

        // Continue exactly the sprite on the town side. The two sides use
        // the same world anchor and share a pixel-aligned clipping boundary.
        if(left<6 || right>=Highway.Length-6)
        {
            int bank=left<6?0:Highway.Length;
            int first=bank-3;
            dc.PushClip(new RectangleGeometry(new Rect(ox-TileSize/2,0,Highway.Length*TileSize,height)));
            foreach(int row in new[]{14,25,36,Byways.Cross})
            {
                bool main=row==25;
                int extra=main?16:0;
                if(copper)
                    Paint(Art("bridge"+extra,84,50+extra,a=>a.Bridge(extra)),first*Tile-9,row*Tile-23-extra/2);
                else
                    Paint(Art("archway"+main,98,main?66:28,a=>a.RuneBridge(main)),first*Tile-9,row*Tile-(main?34:12));
            }
            if(copper && story.Has("rope.bridge"))
                Paint(Art("ropewalk",80,22,a=>a.RopeWay()),first*Tile-8,20*Tile-10);
            dc.Pop();
        }

        bool hero=drawHero,bear=drawHero && story.Name=="Друид";
        void DrawFeet(double row)
        {
            if(bear && BearDepth<row){PaintCompanion(dc);bear=false;}
            if(hero && story.Y<row){PaintWalker(dc,moving);hero=false;}
        }
        for(int ty=top;ty<=bottom;ty++)
        {
            DrawFeet(ty);
            int py=ty*Tile;
            for(int d=left;d<=right;d++)
            {
                int x=leg.First+d,px=d*Tile;
                int seed=Highway.Noise(x,ty);
                char tile=land.Tile("Долина",x,ty);
                int part=d/Highway.Stage;
                var hut=RiverHouse.At(leg,x);
                if(tile is '~' or 'r')
                {
                    if(seed%8==0 && tile!='r')
                    {
                        int f=(frame+seed%4)%4;
                        Paint(Art("water"+f,16,10,a=>a.Ripple(f)),px-8,py-5);
                    }
                    if(tile=='~' && seed%11==0 && d>8 && d<Highway.Length-8 && leg.Tile(x,ty+1)=='.')
                        Paint(Art("reed1",21,20,a=>a.Reeds(false)),px-9,py-7);
                }
                else if(tile=='#' && hut!=null && hut.Home.Contains(x,ty))
                {
                    if(hut.Home.X!=x || hut.Home.Front!=ty)continue;
                    bool ghost=ObscuresTraveller(x,ty+.48,4.4,2.95);
                    Shade(px,py,42);
                    if(ghost)dc.PushOpacity(.4);
                    Paint(Art("river-house/"+hut.Style,88,72,a=>a.RiverCottage(hut.Style)),px-44,py-59);
                    int chimney=hut.Style is 0 or 2?22:-23;
                    int puff=(tick+part)%15;
                    Paint(Art("smoke"+puff,34,40,a=>a.Smoke(puff)),px+chimney-17,py-92);
                    if(ghost)dc.Pop();
                }
                else if(tile=='#' && hut!=null && hut.Tree(x,ty))
                {
                    int kind=(hut.Style+1)%4;
                    Shade(px,py,16);
                    bool ghost=ObscuresTraveller(x,ty+.1,3.8,1.35);
                    if(ghost)dc.PushOpacity(.35);
                    Paint(Art("copse"+kind,46,55,a=>a.Copse(kind)),px-22,py-46,NightDetail.Crown);
                    if(ghost)dc.Pop();
                    int phase=(tick/3+part)%7;
                    Shade(px,py+5,9);
                    Paint(SeatedSprite(hut.Style,phase>=3?0:phase),px-16,py-13,NightDetail.Citizen);
                }
                else if(tile=='t')
                {
                    bool rock=!copper && part is 3 or 4 or 8 or 11 or 12 or 14;
                    if(seed%13==1 || rock && (seed>>11)%8<3)
                    {
                        Paint(StoneSprite(x,ty),px-12,py-12);
                        continue;
                    }
                    int variant=seed%4;
                    bool ghost=ObscuresTraveller(x,ty+.1,3.8,1.35);
                    if(ghost)dc.PushOpacity(.35);
                    Shade(px,py,14);
                    int kind=(seed>>5)&1;
                    BitmapSource tree=!copper && (variant<3 || part==1) || copper && part is 2 or 10 && variant<2?
                        Art("pine"+kind,46,55,a=>a.Pine(kind)):
                        part is 4 or 6 or 11 && variant==1?Art("lilac"+kind,46,55,a=>a.Lilac(kind)):
                        Art("copse"+variant,46,55,a=>a.Copse(variant));
                    Paint(tree,px-22,py-46,NightDetail.Crown);
                    if(ghost)dc.Pop();
                }
                else if(tile=='.' && seed%37==0 && Math.Abs(leg.Centre(x)-ty)>2 && hut?.Yard(x,ty)!=true &&
                    leg.Tile(x,ty+1)!='~' && leg.Tile(x,ty-1)!='~' && d>0 && d<Highway.Length-1 &&
                    leg.Tile(x-1,ty)!='~' && leg.Tile(x+1,ty)!='~')
                    Paint(Art("flowers"+(seed%3),29,17,a=>a.Flowers(seed%3)),px-14,py-8);
                else if(tile=='#' && RoadThreat.IsSite(d))
                {
                    var danger=x==thieves.Place.X?thieves:watch;
                    if(danger.Place.X!=x)
                    {
                        Paint(StoneSprite(x,ty),px-12,py-12);
                        continue;
                    }
                    var trip=danger.Trip;
                    bool safe=story.Closed(trip);
                    if(!safe)Paint(Art("warning-field",43,17,a=>a.WildWarning()),px-21,py-3);
                    bool ghost=ObscuresTraveller(x,ty+.1,3.2,1.8);
                    if(ghost)dc.PushOpacity(.35);
                    Shade(px,py,21);
                    if(danger.Bandits)
                        Paint(Art($"bandit-tent/{safe}/{frame}",60,44,a=>a.BanditTent(safe,frame)),px-30,py-36);
                    else
                        Paint(Art($"trail-watch/{copper}/{safe}/{frame}",52,40,
                            a=>a.RoadWatch(copper,frame,safe)),px-26,py-32);
                    if(!safe)Paint(Art($"trail-guard/{trip.Id}/{frame}",32,30,
                        a=>a.RoadOpponent(trip,frame==2,false)),px-10,py-19);
                    if(ghost)dc.Pop();
                }
                else if(tile=='#' && d%Highway.Stage==64)
                {
                    var stop=TrailStop.All[leg.Index*16+part];
                    bool used=stop.Collected(story);
                    bool ghost=ObscuresTraveller(x,ty+.1,stop.Kind==Wayside.Mill?5.8:2.9,stop.Kind==Wayside.Mill?2.8:1.55);
                    if(ghost)dc.PushOpacity(.36);
                    Shade(px,py,stop.Kind==Wayside.Mill?29:13);
                    switch(stop.Kind)
                    {
                        case Wayside.Sign:
                            bool known=story.Knows(leg.Tune());
                            Paint(Art($"bellpost/{copper}/{known}/{frame}",43,41,
                                a=>a.Bellpost(copper,known,frame)),px-21,py-35);
                            if(!known)Lamp(dc,Screen(x,ty-1),46+frame*3);
                            break;
                        case Wayside.Trade:
                            Paint(Art($"cart/{copper}/{frame}",45,39,a=>a.TrailCart(frame,!copper)),px-21,py-31);
                            Paint(Art("trail.vendor",32,25,a=>a.CampaignActor("hall.shop",0,0)),px-15,py-15,NightDetail.Citizen);
                            break;
                        case Wayside.Camp:
                            Paint(Art($"rest/{used}/{frame}",28,24,a=>a.TrailFire(frame,used)),px-14,py-16);
                            if(!used)Lamp(dc,Screen(x,ty-.5),67+frame*3);
                            break;
                        case Wayside.Mill:
                            int phase=(int)(Seconds*14)%24;
                            Paint(Art("lake-mill",86,89,a=>a.OrchardMill()),px-42,py-78);
                            Paint(Art("mill-wheel/"+phase,80,80,a=>a.MillWheel(phase)),px-40,py-86);
                            break;
                        case Wayside.Boat:
                            Paint(BoatArt(),px-28,py-26);break;
                        case Wayside.Cache:
                            Paint(Art("passage-chest/"+used,22,18,a=>a.VaultChest(used)),px-11,py-11);break;
                        case Wayside.Spring:
                            Paint(Art("well",42,43,a=>a.Well()),px-20,py-36);break;
                        case Wayside.Beacon:
                            Paint(Art($"light/{copper}/{used}/{frame}",31,48,a=>a.CoastLamp(copper,used,frame)),px-15,py-42);
                            break;
                        default:
                            bool rune=stop.Kind==Wayside.Cairn;
                            Paint(Art($"milestone/{rune}/{frame}",25,27,a=>a.Milestone(rune,frame)),px-12,py-19);
                            break;
                    }
                    if(ghost)dc.Pop();
                }
            }
        }
        DrawFeet(double.PositiveInfinity);
    }
}
