using System.Runtime.CompilerServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LabyrinthOfAncients.UI;

internal enum SkyTone { Day, Sunset, Night, Lamplight }

// Build a second sprite for this particular tile, not a full-screen filter.
// Sprites share the original alpha and spatial origin. The weak key lets
// scrolling terrain leave the cache along with its night variant.
internal static class DuskPalette
{
    private sealed class Variants { internal readonly BitmapSource?[] Images=new BitmapSource[3]; }
    private static readonly ConditionalWeakTable<BitmapSource,Variants> VariantsByDay=new();

    internal static BitmapSource For(BitmapSource original,SkyTone tone)
    {
        if(tone==SkyTone.Day)return original;
        var variants=VariantsByDay.GetValue(original,static _=>new Variants());
        ref var frame=ref variants.Images[(int)tone-1];
        if(frame!=null)return frame;
        int w=original.PixelWidth,h=original.PixelHeight;
        BitmapSource src=original.Format==PixelFormats.Bgra32?original:
            new FormatConvertedBitmap(original,PixelFormats.Bgra32,null,0);
        var data=new int[w*h];
        src.CopyPixels(data,w*4,0);
        var swaps=new Dictionary<int,int>();
        for(int i=0;i<data.Length;i++)
        {
            int color=data[i];
            if((color>>>24)==0)continue;
            if(!swaps.TryGetValue(color,out var mapped))
                swaps[color]=mapped=(color & unchecked((int)0xff000000))|Change(color&0xffffff,tone);
            data[i]=mapped;
        }
        var result=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,data,w*4);
        result.Freeze();
        return frame=result;
    }

    private static int Change(int c,SkyTone tone)
    {
        int r=c>>16,g=c>>8&255,b=c&255;
        static int Rgb(int red,int green,int blue)=>(Math.Min(red,255)<<16)|(Math.Min(green,255)<<8)|Math.Min(blue,255);
        if(tone==SkyTone.Lamplight)
        {
            if(c is 0xffedb5 or 0xffe6a1 or 0xfff9cd or 0xffe055 or 0xf88642 or 0xd6e5ff)return c;
            if(g>r && b>r)return Rgb(r*2/3,g*2/3,b*4/5+18);
            return Rgb(15+r*13/20,9+g*3/5,21+(r+b*3)/5);
        }
        if(tone==SkyTone.Sunset)
        {
            if(c is 0xfff9cd or 0xffe055 or 0xffcc53)return 0xffe9ad;
            if(g>r && b>r)return Rgb(23+r/2+b/4,13+g*3/5,57+b/2);
            return Rgb(20+r*4/5+g/9,8+g*3/4,23+b*3/5+r/10);
        }

        return c switch
        {
            // Meadow, planting beds and sunken path
            0x77ae58=>0x1d4855,0xa2c959=>0x285e64,0x90bf57=>0x23575e,
            0xb9cc62=>0x396767,0xb5d563=>0x37666a,0xd6df69=>0x63ac97,
            0xbfd959=>0x4a8981,0xd7e86c=>0x4d958c,
            0xc79354=>0x4a485e,0xe3aa5e=>0x61556c,0xf2c57a=>0x76667b,
            0xe2a964 or 0xdca15a=>0x615269,0xffdb91=>0x907e91,
            // Moonlit edges, river and reed shadows
            0x317e7d=>0x12304e,0xb5eed0=>0x73c6da,0x64d3b8=>0x347898,0x43bfb2=>0x185180,
            0x2ba6a4=>0x153961,0x284e40=>0x101e34,0x37704a or 0x275f4f=>0x142d45,
            0x629841 or 0x428650=>0x18485a,0x72ad49 or 0x94bb40=>0x256063,
            0x9aca55 or 0xc0d452=>0x529488,
            // Ceramic, timber, cross beams and lighted glass
            0x422f35=>0x11172e,0x824431=>0x362b48,0xb9693b=>0x583951,0xedab56=>0x9d6062,
            0x8e3931=>0x422236,0xc64e33=>0x70334a,0xffd286=>0xa17b76,
            0xfff9cd or 0xffe055 or 0xffcc53=>0xffeb9a,0xffe6a1=>0xffb358,
            0xf7a641=>0xf17432,0xf88642=>0xd05d39,
            _ when g>r && b>r=>Rgb(6+r/3,9+g*2/5,25+b*3/5),
            _ when g>r=>Rgb(3+r/4,11+g*2/5,31+(b+g)/5),
            _ when r>g*1.35=>Rgb(r*9/20,g/3+9,23+b/2+r/11),
            _=>Rgb(3+(r*2+b)/7,5+(g*3+b)/9,23+(r+3*b)/7)
        };
    }
}
