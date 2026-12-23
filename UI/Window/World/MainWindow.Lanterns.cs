using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private SkyTone LightPhase=>story.Hour switch
    {
        6 or 18=>SkyTone.Sunset,
        >=19 or <6=>SkyTone.Night,
        _=>SkyTone.Day
    };
    private BitmapSource Lit(BitmapSource source)=>DuskPalette.For(source,LightPhase);
    private static RadialGradientBrush Pool(Color color)
    {
        var light=new RadialGradientBrush();
        light.GradientStops.Add(new GradientStop(color,0));
        light.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(color.A*.58),color.R,color.G,color.B),.42));
        light.GradientStops.Add(new GradientStop(Color.FromArgb(0,color.R,color.G,color.B),1));
        light.Freeze();
        return light;
    }
    private readonly Brush glowPool=Pool(Color.FromArgb(121,255,158,50));
    private readonly Brush moonPool=Pool(Color.FromArgb(89,101,186,251));
    private readonly Brush porchLight=Pool(Color.FromArgb(83,255,177,71));

    private void Lamp(DrawingContext dc,Point anchor,double radius,bool cold=false)
    {
        if(anchor.X<-radius || anchor.X>Viewport.ActualWidth+radius ||
            anchor.Y<-radius || anchor.Y>Viewport.ActualHeight+radius)return;
        dc.DrawEllipse(cold?moonPool:glowPool,null,anchor,radius,radius*.92);
        dc.DrawEllipse(cold?moonPool:porchLight,null,anchor+new Vector(0,radius*.7),radius*1.33,radius*.52);
    }
    private void DrawCabinLights(DrawingContext dc,bool night,int phase)
    {
        foreach(int x in new[]{2,16})Lamp(dc,Screen(x,1.9),night?130+phase*3:64);
        foreach(double x in new[]{6.15,12.15})dc.DrawEllipse(night?moonPool:porchLight,null,Screen(x,3),67,139);
        if(story.Has("home.furnace"))Lamp(dc,Screen(3.5,8.5),94+phase*4);
    }
    private void DrawOutdoorLights(DrawingContext dc)
    {
        if(LightPhase==SkyTone.Day)return;
        int tick=(int)(Seconds*5);
        double pulse=4*Math.Sin(Seconds*3);
        if(story.Overseas)
        {
            Lamp(dc,Screen(36,11),129+pulse);
            Lamp(dc,Screen(24,4),104,true);
            Lamp(dc,Screen(8,22),128);
            foreach(var b in new[]{Tideway.Charts,Tideway.Lodge})Lamp(dc,Screen(b.X,b.Front-.8),98+pulse);
        }
        else
        {
            Lamp(dc,Screen(6,20.45),90+pulse);
            Lamp(dc,Screen(10,20.45),90-pulse);
            Lamp(dc,Screen(25.65,20.7),118+pulse);
            foreach(var (x,y) in new[]{(10,23),(21,23),(12,28),(19,28)})
                Lamp(dc,Screen(x+.61,y-1.42),111+pulse);
            foreach(int y in new[]{EastWatch.NorthPier,EastWatch.SouthPier})
                Lamp(dc,Screen(EastWatch.Column,y-1),81+pulse);
            foreach(var p in LocalPlaces())
            {
                if(p.Id is "board" or "guild" or "archive" or "inn" or "atelier" or "masters" or "exchange" or "tutor" or "harbour" or "mill")
                    Lamp(dc,Screen(p.X,p.Y-1.75),110+pulse,p.Id is "tutor" or "masters");
                if(p.Id is "copper.fire" or "rune.fire" && story.Has(p.Id))
                    Lamp(dc,Screen(p.X,p.Y-2.7),117+pulse,p.Id=="rune.fire");
                if(p.Id is "mine" or "cave" || RoadDungeon.Find(p.Id)!=null)
                    Lamp(dc,Screen(p.X,p.Y-.7),97-pulse,true);
            }
        }
        var centre=Screen(story.X,story.Y);
        dc.DrawEllipse(porchLight,null,centre,104,75);
        // Fireflies gather by the banks and in grass. Only a handful are
        // sampled in the local view, always in world coordinates.
        int col=(int)camera.X/4,row=(int)camera.Y/4;
        for(int i=col-5;i<=col+5;i++)
        for(int j=row-4;j<=row+4;j++)
        {
            int hash=Math.Abs(i*1347^j*2521^i*j*139);
            int x=i*4+hash%4,y=j*4+hash%3;
            char tile=land.Tile(story.Region,x,y);
            if(tile!='~' && tile!='.' || hash%3==0)continue;
            var at=Screen(x+Math.Sin(hash+Seconds*.8)*.21,y+Math.Cos(hash+Seconds*1.3)*.14);
            if(at.X<0 || at.Y<0 || at.X>Viewport.ActualWidth || at.Y>Viewport.ActualHeight)continue;
            int k=(hash+tick)%18;
            if(tile=='~')
            {
                if(k>=9)continue;
                dc.DrawRectangle(Ink("#AF83D2F5"),null,new Rect(Math.Round(at.X),Math.Round(at.Y),3*Math.Min(10-k,k+1),3));
                dc.DrawRectangle(Ink("#7B56A3CC"),null,new Rect(Math.Round(at.X)-6,Math.Round(at.Y)+6,9,3));
            }
            else if(k<11)
            {
                dc.DrawEllipse(porchLight,null,at,12,12);
                dc.DrawRectangle(Ink(k<6?"#FFE891":"#CEAD59"),null,new Rect(Math.Round(at.X),Math.Round(at.Y),3,3));
            }
        }
    }
}
