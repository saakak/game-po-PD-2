using System.Windows;
using System.Windows.Media;
using System.Globalization;
using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private readonly Dictionary<string,Brush> inks=new();
    private readonly DrawingGroup scene=new();
    private double Seconds => System.Diagnostics.Stopwatch.GetTimestamp()/(double)System.Diagnostics.Stopwatch.Frequency;
    private Brush Ink(string color)
    {
        if (!inks.TryGetValue(color,out var brush))
        {
            brush=new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
            brush.Freeze(); inks[color]=brush;
        }
        return brush;
    }
    private Rect Caption(DrawingContext dc,string label,Point pos,string color="#FFE6AC")
    {
        var text=new FormattedText(label,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,
            new Typeface("Segoe UI Semibold"),14,Ink(color),1);
        var box=new Rect(pos.X-text.Width/2-6,pos.Y-2,text.Width+12,23);
        dc.DrawRoundedRectangle(Ink("#DB10191A"),null,box,4,4);
        dc.DrawText(text,new Point(pos.X-text.Width/2,pos.Y));
        return box;
    }
    // Resizing an HWND can synchronously re-enter CompositionTarget.Rendering.
    // Own the shared group until its context is closed, including callbacks
    // from DrawingGroup.Changed. The next frame uses the latest viewport size.
    private bool composingScene;
    private void PaintScene(bool moving,CaveEncounter? battle=null)
    {
        if(composingScene)return;
        composingScene=true;
        try
        {
            if(Field.Source==null)Field.Source=new DrawingImage(scene);
            using var dc=scene.Open();
            var area=new Rect(Viewport.RenderSize);
            dc.PushClip(new RectangleGeometry(area));
            dc.DrawRectangle(Ink("#101C20"),null,area);
            if(battle!=null)PaintCrypt(dc,battle);
            else PaintProvince(dc,moving);
            dc.Pop();
        }
        finally { composingScene=false; }
    }
    // Each legacy district retains its authored origin and art cache. Only
    // the part visible on this side of the crossing is composited. Walkers
    // straddling a seam are drawn just once, outside the two terrain clips.
    private void PaintValley(DrawingContext dc,bool moving)
    {
        if(!story.Overland){DrawQuarter(dc,moving,camera.X,true);return;}
        double eye=story.GroundX(camera.X);
        double radius=Viewport.ActualWidth/(2*TileSize)+1;
        bool seam=story.Road!=null || Math.Abs(story.X-70.5)<5 || Math.Abs(story.X-133.5)<5;
        int district=eye<Highway.Copper.Start+Highway.Length/2?0:eye<Highway.Rune.Start+Highway.Length/2?1:2;
        double local=eye-Highway.Length*district;
        double west=district==0?-64:Highway.Both[district-1].Cut+.5;
        double east=district==2?256:Highway.Both[district].Cut+.5;
        if(local+radius>=west && local-radius<=east)
        {
            double left=Math.Round(Viewport.ActualWidth*.5+(west-local)*TileSize);
            dc.PushClip(new RectangleGeometry(new Rect(left,0,(east-west)*TileSize,Viewport.ActualHeight)));
            DrawQuarter(dc,moving,local,!seam);
            dc.Pop();
        }
        foreach(var road in Highway.Both)
        {
            double near=road.Start-.5,far=near+Highway.Length;
            if(eye+radius>=near && eye-radius<=far)
                PaintHighway(dc,road,eye-road.Start,moving,seam);
            else if(eye+radius+7>=near && eye-radius-7<=far)
                WarmBridge(road,eye<near,(int)camera.Y);
        }
        if(seam && story.Road==null && radius<5)
        {
            if(story.Name=="Друид")PaintCompanion(dc);
            PaintWalker(dc,moving);
        }
    }

    private void DrawProvince(bool moving)
    {
        if(composingScene)return;
        ApplyZoom();
        PaintScene(moving);
    }

    private void PaintProvince(DrawingContext dc,bool moving)
    {
        if(story.InPassage){DrawPassage(dc,moving);return;}
        if(story.Region=="Дом") { DrawResidence(dc,moving);return; }
        if(story.Overseas) { DrawLior(dc,moving);return; }
        if(story.Region=="Долина")
        {
            RenderOptions.SetBitmapScalingMode(Field,BitmapScalingMode.NearestNeighbor);
            dc.DrawRectangle(Ink(story.Hour is <6 or >=19?"#153961":story.Hour is 6 or 18?"#666E8B":"#2BA6A4"),null,new Rect(Viewport.RenderSize));
            var coast=Screen(192.5,4.5);
            var south=Screen(192.5,41.5);
            if(coast.X<Viewport.ActualWidth || coast.Y>0 || south.Y<Viewport.ActualHeight)
            {
                int frame=(int)(Seconds*4)%4;
                for(int x=(int)camera.X-(int)(Viewport.ActualWidth/96)-2;x<camera.X+Viewport.ActualWidth/96+2;x++)
                for(int y=(int)camera.Y-(int)(Viewport.ActualHeight/96)-3;y<camera.Y+Viewport.ActualHeight/96+3;y++)
                {
                    if(OnFirstRoad(x,y) && !ValleyCoast.Sea(x,y))continue;
                    if((x*7+y*13)%5!=0)continue;
                    var pt=Screen(x,y);
                    dc.DrawImage(Lit(Art("water"+frame,16,10,a=>a.Ripple(frame))),new Rect(Math.Round(pt.X),Math.Round(pt.Y),48,30));
                }
            }
            PaintValley(dc,moving);
            DrawOutdoorLights(dc);
            return;
        }
        DrawChambers(dc,moving);
    }
}
