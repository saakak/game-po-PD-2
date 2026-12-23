using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    // While the player chooses a hero, prepare only the CPU pixel buffer.
    // No WPF objects, live Chronicle or UI caches cross the thread boundary.
    private readonly record struct ChartTerrain(bool Tide,bool West,bool East,bool WestPaths,bool EastPaths)
    {
        internal static ChartTerrain Of(Chronicle s)=>new(s.Has("causeway"),
            Byways.Open(s,Byways.Copper),Byways.Open(s,Byways.Rune),
            Byways.Footpaths(s,Byways.Copper),Byways.Footpaths(s,Byways.Rune));

        internal VelisArt Paint()
        {
            var art=new VelisArt(WorldChart.Width,WorldChart.Height);
            art.WorldSeaChart(Tide,West,East,WestPaths,EastPaths);
            return art;
        }
    }

    private ChartTerrain paperTerrain;
    private Task<VelisArt>? preparingPaper;
    private ImageSource? paperImage;
    private void PreparePaper(ChartTerrain terrain)
    {
        if(terrain==paperTerrain && (preparingPaper!=null || paperImage!=null))return;
        paperTerrain=terrain;
        paperImage=null;
        preparingPaper=Task.Run(terrain.Paint);
    }

    private ImageSource CurrentPaper()
    {
        var current=ChartTerrain.Of(story);
        if(paperTerrain==current && paperImage!=null)return paperImage;
        // A bridge can change while the journey is already under way.
        // Never show the previous shoreline, even on an immediate key press.
        var art=current==paperTerrain && preparingPaper!=null?
            preparingPaper.GetAwaiter().GetResult():current.Paint();
        preparingPaper=null;
        paperTerrain=current;
        return paperImage=art.Image();
    }

    private Button ChartButton(string key,string label,Action? selected,bool active=false)
    {
        int revision=sheetRevision;
        var button=new Button{Tag=key,Content=label,Style=(Style)FindResource("SheetChoice"),
            Padding=new Thickness(12,5,12,5),Margin=new Thickness(2,0,2,0),FontSize=15,
            Background=Ink(active?"#236658":"#5A3830"),Foreground=Ink(active?"#FFEEB6":"#FFE4B3"),
            BorderBrush=Ink(active?"#FFCE6D":"#9A684C")};
        AutomationProperties.SetName(button,label);
        if(selected!=null)button.Click+=(_,_)=>{if(atlasOpen && revision==sheetRevision && button.IsEnabled)selected();};
        return button;
    }

    private WrapPanel WorldTabs(bool world,Landmark? stop,Landmark? pin)
    {
        var row=new WrapPanel{Tag="atlas.tabs",Margin=new Thickness(0,0,0,6)};
        var overview=ChartButton("world.open","Карта мира",()=>ShowWorldChart(stop,pin),world);
        string name=story.Road!=null?"Карта тракта":story.InChambers?story.Region:
            story.Overseas?"Места Лиора":"Места и услуги";
        var detail=ChartButton("world.local",name,()=>ShowAtlas(stop,pin),!world);
        var current=world?overview:detail;
        current.IsHitTestVisible=false;
        current.Focusable=false;
        current.BorderThickness=new Thickness(2);
        row.Children.Add(overview);row.Children.Add(detail);
        return row;
    }

    // Only the drawing transforms. Helpers keep hit tests, labels and
    // routes in board coordinates. A drag must never set a personal pin.
    internal sealed class ChartCamera(Canvas window,Canvas layer)
    {
        private Point origin;
        private Vector before,pan;
        private bool moving;
        private double scale=1;
        private readonly MatrixTransform transform=new();

        private Action<Point>? onPick;
        internal void Bind(Action<Point> pick,Action<double> changed)
        {
            window.DataContext=this;
            onPick=pick;
            layer.RenderTransform=transform;
            window.PreviewMouseWheel+=(_,e)=>{
                Zoom(e.GetPosition(window),e.Delta>0?1.32:1/1.32);
                e.Handled=true;
            };
            window.MouseLeftButtonDown+=(_,e)=>{
                origin=e.GetPosition(window);before=pan;moving=false;
                window.CaptureMouse();e.Handled=true;
            };
            window.MouseMove+=(_,e)=>{
                if(!window.IsMouseCaptured)return;
                var delta=e.GetPosition(window)-origin;
                if(delta.Length<5 && !moving)return;
                moving=true;
                pan=before+delta;Apply();
            };
            window.MouseLeftButtonUp+=(_,e)=>{
                if(!window.IsMouseCaptured)return;
                var at=e.GetPosition(window);
                bool click=!moving && (at-origin).Length<5;
                window.ReleaseMouseCapture();
                if(click)SelectAt(at);
                e.Handled=true;
            };
            window.LostMouseCapture+=(_,_)=>moving=false;
            onChanged=changed;Apply();
        }
        private Action<double>? onChanged;
        internal void SelectAt(Point pixel)
        {
            if(pixel.X>=0 && pixel.X<window.Width && pixel.Y>=0 && pixel.Y<window.Height)
                onPick?.Invoke(Inverse(pixel));
        }
        internal Point Inverse(Point pixel)=>new((pixel.X-pan.X)/scale,(pixel.Y-pan.Y)/scale);
        private Point Centre=>new(window.Width/2,window.Height/2);
        internal void Zoom(Point? cursor,double factor)
        {
            var anchor=cursor??Centre;
            var world=Inverse(anchor);
            scale=Math.Clamp(scale*factor,1,3);
            pan=anchor-new Point(world.X*scale,world.Y*scale);
            Apply();
        }
        internal void Focus(Point at)
        {
            scale=Math.Max(scale,1.8);
            pan=Centre-new Point(at.X*scale,at.Y*scale);
            Apply();
        }
        internal void Reset(){scale=1;pan=new Vector();Apply();}
        private void Apply()
        {
            pan=new Vector(Math.Clamp(pan.X,window.Width*(1-scale),0),Math.Clamp(pan.Y,window.Height*(1-scale),0));
            transform.Matrix=new Matrix(scale,0,0,scale,pan.X,pan.Y);
            window.Cursor=scale>1?Cursors.SizeAll:Cursors.Cross;
            onChanged?.Invoke(scale);
        }
    }

    // Keep each entry clickable when the hero, an objective and several
    // discovered entrances share a street. Only the badge may move.
    private sealed record ChartSign(string Id,Button Badge,Line Lead,Point World,double Zoom,bool Primary);
    private static void ArrangeSigns(List<ChartSign> signs,List<FrameworkElement> anchors,double z,string? selected)
    {
        var occupied=new List<Rect>(signs.Count+anchors.Count);
        bool Busy(Rect area)
        {
            foreach(var rect in occupied)if(rect.IntersectsWith(area))return true;
            return false;
        }
        foreach(var a in anchors)
        {
            double x=Canvas.GetLeft(a)+a.Width/2,y=Canvas.GetTop(a)+a.Height/2;
            occupied.Add(new Rect(x*z-a.Width/2,y*z-a.Height/2,a.Width,a.Height));
        }
        foreach(var pin in signs.OrderByDescending(s=>s.Primary).ThenBy(s=>s.Zoom))
        {
            var b=pin.Badge;
            if(pin.Zoom>z && pin.Id!=selected)
            {
                b.Visibility=pin.Lead.Visibility=Visibility.Collapsed;
                continue;
            }
            double half=b.Width/2;
            double x=pin.World.X*z,y=pin.World.Y*z;
            Rect Box(double cx,double cy)=>new(cx-half-2,cy-half-2,b.Width+4,b.Height+4);
            var area=Box(x,y);
            var bounds=new Rect(0,0,WorldChart.Width*2*z,WorldChart.Height*2*z);
            if(!bounds.Contains(area) || Busy(area))
            {
                bool found=false;
                for(int r=10;r<=120 && !found;r+=5)
                for(int i=0;i<16;i++)
                {
                    var target=Box(x+r*Math.Sin(Math.PI*i/8),y+r*Math.Cos(Math.PI*i/8));
                    if(!bounds.Contains(target) || Busy(target))continue;
                    area=target;found=true;break;
                }
            }
            occupied.Add(area);
            b.Visibility=Visibility.Visible;
            b.BorderThickness=new Thickness(pin.Primary || selected==pin.Id?3:1);
            var centre=new Point((area.Left+area.Width/2)/z,(area.Top+area.Height/2)/z);
            Canvas.SetLeft(b,centre.X-half);
            Canvas.SetTop(b,centre.Y-half);
            pin.Lead.X2=centre.X;pin.Lead.Y2=centre.Y;
            pin.Lead.StrokeThickness=2.5/z;
            pin.Lead.Visibility=(centre-pin.World).Length*z>half?Visibility.Visible:Visibility.Collapsed;
        }
    }

    private static Point DoubleDot(Point p)=>new(p.X*2,p.Y*2);

    private void ShowWorldChart(Landmark? runningStop,Landmark? runningPin)
    {
        if(!activeJourney || fight!=null || story.Battle!=null || story.ShortTrip || story.InPassage)return;
        SurveyRoad();
        var paused=ResumeRoad;
        string goalId=GoalPlace();
        bool home=story.Region=="Дом";
        var goal=places.Find(p=>p.Id==goalId);
        string? exit=story.Region switch
        {
            SealMap.Sky=>"skyBack",SealMap.Forge=>"fireBack",Chronicle.Sanctuary=>"belowBack",
            "Дом"=>"street", _=>null
        };
        var chartHome=places.Single(p=>p.Id==(story.Region switch
        {
            SealMap.Sky=>"stair",SealMap.Forge=>"mine",Chronicle.Sanctuary=>"rift",_=>"home"
        }));
        ImageSource Symbol(string id)=>id is "cave" or "mine" || RoadDungeon.Find(id)!=null
            ?Art("world.entrance/"+id,12,12,a=>a.ChartEntrance(id)):PlaceBadge(id);
        Point ChartPoint(Landmark p)
        {
            if(p.Region is not (WorldChart.Valley or Tideway.Isle))p=chartHome;
            return DoubleDot(p.Region==story.Region && IsLocal(p)
                ?WorldChart.Project(p.Region,PositionOf(p)):WorldChart.Project(p));
        }
        var player=exit!=null?ChartPoint(chartHome):DoubleDot(WorldChart.Project(story.Region,Traveller));
        Sheet("Карта мира    ·    "+District);
        atlasOpen=true;
        int revision=sheetRevision;
        bool Current()=>revision==sheetRevision && atlasOpen;
        gameAudio.PlayCue("page");
        SheetFrame.MaxWidth=1040;
        var tabs=WorldTabs(true,runningStop,runningPin);
        Options.Children.Add(tabs);
        const double width=WorldChart.Width*2,height=WorldChart.Height*2;
        var viewport=new Canvas{Width=width,Height=height,ClipToBounds=true,Tag="world.surface",Background=Ink("#185465")};
        var paper=new Canvas{Width=width,Height=height,Tag="world.layer",ClipToBounds=true};
        viewport.Children.Add(paper);
        var camera=new ChartCamera(viewport,paper);
        var sizeBox=new Viewbox{Child=viewport,StretchDirection=StretchDirection.DownOnly};
        var frame=new Border{Child=sizeBox,BorderBrush=Ink("#D29254"),BorderThickness=new Thickness(2),
            Background=Ink("#153C45"),Margin=new Thickness(2,0,2,4)};
        Options.Children.Add(frame);
        void SizeMap(object? sender,SizeChangedEventArgs? e)
        {
            if(Shade.ActualHeight>0)
                sizeBox.MaxHeight=Math.Clamp(Math.Min(SheetFrame.MaxHeight,Shade.ActualHeight-40)-237,300,height);
        }
        SizeMap(null,null);
        sizeBox.SizeChanged+=SizeMap;
        sizeBox.Loaded+=(_,_)=>{Shade.SizeChanged+=SizeMap;SizeMap(null,null);};
        sizeBox.Unloaded+=(_,_)=>Shade.SizeChanged-=SizeMap;
        var floating=new List<FrameworkElement>();
        var mapSigns=new List<ChartSign>();
        var anchors=new List<FrameworkElement>();
        void At(FrameworkElement element,double x,double y,int z=0,bool fixedSize=false)
        {
            Canvas.SetLeft(element,x);Canvas.SetTop(element,y);Panel.SetZIndex(element,z);
            paper.Children.Add(element);
            if(fixedSize){element.RenderTransformOrigin=new Point(.5,.5);floating.Add(element);}
        }
        var ground=AtlasImage(CurrentPaper(),width,height);
        At(ground,0,0);

        // Route samples and the active leg end at the actual door or the
        // real ferry. The sea lane is an illustration, never a walking order.
        var ferry=new Polyline{Stroke=Ink("#B1EBDB"),StrokeThickness=3,StrokeDashArray=new DoubleCollection{1,2.4},
            StrokeLineJoin=PenLineJoin.Round,IsHitTestVisible=false,Tag="world.sea",
            Points=new PointCollection{ChartPoint(places.Single(p=>p.Id=="harbour")),new(476,302),
                new(484,342),new(514,374),new(575,394),new(672,402),new(766,397),
                ChartPoint(places.Single(p=>p.Id=="pier"))}};
        At(ferry,0,0,1);
        var trace=new Polyline{Stroke=Ink("#46293C"),StrokeThickness=7,StrokeLineJoin=PenLineJoin.Round,
            StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,IsHitTestVisible=false};
        var path=new Polyline{Stroke=Ink("#FFF5AB"),StrokeThickness=3.5,StrokeLineJoin=PenLineJoin.Round,
            StrokeDashArray=new DoubleCollection{2,1.15},IsHitTestVisible=false,Tag="world.route"};
        At(trace,0,0,2);At(path,0,0,2);
        var chosen=new Ellipse{Width=38,Height=38,Stroke=Ink("#FFF496"),StrokeThickness=3,
            Fill=Ink("#44482B28"),IsHitTestVisible=false,Tag="world.target",Visibility=Visibility.Hidden};
        At(chosen,0,0,4,true);

        // Compact action strip. Selection only previews. Walking, setting
        // a flag and paying for a carriage are three independent actions.
        var summary=new DockPanel{Tag="world.selection",LastChildFill=true,Margin=new Thickness(2,1,2,0)};
        Options.Children.Add(summary);
        var name=AtlasText("",17,"#FFE3A0");
        var detail=AtlasText("",14,"#FFF1D1");
        name.Tag="world.name";detail.Tag="world.info";
        name.TextAlignment=detail.TextAlignment=TextAlignment.Left;
        name.TextTrimming=TextTrimming.CharacterEllipsis;
        detail.TextWrapping=TextWrapping.Wrap;
        var explanation=new StackPanel{Margin=new Thickness(7,2,8,2)};
        explanation.Children.Add(name);explanation.Children.Add(detail);
        double lens=1;
        string? selected=null;
        Action? start=null;
        Point? pointed=null;
        var go=ChartButton("world.walk","Идти",()=>start?.Invoke(),true);
        go.MinWidth=119;go.FontSize=16;
        var save=ChartButton("world.flag","Поставить флаг",null);
        var previewIcon=AtlasImage(HudArt.Steps,38,38);
        void Docked(FrameworkElement e,Dock side)
        {
            DockPanel.SetDock(e,side);summary.Children.Add(e);
        }
        Docked(go,Dock.Right);Docked(save,Dock.Right);
        Docked(previewIcon,Dock.Left);summary.Children.Add(explanation);

        var routes=new Dictionary<(Point,bool),AtlasPath?>();
        AtlasPath? Plan(Point end,bool interact)
        {
            if(routes.TryGetValue((end,interact),out var known))return known;
            if(routes.Count>32)routes.Clear();
            var route=atlasRoutes.Preview(story,Traveller,end,interact);
            return routes[(end,interact)]=route==null?null:SurveyPath(end,route,null,new SurveyGrid(story.Region),true);
        }
        void Present(string title,string note,Point where,AtlasPath? plan,string action,Action? take,ImageSource icon)
        {
            previewIcon.Source=icon;
            trace.Points=path.Points=exit==null && plan!=null?plan.Valley:new PointCollection();
            Canvas.SetLeft(chosen,where.X-19);Canvas.SetTop(chosen,where.Y-19);
            chosen.Visibility=Visibility.Visible;
            start=take;
            go.IsEnabled=take!=null;
            go.Content=action;
            AutomationProperties.SetName(go,action+" · "+title);
            name.Text=title+(plan is {Seconds:>0} ? "     ·     "+RoadTime(plan.Seconds):"");
            detail.Text=note;
            save.Visibility=pointed.HasValue?Visibility.Visible:Visibility.Collapsed;
            save.Content=pointed==SavedMark()?"Убрать флаг":"Поставить флаг";
            AutomationProperties.SetName(save,save.Content.ToString());
            ArrangeSigns(mapSigns,anchors,lens,selected);
        }
        Landmark Place(string key)=>places.Single(p=>p.Id==key);
        void Site(Landmark p,string? title=null,string? hint=null)
        {
            if(!Current())return;
            pointed=null;
            selected=p.Id;
            string action="Идти";
            var dest=p;
            var target=ChartPoint(p);
            string label=title??MarkerName(p);
            var dungeon=RoadDungeon.Find(p.Id);
            string note=hint??(dungeon!=null?story.Completed(dungeon)?"Зачищено.":$"Залы  {story.DepthOf(dungeon)} / {story.RoomCount(dungeon)}   ·   Рекомендуется ур. {dungeon.Level}":
                p.Id=="mine"?$"Пройдено ярусов  {story.MineProgress} / 3":
                p.Id==goalId?Goal():p.Title);
            if(p.Id is "shells" or "grocer" or "atelier" or "courier")
                note+=story.HoursOpen==1?"   ·   До 18:00":"   ·   Закрыто до 08:00";
            if(p.Region!=story.Region)
            {
                if(exit!=null)
                {
                    dest=Place(exit);
                    action=home?"К двери":"К выходу";
                    note=home?"Сначала выйди из дома в Велис.":"Сначала вернись в долину.  "+dest.Title;
                }
                else if(story.Overseas)
                {
                    dest=Place("pier");
                    action="К шхуне";
                    note=$"Шхуна до Тарвы   ·   {Tideway.Hours} ч   ·   Обратный путь оплачен";
                }
                else if(p.Region==Tideway.Isle)
                {
                    var step=story.SeaGoal();
                    dest=Place(step?.Place??"harbour");
                    action=dest.Id switch{"float"=>"На склад","westLight"=>"К створу",_=>"К причалу"};
                    note=step?.Task??(story.Has("harbour.paid")?
                        $"Шхуна Таль из Тарвы   ·   {Tideway.Hours} ч   ·   {Chronicle.Money(Tideway.Fare)} за оба пути":
                        "Помоги Таль на южном причале Тарвы. Рейс стоит 1 серебряную.");
                }
            }
            if(dest.Region==WorldChart.Valley && story.Region==WorldChart.Valley)
            {
                string next=NextOnFoot(dest.Id);
                if(next!=dest.Id)
                {
                    dest=Place(next);
                    if(next=="door")
                    {
                        action="К заставе";
                        note="Подними засов на востоке Велиса."+(Highway.IsIrden(p.X)?" Для входа в Ирден нужен ранг D.":"");
                    }
                    else if(next=="eastgate")
                    {
                        action="К воротам";
                        note="Нужен ранг D. Подтверди заслуги в гильдии Велиса.";
                    }
                }
            }
            if(dest.Region==story.Region && IsLocal(dest))
            {
                var plan=Plan(PositionOf(dest),true);
                if(plan!=null)
                {
                    if(p==dest && p.Art!="road.fight" && p.Region==WorldChart.Valley && !p.OnRoad && story.Overland &&
                        Math.Abs(Highway.Side(story.X)-Highway.Side(dest.X))==2 && story.Road==null)
                        note="Через Тарву по двум трактам.";
                    if(plan.Steps>300 && p.Id.StartsWith("post.") && !Byways.Footpaths(story,Byways.Copper)
                        && !Byways.Footpaths(story,Byways.Rune))note+="   ·   Обход по южным мостам";
                    if(plan.Steps==0 && action=="Идти")action=dest.Id switch
                    {
                        "pier"=>"К шхуне","harbour"=>"К Таль","street"=>"Выйти","home"=>"Войти",
                        "forge"=>"К Торну","mentor"=>"К Эйре",_=>"Открыть"
                    };
                    Present(label,note,target,plan,action,()=>Approach(dest.Id),Symbol(dest.Id));
                    return;
                }
            }
            Present(label,story.Overseas && !story.Has("causeway")?"Отмель под водой. Найди Ильту у причала.":
                "Пока нет пути. Открой карту мест и проверь переправы.",target,null,"Недоступно",null,Symbol(p.Id));
        }
        void Ground(Point cell,bool fromFlag=false)
        {
            if(!Current())return;
            pointed=null;
            selected=null;
            var where=DoubleDot(WorldChart.Project(story.Region,cell));
            var plan=Plan(cell,false);
            if(plan==null)
            {
                string reason=story.Overland && Highway.IsIrden(cell.X) && story.Rank<2?"Ворота Ирдена откроются с ранга D.":
                    story.Overland && !story.Has("door") && cell.X>56?"Сначала подними засов на востоке Велиса.":
                    "Здесь не пройти. Выбери дорогу, мост или берег.";
                if(fromFlag)pointed=cell;
                Present(fromFlag?"Мой флаг":"Нет пути",reason,where,null,"Недоступно",null,HudArt.Steps);
                return;
            }
            pointed=cell;
            var road=Highway.At(cell.X);
            var title=fromFlag?"Мой флаг":road?.Location(cell.X)??"Точка на карте";
            Present(title,road==null?$"Пешком   ·   {plan.Steps} кл.   ·   Флаг останется после загрузки.":
                $"{road.Title}   ·   участок {road.Part(cell.X)+1} из {RoadChart.Parts}   ·   {plan.Steps} кл.",
                where,plan,"Идти",()=>WalkToPin((int)cell.X,(int)cell.Y,fromFlag?"Моя метка":title),HudArt.Steps);
        }
        void Pick(Point screen)
        {
            if(!Current())return;
            var dot=new Point(screen.X/2,screen.Y/2);
            // The city miniatures, as well as their names, are destinations.
            // Zoom in to select an individual street or service instead.
            if(lens<1.6)
            {
                var town=dot switch
                {
                    {X:>=35 and <=71,Y:>=32 and <=59}=>"post.velis",
                    {X:>=220 and <=253,Y:>=32 and <=59}=>"post.tarva",
                    {X:>=413 and <=447,Y:>=28 and <=59}=>"post.irden",
                    {X:>=407 and <=429,Y:>=153 and <=171}=>"pier",
                    _=>null
                };
                if(town!=null){Site(Place(town),town=="pier"?"Лиор":null);return;}
            }
            var tile=WorldChart.Cell(dot);
            bool island=WorldChart.Island(dot);
            if(!WorldChart.OnLand(tile,island,story))
            {
                Point where=new(Math.Clamp(screen.X,14,width-14),Math.Clamp(screen.Y,14,height-14));
                pointed=null;selected=null;
                Present("Море","На шхуну можно сесть на причале.",where,null,"Нет пути",null,HudArt.Ship);
                return;
            }
            if(exit!=null){Site(Place(exit));return;}
            if(island!=story.Overseas)
            {
                if(island)Site(Place("pier"),"Лиор");
                else Site(Place("harbour"),"Тарва");
                return;
            }
            Ground(tile,SavedMark()==tile);
        }

        // Camera tools are always on the same row, even when panning.
        var centre=ChartButton("world.locate","Я здесь",()=>camera.Focus(player));
        var goalButton=ChartButton("world.goal","Показать цель",()=>{
            if(goal!=null){Site(goal);camera.Focus(ChartPoint(goal));}
        });
        if(goal!=null)tabs.Children.Add(goalButton);
        tabs.Children.Add(centre);
        var minus=ChartButton("world.minus","−",()=>camera.Zoom(null,1/1.32));
        var plus=ChartButton("world.plus","+",()=>camera.Zoom(null,1.32));
        var scale=ChartButton("world.reset","100%",camera.Reset);
        plus.ToolTip="Приблизить  ·  колесо мыши";minus.ToolTip="Отдалить";scale.ToolTip="Весь мир";
        foreach(var b in new[]{minus,scale,plus})tabs.Children.Add(b);
        var noteText=AtlasText("Колесо — масштаб  ·  Тяни мышью",14,"#FBC990");
        noteText.Margin=new Thickness(10,0,12,0);tabs.Children.Add(noteText);
        tabs.Children.Add(ChartButton("world.close","Закрыть  M",CloseSheet));

        var pins=new HashSet<string>();
        void Label(Landmark p,string caption,int x,int y,int length,string? hint=null)
        {
            var b=ChartButton("world."+p.Id,caption,()=>Site(p,caption,hint));
            b.Margin=new Thickness();b.Width=length;b.Height=31;b.Padding=new Thickness(4,1,4,1);
            b.Foreground=Ink("#47242B");b.Background=Ink("#FFE2A0");b.BorderBrush=Ink("#733E2A");
            b.FontWeight=FontWeights.Bold;b.ToolTip=hint??p.Title;
            b.MouseDoubleClick+=(_,_)=>{if(Current())camera.Focus(ChartPoint(p));};
            At(b,x-length/2d,y-15,7,true);
            anchors.Add(b);
            pins.Add(p.Id);
        }
        void Sign(Landmark p,string title,ImageSource icon,double minScale=1,string? hint=null)
        {
            if(!pins.Add(p.Id))return;
            var at=ChartPoint(p);
            bool primary=p.Id==goalId,done=RoadDungeon.Find(p.Id) is {} site && story.Completed(site);
            var b=ChartButton("world."+p.Id,title,()=>Site(p,title,hint));
            b.ToolTip=hint==null?title:title+"  ·  "+hint;
            ToolTipService.SetInitialShowDelay(b,160);
            b.Width=b.Height=primary?36:30;b.Margin=new Thickness();b.Padding=new Thickness();
            b.Background=Ink(primary?"#9C431F":done?"#205349":minScale>1?"#234550":"#422D2D");
            b.BorderBrush=Ink(primary?"#FFDB69":done?"#86E3BA":minScale>1?"#87CFC8":"#E5B873");
            b.BorderThickness=new Thickness(primary?3:1);
            b.Content=AtlasImage(icon,24,24);
            var lead=new Line{X1=at.X,Y1=at.Y,Stroke=Ink("#FFF0BC"),StrokeStartLineCap=PenLineCap.Round,
                IsHitTestVisible=false};
            At(lead,0,0,4);
            At(b,at.X-b.Width/2,at.Y-b.Height/2,primary?8:6,true);
            mapSigns.Add(new ChartSign(p.Id,b,lead,at,primary?1:minScale,primary));
        }
        Label(Place("post.velis"),"Велис",106,27,105,"Почтовая станция у восточной заставы");
        Label(Place("post.tarva"),"Тарва",474,27,105,"Станция у рынка и южного порта");
        Label(Place("post.irden"),story.Rank>=2?"Ирден":"Ирден  ·  D",859,27,118,"Город мастеров   ·   ранг D");
        Label(Place("pier"),"Лиор",866,413,102,story.Overseas?
            $"Шхуна до Тарвы   ·   {Tideway.Hours} ч   ·   Обратный путь оплачен":"Заморское королевство   ·   шхуна Таль");
        void Legend(string text,int x,int y,int size=15)
        {
            var tag=AtlasText(text,size,"#ACE3D6");
            tag.IsHitTestVisible=false;tag.Width=176;
            At(tag,x-88,y,3,true);
        }
        Legend(Highway.Copper.Title,297,251);Legend(Highway.Rune.Title,662,251);
        Legend("С",64,317,15);
        Legend("М О Р Е    Э Х А",295,361,18);
        var guide=new StackPanel{Orientation=Orientation.Horizontal,IsHitTestVisible=false};
        void KeyEntry(ImageSource image,string caption,string ink)
        {
            guide.Children.Add(new Border{Width=26,Height=26,Child=AtlasImage(image,20,20),
                BorderThickness=new Thickness(2),CornerRadius=new CornerRadius(4),
                Background=Ink("#362936"),BorderBrush=Ink(ink)});
            var label=AtlasText(caption,14,"#FFECCA");
            label.Margin=new Thickness(6,0,18,0);guide.Children.Add(label);
        }
        KeyEntry(HudArt.Order,"Цель","#FFDB69");
        KeyEntry(Symbol("crypt"),"Подземелье","#E5B873");
        if(exit==null)KeyEntry(HudArt.Forge,"Приблизь, чтобы увидеть лавки","#87CFC8");
        At(guide,36,400,3,true);
        var boat=ChartButton("world.ship","В Лиор за море",()=>Site(Place(story.Overseas?"harbour":"pier"),
            story.Overseas?"В Тарву":"Лиор"));
        boat.Content=AtlasImage(BoatArt(),68,45);boat.Background=Brushes.Transparent;
        boat.BorderThickness=new Thickness(0);boat.Padding=new Thickness(0);
        boat.ToolTip=story.Overseas?"В Тарву":"Корабль в Лиор";
        At(boat,589,347,5,true);

        // Only charted entrances are advertised. Nearby places remain
        // available on the detailed sheet without covering the whole atlas.
        Sign(Place("harbour"),"Причал Таль",HudArt.Ship);
        Sign(Place("cave"),"Пещера звона",Symbol("cave"));
        Sign(Place("mine"),story.Has("lift.open")?"Штольня · лифт в Ад":"Кристальная штольня",Symbol("mine"));
        if(story.Has("bell.restored"))Sign(Place("stair"),story.Has("stair.open")?"Лестница в Рай":"Звонница",HudArt.Bell);
        if(story.Has("rift.heard"))Sign(Place("rift"),story.SeekingSeals?"Святилище":"Трещина",PlaceBadge("rift"));
        foreach(var d in story.Routes.Where(story.Surveyed))
            Sign(d.Door,d.Name+(story.Completed(d)?"  ✓":""),Symbol(d.Id));
        if(goal!=null && !home && !story.InChambers && (RoadDungeon.Find(goal.Id) is not {} hidden || story.Surveyed(hidden)))
            Sign(goal,MarkerName(goal),Symbol(goal.Id));
        if(exit==null)
        {
            void Service(string id,string hint,double zoom=1.6)
            {
                var place=Place(id);
                if(IsLocal(place))Sign(place,MarkerName(place),PlaceBadge(id),zoom,hint);
            }
            if(story.Overseas)
            {
                Service("chart","Картограф Ильта");
                Service("bunk","Здесь можно поспать");
                Service("shells","Лунная соль и островные товары");
                Service("fireglass","Маяк Ракушечного мыса");
                Service("salter","Заказы Ниса");
            }
            else if(story.Overland)
            {
                Service("home","Сон и тренировки");
                Service("forge","Ковка и продажа трофеев");
                Service("board","Заказы гильдии");
                Service("mentor","Первый приём",2.15);
                Service("guild","Подтвердить ранг",2.15);
                Service("lake","Рыбалка",2.15);
                Service("exchange","Лавки и услуги");
                Service("grocer","Покупка и продажа",2.15);
                Service("inn","Сон и восстановление");
                Service("atelier","Ремонт и чары",2.15);
                Service("tutor","Обучение рунам");
                Service("masters","Мастерские Ирдена");
                Service("irdenBoard","Контракты Ирдена",2.15);
            }
        }

        Button? marker=null;
        void Flag()
        {
            if(marker!=null){paper.Children.Remove(marker);floating.Remove(marker);anchors.Remove(marker);marker=null;}
            if(exit!=null || SavedMark() is not Point saved)return;
            var pt=DoubleDot(WorldChart.Project(story.Region,saved));
            marker=ChartButton("world.marker","Мой флаг",()=>Ground(saved,true));
            marker.Content=FlagShape();marker.Padding=new Thickness();
            marker.Width=29;marker.Height=32;marker.Background=Ink("#91392D");
            marker.Foreground=Ink("#FFF1A8");marker.ToolTip="Мой флаг";
            At(marker,pt.X-14,pt.Y-31,10,true);
            marker.RenderTransformOrigin=new Point(.5,31d/32);
            anchors.Add(marker);
        }
        void ToggleFlag()
        {
            if(pointed is not Point here)return;
            string x="map.x."+story.Region,y="map.y."+story.Region;
            bool erase=SavedMark()==here;
            if(erase){story.Values.Remove(x);story.Values.Remove(y);}
            else
            {
                if(Plan(here,false)==null)return;
                story.Values[x]=(int)here.X;story.Values[y]=(int)here.Y;
            }
            SaveJourney();Flag();Ground(here,!erase);
            if(marker!=null)marker.RenderTransform=new ScaleTransform(1/lens,1/lens);
        }
        save.Click+=(_,_)=>{if(Current())ToggleFlag();};
        Flag();
        var hero=new Grid{Width=44,Height=44,IsHitTestVisible=false,Tag="world.hero"};
        hero.Children.Add(new Ellipse{Width=38,Height=38,Fill=Ink("#322637"),Stroke=Ink("#FFFACC"),StrokeThickness=3});
        hero.Children.Add(AtlasImage(EquippedPortrait(),44,37));
        At(hero,player.X-22,player.Y-22,9,true);
        anchors.Add(hero);
        camera.Bind(Pick,z=>{
            if(lens==z && hero.RenderTransform is ScaleTransform)return;
            lens=z;
            guide.Visibility=z<1.6?Visibility.Visible:Visibility.Collapsed;
            scale.Content=$"{z*100:0}%";minus.IsEnabled=z>1;plus.IsEnabled=z<3;
            var inverse=new ScaleTransform(1/z,1/z);
            inverse.Freeze();
            foreach(var e in floating)e.RenderTransform=inverse;
            trace.StrokeThickness=7/z;path.StrokeThickness=3.5/z;
            ArrangeSigns(mapSigns,anchors,z,selected);
        });
        if(runningPin!=null && exit==null)
        {
            var at=new Point(runningPin.X,runningPin.Y);
            Ground(at,SavedMark()==at);
        }
        else if((runningStop??paused??goal) is {} target)Site(target);
        else if(exit==null && SavedMark() is Point mark)Ground(mark,true);
        else Site(Place(story.Overseas?"pier":"post.velis"));

        if(story.Overland)ExpressChoices(()=>ShowWorldChart(runningStop,runningPin));
    }
}
