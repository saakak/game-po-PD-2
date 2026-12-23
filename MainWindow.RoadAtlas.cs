using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private static string RoadTime(int seconds)
    {
        if(seconds<1)return "";
        if(seconds<60)return $"≈ {seconds} с";
        int rounded=(seconds+2)/5*5;
        return $"≈ {rounded/60} мин"+(rounded%60==0?"":$" {rounded%60} с");
    }

    private static Image AtlasImage(ImageSource source,double width,double height)
    {
        var image=new Image{Source=source,Width=width,Height=height,SnapsToDevicePixels=true};
        RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.NearestNeighbor);
        return image;
    }

    private TextBlock AtlasText(string text,int size,string colour)=>new()
    {
        Text=text,FontSize=size,FontWeight=FontWeights.SemiBold,Foreground=Ink(colour),
        TextAlignment=TextAlignment.Center,VerticalAlignment=VerticalAlignment.Center
    };

    private ImageSource RoadStopIcon(TrailStop stop)=>stop.Kind switch
    {
        Wayside.Trade=>Art("atlas/cart/"+stop.Leg.Index,45,39,a=>a.TrailCart(0,stop.Leg==Highway.Rune)),
        Wayside.Camp=>Art("atlas/fire",28,24,a=>a.TrailFire(0,false)),
        Wayside.Spring=>Art("well",42,43,a=>a.Well()),
        Wayside.Mill=>Art("atlas/mill",86,89,a=>{a.OrchardMill();a.MillWheel(0);}),
        Wayside.Boat=>BoatArt(),
        Wayside.Beacon=>Art("atlas/beacon",31,48,a=>a.CoastLamp(false,false,0)),
        Wayside.Cairn=>Art("atlas/cairn",25,27,a=>a.Milestone(true,0)),
        _=>StopIcon(stop)
    };

    // Place arrows on the actual bends of the walk, even when the path
    // first leads away from the destination to find a passable bridge.
    private void RouteArrows(Canvas layer,PointCollection path)
    {
        layer.Children.Clear();
        double walked=0,next=100;
        for(int i=1;i<path.Count && next<280;i++)
        {
            Vector segment=path[i]-path[i-1];
            double length=segment.Length;
            if(length<.01)continue;
            segment.Normalize();
            while(next<=walked+length && next<280)
            {
                var point=path[i-1]+segment*(next-walked);
                next+=126;
                if(point.X<11 || point.X>RoadChart.Width-11 || point.Y<11 || point.Y>RoadChart.Height-11)continue;
                var normal=new Vector(-segment.Y,segment.X);
                layer.Children.Add(new Polygon{Points=new PointCollection{
                    point+segment*10,point-segment*7+normal*8,point-segment*4,point-segment*7-normal*8},
                    Stroke=Ink("#592D29"),Fill=Ink("#FFF199"),StrokeThickness=2,StrokeLineJoin=PenLineJoin.Round});
            }
            walked+=length;
        }
    }

    private void StationCard(Button link,PostHouse post,AtlasPath? path,string title,bool gate)
    {
        int town=Array.IndexOf(PostHouse.Stops,post);
        var picture=Art("atlas/town/"+town,68,36,a=>a.StationView(town));
        var body=new StackPanel();
        body.Children.Add(AtlasImage(picture,136,72));
        var name=AtlasText(title,20,"#FFF2BE");
        name.Margin=new Thickness(0,4,0,1);
        body.Children.Add(name);
        string distance=path==null?"Нет пути":StepCount(path.Steps);
        var steps=AtlasText(distance,16,"#FFF7E4");
        steps.Tag="atlas.distance";
        body.Children.Add(steps);
        string timing=path==null?"":RoadTime(path.Seconds);
        var eta=AtlasText(timing,15,"#FFDD90");
        eta.Tag="atlas.time";
        body.Children.Add(eta);
        if(gate)body.Children.Add(AtlasText("До врат · нужен D",14,"#FFBC8D"));
        link.Width=154;
        link.Padding=new Thickness(3);
        link.BorderThickness=new Thickness(2);
        link.Content=body;
        link.IsEnabled=path!=null;
        System.Windows.Automation.AutomationProperties.SetName(link,$"{title} · {distance} · {timing}"+(gate?" · до врат, нужен ранг D":""));
    }

    private Action<AtlasPath?,string,bool>? RoadDirections(Highway? road,Landmark? paused,
        Action<Button,string> preview,Func<Landmark,AtlasPath?> pathTo,Action returnToMap)
    {
        int revision=sheetRevision;
        Button Link(string id,string label,string hint,ImageSource? icon=null)
        {
            var content=new StackPanel{Orientation=Orientation.Horizontal};
            if(icon!=null)content.Children.Add(new Image{Source=icon,Width=24,Height=24,Margin=new Thickness(0,0,7,0)});
            content.Children.Add(new TextBlock{Text=label,TextAlignment=TextAlignment.Center,VerticalAlignment=VerticalAlignment.Center});
            var link=new Button{Tag=id,Content=content,
                Style=(Style)FindResource("SheetChoice"),ToolTip=hint,FontSize=15,
                Padding=new Thickness(9,5,9,5),Margin=new Thickness(3,0,3,0)};
            System.Windows.Automation.AutomationProperties.SetName(link,label);
            link.Click+=(_,_)=>{
                if(atlasOpen && revision==sheetRevision)Approach(NextOnFoot(id));
            };
            preview(link,id);
            return link;
        }

        Button Station(PostHouse post)
        {
            bool west=story.GroundX(post.X)<story.GroundX(story.X);
            bool local=road==null && Highway.Side(post.X)==Highway.Side(story.X);
            string next=NextOnFoot(post.Id);
            string title=local?"Станция · "+post.Town:west?"←  "+post.Town:post.Town+"  →";
            string detail=next switch {"door"=>"к засову","eastgate"=>"до врат · нужен D",_=>""};
            string hint=next switch
            {
                "door"=>"Сначала подними засов у восточной заставы Велиса.",
                "eastgate"=>"Идти до врат. Для входа в Ирден нужен ранг D.",
                _ when local=>"Подойти к станции. Здесь можно нанять коня или сесть на повозку по открытому маршруту.",
                _=>"Идти к станции. Указано реальное время без остановок."
            };
            var link=Link(post.Id,title+(detail.Length>0?"  ·  "+detail:""),hint);
            if(road!=null)
                StationCard(link,post,pathTo(places.Single(p=>p.Id==next)),title,next=="eastgate");
            else if(local)link.Background=Ink("#295344");
            return link;
        }

        var row=new DockPanel{Margin=new Thickness(0,3,6,2),Tag="atlas.stations"};
        Options.Children.Add(row);
        ExpressChoices(returnToMap);
        if(road==null)
        {
            foreach(var post in PostHouse.Stops)row.Children.Add(Station(post));
            row.Children.Add(new TextBlock{Text="Нажми город, чтобы идти. В пути — от 3 реальных минут.",
                VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(10,0,0,0),
                FontSize=15,Foreground=Ink("#FFDEA0")});
            return null;
        }

        var left=PostHouse.Stops[road.Index];
        var right=PostHouse.Stops[road.Index+1];
        var west=Station(left);
        var east=Station(right);
        row.Children.Add(west);
        DockPanel.SetDock(east,Dock.Right);
        row.Children.Add(east);

        const int width=RoadChart.Width,height=RoadChart.Height;
        var view=RoadChart.Around(story);
        var chart=new Canvas{Width=width,Height=height+44,ClipToBounds=true,Background=Ink("#35232A")};
        row.Children.Add(new Viewbox{Child=chart,StretchDirection=StretchDirection.DownOnly});
        var local=new Canvas{Width=width,Height=height,ClipToBounds=true,Tag="atlas.local"};
        chart.Children.Add(local);
        void At(UIElement ui,double x,double y,Canvas? layer=null)
        {
            Canvas.SetLeft(ui,x);Canvas.SetTop(ui,y);
            (layer??local).Children.Add(ui);
        }
        var art=new VelisArt(width/2,height/2);
        art.AtlasTrack(story,view);
        At(AtlasImage(art.Image(),width,height),0,0);
        var outline=new Polyline{Stroke=Ink("#663039"),StrokeThickness=6,StrokeLineJoin=PenLineJoin.Round};
        var dots=new Polyline{Stroke=Ink("#FFF6A5"),StrokeThickness=3,StrokeDashArray=new DoubleCollection{2,1.3},
            StrokeLineJoin=PenLineJoin.Round};
        At(outline,0,0);At(dots,0,0);
        var arrows=new Canvas{Width=width,Height=height,IsHitTestVisible=false,Tag="atlas.arrows"};
        At(arrows,0,0);

        var choices=new WrapPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,
            Margin=new Thickness(0,4,0,0),Tag="atlas.stops"};
        Options.Children.Add(choices);
        var hero=view.Project(Traveller);
        if(SavedMark() is Point flag)
        {
            var tip=view.Project(flag);
            if(tip.X>=0 && tip.Y>=0 && tip.X<=width && tip.Y<=height)
                At(FlagShape(),tip.X,tip.Y-23);
        }
        void Mark(Landmark p,ImageSource icon)
        {
            Point at=view.Project(PositionOf(p));
            if(at.X<15 || at.X>width-15 || at.Y<15 || at.Y>height-15)return;
            // Shift a nearby marker sideways while keeping its anchor on the
            // correct clearing. A camp can be only one tile from the hero.
            double shift=Math.Abs(at.X-hero.X)<44 && Math.Abs(at.Y-hero.Y)<55?
                (at.X<hero.X?-46:46):0;
            if(shift!=0)
                At(new Line{X1=at.X,Y1=at.Y,X2=at.X+shift,Y2=at.Y,
                    Stroke=Ink("#FFF2BE"),StrokeThickness=2},0,0);
            var pin=new Border{Child=AtlasImage(icon,23,23),Width=30,Height=30,CornerRadius=new CornerRadius(15),
                Background=Ink("#443037"),BorderBrush=Ink("#FFDB83"),BorderThickness=new Thickness(2),
                ToolTip=p.Title,Cursor=System.Windows.Input.Cursors.Hand};
            pin.MouseLeftButtonDown+=(_,e)=>{
                e.Handled=true;
                if(atlasOpen && revision==sheetRevision)Approach(p.Id);
            };
            At(pin,at.X+shift-15,at.Y-15);
        }

        var stop=TrailStop.All.Where(s=>s.Leg==road && s.Kind is not (Wayside.Cache or Wayside.Sign) &&
            !s.Collected(story) && IsLocal(s.Place)).MinBy(s=>Distance(s.Place));
        if(stop!=null)
        {
            var p=stop.Place;
            string direction=stop.InRange(story)?"Рядом":p.X<story.X?"←  Ближайшая стоянка":"Ближайшая стоянка  →";
            var icon=RoadStopIcon(stop);
            Mark(p,icon);
            var distance=pathTo(p);
            string range=distance is {Steps:>0} ? "   ·   "+StepCount(distance.Steps):"";
            var link=Link(p.Id,$"{direction}   ·   {p.Title}"+range,road.Location(p.X),icon);
            link.Background=Ink("#295344");link.Foreground=Ink("#A6FFEC");
            choices.Children.Add(link);
        }
        var tune=road.Tune();
        var bellpost=TrailStop.All.Where(s=>s.Leg==road && s.Kind==Wayside.Sign).MinBy(s=>Distance(s.Place))!;
        var bell=BellIcon((int)tune);
        Mark(bellpost.Place,bell);
        if(!story.Knows(tune))
        {
            string arrow=bellpost.InRange(story)?"":bellpost.Place.X<story.X?"←  ":"→  ";
            var learn=Link(bellpost.Place.Id,arrow+"Звонница  ·  "+tune.Title(),tune.Rule(),bell);
            learn.Background=Ink("#5D3932");learn.Foreground=Ink("#FFE597");
            choices.Children.Add(learn);
        }
        foreach(var camp in RoadThreat.VisibleCamps(story,road))
        {
            if(!story.Has(camp.Discovery) || story.Closed(camp.Trip))continue;
            Mark(camp.Place,HudArt.Skull);
            choices.Children.Add(Link(camp.Place.Id,camp.Place.Title+"  ·  ур. "+camp.Trip.Level,
                "Подойти к стоянке. Вступить в бой можно по желанию.",HudArt.Skull));
        }
        if(paused!=null && paused.Id!=NextOnFoot(left.Id) && paused.Id!=NextOnFoot(right.Id))
            choices.Children.Add(Link(paused.Id,"Продолжить   ·   "+MarkerName(paused),"Идти к прежней цели"));

        // The portrait sits above the point where the route actually begins.
        At(new Ellipse{Width=42,Height=42,Fill=Ink("#332332"),Stroke=Ink("#FFF1A2"),
            StrokeThickness=3,Tag="atlas.hero"},hero.X-21,hero.Y-21);
        At(AtlasImage(EquippedPortrait(),50,39),hero.X-25,hero.Y-22);
        At(new Border{Child=AtlasText("Ты здесь",15,"#FFF9D1"),Width=90,Height=25,
            Background=Ink("#36232B"),BorderBrush=Ink("#FFDB83"),BorderThickness=new Thickness(1),
            CornerRadius=new CornerRadius(5)},hero.X-45,hero.Y-50);

        // A separate position strip has west on the left even on a return
        // trip. The gold section points towards the current destination.
        const int start=12,end=width-start,rail=height+10;
        double fraction=RoadChart.Progress(road,story.X);
        double here=start+(end-start)*fraction;
        At(new Rectangle{Width=end-start,Height=4,Fill=Ink("#88604C")},start,rail-2,chart);
        var remaining=new Rectangle{Height=4,Fill=Ink("#FFCA69")};
        At(remaining,here,rail-2,chart);
        At(new Ellipse{Width=14,Height=14,Fill=Ink("#FC7340"),Stroke=Ink("#FFF1BB"),
            StrokeThickness=3,Tag="atlas.position"},here-7,rail-7,chart);
        var status=AtlasText("",17,"#FFF2BE");
        status.Tag="atlas.route";
        var line=new Viewbox{Child=status,StretchDirection=StretchDirection.DownOnly,Width=width-12,Height=25};
        At(line,6,height+17,chart);
        void Highlight(Button button,bool selected)
        {
            button.Background=Ink(selected?"#265447":"#493032");
            button.BorderBrush=Ink(selected?"#FFDB83":"#986243");
        }
        void Show(AtlasPath? path,string name,bool previewing)
        {
            outline.Points=dots.Points=path?.Local??new PointCollection();
            RouteArrows(arrows,dots.Points);
            double dest=path==null?fraction:RoadChart.Progress(road,path.End.X);
            int direction=Math.Sign(dest-fraction);
            double target=start+(end-start)*dest;
            Canvas.SetLeft(remaining,Math.Min(here,target));
            remaining.Width=Math.Abs(target-here);
            Highlight(west,dest==0 && direction<0);
            Highlight(east,dest==1 && direction>0);
            string heading=direction<0?"←  "+name:direction>0?name+"  →":name;
            string action=previewing?"Просмотр":"Цель";
            string detail=path==null?"":path.Steps==0?"Рядом":$"{StepCount(path.Steps)}   ·   {RoadTime(path.Seconds)}";
            if(path!=null && (path.End==new Point(left.X,left.Y) || path.End==new Point(right.X,right.Y)))
            {
                double percent=Math.Abs(dest-fraction)*100;
                detail=percent<1?"Съезд рядом":$"Осталось {Math.Round(percent)}% тракта";
            }
            status.Text=name.Length==0?"Выбери город или стоянку":path==null?$"{name}   ·   Нет пути":
                $"{action}   {heading}     ·     {detail}";
            status.ToolTip=status.Text;
        }
        return Show;
    }
}
