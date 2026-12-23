using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;
using static LabyrinthOfAncients.Engine.VelisQuarter;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void DrawSeaFloor(int x,int y,int frame,Action<BitmapSource,int,int> put)
    {
        int seed=Math.Abs((x*79^y*17^x*y*71^y*y*13)%11);
        int offset=seed<4?(frame+seed)%4:0;
        put(Art($"ocean/{Math.Min(4,seed)}/{offset}",16,16,a=>a.SeaSurface(seed,offset)),x*Tile-8,y*Tile-8);
    }

    private void DrawHarbour(int tick,DrawingContext dc,Action<BitmapSource,int,int> put,
        Action<double,Action> layer,Action<int,int,int,int> shade)
    {
        int phase=(tick/2)%4;
        layer(44.2,()=>put(Art("packet/"+phase,107,81,a=>a.PacketBoat(phase)),105*Tile-53,45*Tile-75));
        foreach(int x in new[]{90,111})
        {
            layer(39.5,()=>{
                bool hide=story.Y<39 && story.Y>=35 && Math.Abs(story.X-x)<2;
                if(hide)dc.PushOpacity(.4);
                shade(x*Tile,39*Tile+6,x==90?13:24,3);
                if(x==90)
                {
                    bool lit=story.Has("beacon");
                    put(Art($"mark/{lit}/{phase}",26,48,a=>a.Marker(phase,lit)),x*Tile-13,39*Tile-42);
                }
                else put(Art("glass-store",51,37,a=>a.CoastStore()),x*Tile-25,39*Tile-30);
                if(hide)dc.Pop();
            });
        }
    }

    private void DrawLior(DrawingContext dc,bool moving)
    {
        RenderOptions.SetBitmapScalingMode(Field,BitmapScalingMode.NearestNeighbor);
        var origin=Screen(0,0);
        int ox=(int)Math.Round(origin.X),oy=(int)Math.Round(origin.Y);
        var view=new Rect(Viewport.RenderSize);
        void Put(BitmapSource image,int x,int y)=>Paint(image,x,y,NightDetail.None);
        void Paint(BitmapSource image,int x,int y,NightDetail detail)
        {
            var bounds=new Rect(ox+x*Scale,oy+y*Scale,image.PixelWidth*Scale,image.PixelHeight*Scale);
            if(bounds.IntersectsWith(view)) dc.DrawImage(DuskPalette.For(image,LightPhase,detail),bounds);
        }
        void Shade(int x,int y,int rx,int ry) =>
            dc.DrawEllipse(Ink("#45343C44"),null,new Point(ox+x*Scale,oy+y*Scale),rx*Scale,ry*Scale);
        var layers=new List<(double Depth,Action Draw)>();
        void Layer(double depth,Action draw)=>layers.Add((depth,draw));
        bool crossing=story.Has("causeway");
        char Cell(int x,int y)
        {
            if(x<0 || y<0 || x>41 || y>27)return '~';
            char c=land.Tile(Tideway.Isle,x,y);
            return c=='+'?(crossing?'b':'~'):c;
        }
        int phase=(int)(Seconds*3)%4;
        int limitX=(int)(Viewport.ActualWidth/TileSize/2)+3;
        int limitY=(int)(Viewport.ActualHeight/TileSize/2)+5;
        for(int x=(int)camera.X-limitX;x<=(int)camera.X+limitX;x++)
        for(int y=(int)camera.Y-limitY;y<=(int)camera.Y+limitY;y++)
        {
            char cell=Cell(x,y);
            if(cell=='~')
            {
                DrawSeaFloor(x,y,phase,Put);
                continue;
            }
            int edges=(Cell(x,y-1)=='~'?1:0) | (Cell(x+1,y)=='~'?2:0) |
                      (Cell(x,y+1)=='~'?4:0) | (Cell(x-1,y)=='~'?8:0);
            int seed=(x*3+y*17)%7;
            BitmapSource tile;
            if(cell=='b')
            {
                bool vertical=x<12 || x>=35 && y<20;
                int rails=vertical?(edges&8)/8+(edges&2):(edges&1)+(edges&4)/2;
                tile=Art($"jetty/{rails}/{vertical}/{seed%2}",16,16,a=>a.Jetty(rails,vertical,seed%2));
            }
            else
            {
                int wash=edges==0?0:phase;
                tile=Art($"dune/{edges}/{cell=='='}/{seed}/{wash}",16,16,a=>a.Beach(edges,cell=='=',seed,wash));
            }
            Put(tile,x*Tile-8,y*Tile-8);
        }

        void Feature(double x,double y,BitmapSource sprite,NightDetail detail=NightDetail.None)
        {
            int u=(int)(x*Tile),v=(int)(y*Tile)+7;
            Layer(y+.48,()=>{
                bool pale=ObscuresTraveller(x,y,sprite.PixelHeight/(double)Tile,(sprite.PixelWidth*.5+4)/Tile);
                if(pale)dc.PushOpacity(.42);
                Shade(u,v-1,sprite.PixelWidth*2/5,3);
                Paint(sprite,u-sprite.PixelWidth/2,v-sprite.PixelHeight,detail);
                if(pale)dc.Pop();
            });
        }
        void Foundation(Building model,BitmapSource sprite) => Feature(model.X,model.Front,sprite,
            model==Tideway.Lodge || model==Tideway.Charts?NightDetail.Port:NightDetail.None);
        Foundation(Tideway.Lodge,Art("lodge",81,87,a=>a.QuayHouse(false)));
        Foundation(Tideway.Charts,Art("charts",81,87,a=>a.QuayHouse(true)));
        Foundation(Tideway.Tower,Art("lighthouse"+phase,53,108,a=>a.Lighthouse(phase)));
        Foundation(Tideway.Shed,Art("salt-pans",81,72,a=>a.SaltPans()));
        var vault=RoadDungeon.Find("tideVault")!;
        Layer(vault.Door.Y-.5,()=>PaintEntrance(dc,vault,phase,Put));
        Feature(24,6,Art($"mark/True/{phase}",26,48,a=>a.Marker(phase,true)));
        bool open=story.HoursOpen==1;
        Feature(9,9,Art("shells/"+open,50,40,a=>a.Stall(false,open)));
        foreach(var (x,y) in Tideway.Palms)
            Feature(x,y,Art("palm/"+phase,45,52,a=>a.DatePalm(phase)),NightDetail.Crown);
        Layer(25,()=>Put(Art("packet/"+phase,107,81,a=>a.PacketBoat(phase)),13*Tile-53,25*Tile-75));
        if(!story.Has("drift.open"))Feature(20,24,Art("chest",22,18,a=>a.Chest()));
        foreach(var (id,npc) in residents)
            if(npc.Visible && npc.Nearby(story))
                WorldActor(id,npc.Position.X,npc.Position.Y,npc.Walking?1+(int)(npc.Stride*2):0,Layer,Shade,Paint);
        Travellers(dc,moving,Layer);
        foreach(var layer in layers.OrderBy(s=>s.Depth))layer.Draw();
        DrawOutdoorLights(dc);
    }
}
