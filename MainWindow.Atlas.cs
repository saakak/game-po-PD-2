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
        if(p.Region=="Долина" && story.Region=="Долина")
        {
            if(p.X>56 && !story.Has("door") && story.X<57)return "door";
            if(p.X>=150 && story.Rank<2)return "eastgate";
        }
        return id;
    }

    private Point? SavedMark()
    {
        if(story.Region=="Дом" || !story.Values.TryGetValue("map.x."+story.Region,out int x) ||
            !story.Values.TryGetValue("map.y."+story.Region,out int y))return null;
        var grid=new SurveyGrid(story.Region);
        return x>=0 && x<grid.Columns && y>=0 && y<grid.Rows ? new Point(x,y):null;
    }

    private void ClearMark()
    {
        story.Values.Remove("map.x."+story.Region);
        story.Values.Remove("map.y."+story.Region);
        OpenAtlas();
        SaveJourney();
    }

    // One personal flag per region. Never store an unreachable point or a
    // temporary navigation path. Shifting bridges get checked again on use.
    private string? PinGround(Point cursorOnMap)
    {
        if(!atlasOpen || story.Region=="Дом")return "Сначала выйди на улицу.";
        var cell=new SurveyGrid(story.Region).CellAt(cursorOnMap);
        if(new WorldNavigation().TravelPath(story,Traveller,cell)==null)
            return story.Region=="Долина" && cell.X>=150 && story.Rank<2 ? "За восточными вратами нужен ранг D." :
                story.Region=="Долина" && cell.X>56 && !story.Has("door")?"Сначала подними засов у восточной заставы Велиса.":
                "Сюда нет пути. Выбери свободный участок улицы, тропы или моста.";
        story.Values["map.x."+story.Region]=(int)cell.X;
        story.Values["map.y."+story.Region]=(int)cell.Y;
        OpenAtlas();
        SaveJourney();
        return null;
    }

    private void OpenAtlas()
    {
        if(!activeJourney || fight!=null)return;
        if(story.InPassage){PassageMap();return;}
        SurveyRoad();
        gameAudio.PlayCue("page");
        bool home=story.Region=="Дом";
        var grid=new SurveyGrid(home?"Долина":story.Region);
        var known=story.Routes.Count(story.Surveyed);
        Sheet($"Карта   ·   {story.Name}     /     {District}");
        atlasOpen=true;
        SheetFrame.MaxWidth=1000;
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
        var art=Art($"atlas/{grid.Region}/{shoal}/{copper}/{runes}",SurveyGrid.Width,SurveyGrid.Height,a=>a.AtlasPaper(grid,shoal,copper,runes));
        var ground=new Image{Source=art,Width=paper.Width,Height=paper.Height,Stretch=Stretch.Fill};
        RenderOptions.SetBitmapScalingMode(ground,BitmapScalingMode.NearestNeighbor);
        Place(ground,0,0);
        var planner=new WorldNavigation();
        var trace=new Polyline{Stroke=Ink("#47283D"),StrokeThickness=6,IsHitTestVisible=false,
            StrokeLineJoin=PenLineJoin.Round};
        var dots=new Polyline{Stroke=Ink("#FFF1A2"),StrokeThickness=3,StrokeDashArray=new DoubleCollection{2,1.3},
            StrokeLineJoin=PenLineJoin.Round,IsHitTestVisible=false};
        Place(trace,0,0);Place(dots,0,0);
        string goal=GoalPlace();
        var flag=SavedMark();
        var labels=new List<Rect>();
        void Trace(Point? to,bool interact)
        {
            var points=new PointCollection();
            if(!home && to.HasValue && planner.TravelPath(story,Traveller,to.Value,interact) is {} path)
            {
                points.Add(new Point(grid.X(story.X)*2,grid.Y(story.Y)*2));
                foreach(var tile in path)points.Add(new Point(grid.X(tile.X)*2,grid.Y(tile.Y)*2));
            }
            points.Freeze();
            trace.Points=dots.Points=points;
        }
        void TraceSite(string id)
        {
            if(!home && places.Any(p=>p.Id==id && IsLocal(p)))
            {
                string next=NextOnFoot(id);
                Trace(PositionOf(places.Single(p=>p.Id==next)),true);
            }
            else Trace(null,false);
        }
        void DefaultPath()
        {
            if(flag.HasValue)Trace(flag,false);
            else TraceSite(goal);
        }
        DefaultPath();
        void Preview(Button b,string id)
        {
            b.MouseEnter+=(_,_)=>TraceSite(id);
            b.MouseLeave+=(_,_)=>DefaultPath();
            b.GotKeyboardFocus+=(_,_)=>TraceSite(id);
            b.LostKeyboardFocus+=(_,_)=>DefaultPath();
        }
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
                Background=Ink(id==goal?"#654521":special || clear?"#154648":site!=null?"#532F30":"#172C3C"),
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
            Pin("forge","Кузница",115,229);
            Pin("guild","Гильдия",126,75,116);
            Pin("lake","Мосток",198,21,106);
            Pin("mill","Мельница",337,77,128);
            Pin("door",story.Has("door")?"Застава":"Засов",251,248,112);
            Pin("cave","Пещера звона",352,30,146);
            Pin("crypt","Склеп дозора",293,171,174);
            var west=Byways.Lock(story,Byways.Copper);
            var east=Byways.Lock(story,Byways.Rune);
            Pin(west.Id,west.Id=="lockhouse"?"Плотина":"Мельница",333,216,156);
            Pin(east.Id,east.Id=="kilnlock"?"Горн":"Привод",693,99,141);
            Pin("salthouse","Погреб",370,280,145);
            Pin("pitchhouse","Смоляная",795,183,156);
            Pin("exchange","Тарва",486,65,112);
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
                    "prism"=>(795d,28d),
                    "glass"=>(544d,28d),
                    "choir"=>(289d,28d),
                    "kiln"=>(551d,31d),
                    "fireBack"=>(787d,271d),
                    "ember"=>(138d,31d),
                    "watchman"=>(163d,86d),
                    "circle"=>(720d,196d),
                    _=>(grid.X(sign.X)*2,29d)
                };
                Pin(sign.Id,sign.Title,x,y,218);
            }
        }

        double heroX=grid.X(home?VelisQuarter.Home:story.X)*2;
        double heroY=grid.Y(home?VelisQuarter.Door:story.Y)*2;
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
        if(flag is Point mark)
        {
            double x=grid.X(mark.X)*2,y=grid.Y(mark.Y)*2;
            var icon=new Polygon{Points=new PointCollection{new(0,0),new(22,4),new(0,12),new(0,23)},
                Stroke=Ink("#582B31"),StrokeThickness=2,Fill=Ink("#FF7554"),IsHitTestVisible=false};
            Place(icon,x,y-23);
        }
        var portrait=EquippedPortrait();
        var face=new Image{Source=portrait,Width=52,Height=41,IsHitTestVisible=false};
        RenderOptions.SetBitmapScalingMode(face,BitmapScalingMode.NearestNeighbor);
        Place(new Ellipse{Width=38,Height=38,Fill=Ink("#252331"),Stroke=Ink("#FFF6AA"),StrokeThickness=3,IsHitTestVisible=false},px-19,py-19);
        Place(face,px-26,py-23);
        Options.Children.Add(new Viewbox{Child=paper,StretchDirection=StretchDirection.DownOnly,
            Margin=new Thickness(0,6,6,4)});
        var status=new TextBlock{FontSize=15,Foreground=Ink("#FFDEA0"),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(4,4,8,7)};
        status.Text=$"Открыто подземелий   {known} / {story.Routes.Count()}      ·      "+
            (home?"Выбери метку, чтобы подойти к двери дома.":$"Ты здесь   {story.X:0}, {story.Y:0}      ·      Нажми название, чтобы идти. Щёлкни по земле для метки.");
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
            var erase=new Button {Content="Убрать метку",Padding=new Thickness(15,6,15,6),Margin=new Thickness(7,0,0,0)};
            erase.Click+=(_,_)=>ClearMark();
            DockPanel.SetDock(erase,Dock.Right);
            controls.Children.Add(erase);
            var walk=new Button {Content=$"К моей метке   ·   {spot.X:0}, {spot.Y:0}",Tag="map.walk",
                Padding=new Thickness(12,6,12,6),Foreground=Ink("#FFCA98"),Background=Ink("#432B34")};
            walk.Click+=(_,_)=>{CloseSheet();Walk((int)spot.X,(int)spot.Y,null);};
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
            Illustrated(Choice("К цели   ·   "+target.Title,()=>Approach(NextOnFoot(target.Id))),HudArt.Order);
        Back();
    }
}
