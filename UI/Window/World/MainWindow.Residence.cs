using System.Windows;
using System.Windows.Media;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void DrawResidence(DrawingContext dc,bool moving)
    {
        RenderOptions.SetBitmapScalingMode(Field,BitmapScalingMode.NearestNeighbor);
        dc.DrawRectangle(Ink("#231D2A"),null,new Rect(Viewport.RenderSize));
        var origin=Pixel(Screen(0,0));
        bool night=story.Hour is <7 or >=18;
        void Put(string key,int w,int h,Action<VelisArt> render,int x,int y)
            => dc.DrawImage(DuskPalette.For(Art(key,w,h,render),night?SkyTone.Lamplight:SkyTone.Day),new Rect(origin.X+x*3,origin.Y+y*3,w*3,h*3));
        void Beam(int x,int y,int width,int height,string color)
            => dc.DrawRectangle(Ink(color),null,new Rect(origin.X+x*3,origin.Y+y*3,width*3,height*3));

        // Walls hug the same boundary as the 15 x 9 walkable interior.
        for(int x=2;x<=16;x++)
        for(int y=3;y<=11;y++)
        {
            int planks=(x+2*y)%3;
            Put("planks"+planks,16,16,a=>a.CottageFloor(planks),x*16-8,y*16-8);
        }
        for(int i=0;i<5;i++)
        {
            bool window=i is 1 or 3;
            if(window)Put("window/"+night,49,42,a=>a.CabinWindow(night),24+i*48,-2);
            else Put("lintel",49,42,a=>a.Lintel(false),24+i*48,-2);
        }
        foreach(int x in new[]{13,264})
        {
            Beam(x,-2,11,198,"#432C32");
            Beam(x+2,0,7,192,"#8A4C33");
            Beam(x+3,1,1,190,"#D39150");
            for(int y=37;y<191;y+=48) Beam(x+1,y,9,4,"#623339");
        }
        Put("rug",80,48,a=>a.Carpet(),104,92);
        Put("runner",48,18,a=>a.CotRunner(),40,97);
        Put("shelf",42,41,a=>a.FamilyShelf(),26,19);
        Put("fern",26,30,a=>a.RoomFern(),233,30);
        Put("token/"+story.Name+story.TrainingStage,43,27,a=>a.WallRelic(story.Name,story.TrainingStage),126,7);
        for(int i=0;i<2;i++)
        {
            int x=24+i*144;
            Beam(x,184,96,12,"#4A2B31");
            Beam(x,185,96,6,"#995332");
            Beam(x,185,96,1,"#ECB761");
        }
        Put("steps",48,30,a=>a.ThresholdDoor(),120,174);
        int phase=(int)(Seconds*6)%4;
        foreach(int x in new[]{25,247})
            Put("brazier"+phase,16,22,a=>a.Torch(phase),x,18);

        var layers=new List<(double Depth,Action Draw)>();
        layers.Add((7,()=>Put("teapot"+phase,32,33,a=>a.TeaStand(phase),231,87)));
        if(story.Name=="Друид")
            layers.Add((9,()=>Put("garden/"+story.GardenStage,48,25,a=>a.GardenBox(story.GardenStage),184,127)));
        if(story.Name=="Крюкарь")
            Put("archery",46,19,a=>a.Archery(),185,16);
        if(story.Has("home.furnace"))
            layers.Add((9,()=>Put("stove/"+phase,32,40,a=>a.Hearth(phase),40,112)));
        if(story.Has("home.anvil"))
            layers.Add((9.1,()=>Put("personal-anvil",20,18,a=>a.TableAnvil(),70,134)));
        layers.Add((5,()=>Put("bed",36,46,a=>a.Bed(),46,49)));
        if(story.Name=="Мечник") layers.Add((5,()=>Put("punch-bag",34,33,a=>a.PunchBag(),190,54)));
        else layers.Add((5,()=>Put("desk",40,33,a=>a.Desk(),188,54)));
        Travellers(dc,moving,(y,draw)=>layers.Add((y,draw)));
        foreach(var layer in layers.OrderBy(s=>s.Depth)) layer.Draw();
        DrawCabinLights(dc,night,phase);
    }
}
