using System.Windows;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using static LabyrinthOfAncients.Engine.VelisQuarter;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void DrawChambers(DrawingContext dc,bool moving)
    {
        RenderOptions.SetBitmapScalingMode(Field,BitmapScalingMode.NearestNeighbor);
        bool sky=story.Region==SealMap.Sky,fire=story.Region==SealMap.Forge;
        var room=sky ? SealRoom.Choir : fire ? SealRoom.Foundry:SealRoom.Ancient;
        int phase=(int)(Seconds*5)%4;
        var view=new Rect(Viewport.RenderSize);
        // Only the distant sky or rock face drifts more slowly. All walkable
        // tiles, prompts, doors, actors and hit tests use the same camera.
        var depth=Art("horizon/"+room,768,432,a=>a.VaultVista(room));
        var s=Math.Max(Scale,Math.Ceiling(Math.Max((view.Width+380)/768,(view.Height+270)/432)));
        var x0=Math.Round((view.Width-768*s)/2+(14-camera.X)*TileSize*.24);
        var y0=Math.Round((view.Height-432*s)/2+(10-camera.Y)*TileSize*.24);
        dc.DrawImage(depth,new Rect(x0,y0,768*s,432*s));
        dc.DrawRectangle(Ink(sky?"#5A2A2347":"#74210F21"),null,view);
        var layers=new List<(double Depth,Action Draw)>();
        void Stamp(string id,int width,int height,Action<VelisArt> painter,Point at,int left,int top)
        {
            var target=new Rect(Math.Round(at.X-left*Scale),Math.Round(at.Y-top*Scale),width*Scale,height*Scale);
            if(view.IntersectsWith(target)) dc.DrawImage(Art(id,width,height,painter),target);
        }
        bool extended=SealMap.Extended(story);
        char At(int x,int y)=>SealMap.Deck(land.Tile(story.Region,x,y),extended);
        bool Open(int x,int y)=>At(x,y) is 'b' or 'p' && !SealMap.Locked(story,x,y);
        for(int j=1;j<SealMap.Height;j++)
        for(int i=1;i<SealMap.Width;i++)
        {
            var p=Pixel(Screen(i,j));
            if(p.X<-70 || p.X>view.Width+70 || p.Y<-48 || p.Y>view.Height+140) continue;
            char tile=At(i,j);
            if(tile=='~') continue;
            int edges=(At(i,j-1)=='~'?1:0) | (At(i,j+1)=='~'?2:0) | (At(i-1,j)=='~'?4:0) | (At(i+1,j)=='~'?8:0);
            bool locked=SealMap.Locked(story,i,j);
            bool barrier=locked && (Open(i-1,j) || Open(i+1,j) || Open(i,j-1) || Open(i,j+1));
            int kind=(i*17+j*23+i*j*5)%11;
            Stamp($"terrace/{room}/{kind}/{tile}/{edges}/{barrier}",16,16,
                a=>a.ThresholdTile(room,kind,tile=='b',edges,barrier),p,8,8);
            if(locked && !barrier) dc.DrawRectangle(Ink("#68160D24"),null,
                new Rect(p.X-TileSize/2,p.Y-TileSize/2,TileSize,TileSize));
            if(tile=='#')
            {
                int x=i,y=j;
                layers.Add((j,()=>{
                    bool obscure=story.Y<y && y-story.Y<=2.5 && Math.Abs(story.X-x)<=1;
                    if(obscure) dc.PushOpacity(.43);
                    Stamp($"pier/{room}/{phase}",28,38,a=>a.PortalPillar(room,phase),p,14,30);
                    if(obscure) dc.Pop();
                }));
            }
        }
        // Inlay one direction sign across both lanes, above all deck tiles.
        if(extended)
        {
            void Arrow(double x,double y,bool vertical,int offset)
            {
                int pulse=(phase+offset)%4;
                Stamp($"span/{sky}/{vertical}/{pulse}",16,16,a=>a.SpanMark(sky,vertical,pulse),
                    Pixel(Screen(x,y)),8,8);
            }
            if(sky){Arrow(14,15.5,false,0);Arrow(12,15.5,false,2);}
            else {Arrow(18,5.5,false,0);Arrow(21.5,8,true,2);}
        }
        foreach(var landmark in LocalPlaces())
        {
            var p=Pixel(PlaceAnchor(landmark));
            var id=landmark.Id;
            if(id=="circle")
            {
                var seals=(story.Has("seal.stone")?1:0)+(story.Has("seal.light")?2:0)+(story.Has("seal.fire")?4:0);
                bool active=story.Has("circle.ready");
                Stamp($"circle/{seals}/{active}/{phase}",87,55,
                    a=>a.CircleSeal((seals&1)!=0,(seals&2)!=0,(seals&4)!=0,active,phase),p,43,27);
                continue;
            }
            layers.Add((landmark.Y-.01,()=>{
                bool behind=story.Y<landmark.Y && landmark.Y-story.Y<3.2 &&
                    Math.Abs(story.X-landmark.X)<(id is "glass" or "valves"?2.9:1.9);
                if(behind) dc.PushOpacity(.38);
                if(id is "skyBack" or "belowBack")
                    Stamp("belltower/True/"+phase,51,50,a=>a.BellTower(true,phase),p,25,43);
                else if(id=="fireBack")
                    Stamp($"elevator/{phase}",57,56,a=>a.ReturnLift(phase),p,28,49);
                else if(id is "harp" or "winch")
                    Stamp($"span/{sky}/{extended}/{phase}/post",41,42,a=>a.SpanPost(sky,extended,phase),p,20,36);
                else if(id=="watchman")
                    Stamp("lantern",27,42,a=>a.Lantern(),p,12,35);
                else if(id is "glass" or "valves")
                {
                    bool open=story.Has(sky?"glass.open":"valves.open");
                    Stamp($"lock/{sky}/{open}/{phase}",81,41,a=>a.Mechanism(sky,open,phase),p,40,36);
                }
                else
                {
                    var trial=id switch { "choir"=>SealRoom.Choir,"prism"=>SealRoom.Prism,"kiln"=>SealRoom.Foundry,
                        "ember"=>SealRoom.Ember,_=>SealRoom.Ancient };
                    bool open=story.HasWon(trial) || trial==SealRoom.Ancient && story.Has("circle.ready");
                    Stamp($"inner/{trial}/{open}/{phase}",49,50,a=>a.EchoGate(trial,open,phase),p,24,44);
                }
                if(behind) dc.Pop();
            }));
        }
        Travellers(dc,moving,(y,draw)=>layers.Add((y,draw)));
        foreach(var layer in layers.OrderBy(s=>s.Depth)) layer.Draw();
    }
}
