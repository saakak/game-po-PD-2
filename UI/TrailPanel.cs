using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace LabyrinthOfAncients.UI;

public enum TrailFinish { Timber, Parchment, Scroll, Honey, Green, Red, Cocoa, Portrait }

// Pixel-cut corners and hand-placed inlays stay the same size when the window
// grows. Only the space for the label stretches. No scaled frame textures.
public sealed class TrailPanel : Border
{
    public static readonly DependencyProperty FinishProperty=DependencyProperty.Register(
        nameof(Finish),typeof(TrailFinish),typeof(TrailPanel),
        new FrameworkPropertyMetadata(TrailFinish.Parchment,FrameworkPropertyMetadataOptions.AffectsRender));
    public TrailFinish Finish {get=>(TrailFinish)GetValue(FinishProperty);set=>SetValue(FinishProperty,value);}
    private static readonly Dictionary<int,SolidColorBrush> BrushesByColor=new();
    private static SolidColorBrush Paint(int rgb)
    {
        if(BrushesByColor.TryGetValue(rgb,out var found))return found;
        var brush=new SolidColorBrush(Color.FromRgb((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb));
        brush.Freeze();
        return BrushesByColor[rgb]=brush;
    }
    public TrailPanel()
    {
        SnapsToDevicePixels=true;
        RenderOptions.SetEdgeMode(this,EdgeMode.Aliased);
    }
    protected override void OnRender(DrawingContext dc)
    {
        double w=ActualWidth,h=ActualHeight;
        if(w<16 || h<16)return;
        void Fill(Brush brush,double x,double y,double width,double height)
        {
            if(width>0 && height>0)dc.DrawRectangle(brush,null,new Rect(x,y,width,height));
        }
        void Box(int c,double x,double y,double width,double height)=>Fill(Paint(c),x,y,width,height);
        void Plate(Brush color,double inset,double bottom)
        {
            Fill(color,inset+4,inset,w-inset*2-8,h-inset-bottom);
            Fill(color,inset+2,inset+2,w-inset*2-4,h-inset-bottom-4);
            Fill(color,inset,inset+4,w-inset*2,h-inset-bottom-8);
        }
        const int edge=0x472532;
        if(Finish==TrailFinish.Timber)
        {
            Box(edge,0,0,w,h);
            Box(0x935039,0,2,w,h-5);
            Box(0xcd7d45,0,2,w,2);
            Box(0x693533,0,h-6,w,3);
            // Separate, staggered boards in the gaps between controls.
            for(double x=-24;x<w;x+=120)
            {
                double left=Math.Max(0,x);
                Box(0xb86740,left,7,Math.Min(w-left,x+53-left),2);
                Box(0x753935,left,h-12,Math.Min(w-left,x+79-left),2);
                if(x>=0)Box(0x683332,x,2,2,h-7);
                if(x+86<w)Box(0x773835,x+60,11,26,2);
            }
            return;
        }
        var (light,baseColor,shadow)=Finish switch
        {
            TrailFinish.Green=>(0x82d472,0x297558,0x184637),
            TrailFinish.Red=>(0xff9971,0xa53d37,0x762636),
            TrailFinish.Honey=>(0xffefa0,0xffcb65,0xbe6c39),
            TrailFinish.Portrait=>(0x984333,0xf5a958,0xffe399),
            TrailFinish.Cocoa=>(0xc98552,0x492c2a,0x2d1e26),
            _=>(0xfff9d6,0xffe5a9,0xc2834d)
        };
        Plate(BorderBrush??Paint(edge),0,0);
        Plate(Paint(shadow),2,2);
        Plate(Paint(light),2,5);
        var face=Background??Paint(baseColor);
        Fill(face,4,5,w-8,h-10);
        Fill(face,7,4,w-14,h-8);
        Fill(face,2,7,w-4,h-15);
        if(Finish is TrailFinish.Parchment or TrailFinish.Scroll)
        {
            Box(0xf7cb83,6,h-6,w-12,2);
            Box(0xffefbf,7,5,w-14,2);
            if(w>92)
            {
                Box(0xeab773,7,h-12,6,2);
                Box(0xeab773,w-14,9,7,2);
            }
        }
        if(Finish==TrailFinish.Scroll && w>=120)
        {
            foreach(double x in new[]{3d,w-13})
            {
                Box(0xad5935,x,3,10,h-6);
                Box(0xf1aa4f,x+2,3,6,h-8);
                Box(0xffdf83,x+2,5,2,h-11);
                Box(edge,x-2,2,14,5);
                Box(edge,x-2,h-9,14,6);
                Box(0xffcb5e,x,2,10,3);
                Box(0xe89349,x,h-8,10,3);
            }
        }
        if(Finish==TrailFinish.Cocoa && w>=165 && h>48)
        {
            foreach(double x in new[]{5d,w-11})
            foreach(double y in new[]{6d,h-13})
            {
                Box(0x975137,x,y,6,6);
                Box(0xf1ad44,x+1,y+1,4,4);
                Box(0xffed91,x+1,y+1,2,2);
            }
        }
    }
}
