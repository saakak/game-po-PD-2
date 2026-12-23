using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;
using static LabyrinthOfAncients.Engine.VelisQuarter;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private readonly Dictionary<string,BitmapSource> quarterSprites=new();
    private const int RoadEnd=192;
    private readonly MeadowCache meadow=new();
    private double latchRaisedAt=double.NegativeInfinity;
    private readonly List<(double Depth,int Order,Action Paint)> quarterLayers=new(100);
    private string? promptTitle;
    private static bool OnFirstRoad(double x,double y) => x<RoadEnd+.5 && y>=North-.5 && y<Byways.Bank(WorldNavigation.Cell(x))+.5;
    private bool InQuarter => story.Region=="Долина" && (OnFirstRoad(story.X,story.Y) || NorthBank.Dock(WorldNavigation.Cell(story.X),WorldNavigation.Cell(story.Y)));

    private static bool LowOutcrop(int x,int y)
    {
        if(y is >=13 and <=16 or >=35 and <=38 or >=53 and <=57)
            foreach(var d in Byways.Sites)
                if(Math.Abs(d.Door.X-x)<=3 && y>=d.Door.Y && y<=d.Door.Y+4)return true;
        if(Math.Abs(x-64)<=2 && y is >=20 and <=23 ||
            Math.Abs(x-EastWatch.Column)<=1 && y is >=EastWatch.SouthPier and <=EastWatch.SouthPier+3)return true;
        // A 46×55 tree rises 46 pixels from its tile. Even three rows
        // below a 41×34 site its crown can cover the sign or the steps.
        bool InFrontOf(Landmark p)=>y-p.Y is >=0 and <=3 && Math.Abs(x-p.X)<=2;
        foreach(var site in Excursion.Places)
            if(InFrontOf(site))return true;
        return InFrontOf(Artisan.College);
    }

    private BitmapSource Art(string id,int width,int height,Action<VelisArt> paint)
    {
        if(quarterSprites.TryGetValue(id,out var image)) return image;
        var art=new VelisArt(width,height);
        paint(art);
        return quarterSprites[id]=art.Image();
    }

    private Point PlaceAnchor(Landmark p)
    {
        var at=PositionOf(p);
        return Screen(at.X,at.Y);
    }

    private void QuarterHud(bool compact,Landmark? near=null)
    {
        if(compact) UseButton.Visibility=Visibility.Collapsed;
        PlacePrompt.Visibility=compact && near!=null ? Visibility.Visible:Visibility.Collapsed;
        if(!compact || near==null) return;
        string title=near.Id=="door" && story.Has("door")?"Восточная застава":RoadDungeon.Find(near.Id) is {} site?"Вход в подземелье · "+site.Name:near.Title;
        if(near.Art=="road.fight")
        {
            var fightSite=RoadThreat.ById[near.Id].Trip;
            title=story.Closed(fightSite)?"Путь свободен":$"{near.Title}   ·   Бой ур. {fightSite.Level}";
        }
        else if(near.OnRoad && !navigation.CanInteract(story,Traveller,PositionOf(near)))
            title="Подойти   ·   "+title;
        if(promptTitle!=title)
        {
            promptTitle=title;
            PlacePrompt.Content="F   ·   "+promptTitle;
        }
        PlacePrompt.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
        var at=ToFrame(PlaceAnchor(near));
        Canvas.SetLeft(PlacePrompt,Math.Clamp(Math.Round(at.X-PlacePrompt.DesiredSize.Width/2),0,Math.Max(0,WorldFrame.ActualWidth-PlacePrompt.DesiredSize.Width)));
        var player=ToFrame(Screen(story.X,story.Y));
        double anchor=Math.Abs(at.X-player.X)<PlacePrompt.DesiredSize.Width/2+35
            ? Math.Min(at.Y,player.Y) : at.Y;
        double clearance=near.Id switch
        {
            _ when near.Art=="road.fight"=>201,
            _ when near.Art=="river"=>194,
            _ when near.Art=="road"=>TrailStop.ById[near.Id].Kind==Wayside.Mill?303:193,
            _ when WatchLight.Find(near.Id)!=null=>221,
            RoadDungeon.Spire=>308,
            "copper.fire" or "rune.fire"=>210,
            "copper.crate" or "rune.crate"=>136,
            _ when RoadDungeon.Find(near.Id)!=null=>151,
            "hall.in" or "hall.out" or "hall.shop"=>164,
            "glass" or "valves" or "harp" or "winch" or "float" or "tideMark" or "westLight"=>148,
            "fireglass" or "bunk"=>162,
            "stair" or "heart" or "prism" or "choir" or "kiln" or "ember" or "belowBack" or "skyBack" or "fireBack"=>176,
            _=>102
        };
        Canvas.SetTop(PlacePrompt,Math.Max(HudHeader.Margin.Top+HudHeader.ActualHeight+6,Math.Round(anchor-clearance*WorldScale.ScaleY)));
    }

    // Prepare the actual landing view during the fare preview. A cancellation
    // touches no player state, clock or wallet. Rendering uses the same camera offset.
    private void WarmArrival(double x,double y)
    {
        double width=Viewport.ActualWidth>0 ? Viewport.ActualWidth : Math.Max(1280,ActualWidth);
        double height=Viewport.ActualHeight>0 ? Viewport.ActualHeight : Math.Max(780,ActualHeight);
        double left=Math.Round(width/2-x*TileSize);
        double top=Math.Round(QuarterViewY(x,y,height)-y*TileSize);
        const int block=MeadowCache.Block*Scale;
        meadow.Warm(Math.Max(-4,(int)Math.Floor(-left/block)),Math.Max(0,(int)Math.Floor(-top/block)),
            Math.Min(RoadEnd/8,(int)Math.Ceiling((width-left)/block)-1),Math.Min(Byways.South/8,(int)Math.Ceiling((height-top)/block)-1));
    }

    private void PrepareLandscape(Rect view,int left,int top,int right,int bottom,double localX)
    {
        // A wheel flick can go straight to the widest lens. Request only the
        // union of that footprint and the walking margin in the same LRU.
        int pixels=MinimumPixels;
        double width=WorldFrame.ActualWidth*Scale/pixels;
        double height=WorldFrame.ActualHeight*Scale/pixels;
        var wide=new Rect(Math.Round(localX*TileSize-width/2)/Scale,
            Math.Round(camera.Y*TileSize-QuarterViewY(localX,camera.Y,height))/Scale,
            width/Scale,height/Scale);
        const int span=MeadowCache.Block;
        left=Math.Min(left-1,(int)Math.Floor(wide.Left/span));
        top=Math.Min(top-1,(int)Math.Floor(wide.Top/span));
        right=Math.Max(right+1,(int)Math.Ceiling(wide.Right/span)-1);
        bottom=Math.Max(bottom+1,(int)Math.Ceiling(wide.Bottom/span)-1);
        meadow.Warm(Math.Max(-4,left),Math.Max(0,top),Math.Min(RoadEnd/8,right),Math.Min(Byways.South/8,bottom));

        // The procedural shoreline has its own layer. Build at most one
        // nearby strip (or pier sprite) per frame before it enters the view.
        if(wide.Top>115 || wide.Right<4*Tile || wide.Left>68*Tile || view.Contains(wide))return;
        for(int x=5;x<68;x+=7)
        {
            var strip=new Rect(x*Tile-8,55,112,60);
            if(!wide.IntersectsWith(strip) || view.IntersectsWith(strip))continue;
            if(quarterSprites.ContainsKey("shore-velis/"+x))continue;
            LakeStrip(x);
            return;
        }
        var pier=new Rect(NorthBank.PierX*Tile-87,5,129,111);
        if(!wide.IntersectsWith(pier) || view.IntersectsWith(pier))return;
        if(!quarterSprites.ContainsKey("lake-pier"))PierArt();
        else if(!quarterSprites.ContainsKey("lake-boat"))BoatArt();
    }
    private BitmapSource LakeStrip(int x)=>Art("shore-velis/"+x,112,60,a=>a.LakeShore(x*Tile-8));
    private BitmapSource PierArt()=>Art("lake-pier",52,88,a=>a.LakePier());
    private BitmapSource BoatArt()=>Art("lake-boat",56,39,a=>a.LakeBoat());

    private bool ObscuresTraveller(double x,double front,double depth,double radius)
    {
        bool Behind(Point unit)=>unit.Y<front && unit.Y>front-depth && Math.Abs(unit.X-x)<radius;
        if(Behind(Traveller) || story.Name=="Друид" && Behind(bearPosition))return true;
        foreach(var n in residents.Values)
            if(n.Visible && n.Nearby(story) && Behind(n.Position))return true;
        return false;
    }

    private void DrawQuarter(DrawingContext dc,bool moving,double localX,bool drawHero)
    {
        var topLeft=Screen(-32,North-.5);
        var bottomRight=Screen(RoadEnd+.5,Byways.South+.5);
        if(topLeft.Y>Viewport.ActualHeight || bottomRight.Y<0 || bottomRight.X<0) return;
        var origin=new Point(Viewport.ActualWidth*.5-localX*TileSize,ViewCentreY-camera.Y*TileSize);
        int ox=(int)Math.Round(origin.X),oy=(int)Math.Round(origin.Y);
        // Test in art pixels before constructing a sprite key or depth layer.
        // Leave the actual drawing clip in place for partially visible objects.
        var view=new Rect(-ox/(double)Scale,-oy/(double)Scale,
            Viewport.ActualWidth/Scale,Viewport.ActualHeight/Scale);
        bool Visible(double x,double y,double width,double height)=>
            x<=view.Right && x+width>=view.Left && y<=view.Bottom && y+height>=view.Top;
        dc.PushClip(new RectangleGeometry(new Rect(ox-32*TileSize,oy+(North-.5)*TileSize,
            (RoadEnd+32.5)*TileSize,(Byways.South-North+1)*TileSize)));
        var tone=LightPhase;
        var upcoming=story.Minutes%60>=56 ? story.Hour switch
        {
            5 or 17=>SkyTone.Sunset,
            18=>SkyTone.Night,
            _=>SkyTone.Day
        } : SkyTone.Day;
        void Put(BitmapSource image,int x,int y)=>Paint(image,x,y,NightDetail.None);
        void Paint(BitmapSource image,int x,int y,NightDetail detail)
        {
            var bounds=new Rect(ox+x*Scale,oy+y*Scale,image.PixelWidth*Scale,image.PixelHeight*Scale);
            if(!bounds.IntersectsWith(new Rect(Viewport.RenderSize)))return;
            dc.DrawImage(DuskPalette.For(image,tone,detail),bounds);
            if(upcoming!=SkyTone.Day && DuskPalette.Prepare(image,upcoming,detail))upcoming=SkyTone.Day;
        }
        void ShadeAt(int x,int y,int rx,int ry)
        {
            if(ox+(x+rx)*Scale<0 || ox+(x-rx)*Scale>Viewport.ActualWidth ||
               oy+(y+ry)*Scale<0 || oy+(y-ry)*Scale>Viewport.ActualHeight) return;
            dc.DrawEllipse(Ink("#452E342D"),null,new Point(ox+x*Scale,oy+y*Scale),rx*Scale,ry*Scale);
        }
        const int block=MeadowCache.Block;
        int colMin=Math.Max(-4,(int)Math.Floor(view.Left/block));
        int rowMin=Math.Max(0,(int)Math.Floor(view.Top/block));
        int colMax=Math.Min(RoadEnd/8,(int)Math.Ceiling(view.Right/block)-1);
        int rowMax=Math.Min(Byways.South/8,(int)Math.Ceiling(view.Bottom/block)-1);
        for(int x=colMin;x<=colMax;x++)
        for(int y=rowMin;y<=rowMax;y++)
            Put(meadow.Draw(x,y),x*block,y*block);
        PrepareLandscape(view,colMin,rowMin,colMax,rowMax,localX);

        if(Visible(WellX*Tile-75,25*Tile-59,151,119))Put(Art("plaza",151,119,a=>a.Ring()),WellX*Tile-75,25*Tile-59);
        int tick=(int)(Seconds*6);
        if(view.Left<9*Tile)
        for(int i=North;i<=South;i++)
        {
            int pulse=(tick/2+i)%4;
            int x=(int)(Bank(i)*Tile)-39+i*13%19;
            if(Visible(x,i*Tile,16,10))Put(Art("water"+pulse,16,10,a=>a.Ripple(pulse)),x,i*Tile);
        }
        if(LightPhase==SkyTone.Night && view.Left<5*Tile)
        {
            // Reflections touch water only, behind reeds and the bridge deck.
            int shimmer=tick/2%6;
            if(Visible(5,20*Tile,33,62))
                Paint(Art("moonlight/"+shimmer,33,62,a=>a.MoonPath(shimmer)),5,20*Tile,NightDetail.None);
        }
        if(view.Left<9*Tile)
        foreach(int y in new[]{16,19,23,28,31,34,37})
        {
            int bank=(int)(Bank(y)*Tile);
            Put(Art("reed"+(y&1),21,20,a=>a.Reeds(y%2==0)),bank-10,y*Tile-16);
            Put(Art("reed1",21,20,a=>a.Reeds(false)),bank-64,y*Tile+8);
            if(y%2==1) Put(Art("lily",20,14,a=>a.Lily()),bank-48,y*Tile+3);
        }
        Put(Art("bridge",84,50,a=>a.Bridge()),-7,BridgeY*Tile-23);
        dc.Pop(); // Let foliage overhang the seam like any other world object.
        var layers=quarterLayers;
        layers.Clear();
        void Layer(double depth,Action draw)=>layers.Add((depth,layers.Count,draw));
        void Person(string name,double x,double y,int pose)
        {
            if(Visible(x*Tile-17,y*Tile+FeetPixels-26,34,30))WorldActor(name,x,y,pose,Layer,ShadeAt,Paint);
        }
        void Facade(Building house,Action paint)
        {
            bool veil=ObscuresTraveller(house.X,house.Front+.5,house.Depth+2.1,house.Width*.5+1);
            if(veil) dc.PushOpacity(.42);
            paint();
            if(veil) dc.Pop();
        }
        // Draw the same crown for all stages of the companion. Only the
        // area occluding a character fades. Each brush lives for one frame
        // and can be shared by every foreground tree in the quarter.
        RadialGradientBrush? heroMask=null,bearMask=null;
        static RadialGradientBrush Silhouette(Point centre,double rx,double ry)
        {
            var mask=new RadialGradientBrush
            {
                MappingMode=BrushMappingMode.Absolute,Center=centre,GradientOrigin=centre,RadiusX=rx,RadiusY=ry,
                GradientStops={new GradientStop(Colors.Transparent,.63),
                    new GradientStop(Color.FromArgb(44,255,255,255),.81),new GradientStop(Colors.White,1)}
            };
            mask.Freeze();
            return mask;
        }
        void Plant(int tx,int ty)
        {
            if(!Visible(tx*Tile-22,ty*Tile-46,46,55))return;
            int key=Math.Abs(tx*31^ty*211^tx*ty*73);
            int tone=(key>>3)&1;
            int variety=key%11;
            Layer(ty,()=>{
                ShadeAt(tx*Tile,ty*Tile+4,18,5);
                int masks=0;
                void Protect(Point foot,double order,int width,int height,ref RadialGradientBrush? mask)
                {
                    if(order>ty)return;
                    double rx=width*Scale*.88,ry=height*Scale*.86;
                    var centre=Pixel(Screen(foot.X,foot.Y))+new Vector(0,(FeetPixels-height*.5)*Scale);
                    double dx=centre.X-ox-tx*TileSize,dy=centre.Y-oy-ty*TileSize;
                    if(dx < -22*Scale-rx || dx>24*Scale+rx || dy < -46*Scale-ry || dy>9*Scale+ry)return;
                    mask??=Silhouette(centre,rx,ry);
                    dc.PushOpacityMask(mask);masks++;
                }
                Protect(Traveller,story.Y,story.Mounted?40:26,story.Mounted?36:23,ref heroMask);
                if(story.Name=="Друид")
                {
                    var (width,height)=VelisArt.BearSize(story.BearStage);
                    Protect(bearPosition,BearDepth,width,height,ref bearMask);
                }
                if(tx>150 && variety>3) Paint(Art("lilac"+tone,46,55,a=>a.Lilac(tone)),tx*Tile-22,ty*Tile-46,NightDetail.Crown);
                else if(tx>=116 && variety>2 || variety==5) Paint(Art("pine"+tone,46,55,a=>a.Pine(tone)),tx*Tile-22,ty*Tile-46,NightDetail.Crown);
                else if(variety<4)Paint(Art("copse"+variety,46,55,a=>a.Copse(variety)),tx*Tile-22,ty*Tile-46,NightDetail.Crown);
                else
                {
                    int kind=variety==7 || ty<=13 && variety==8?0:variety==10?2:1;
                    Paint(Art("tree"+kind,46,55,a=>a.Tree(kind)),tx*Tile-22,ty*Tile-46,NightDetail.Crown);
                }
                while(masks-->0)dc.Pop();
            });
        }
        // Lake scenery is still in world space. Only the water and dock
        // extend beyond the northern edge of the mainland ground chunks.
        if(Visible(4*Tile,-Tile,64*Tile,18*Tile))
        {
            for(int x=5;x<68;x+=7)
            {
                int left=x*Tile-8;
                if(!Visible(left,55,112,60))continue;
                Put(LakeStrip(x),left,55);
            }
            foreach(int x in new[]{7,12,16,22,25,30,34,37,40,47,54,60,65})
            {
                int y=NorthBank.FirstGrass(x)*Tile-8;
                if(!Visible(x*Tile-25,y-45,49,60))continue;
                Put(Art("reed"+(x&1),21,20,a=>a.Reeds(x%2==0)),x*Tile-10,y-16);
                if(x%2==0)Put(Art("lily",20,14,a=>a.Lily()),x*Tile-22,y-33);
            }
            const int pier=NorthBank.PierX*Tile;
            if(Visible(pier-87,5,129,111))
            {
                Put(PierArt(),pier-26,NorthBank.PierEnd*Tile-11);
                int swell=(int)Math.Round(1.3*Math.Sin(Seconds*2));
                Put(BoatArt(),pier-79,21+swell);
                for(int i=0;i<3;i++)
                    Put(Art("water"+(tick/2+i)%4,16,10,a=>a.Ripple((tick/2+i)%4)),pier+30+i*3,17+19*i);
            }
            foreach(var (x,y) in NorthBank.Trees)Plant(x,y);
            foreach(var (x,y,n) in NorthBank.Rails)
                if(Visible(x*Tile-8,y*Tile-12,n*Tile,19))
                    Layer(y,()=>Put(Art("fence"+n,n*Tile,18,a=>a.Fence(n)),x*Tile-8,y*Tile-11));
            foreach(var (x,y) in NorthBank.Benches)
                if(Visible(x*Tile-8,y*Tile-12,32,18))
                    Layer(y,()=>Put(Art("orchard-seat",32,18,a=>a.OrchardSeat()),x*Tile-8,y*Tile-12));
            foreach(var (x,y) in NorthBank.Wheat)
                if(Visible(x*Tile-8,y*Tile-14,16,21))
                    Layer(y,()=>Put(Art($"oats/{(tick+x)%6}/{y%2}",16,21,a=>a.Oats((tick+x)%6,y%2)),x*Tile-8,y*Tile-14));
            var mill=NorthBank.Mill;
            int millX=mill.X*Tile, millY=mill.Front*Tile;
            if(Visible(millX-43,millY-94,86,105))
                Layer(mill.Front+.5,()=>Facade(mill,()=>{
                    ShadeAt(millX,millY+4,42,6);
                    Put(Art("lake-mill",86,89,a=>a.OrchardMill()),millX-42,millY-78);
                    int phase=(int)(Seconds*14)%24;
                    Put(Art("mill-wheel/"+phase,80,80,a=>a.MillWheel(phase)),millX-40,millY-86);
                }));
        }
        if(view.Top<15*Tile || view.Bottom>34*Tile)
            OuterLanes(tick,Visible,Layer,Facade,Put,ShadeAt,Plant);
        foreach(var (x,y) in Trees) Plant(x,y);
        if(localX+Viewport.ActualWidth/(2*TileSize)>East-1)
        {
            foreach(var building in Province.Buildings.Where(b=>b.X<=RoadEnd))
            {
                if(!Visible(building.X*Tile-42,building.Front*Tile-115,84,130))continue;
                int variant=(building.X/8+building.Front/7)%3;
                Layer(building.Front+.5,()=>{
                    ShadeAt(building.X*Tile,building.Front*Tile+5,41,6);
                    int u=building.X*Tile-40,v=building.Front*Tile+10;
                    Facade(building,()=>{
                        if(building.X>=152 && building.Front==20)
                        {
                            if(building.X==172)
                                Paint(Art("observatory"+tick%4,81,89,a=>a.Observatory(tick%4)),u,v-89,NightDetail.Observatory);
                            else if(building.X==156)
                                Paint(Art("academy"+tick%4,81,73,a=>a.Dome(tick%4)),u,v-73,NightDetail.Academy);
                            else
                            {
                                int kind=building.X==164?1:2;
                                Paint(Art("spire"+kind+tick%4,81,118,a=>a.Spire(kind,tick%4)),u,v-118,NightDetail.Spire);
                            }
                        }
                        else if(building.X==100 && building.Front==20)
                            Paint(Art("exchange",81,97,a=>a.Exchange()),u,v-97,NightDetail.Exchange);
                        else if(building.X>=Market.West && building.Front==20)
                        {
                            bool inn=building.X==108;
                            Paint(Art("shop"+inn,81,89,a=>a.ShopFront(inn)),u,v-89,NightDetail.Shop);
                            if(inn) Put(Art("smoke"+tick%15,34,40,a=>a.Smoke(tick%15)),u,v-115);
                            else if(story.Service!=null)
                                Put(Art("chest",22,18,a=>a.Chest()),u+46,v-17);
                        }
                        else Paint(Art("facade"+variant,81,89,a=>a.TownHouse(variant)),u,v-89,NightDetail.Gable);
                    });
                });
            }
            if(localX+Viewport.ActualWidth/(2*TileSize)>150)
            {
                Put(Art("lens"+tick%4,101,68,a=>a.Lens(tick%4)),168*Tile-50,25*Tile-32);
                foreach(int x in new[]{152,160,176,184})
                {
                    Layer(23,()=>Put(Art("flowers"+x%3,29,17,a=>a.Flowers(x%3)),x*Tile-14,23*Tile-8));
                    Layer(28,()=>Put(Art("flowers"+x%3,29,17,a=>a.Flowers(x%3)),x*Tile-14,28*Tile-8));
                }
            }
            if(localX+Viewport.ActualWidth/(2*TileSize)>Market.West-1 && localX-Viewport.ActualWidth/(2*TileSize)<Market.East+1)
            {
                Put(Art("compass",97,69,a=>a.Compass()),100*Tile-48,25*Tile-34);
                bool open=story.HoursOpen==1;
                foreach(int centre in new[]{Market.Grocer,Market.Courier})
                {
                    Layer(Market.StallY+.2,()=>{
                        int x=centre*Tile,y=Market.StallY*Tile;
                        bool behind=ObscuresTraveller(centre,Market.StallY,2.6,2.1);
                        ShadeAt(x,y+5,26,4);
                        if(behind) dc.PushOpacity(.42);
                        Put(Art("stall"+centre+open,50,40,a=>a.Stall(centre==Market.Grocer,open)),x-25,y-32);
                        if(behind) dc.Pop();
                    });
                }
                foreach(int x in new[]{93,101})
                    Layer(20.6,()=>Put(Art("garland"+tick%3,97,21,a=>a.Bunting(tick%3)),x*Tile,18*Tile));
                foreach(var (x,y) in new[]{(90,21),(98,21),(102,21),(110,21),(94,29),(98,29),(102,29),(106,29)})
                    Layer(y,()=>Put(Art("flowers"+x%3,29,17,a=>a.Flowers(x%3)),x*Tile-14,y*Tile-6));
            }
            int limitX=(int)(Viewport.ActualWidth/TileSize/2)+3;
            int limitY=(int)(Viewport.ActualHeight/TileSize/2)+4;
            for(int x=Math.Max(55,(int)localX-limitX);x<=Math.Min(RoadEnd,(int)localX+limitX);x++)
            for(int y=Math.Max(North,(int)camera.Y-limitY);y<=Math.Min(Byways.Bank(x),(int)camera.Y+limitY);y++)
            {
                char tile=land.Tile("Долина",x,y);
                // The curved lake edge is already drawn under the reeds.
                if(x<68 && tile=='~' && y<NorthBank.FirstGrass(x))continue;
                if(x==150)
                {
                    if(tile=='#') Put(Art("rampart",16,16,a=>a.Rampart()),x*Tile-8,y*Tile-8);
                    else if(story.Rank<2) Put(Art("seal"+tick%4,16,16,a=>a.Seal(tick%4)),x*Tile-8,y*Tile-8);
                }
                if(EastWatch.Fence(x,y))
                {
                    int variant=y%9;
                    Put(Art("watch-rail"+variant,16,16,a=>a.WatchFence(variant)),x*Tile-8,y*Tile-8);
                }
                // Both sprites use the same solid cell from Province.Tile.
                if(tile=='t' && LowOutcrop(x,y))
                    Put(StoneSprite(x,y),x*Tile-12,y*Tile-12);
                else if(tile=='t') Plant(x,y);
                else if(Tideway.IsDock(x,y))
                {
                    int rail=x==99?1:x==101?2:0;
                    Put(Art($"jetty/{rail}/True/{y%2}",16,16,a=>a.Jetty(rail,true,y%2)),x*Tile-8,y*Tile-8);
                }
                else if(tile is '~' or 'b' && (Byways.IsRiver(x) || Byways.Channel(x)!=0) && !ValleyCoast.Sea(x,y))
                {
                    int shore=Byways.Channel(x) is >0 and var channel ? x-channel : x is 68 or 131 ? 0 : x is 72 or 136 ? 1 : 2;
                    bool mouth=y>Province.SouthEdge && y>=Byways.Bank(x)-3;
                    var current=mouth?Art($"estuary/{x}/{y}",16,16,a=>a.RiverMouth(shore,x,y)):
                        Art("bank"+shore,16,16,a=>a.River(shore));
                    Put(current,x*Tile-8,y*Tile-8);
                    if(tile=='~' && (x+y)%3==0)
                        Put(Art("water"+(tick%4),16,10,a=>a.Ripple(tick%4)),x*Tile-8,y*Tile-5);
                }
            }
            if(Visible(EastWatch.Column*Tile-12,EastWatch.Road*Tile-70,24,140))
            {
                const int centre=EastWatch.Column*Tile, row=EastWatch.Road*Tile;
                double travel=story.Has("door")?Math.Clamp((Seconds-latchRaisedAt)/.39,0,1):0;
                int slide=(int)Math.Round(travel*travel*(3-2*travel)*42);
                Put(Art("north-leaf",16,24,a=>a.WatchLeaf(true)),centre-8,row-24-slide);
                Put(Art("south-leaf",16,24,a=>a.WatchLeaf(false)),centre-8,row+slide);
                foreach(int pier in new[]{EastWatch.NorthPier,EastWatch.SouthPier})
                    Layer(pier,()=>{
                        ShadeAt(centre,pier*Tile+5,11,4);
                        bool veil=story.Y<pier && story.Y>pier-1.6 && Math.Abs(story.X-EastWatch.Column)<1;
                        if(veil)dc.PushOpacity(.48);
                        Put(Art("watch-lamp"+tick%2,22,29,a=>a.WatchLantern(tick%2)),centre-11,pier*Tile-22);
                        if(veil)dc.Pop();
                    });
            }
            if(Math.Abs(localX-100)<limitX+13 && camera.Y+limitY>=36)
                DrawHarbour(tick,dc,Put,Layer,ShadeAt);
            if(story.Has("rope.bridge"))
                Put(Art("ropewalk",80,22,a=>a.RopeWay()),68*Tile-8,20*Tile-10);
            if(story.Name=="Крюкарь" && story.Has("awake"))
                foreach(int side in new[]{67,73})
                    Layer(20,()=>Put(Art("rope-post",14,20,a=>a.RopePost()),side*Tile-7,20*Tile-15));
            foreach(var bush in Trail.Shrubs)
            {
                if(!Visible(bush.X*Tile-14,bush.Y*Tile-12,29,18))continue;
                bool empty=story.Picked(bush);
                int growth=story.Name=="Друид"?story.Quality(bush):1;
                Layer(bush.Y-.1,()=>Put(Art($"bramble/{growth}/{empty}",29,18,a=>a.Bramble(growth,empty)),bush.X*Tile-14,bush.Y*Tile-12));
            }
            foreach(int c in new[]{Byways.Copper,Byways.Rune})
            {
                if(!Visible(c*Tile-12,13*Tile,40,(Byways.CoastCross-11)*Tile))continue;
                foreach(int row in new[]{14,25,36,Byways.CoastCross})
                {
                    bool main=row==25,down=Byways.Lowered(story,c,row);
                    int height=main?56:24;
                    Put(Art($"span/{main}/{down}",40,height,a=>a.SwingSpan(main,down)),c*Tile-12,row*Tile-height/2);
                }
            }
            foreach(var coast in Byways.Coasts)
            {
                bool west=coast.Channel==Byways.Copper;
                void CoastObject(Landmark p,bool lamp)
                {
                    int x=p.X*Tile,y=(p.Y-1)*Tile,dy=lamp?48:22;
                    if(!Visible(x-16,y-dy,32,dy+8))return;
                    Layer(p.Y-1,()=>{
                        ShadeAt(x,y+5,13,4);
                        bool veil=ObscuresTraveller(p.X,p.Y-1,dy/(double)Tile,1.15);
                        if(veil)dc.PushOpacity(.42);
                        if(lamp)
                        {
                            bool lit=coast.Lit(story);
                            int frame=lit?tick%4:0;
                            Put(Art($"light/{west}/{lit}/{frame}",31,48,a=>a.CoastLamp(west,lit,frame)),x-15,y-42);
                        }
                        else
                        {
                            bool taken=coast.Looted(story);
                            Put(Art($"cargo/{west}/{taken}",31,22,a=>a.StrandedCargo(west,taken)),x-15,y-16);
                        }
                        if(veil)dc.Pop();
                    });
                }
                CoastObject(coast.Beacon,true);
                CoastObject(coast.Cargo,false);
            }
            foreach(int row in new[]{14,25,36,Byways.Cross})
            {
                int extra=row==25?16:0;
                Put(Art("bridge"+extra,84,50+extra,a=>a.Bridge(extra)),68*Tile-9,row*Tile-23-extra/2);
                bool main=row==25;
                Put(Art("archway"+main,98,main?66:28,a=>a.RuneBridge(main)),131*Tile-9,row*Tile-(main?34:12));
            }
            foreach(int x in new[]{130,137,150})
            foreach(int y in new[]{23,27})
            {
                if(!Visible(x*Tile-12,y*Tile-31,24,40))continue;
                bool closed=x==150 && story.Rank<2;
                Layer(y,()=>{
                    bool behind=story.Y<y && story.Y>y-2.7 && Math.Abs(story.X-x)<1.2;
                    if(behind) dc.PushOpacity(.42);
                    Put(Art("beacon"+closed+tick%4,24,40,a=>a.Beacon(tick%4,closed)),x*Tile-12,y*Tile-31);
                    if(behind) dc.Pop();
                });
            }
            foreach(int y in new[]{11,17,20,29,33,39})
            {
                Put(Art("lily",20,14,a=>a.Lily()),(y%2==0?132:135)*Tile-10,y*Tile);
                Put(Art("reed1",21,20,a=>a.Reeds(false)),(y%2==0?131:137)*Tile-18,y*Tile-3);
            }
            foreach(var p in places)
            {
                if(p.Id is "copper.fire" or "rune.fire" or "copper.crate" or "rune.crate")continue;
                if(p.X<=East && p.Id!="warnWest" || p.X>RoadEnd || p.Region!=story.Region || WatchLight.Find(p.Id)!=null)continue;
                int px=p.X*Tile,py=p.Y*Tile;
                if(!Visible(px-42,py-100,84,124)||!IsLocal(p))continue;
                if(RoadDungeon.Find(p.Id) is {} site)
                {
                    Layer(p.Y-.5,()=>PaintEntrance(dc,site,tick%4,Put));
                    continue;
                }
                if(p.Id=="mailSouth" && TessaAtPost)Person("tessa",p.X+1,p.Y+.15,0);
                if(Excursion.ForSite(p.Id) is var encounter && encounter!=EncounterId.None)
                {
                    bool done=story.Closed(Excursion.ById(encounter));
                    int frame=tick/2%4;
                    if(encounter is EncounterId.Hound or EncounterId.Lookout && !done)
                        Put(Art("warning-field",43,17,a=>a.WildWarning()),px-21,py-5);
                    Layer(p.Y-.05,()=>{
                        bool veil=story.Y<p.Y && story.Y>p.Y-2 && Math.Abs(story.X-p.X)<1.45;
                        if(veil)dc.PushOpacity(.46);
                        ShadeAt(px,py+5,16,3);
                        Put(Art($"field/{encounter}/{done}/{frame}",41,34,a=>a.ExcursionSite(encounter,frame,done)),px-20,py-27);
                        if(veil)dc.Pop();
                    });
                    continue;
                }
                if(p.Id=="seaway")
                {
                    // A brass inlay on the street, flush with the ground.
                    Put(Art("seaway",37,29,a=>a.QuayPointer()),px-18,py-13);
                    continue;
                }
                if(p.Id=="mine")
                {
                    Layer(Chronicle.Adit.Front+.5,()=>Facade(Chronicle.Adit,()=>{
                        ShadeAt(px,py-6,40,6);
                        bool opened=story.Has("mine.taken");
                        Put(Art($"adit/{opened}/{tick%4}",81,66,a=>a.ShaftMouth(tick%4,opened)),px-40,py-63);
                    }));
                    continue;
                }
                if(residents.ContainsKey(p.Id))continue;
                Layer(p.Y,()=>{
                    if(Byways.Posts.Contains(p))
                    {
                        bool open=Byways.Open(story,Byways.ForPost(p.Id));
                        Put(Art("fork/"+open,25,29,a=>a.ForkSign(open)),px-12,py-24);
                    }
                    else if(p.Id.StartsWith("post.",StringComparison.Ordinal))
                    {
                        bool veil=story.Y<p.Y && story.Y>p.Y-2.6 && Math.Abs(story.X-p.X)<1.9;
                        if(veil) dc.PushOpacity(.42);
                        Put(Art("station/"+tick%4,50,38,a=>a.Station(tick%4)),px-25,py-33);
                        if(veil) dc.Pop();
                    }
                    else if(p.Id=="stair")
                    {
                        bool active=story.Has("stair.open");
                        bool veil=story.Y<=p.Y && story.Y>p.Y-3 && Math.Abs(story.X-p.X)<1.9;
                        if(veil) dc.PushOpacity(.42);
                        Put(Art($"belltower/{active}/{tick%4}",51,50,a=>a.BellTower(active,tick%4)),px-25,py-44);
                        if(veil) dc.Pop();
                    }
                    else if(p.Id is "tracks" or "warnWest" or "warnEast" or "markWest" or "markEast")
                    {
                        int frame=p.Id=="warnEast"?tick%4:0;
                        bool veil=story.Y<=p.Y && story.Y>p.Y-2 && Math.Abs(story.X-p.X)<.95;
                        if(veil) dc.PushOpacity(.52);
                        Put(Art($"notices/{p.Id}/{frame}",26,31,a=>a.NoticeSign(p.Id,frame)),px-13,py-25);
                        if(veil) dc.Pop();
                    }
                    else if(p.Id is "board" or "tarvaBoard" or "irdenBoard") Put(Art("board",38,36,a=>a.Board()),px-18,py-29);
                    else if(p.Id=="cave")
                    {
                        bool behind=story.Y<p.Y && story.Y>p.Y-3.1 && Math.Abs(story.X-p.X)<2.1;
                        if(behind) dc.PushOpacity(.48);
                        Put(Art(p.Id,62,51,a=>a.Mouth()),px-30,py-43);
                        foreach(int sign in new[]{-1,1})
                            Put(Art("brazier"+tick%4,16,22,a=>a.Torch(tick%4)),px+sign*21-8,py-24);
                        if(behind) dc.Pop();
                    }
                    else if(p.Id=="rift")
                    {
                        if(story.Ended)
                            Put(Art($"heart/{story.Beating}/{tick%4}",69,31,a=>a.HeartGarden(story.Beating,tick%4)),px-34,py-19);
                        else Put(Art("rift",30,20,a=>a.Fissure()),px-15,py-10);
                        if(story.WatchReturned && !story.Ended)
                            Put(Art($"vigil/{story.WellRoute}/{tick%4}",53,27,a=>a.Vigil(story.WellRoute,tick%4)),px-26,py-24);
                    }
                    else if(p.Id=="cache") Put(Art("chest",22,18,a=>a.Chest()),px-11,py-13);
                });
            }
        }
        foreach(var (x,y) in new[]{(10,23),(21,23),(12,28),(19,28)})
            if(Visible(x*Tile-8,y*Tile-34,27,42))Layer(y+.2,()=>Put(Art("lantern",27,42,a=>a.Lantern()),x*Tile-8,y*Tile-34));
        foreach(var (x,y) in new[]{(-1,15),(-4,17),(-6,16),(-9,18),(-11,20),(-3,19),(-1,21),(-5,21),
                (-8,22),(-7,24),(-12,23),(-3,24),(-2,26),(-4,28),(-1,29),(-8,28),(-10,26),(-9,31),
                (-6,31),(-12,30),(-1,33),(-4,35),(-7,37),(-12,35),(-2,38)}) Plant(x,y);
        foreach(int y in new[]{16,18,20,22,28,30,32,34}) Plant(East,y);
        Put(Art("threshold",26,48,a=>a.Threshold()),East*Tile-5,25*Tile-24);
        foreach(int y in new[]{23,27})
            Layer(y,()=>Put(Art("post",16,33,a=>a.Gatepost()),East*Tile-8,y*Tile-25));
        foreach(var (x,y,n) in Fences)
        {
            if(!Visible(x*Tile-8,y*Tile-11,n*Tile,18))continue;
            Layer(y,()=>Put(Art("fence"+n,n*Tile,18,a=>a.Fence(n)),x*Tile-8,y*Tile-11));
        }
        foreach(var (x,y) in new[]{(5,22),(6,22),(10,22),(15,21),(16,21),(17,21),(26,23),(7,28),(10,28),(11,28),(20,28),(21,28),(26,28),(5,30),(18,18)})
        {
            if(!Visible(x*Tile-14,y*Tile-6,29,17))continue;
            int variant=(x+y)%3;
            Layer(y+.1,()=>Put(Art("flowers"+variant,29,17,a=>a.Flowers(variant)),x*Tile-14,y*Tile-6));
        }
        if(Visible(Cottage.X*Tile-64,Door*Tile-118,(Smithy.X-Cottage.X)*Tile+128,130))
        Layer(Cottage.Front+.5,()=>{
            ShadeAt(Cottage.X*Tile,Door*Tile-5,63,9);
            Facade(Cottage,()=>Paint(Art("cottage",128,100,a=>a.House()),Cottage.X*Tile-64,Door*Tile-94,NightDetail.Home));
            ShadeAt(Smithy.X*Tile,Door*Tile-5,63,9);
            int flame=tick%4, smoke=tick%15;
            Facade(Smithy,()=>Paint(Art("smithy"+flame,128,100,a=>a.Smithy(flame)),Smithy.X*Tile-64,Door*Tile-94,NightDetail.Smith));
            dc.PushOpacity(.78);
            Put(Art("smoke"+smoke,34,40,a=>a.Smoke(smoke)),Smithy.X*Tile+19,Door*Tile-118);
            dc.Pop();
        });
        if(Visible(WellX*Tile-21,WellY*Tile-42,49,53))
        Layer(WellY,()=>{
            bool behind=story.Y<WellY && story.Y>WellY-2.6 && Math.Abs(story.X-WellX)<1.55;
            if(behind) dc.PushOpacity(.43);
            ShadeAt(WellX*Tile,WellY*Tile+5,18,5);
            Put(Art("well",42,43,a=>a.Well()),WellX*Tile-20,WellY*Tile-33);
            if(story.WellRoute) Put(Art("well-knot"+tick%4,19,23,a=>a.Knot(tick%4)),WellX*Tile+9,WellY*Tile-42);
            if(behind) dc.Pop();
        });
        foreach(var (id,npc) in residents)
            if(npc.Visible && npc.Nearby(story))Person(id,npc.Position.X,npc.Position.Y,npc.Walking?1+(int)(npc.Stride*2):0);
        if(InQuarter && drawHero) Travellers(dc,moving,Layer);
        // Preserve the original tie order at doors, foot level and fence corners.
        layers.Sort(static (a,b)=>a.Depth==b.Depth?a.Order.CompareTo(b.Order):a.Depth.CompareTo(b.Depth));
        foreach(var layer in layers)layer.Paint();
        layers.Clear();
    }

    private void WorldActor(string name,double x,double y,int pose,Action<double,Action> Layer,
        Action<int,int,int,int> ShadeAt,Action<BitmapSource,int,int,NightDetail> Put)
    {
        int px=(int)Math.Round(x*Tile),py=(int)Math.Round(y*Tile)+FeetPixels;
        Layer(y,()=>{
            ShadeAt(px,py,8,2);
            if(residents.TryGetValue(name,out var person) && person.Plan.Passer)
            {
                Put(PasserFrame(person.Plan.Sprite,pose),px-15,py-23-(pose==0 ? 0:1),NightDetail.Citizen);
                return;
            }
            int stage=name==story.Name?story.TrainingStage:0;
            Put(Art($"{name}{pose}/{stage}",32,25,a=>a.CampaignActor(name,pose,stage)),px-15,py-23,NightDetail.Citizen);
        });
    }

}
