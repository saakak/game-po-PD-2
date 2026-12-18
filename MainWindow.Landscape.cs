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
    private DrawingContext StartFrame()
    {
        if (Field.Source==null) Field.Source=new DrawingImage(scene);
        var dc=scene.Open();
        var area=new Rect(Viewport.RenderSize);
        dc.PushClip(new RectangleGeometry(area));
        dc.DrawRectangle(Ink("#101C20"),null,area);
        return dc;
    }
    private void DrawProvince(bool moving)
    {
        ApplyZoom();
        using var dc=StartFrame();
        if(story.InPassage){DrawPassage(dc,moving);dc.Pop();return;}
        if(story.Region=="Дом") { DrawResidence(dc,moving);dc.Pop();return; }
        if(story.Overseas) { DrawLior(dc,moving);dc.Pop();return; }
        if(story.Region=="Долина")
        {
            RenderOptions.SetBitmapScalingMode(Field,BitmapScalingMode.NearestNeighbor);
            dc.DrawRectangle(Ink(story.Hour is <6 or >=19?"#153961":story.Hour is 6 or 18?"#666E8B":"#2BA6A4"),null,new Rect(Viewport.RenderSize));
            var coast=Screen(192.5,4.5);
            var south=Screen(192.5,45.5);
            if(coast.X<Viewport.ActualWidth || coast.Y>0 || south.Y<Viewport.ActualHeight)
            {
                int frame=(int)(Seconds*4)%4;
                for(int x=(int)camera.X-(int)(Viewport.ActualWidth/96)-2;x<camera.X+Viewport.ActualWidth/96+2;x++)
                for(int y=(int)camera.Y-(int)(Viewport.ActualHeight/96)-3;y<camera.Y+Viewport.ActualHeight/96+3;y++)
                {
                    if(OnFirstRoad(x,y) && (y!=45 || x is <86 or >115)) continue;
                    if(y>=45 && x is >=86 and <=115)
                    {
                        var origin=Screen(0,0);
                        DrawSeaFloor(x,y,frame,(bitmap,u,v)=>dc.DrawImage(Lit(bitmap),new Rect(Math.Round(origin.X)+u*3,Math.Round(origin.Y)+v*3,48,48)));
                        continue;
                    }
                    if((x*7+y*13)%5!=0)continue;
                    var pt=Screen(x,y);
                    dc.DrawImage(Lit(Art("water"+frame,16,10,a=>a.Ripple(frame))),new Rect(Math.Round(pt.X),Math.Round(pt.Y),48,30));
                }
            }
            DrawQuarter(dc,moving);
            DrawOutdoorLights(dc);
            dc.Pop();
            return;
        }
        DrawChambers(dc,moving);
        dc.Pop();
    }
}
