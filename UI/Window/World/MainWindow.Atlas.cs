using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private bool atlasOpen;
    private void Map_Click(object sender,RoutedEventArgs e)=>OpenAtlas();

    private void SurveyRoad()
    {
        if(story.Road is {} road)
        {
            foreach(var encounter in RoadThreat.VisibleCamps(story,road))
                if(Distance(encounter.Place)<=9)story.Flags.Add(encounter.Discovery);
            return;
        }
        foreach(var site in story.Routes)
        {
            var p=site.Door;
            if(story.Region!=p.Region || Math.Abs(story.X-p.X)>6 || Math.Abs(story.Y-p.Y)>4.5 ||
                !story.Flags.Add("map."+site.Id)) continue;
            if(Environment.TickCount64>=noticeUntil)Tell($"На карте M   ·   {site.Name}   ·   Вход у каменной арки");
        }
    }

    // Walking to an atlas marker goes through the usual doors, rank checks,
    // collision map and interaction radius. It never advances the quest.
    private string NextOnFoot(string id)
    {
        var p=places.Single(item=>item.Id==id);
        if(story.Region=="Дом" && p.Region=="Долина")return "street";
        if(story.Region==SealMap.Sky && id=="harp" && !story.Has("choir.free"))return "choir";
        if(story.Region==SealMap.Forge && id=="winch")
        {
            if(!story.Has("foundry.free"))return "kiln";
            if(!story.Has("valves.open"))return "valves";
        }
        if(p.Region=="Долина" && story.Region=="Долина")
        {
            if(p.X>56 && !story.Has("door") && story.X<57)return "door";
            if(Highway.IsIrden(p.X) && story.Rank<2)return "eastgate";
        }
        return id;
    }

    private Point? SavedMark()
    {
        if(story.Region=="Дом" || !story.Values.TryGetValue("map.x."+story.Region,out int x) ||
            !story.Values.TryGetValue("map.y."+story.Region,out int y))return null;
        var grid=new SurveyGrid(story.Region);
        if(story.Overland && Highway.At(x)!=null && y is >=4 and <=65)return new Point(x,y);
        return x>=0 && x<grid.Columns && y>=0 && y<grid.Rows ? new Point(x,y):null;
    }

    private Polygon FlagShape()=>new(){Points=new PointCollection{new(0,0),new(22,4),new(0,12),new(0,23)},
        Stroke=Ink("#582B31"),StrokeThickness=2,Fill=Ink("#FF7554"),IsHitTestVisible=false};
    private void ClearMark()
    {
        story.Values.Remove("map.x."+story.Region);
        story.Values.Remove("map.y."+story.Region);
        ShowAtlas(destination,ActivePin);
        SaveJourney();
    }

    // One personal flag per region. Never store an unreachable point or a
    // temporary navigation path. Shifting bridges get checked again on use.
    private string? PinGround(Point cursorOnMap)
    {
        if(!atlasOpen || story.Region=="Дом")return "Сначала выйди на улицу.";
        var cell=new SurveyGrid(story.Region).CellAt(cursorOnMap);
        if(new WorldNavigation().TravelPath(story,Traveller,cell)==null)
            return story.Region=="Долина" && Highway.IsIrden(cell.X) && story.Rank<2 ? "За восточными вратами нужен ранг D." :
                story.Region=="Долина" && cell.X>56 && !story.Has("door")?"Сначала подними засов у восточной заставы Велиса.":
                "Сюда нет пути. Выбери свободный участок улицы, тропы или моста.";
        story.Values["map.x."+story.Region]=(int)cell.X;
        story.Values["map.y."+story.Region]=(int)cell.Y;
        ShowAtlas(destination,ActivePin);
        SaveJourney();
        return null;
    }

    // Measured on the same collision-safe path as WalkTo. The preview has
    // its own planner and never moves the hero or consumes a rental minute.
    private sealed record AtlasPath(Point End,PointCollection Valley,PointCollection Local,int Steps,int Seconds);

    private readonly SurveyRoutes atlasRoutes=new();

    private AtlasPath SurveyPath(Point target,IReadOnlyCollection<Point> path,RoadChart? view,SurveyGrid grid,bool world=false)
    {
        PointCollection valley=new(),local=new();
        Point OnWorld(Point p,bool along=false)
        {
            if(along && Highway.At(p.X) is {} road)
            {
                // Approaches favour either edge of the three-tile road.
                // Keep its middle line on the small-scale overview.
                var middle=road.Centre(WorldNavigation.Cell(p.X));
                if(Math.Abs(p.Y-middle)<=1.5)p.Y=middle;
            }
            var dot=WorldChart.Project(story.Region,p);
            return new Point(2*dot.X,2*dot.Y);
        }
        if(view==null)valley.Add(world?OnWorld(Traveller):grid.Project(Traveller));
        if(view is {} window)local.Add(window.Project(Traveller));
        var from=Traveller;
        double distance=0,seconds=0;
        double hiredFor=(story.Get("mount")-story.Minutes)*(double)Chronicle.WalkPerMinute-story.WalkRemainder;
        foreach(var tile in path)
        {
            if(world)
            {
                var at=OnWorld(tile,true);
                // Hundreds of steps can land in the same pixel along a
                // compressed road. Keep turns, and measure every real step.
                if(Highway.At(tile.X)==null || Math.Abs(at.X-valley[^1].X)>=1.7)valley.Add(at);
            }
            else if(!story.Overland || Highway.At(tile.X)==null)valley.Add(grid.Project(tile));
            if(view is {} chart)local.Add(chart.Project(tile));
            if(view!=null || world)
            {
                Vector span=story.Between(from,tile);
                distance+=span.Length;
                // Sample at most one tile per interval so the estimate also
                // covers the slower town streets and an expiring horse hire.
                int samples=Math.Max(1,(int)Math.Ceiling(span.Length));
                double cost=story.ClockDistance(from,tile)/samples;
                for(int i=0;i<samples;i++)
                {
                    double x=story.StreetX(story.GroundX(from.X)+span.X*((i+.5)/samples));
                    seconds+=span.Length/samples/story.PaceAt(x,hiredFor>cost*.5);
                    hiredFor-=cost;
                }
            }
            from=tile;
        }
        if(world && OnWorld(from)!=valley[^1])valley.Add(OnWorld(from));
        local.Freeze();valley.Freeze();
        return new(target,valley,local,(int)Math.Ceiling(distance),(int)Math.Ceiling(seconds));
    }

    private void PlaceSurveyHero(Canvas paper,List<Rect> labels,Point here)
    {
        void Place(UIElement ui,double x,double y)
        {
            Canvas.SetLeft(ui,x);Canvas.SetTop(ui,y);
            paper.Children.Add(ui);
        }
        double heroX=here.X,heroY=here.Y;
        // Keep the hero's face out of labels along the shore. A leader stays
        // attached to the exact world coordinate when the badge needs to move.
        double px=heroX,py=heroY;
        foreach(int shift in new[]{0,-37,37,-61,61,-85,85})
        {
            double top=heroY+shift-20;
            if(top<0 || top+40>paper.Height || labels.Any(r=>r.IntersectsWith(new Rect(heroX-20,top,40,40))))continue;
            py=heroY+shift;break;
        }
        if(py!=heroY)
        {
            Place(new Line{X1=px,Y1=py,X2=heroX,Y2=heroY,Stroke=Ink("#FFEF8D"),StrokeThickness=3,
                IsHitTestVisible=false},0,0);
            Place(new Ellipse{Width=10,Height=10,Fill=Ink("#FFF497"),Stroke=Ink("#42263A"),StrokeThickness=2,
                IsHitTestVisible=false},heroX-5,heroY-5);
        }
        var portrait=EquippedPortrait();
        var face=new Image{Source=portrait,Width=52,Height=41,IsHitTestVisible=false};
        RenderOptions.SetBitmapScalingMode(face,BitmapScalingMode.NearestNeighbor);
        Place(new Ellipse{Width=38,Height=38,Fill=Ink("#252331"),Stroke=Ink("#FFF6AA"),StrokeThickness=3,IsHitTestVisible=false},px-19,py-19);
        Place(face,px-26,py-23);
    }

    // Sheet clears the live queue. Keep its original target while a traveller
    // checks a fare and returns to the map, including a walk to a personal pin.
    private void OpenAtlas()
    {
        if(!activeJourney || fight!=null || story.Battle!=null)return;
        if(story.ShortTrip || story.InPassage || story.InChambers || story.Road!=null)
            ShowAtlas(destination,ActivePin);
        else ShowWorldChart(destination,ActivePin);
    }

    private void ShowAtlas(Landmark? runningStop,Landmark? runningPin)
    {
        if(!activeJourney || fight!=null || story.Battle!=null)return;
        if(story.InPassage){PassageMap();return;}
        SurveyRoad();
        gameAudio.PlayCue("page");
        bool home=story.Region=="Дом";
        var grid=new SurveyGrid(home?"Долина":story.Region);
        var known=story.Routes.Count(story.Surveyed);
        var road=story.Road;
        var paused=ResumeRoad;
        Sheet(road==null?$"Карта   ·   {story.Name}     /     {District}":
            $"{road.Title}     /     {District}   ·   участок {road.Part(story.X)+1} из {RoadChart.Parts}");
        atlasOpen=true;
        SheetFrame.MaxWidth=1000;
        if(!story.ShortTrip)Options.Children.Add(WorldTabs(false,runningStop,runningPin));
        var paper=new Canvas {Width=SurveyGrid.Width*2,Height=SurveyGrid.Height*2,ClipToBounds=true};
        void Place(UIElement ui,double x,double y)
        {
            Canvas.SetLeft(ui,x);Canvas.SetTop(ui,y);
            paper.Children.Add(ui);
        }
        // The labels and portrait are live controls over a cached drawing of the current region.
        bool shoal=grid.Island && story.Has("causeway");
        bool copper=grid.Mainland && Byways.Open(story,Byways.Copper);
        bool runes=grid.Mainland && Byways.Open(story,Byways.Rune);
        bool westPath=grid.Mainland && Byways.Footpaths(story,Byways.Copper);
        bool eastPath=grid.Mainland && Byways.Footpaths(story,Byways.Rune);
        bool extended=SealMap.Extended(story);
        var art=Art($"atlas/{grid.Region}/{shoal}/{copper}/{runes}/{westPath}/{eastPath}/{extended}",SurveyGrid.Width,SurveyGrid.Height,
            a=>a.AtlasPaper(grid,shoal,copper,runes,westPath,eastPath,extended));
        var ground=new Image{Source=art,Width=paper.Width,Height=paper.Height,Stretch=Stretch.Fill};
        RenderOptions.SetBitmapScalingMode(ground,BitmapScalingMode.NearestNeighbor);
        Place(ground,0,0);
        var trace=new Polyline{Stroke=Ink("#47283D"),StrokeThickness=6,IsHitTestVisible=false,
            StrokeLineJoin=PenLineJoin.Round};
        var dots=new Polyline{Stroke=Ink("#FFF1A2"),StrokeThickness=3,StrokeDashArray=new DoubleCollection{2,1.3},
            StrokeLineJoin=PenLineJoin.Round,IsHitTestVisible=false};
        Place(trace,0,0);Place(dots,0,0);
        string goal=GoalPlace();
        var flag=SavedMark();
        var labels=new List<Rect>();
        // Cache only for the lifetime of this paused sheet. Hover and focus
        // can switch the preview without enqueuing a movement or changing a goal.
        RoadChart? view=road==null?null:RoadChart.Around(story);
        var previews=new Dictionary<(Point,bool),AtlasPath?>();
        AtlasPath? Plan(Point end,bool interact)
        {
            if(previews.TryGetValue((end,interact),out var cached))return cached;
            var path=atlasRoutes.Preview(story,Traveller,end,interact);
            return previews[(end,interact)]=path==null?null:SurveyPath(end,path,view,grid);
        }
        Landmark? Site(string id)
        {
            if(home || !places.Exists(p=>p.Id==id && IsLocal(p)))return null;
            string next=NextOnFoot(id);
            return places.Find(p=>p.Id==next);
        }
        AtlasPath? PathTo(Landmark p)=>Plan(PositionOf(p),true);
        Action<AtlasPath?,string,bool>? showRoute=null;
        void Draw(AtlasPath? path,string name,bool preview=false)
        {
            trace.Points=dots.Points=path?.Valley??new PointCollection();
            showRoute?.Invoke(path,name,preview);
        }
        void TraceSite(Landmark? p,bool preview=false)
        {
            if(p==null)Draw(null,"");
            else
            {
                string name=p.Id=="eastgate"?"Врата Ирдена":MarkerName(p);
                if(road==Highway.Copper && p.Id is "post.irden" or "eastgate")name+=" через Тарву";
                if(road==Highway.Rune && p.Id=="post.velis")name+=" через Тарву";
                Draw(PathTo(p),name,preview);
            }
        }
        void DefaultPath()
        {
            // A saved flag may be on the other side of the continent.
            // It must never turn a chosen eastbound trip into a westbound one.
            if(road!=null)
            {
                if(runningPin!=null)Draw(Plan(new Point(runningPin.X,runningPin.Y),false),runningPin.Title);
                else TraceSite(runningStop??(paused==null?null:Site(paused.Id)));
            }
            else if(flag.HasValue)Draw(Plan(flag.Value,false),"Моя метка");
            else TraceSite(Site(goal));
        }
        void Preview(Button b,string id)
        {
            void Show()=>TraceSite(Site(id),true);
            b.MouseEnter+=(_,_)=>Show();
            b.MouseLeave+=(_,_)=>DefaultPath();
            b.GotKeyboardFocus+=(_,_)=>Show();
            b.LostKeyboardFocus+=(_,_)=>DefaultPath();
        }
        if(story.Overland)showRoute=RoadDirections(road,paused,Preview,PathTo,()=>ShowAtlas(runningStop,runningPin));
        DefaultPath();
        void Pin(string id,string label,double cx,double cy,int width=124)
        {
            var p=places.Single(place=>place.Id==id);
            if(p.Region!=grid.Region || !home && !IsLocal(p))return;
            var site=RoadDungeon.Find(id);
            if(site!=null)
            {
                if(!story.Surveyed(site))return;
                label+=story.Completed(site)?"  ✓":$"  {story.DepthOf(site)}/{story.RoomCount(site)}";
            }
            var pt=home?new Point(p.X,p.Y):PositionOf(p);
            double x=grid.X(pt.X)*2,y=grid.Y(pt.Y)*2;
            bool locked=story.InChambers && SealMap.Locked(story,p.X,p.Y);
            bool special=id is "harbour" or "pier";
            bool clear=site!=null && story.Completed(site);
            string color=locked?"#BEC5D2":id==goal?"#FFF0A3":special || clear?"#78FFE0":site!=null?"#FFB480":"#FFDD97";
            void Stroke(string ink,int thickness)=>Place(new Line{X1=cx,Y1=cy,X2=x,Y2=y,
                Stroke=Ink(ink),StrokeThickness=thickness,IsHitTestVisible=false},0,0);
            Stroke("#61392D",4);
            Stroke(color,2);
            var target=new Ellipse{Width=12,Height=12,Fill=Ink(color),Stroke=Ink("#412D2A"),StrokeThickness=2};
            Place(target,x-6,y-6);
            string next=NextOnFoot(id);
            var contents=new StackPanel{Orientation=Orientation.Horizontal};
            contents.Children.Add(new Image{Source=PlaceBadge(id),Width=18,Height=18,Margin=new Thickness(0,0,6,0)});
            contents.Children.Add(new TextBlock{Text=label,VerticalAlignment=VerticalAlignment.Center,FontWeight=FontWeights.SemiBold});
            var pin=new Button{Content=contents,Tag=id,Width=width,Height=33,FontSize=14,
                Padding=new Thickness(3,1,3,1),BorderThickness=new Thickness(1),BorderBrush=Ink(color),
                Background=Ink(id==goal?"#654521":special || clear?"#295344":site!=null?"#532F30":"#50302B"),
                Foreground=Ink(color),ToolTip=$"{p.Title}   ·   {pt.X:0}, {pt.Y:0}\n"+(locked ? SealMap.Obstacle(story) : id==next?"Идти пешком":"Сначала к месту «"+places.Single(place=>place.Id==next).Title+"»")};
            System.Windows.Automation.AutomationProperties.SetName(pin,label);
            pin.Click+=(_,_)=>Approach(next);
            Preview(pin,id);
            target.MouseLeftButtonDown+=(_,e)=>{e.Handled=true;Approach(next);};
            labels.Add(new Rect(cx-width/2d,cy-16,width,33));
            Panel.SetZIndex(pin,2);
            Place(pin,cx-width/2d,cy-16);
        }

        if(grid.Mainland)
        {
            Pin("home","Велис",78,25,110);
            Pin("forge","Торн · Выкуп",115,229,144);
            Pin("guild","Гильдия",126,75,116);
            Pin("lake","Мосток",198,21,106);
            Pin("mill","Мельница",337,77,128);
            Pin("door",story.Has("door")?"Застава":"Засов",251,241,112);
            Pin("cave","Пещера звона",352,30,146);
            Pin("crypt","Склеп дозора",293,171,174);
            var west=Byways.Lock(story,Byways.Copper);
            var east=Byways.Lock(story,Byways.Rune);
            Pin(west.Id,west.Id=="lockhouse"?"Плотина":"Мельница",333,216,156);
            Pin(east.Id,east.Id=="kilnlock"?"Горн":"Привод",693,99,141);
            Pin("salthouse","Погреб",370,280,145);
            Pin("pitchhouse","Смоляная",795,183,156);
            Pin("exchange","Тарва · Рынок",486,65,154);
            Pin("harbour","Корабль в Лиор",548,279,175);
            Pin("kilnRoad","Угольные своды",602,195,192);
            Pin("mine","Штольня",611,27,132);
            Pin(RoadDungeon.Spire,"Башня огней",751,279,182);
            Pin("masters",story.Rank>=2?"Ирден":"Ирден  ·  D",779,54,134);
            if(story.Has("bell.restored"))Pin("stair","Звонница",798,234,138);
        }
        else if(grid.Island)
        {
            Pin("pier","В Тарву",97,278,124);
            Pin("bunk","Ночлег",82,101,120);
            Pin("chart","Ильта",297,225,120);
            Pin("shells","Лавка Кела",220,38,148);
            Pin("tideMark","Мерный столб",430,34,170);
            Pin("tideVault","Храм отлива",673,35,180);
            Pin("fireglass","Маяк",835,103,116);
            Pin("salter","Солеварня",684,267,152);
            if(story.Has("salt.taken"))Pin("drift","Сундук отлива",464,276,160);
        }
        else if(story.InChambers)
        {
            foreach(var sign in SealMap.Sights.Where(p=>p.Region==grid.Region))
            {
                var (x,y)=sign.Id switch
                {
                    "skyBack" or "valves" or "belowBack"=>(grid.X(sign.X)*2,275d),
                    "harp"=>(606d,275d),
                    "winch"=>(373d,31d),
                    "prism"=>(795d,28d),
                    "glass"=>(544d,28d),
                    "choir"=>(289d,28d),
                    "kiln"=>(639d,31d),
                    "fireBack"=>(787d,271d),
                    "ember"=>(138d,31d),
                    "watchman"=>(163d,86d),
                    "circle"=>(720d,196d),
                    _=>(grid.X(sign.X)*2,29d)
                };
                bool side=sign.Id is "harp" or "winch";
                Pin(sign.Id,sign.Title+(side && extended?"  ✓":""),x,y,218);
            }
        }

        if(flag is Point mark)
        {
            var dot=grid.Project(mark);
            double x=dot.X,y=dot.Y;
            var icon=FlagShape();
            Place(icon,x,y-23);
        }
        if(road!=null)
        {
            // The tracts are compressed to river crossings here. Showing a
            // second face on a bridge would claim the traveller was there.
            Place(new Border{Background=Ink("#D52B3D3A"),CornerRadius=new CornerRadius(4),
                Child=AtlasText("Вся долина",14,"#FFF2BE"),Padding=new Thickness(9,4,9,4),
                IsHitTestVisible=false},9,272);
        }
        else
            PlaceSurveyHero(paper,labels,grid.Project(home?new Point(VelisQuarter.Home,VelisQuarter.Door):Traveller));
        Options.Children.Add(new Viewbox{Child=paper,StretchDirection=StretchDirection.DownOnly,
            Margin=new Thickness(0,6,6,4)});
        var status=new TextBlock{FontSize=15,Foreground=Ink("#FFDEA0"),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(4,4,8,7)};
        status.Text=$"Открыто подземелий   {known} / {story.Routes.Count()}      ·      "+
            (home?"Выбери метку, чтобы подойти к двери дома.":road!=null?
                "Нажми город, чтобы идти к станции. Щёлкни по земле для метки.":
                $"Ты здесь   {story.X:0}, {story.Y:0}      ·      Нажми название, чтобы идти. Щёлкни по земле для метки.");
        Options.Children.Add(status);
        if(!home)
        {
            ground.Cursor=System.Windows.Input.Cursors.Cross;
            ground.MouseLeftButtonDown+=(_,e)=>{
                e.Handled=true;
                if(PinGround(e.GetPosition(paper)) is {} message)status.Text=message;
            };
        }
        if(flag is Point spot)
        {
            var controls=new DockPanel{Margin=new Thickness(0,0,7,3)};
            var erase=new Button {Style=(Style)FindResource("SheetChoice"),Content="Убрать метку",Padding=new Thickness(15,6,15,6),Margin=new Thickness(7,0,0,0)};
            erase.Click+=(_,_)=>ClearMark();
            DockPanel.SetDock(erase,Dock.Right);
            controls.Children.Add(erase);
            var walk=new Button {Content=$"К моей метке   ·   {spot.X:0}, {spot.Y:0}",Tag="map.walk",
                Padding=new Thickness(12,6,12,6),Foreground=Ink("#FFCA98"),Background=Ink("#432B34")};
            walk.Click+=(_,_)=>WalkToPin((int)spot.X,(int)spot.Y,"Моя метка");
            if(road!=null)
            {
                void Hint()=>Draw(Plan(spot,false),"Моя метка",true);
                walk.MouseEnter+=(_,_)=>Hint();
                walk.MouseLeave+=(_,_)=>DefaultPath();
                walk.GotKeyboardFocus+=(_,_)=>Hint();
                walk.LostKeyboardFocus+=(_,_)=>DefaultPath();
            }
            controls.Children.Add(walk);
            Options.Children.Add(controls);
        }
        if(grid.Mainland)
        {
            var voyage=story.SeaGoal();
            string dest=NextOnFoot(voyage?.Place??"harbour");
            string travel=dest switch
            {
                "street"=>"Выйди из дома и иди на восток в Тарву",
                "door"=>"Подними засов в Велисе, затем иди к южному причалу Тарвы",
                _ when voyage!=null=>voyage.Value.Task,
                _ when story.Has("harbour.paid")=>"Шхуна Таль   ·   Тарва, южный причал   ·   1 с. за оба пути",
                _=>"Тарва, южный причал   ·   Поговори с Таль и зажги «Два огня»"
            };
            var ferry=Choice("В Лиор за море   ·   "+travel,()=>Approach(dest));
            Illustrated(ferry,HudArt.Ship);
            Preview(ferry,dest);
            if(!home)WatchLink();
        }
        else if(grid.Island && story.SeaGoal() is {} island)
            Illustrated(Choice(island.Task,()=>Approach(island.Place)),PlaceBadge(island.Place));
        if(!story.InChambers)
        {
            var hidden=story.Routes.Where(s=>!story.Surveyed(s) && s.Door.Region==grid.Region).ToList();
            if(hidden.Count>0)Say(grid.Mainland?"Арки появляются на карте вблизи. Разведай развилки и оба южных моста.":"Ищи арку к востоку от мерного столба.");
        }
        if(LocalPlaces().FirstOrDefault(p=>p.Id==goal) is {} target && !story.Overseas)
        {
            var quest=Choice("К цели   ·   "+target.Title,()=>Approach(NextOnFoot(target.Id)));
            Illustrated(quest,HudArt.Order);
            Preview(quest,target.Id);
        }
        Back();
    }
}
