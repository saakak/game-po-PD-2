using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    // Preview routes never write to the real movement queue or evict the player's terrain.
    private readonly WorldNavigation guidePlanner=new();
    private readonly DrawingGroup dottedTrail=new(), smallChart=new();
    private readonly List<Point> guideLine=new();
    private const double GuideStride=1.55;
    private readonly List<Point> visibleSteps=new();
    private readonly List<Rect> guideFaces=new();
    private Landmark? suggestedStop;
    private (Chronicle Hero,string Id,int Flags,int Rank)? plannedStop;
    private Point plannedFrom,plannedTo,plannedEnd;
    private Queue<Point>? forecast;
    private int shownDistance=-1;
    private Landmark? displayedStop;
    private bool guideAtEdge;
    private static string StopName(Landmark p)=>p.Id switch
    {
        "post.velis"=>"Велис","post.tarva"=>"Тарва","post.irden"=>"Ирден",
        "street"=>"На улицу","mentor"=>"Эйра","training"=>"Угол героя","board"=>"Доска заказов",
        "door"=>"Засов","guild"=>"Вельт","forge"=>"Кузнец Торн","archive"=>"Лета",
        "grocer"=>"Лавка Миры","courier"=>"Почта Рен","exchange"=>"Рынок Тарвы","wanderer"=>"Сайра",
        "inn"=>"Постоялый двор","harbour"=>"Причал","tutor"=>"Сена","home"=>"Дом",
        "copper.crate"=>"Груз баржи","rune.crate"=>"Сундук",
        "hall.in"=>"Дальше","hall.out"=>"Выход","hall.shop"=>"Сайра",
        _=>p.Title
    };
    private string MarkerName(Landmark p)=>destination==p && buyerTrip is {} trip && trip.Route==route &&
        p.Id==trip.Id?(p.Id=="forge"?"Продажа · Торн":"Продажа · Мира"):
        p.Id=="training" && story.Name=="Друид" && !story.Has("cub.fed")?"Миска Мороша":StopName(p);

    // The button names the next stop before setting out. Once on a long
    // road, the chart handles the journey and can resume the chosen trip.
    private string WalkLabel(Landmark? target)
    {
        if(target==null || story.Has("mine.taken") || story.Road!=null ||
            story.Tracking.Length!=0 || story.Overseas || story.InChambers)return "К цели";
        return target.Id switch
        {
            "training" when story.Name=="Друид" && !story.Has("cub.fed")=>"К миске",
            "street"=>"К двери", "mentor"=>"К Эйре", "board"=>"К доске",
            "door"=>"К заставе", "cave"=>"К пещере", "guild"=>"К Вельту",
            "forge"=>"К Торну", "archive"=>"К Лете", "home"=>"Домой", "sleep"=>"К постели",
            "courier"=>"К Рен", "tutor"=>"К Сене", "inn"=>"К ночлегу",
            _=>"К цели"
        };
    }

    private Landmark? CurrentStop()
    {
        if((destination??ActivePin) is {} selected)return selected;
        // A free walk on a highway should not point back to a job in town.
        // On stopping, offer the traveller the destination they actually chose.
        if(story.Road!=null)return route.Count==0?ResumeRoad:null;
        string id=GoalPlace();
        if(id.Length==0)return null;
        var p=places.Find(t=>t.Id==id);
        if(p==null)return null;
        string step=NextOnFoot(id);
        if(step!=id)p=places.Find(t=>t.Id==step);
        return p!=null && IsLocal(p)?p:null;
    }

    private void Waymark_Click(object sender,RoutedEventArgs e)
    {
        if(fight!=null || Shade.IsVisible || !activeJourney || destination!=null || ActivePin!=null)return;
        if(CurrentStop() is {} p && p==displayedStop)WalkTo(PositionOf(p),p);
    }

    // Follow the same corners as click-to-walk. When walking manually, reuse a
    // corridor until we leave it or reach a turn. Never bridge a blocked corner.
    private Queue<Point>? PreviewPath(Landmark p,Point target)
    {
        if(destination==p || ActivePin==p)return route;
        var key=(story,p.Id,story.Flags.Count,story.Rank);
        var from=Traveller;
        // A walking NPC can move slightly without invalidating the final
        // interaction. Keep a safe corridor until either end really changes.
        if(plannedStop==key && (target==plannedTo ||
            forecast is {Count:>0} && guidePlanner.CanInteract(story,plannedEnd,target)))
        {
            if(from==plannedFrom)return forecast;
            if(forecast is {Count:>0})
            {
                while(forecast.Count>1 && story.Between(from,forecast.Peek()).LengthSquared<.16)forecast.Dequeue();
                var next=forecast.Peek();
                if(story.Between(from,next).LengthSquared>.05 && story.Between(from,next).LengthSquared<=story.Between(plannedFrom,next).LengthSquared+4 &&
                    guidePlanner.Straight(story,from,next))
                {
                    plannedFrom=from;
                    return forecast;
                }
            }
        }
        plannedStop=key;
        plannedFrom=from;
        plannedTo=target;
        forecast=guidePlanner.TravelPath(story,from,target,true);
        plannedEnd=forecast is {Count:>0}?forecast.Last():from;
        return forecast;
    }

    private void HideDirections()
    {
        Wayfinding.Visibility=Waymark.Visibility=PocketMapButton.Visibility=Visibility.Collapsed;
        plannedStop=null;displayedStop=null;shownDistance=-1;
        GoalDistance.Text="";
        GoalDistance.Visibility=Visibility.Collapsed;
        guideLine.Clear();
        visibleSteps.Clear();
    }

    private static string StepCount(int count)
    {
        if(count<0)return "";
        if(count==0)return "Рядом";
        string ending=count%100 is 11 or 12 or 13 or 14?"шагов":(count%10) switch {1=>"шаг",2 or 3 or 4=>"шага",_=>"шагов"};
        return $"{count} {ending}";
    }

    private void RefreshDirections(Landmark? near)
    {
        double w=WorldFrame.ActualWidth,h=WorldFrame.ActualHeight;
        if(w<320 || h<200 || fight!=null || Shade.IsVisible){HideDirections();return;}
        Wayfinding.Visibility=Visibility.Visible;
        var p=destination??ActivePin??suggestedStop;
        bool atGoal=near!=null && near==p;
        bool canGuide=!story.Has("help.off") || destination!=null || ActivePin!=null;
        var pin=p==null?default:PositionOf(p);
        var steps=p==null || atGoal ? null:PreviewPath(p,pin);
        bool hasWay=steps!=null;
        guideLine.Clear();
        visibleSteps.Clear();
        guideLine.Add(Traveller);
        double total=0;
        if(steps!=null)
            foreach(var point in steps)
            {
                total+=story.Between(guideLine[^1],point).Length;
                guideLine.Add(point);
            }
        int count=atGoal || steps is {Count:0} ? 0 : hasWay?Math.Max(1,(int)Math.Ceiling(total)):-1;
        if(count!=shownDistance || displayedStop!=p)
        {
            shownDistance=count;
            GoalDistance.Text=StepCount(count);
            GoalDistance.Visibility=count<0?Visibility.Collapsed:Visibility.Visible;
            GoalDistance.MinWidth=count>0?68:0;
        }
        if(displayedStop!=p)
        {
            displayedStop=p;
            WayName.Text=p==null?"":MarkerName(p);
            Waymark.ToolTip=p==null?null:"Подойти · "+p.Title;
        }
        if(destination==null && route.Count==0 && p!=null)
        {
            RouteButton.Content=atGoal?p.Id switch
            {
                "training" when story.Name=="Друид" && !story.Has("cub.fed")=>"Уход  F",
                "street" or "hall.out"=>"Выйти  F",
                "home" or "cave" or "mine" or "hall.in"=>"Войти  F",
                "mentor" or "forge" or "guild" or "archive" or "courier" or "grocer" or "tutor" or
                "chart" or "salter" or "harbour" or "pier" or "nera" or "tessa" or "atelier"=>"Говорить  F",
                "sleep" or "inn" or "bunk"=>"Отдых  F",
                "float" or "drift" or "tideMark" or "fireglass" or "westLight" or "circle" or "heart"=>"Осмотр  F",
                "board" or "irdenBoard" or "tarvaBoard" or "door"=>"Открыть  F",
                _=>"Действие  F"
            }:WalkLabel(p);
            RouteButton.IsEnabled=hasWay || atGoal;
        }
        else RouteButton.IsEnabled=true;
        Waymark.Visibility=hasWay && canGuide && !atGoal?Visibility.Visible:Visibility.Collapsed;
        Waymark.IsHitTestVisible=destination==null && ActivePin==null;
        GuideDots.Visibility=Waymark.Visibility;
        var foot=ToFrame(Screen(pin.X,pin.Y));
        bool map=story.Region!="Дом" && !story.InPassage && w>=730 && h>=410;
        if(map && (Waymark.Visibility==Visibility.Visible && UnderMap(foot) ||
            near!=null && UnderMap(ToFrame(PlaceAnchor(near)))))map=false;
        bool UnderMap(Point pt)=>pt.X>w-264 && pt.X<w+12 && pt.Y>-10 && pt.Y<163+100*WorldScale.ScaleY;
        PocketMapButton.Visibility=map?Visibility.Visible:Visibility.Collapsed;
        if(map)DrawLocalChart(p,canGuide && hasWay);
        if(Waymark.Visibility!=Visibility.Visible || p==null)return;

        Waymark.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
        double half=Waymark.DesiredSize.Width*.5,high=Waymark.DesiredSize.Height*.5;
        double upper=HudHeader.Margin.Top+HudHeader.ActualHeight+8;
        double lower=ActionDock.ActualHeight+ActionDock.Margin.Bottom+9;
        var bounds=new Rect(half+12,high+upper,Math.Max(0,w-2*half-24),Math.Max(0,h-2*high-upper-lower));
        double rise=p.Id switch {
            "copper.fire" or "rune.fire"=>204,"copper.crate" or "rune.crate"=>125,
            "street"=>35,"door"=>66,"training" when story.Name=="Друид"=>74,
            "forge" or "archive" or "guild" or "grocer" or "courier" or "home" or "cave" or "mine"=>118,
            _ when RoadDungeon.Find(p.Id)!=null=>130,_=>89
        };
        var marker=foot-new Vector(0,rise*WorldScale.ScaleY);
        guideAtEdge=foot.X<14 || foot.X>w-14 || foot.Y<12 || foot.Y>h-10;
        double angle=90;
        GuideDots.Source??=new DrawingImage(dottedTrail);
        using var dc=dottedTrail.Open();
        var area=new Rect(0,0,w,h);
        dc.PushClip(new RectangleGeometry(area));
        dc.DrawRectangle(Brushes.Transparent,null,area);
        // Keep the breadcrumb overlay off the hero and the faces of people
        // standing across the trail, including a companion walking behind.
        guideFaces.Clear();
        void Avoid(Point location,double size=1)
        {
            var at=ToFrame(Screen(location.X,location.Y));
            double scale=WorldScale.ScaleX*size;
            if(at.X<-58 || at.Y<0 || at.X>w+58 || at.Y>h+110)return;
            guideFaces.Add(new Rect(at.X-25*scale,at.Y-65*scale,50*scale,68*scale));
        }
        Avoid(Traveller);
        if(story.Name=="Друид")Avoid(bearPosition,.8+story.BearStage*.26);
        if(story.Region=="Долина" || story.Overseas)
            foreach(var npc in residents.Values)if(npc.Visible && npc.Nearby(story))Avoid(npc.Position);
        // Measure from the destination in world units. The path shrinks
        // at the player's end, so each remaining stone stays on its patch
        // of ground even through a corner, zoom change or bridge seam.
        double advance=total%GuideStride;
        if(advance<.32)advance+=GuideStride;
        bool edgeFound=false;
        for(int i=1;i<guideLine.Count;i++)
        {
            Point a=ToFrame(Screen(guideLine[i-1].X,guideLine[i-1].Y));
            Point b=ToFrame(Screen(guideLine[i].X,guideLine[i].Y));
            Vector d=b-a;double len=d.Length;
            if(len<.01)continue;
            d/=len;
            if(!bounds.Contains(b) && !edgeFound)
            {
                // Place the arrow where the route actually leaves this view.
                edgeFound=true;
                double travel=Math.Min(Math.Abs(d.X)<.001?double.MaxValue:((d.X>0?bounds.Right:bounds.Left)-a.X)/d.X,
                    Math.Abs(d.Y)<.001?double.MaxValue:((d.Y>0?bounds.Bottom:bounds.Top)-a.Y)/d.Y);
                marker=a+d*Math.Clamp(travel,0,len);
                angle=Math.Atan2(d.Y,d.X)*180/Math.PI;
                guideAtEdge=true;
            }
            var segment=story.Between(guideLine[i-1],guideLine[i]);
            double length=segment.Length;
            for(;advance<length;advance+=GuideStride)
            {
                double part=advance/length;
                var dot=a+d*(len*part);
                if(!area.Contains(dot) || (dot-foot).Length<32)continue;
                bool covered=false;
                foreach(var face in guideFaces)if(face.Contains(dot)){covered=true;break;}
                if(covered)continue;
                visibleSteps.Add(story.Shift(guideLine[i-1],segment*part));
                double x=Math.Round(dot.X),y=Math.Round(dot.Y+10*WorldScale.ScaleY);
                dc.DrawRoundedRectangle(Ink("#995E3A23"),null,new Rect(x-4,y-3,8,6),2,2);
                dc.DrawRectangle(Ink("#FFFAF1AA"),null,new Rect(x-3,y-2,6,3));
            }
            advance-=length;
            if(edgeFound)break;
        }
        dc.Pop();
        if(guideAtEdge && !edgeFound)
        {
            var a=ToFrame(Screen(story.X,story.Y));
            angle=Math.Atan2(foot.Y-a.Y,foot.X-a.X)*180/Math.PI;
            marker=foot;
        }
        marker.X=Math.Clamp(marker.X,bounds.Left,bounds.Right);
        marker.Y=Math.Clamp(marker.Y,bounds.Top,bounds.Bottom);
        if(map && marker.X+half>w-PocketMapButton.ActualWidth-21)
            marker.Y=Math.Max(marker.Y,PocketMapButton.Margin.Top+PocketMapButton.ActualHeight+high+8);
        if(FirstSteps.IsVisible && marker.X-half<292 && marker.Y+high>h-FirstSteps.ActualHeight-20)
            marker.Y=h-FirstSteps.ActualHeight-high-25;
        if(ZoomPad.IsVisible && marker.X+half>w-130 && marker.Y+high>h-50)marker.Y=h-high-55;
        WayAngle.Angle=angle;
        Canvas.SetLeft(Waymark,Math.Round(marker.X-half));
        Canvas.SetTop(Waymark,Math.Round(marker.Y-high));
    }

    private (int X,int Y,string Area,int Flags,int Rank,Chronicle Hero,bool Moon)? chartOrigin;
    private BitmapSource? localGround;
    private readonly List<Landmark> smallSymbols=new();
    private (int X,int Y,int GX,int GY,string? Target,bool Show,int Steps)? chartView;
    private void DrawLocalChart(Landmark? target,bool show)
    {
        // Two pixels per tile, rendered at 3×. Keep just one local patch.
        int tx=WorldNavigation.Cell(story.GroundX(story.X)),ty=WorldNavigation.Cell(story.Y);
        bool moon=LightPhase==SkyTone.Night && !story.InChambers;
        if(chartOrigin is not {} saved || saved.Moon!=moon || Math.Abs(saved.X-tx)>6 || Math.Abs(saved.Y-ty)>6 ||
            saved.Hero!=story || saved.Area!=story.Region || saved.Flags!=story.Flags.Count || saved.Rank!=story.Rank)
        {
            chartOrigin=(tx,ty,story.Region,story.Flags.Count,story.Rank,story,moon);
            var art=new VelisArt(90,72);
            art.LocalMap(story,tx-22,ty-18,guidePlanner,moon);
            localGround=art.Image();
            smallSymbols.Clear();
            foreach(var site in LocalPlaces())
                if(site.Art=="road" || site.Art=="road.fight" && story.Has(RoadThreat.ById[site.Id].Discovery) || site.Id is "forge" or "board" or "home" or "archive" or "guild" or "grocer" or "wanderer" or "harbour" or "inn" or "pier" or "cave" or "mine" or "tutor" or
                    "harp" or "winch" or "copper.fire" or "rune.fire" or "copper.crate" or "rune.crate" or "copper.ford" or "rune.ford" ||
                    RoadDungeon.Find(site.Id) is {} room && story.Surveyed(room))smallSymbols.Add(site);
            chartView=null;
        }
        var stop=target==null?default:PositionOf(target);
        var view=((int)Math.Round(story.X*6),(int)Math.Round(story.Y*6),(int)Math.Round(stop.X*6),(int)Math.Round(stop.Y*6),target?.Id,show,guideLine.Count);
        if(chartView==view)return;
        chartView=view;
        PocketMapImage.Source??=new DrawingImage(smallChart);
        using var dc=smallChart.Open();
        var bounds=new Rect(0,0,169,111);
        dc.PushClip(new RectangleGeometry(bounds));
        Point Here(Point p)=>new(Math.Round(84+(story.GroundX(p.X)-story.GroundX(story.X))*6),Math.Round(55+(p.Y-story.Y)*6));
        var origin=Here(new Point(story.StreetX(chartOrigin.Value.X),chartOrigin.Value.Y));
        dc.DrawImage(localGround,new Rect(origin.X-135,origin.Y-111,270,216));
        foreach(var site in smallSymbols)
        {
            if(site==target)continue;
            var at=Here(PositionOf(site));
            // Keep each symbol intact, clear of the frame and north indicator.
            if(at.X<9 || at.X>bounds.Width-9 || at.Y<9 || at.Y>bounds.Height-9 ||
                at.X>bounds.Width-43 && at.Y<28)continue;
            dc.DrawEllipse(Ink("#DB14232B"),null,at,8.5,8.5);
            dc.DrawImage(site.Art=="road.fight"?story.Closed(RoadThreat.ById[site.Id].Trip)?HudArt.Shield:HudArt.Skull:
                site.Art=="road"?StopIcon(TrailStop.ById[site.Id]):PlaceBadge(site.Id),new Rect(at.X-7,at.Y-7,14,14));
        }
        if(show)
        {
            var outline=new Pen(Ink("#9B332129"),4);
            var gold=new Pen(Ink("#FFE682"),2);
            for(int i=1;i<guideLine.Count;i++)
            {
                var a=Here(guideLine[i-1]);var b=Here(guideLine[i]);
                dc.DrawLine(outline,a,b);
                dc.DrawLine(gold,a,b);
                if(!bounds.Contains(b))break;
            }
            var end=Here(stop);
            dc.DrawEllipse(Ink("#FFDD64"),new Pen(Ink("#592D2C"),2),end,5,5);
        }
        dc.DrawEllipse(Ink("#133352"),null,new Point(84,55),7,7);
        dc.DrawEllipse(Ink("#62FFE3"),new Pen(Brushes.White,2),new Point(84,55),4,4);
        dc.Pop();
    }
}

internal sealed partial class VelisArt
{
    internal void LocalMap(Chronicle s,int left,int top,WorldNavigation nav,bool moon)
    {
        for(int row=0;row<36;row++)
        for(int col=0;col<45;col++)
        {
            int x=(int)s.StreetX(left+col),y=top+row;
            var tile=nav.Map.Tile(s.Region,x,y);
            if(tile=='s')tile=SealMap.Deck(tile,SealMap.Extended(s));
            bool ground=nav.CanStand(s,new Point(x,y));
            if((x<0 || y<0) && s.Region=="Долина")tile='~';
            if(tile=='#' && s.Region=="Долина" && VelisQuarter.Contains(x,y) && VelisQuarter.Trees.Contains((x,y)))tile='t';
            if(ground && tile is 'p' or '.' or '=' && s.Region=="Долина" && Highway.At(x)==null)
                tile=Path(x*16,y*16)<0?'=':tile=='p'?'p':'.';
            int color=tile switch
            {
                'b' or '~' or '+' when !ground=>0x217B87,'b'=>0xdcae71,'~' or '+'=>0xc49256,
                't'=>0x194743,'#' when s.Region=="Долина"=>0x954e43,
                _ when !ground=>0x283642,'='=>0xe5b465,'p'=>0x7EA35A,_=>0x557c56
            };
            if(moon)color=color switch
            {
                0x217B87=>0x204969,0x7EA35A or 0x557c56=>0x316868,0x194743=>0x172f46,
                0x954e43=>0x7c485c,0xe5b465 or 0xdcae71 or 0xc49256=>0xbb98a0,_=>color
            };
            Bar(col*2,row*2,2,2,color);
            if(tile=='t')Bar(col*2,row*2,2,1,0x337365);
            if(tile=='#' && s.Region=="Долина")Bar(col*2,row*2,2,1,0xb7694b);
        }
    }
}
