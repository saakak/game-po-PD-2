using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.UI;

// Fixed atlas coordinates. All numbers, labels, fills and input are live WPF
// elements. The artwork contains no baked-in text or progress.
public static class HudArt
{
    private static BitmapImage Load(string name)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.UriSource = new Uri($"pack://application:,,,/Assets/Visuals/Interface/{name}.png");
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    private static BitmapSource Sprite(BitmapSource source, int x, int y, int width, int height)
    {
        var sprite = new CroppedBitmap(source, new Int32Rect(x, y, width, height));
        sprite.Freeze();
        return sprite;
    }

    private static readonly BitmapImage Main = Load("velis-hud");
    private static readonly BitmapImage Controls = Load("velis-controls");
    private static readonly BitmapImage Gear = Load("velis-gear");
    public static ImageSource Bag { get; } = Sprite(Main, 18, 563, 364, 389);
    public static ImageSource Book { get; } = Sprite(Main, 400, 563, 364, 389);
    public static ImageSource Settings { get; } = Sprite(Main, 777, 563, 364, 389);
    public static ImageSource Heart { get; } = Sprite(Main, 1156, 563, 364, 389);

    private static BitmapSource Control(int i) => Sprite(Controls, i%4*443 + 14, i/4*444, 418, 440);
    public static ImageSource Shield { get; } = Control(0);
    public static ImageSource Paw { get; } = Control(1);
    public static ImageSource Hook { get; } = Control(2);
    public static ImageSource Rune { get; } = Control(3);
    public static ImageSource Coins { get; } = Control(4);
    public static ImageSource Energy { get; } = Control(5);
    public static ImageSource Clock { get; } = Control(6);
    public static ImageSource Steps { get; } = Control(7);
    public static ImageSource Map { get; } = Wayfinding(false);
    public static ImageSource Ship { get; } = Wayfinding(true);
    private static BitmapSource Wayfinding(bool ship)
    {
        var art=new VelisArt(24,24);
        if(ship)art.SailingMark();
        else art.PocketMap();
        return art.Image();
    }

    private static BitmapSource Equipment(int i) => Sprite(Gear,i%4*362+4,i/4*362,354,362);
    public static ImageSource Sword { get; } = Equipment(0);
    public static ImageSource Armour { get; } = Equipment(1);
    public static ImageSource Forge { get; } = Equipment(2);
    public static ImageSource Potion { get; } = Equipment(3);
    public static ImageSource Order { get; } = Equipment(4);
    public static ImageSource Crown { get; } = Equipment(5);
    public static ImageSource Skull { get; } = Equipment(6);
    public static ImageSource Bell { get; } = Equipment(7);
    public static ImageSource Soul { get; } = Equipment(8);
    public static ImageSource Chest { get; } = Equipment(9);
    public static ImageSource House { get; } = Equipment(10);
    public static ImageSource Lyre { get; } = Equipment(11);

    private static readonly BitmapImage Arcana = Load("velis-arcana");
    private static readonly ImageSource[] Spells = Enumerable.Range(0,16)
        .Select(i=>Sprite(Arcana,15+i%4*308,12+i/4*305,302,300)).ToArray();

    public static ImageSource Relic(ArtifactId id) => id switch
    {
        ArtifactId.AresBlade => Sword,
        ArtifactId.GorgonCarapace => Armour,
        ArtifactId.HermesBoots => Steps,
        ArtifactId.CerberusFang => Spells[0],
        ArtifactId.OracleOrb => Spells[1],
        ArtifactId.LifeAmulet => Heart,
        ArtifactId.Quartz => Spells[2],
        ArtifactId.CopperBand => Spells[3],
        ArtifactId.MossCharm => Spells[4],
        ArtifactId.JadeSeal => Spells[5],
        ArtifactId.EchoPrism => Spells[6],
        ArtifactId.Bloodedge => Spells[7],
        ArtifactId.PilgrimBoots => Spells[8],
        _ => Chest
    };

    public static ImageSource Skill(HeroClass hero,string key) => (hero,key) switch
    {
        (HeroClass.Swordsman, "Q") => Sword,
        (HeroClass.Swordsman, "W") => Shield,
        (HeroClass.Swordsman, "E") => Spells[9],
        (HeroClass.Druid, "Q") => Paw,
        (HeroClass.Druid, "W") => Spells[10],
        (HeroClass.Druid, "R") => Spells[11],
        (HeroClass.Druid, "E") => Spells[15],
        (HeroClass.AbyssOracle, "Q") => Spells[12],
        (HeroClass.AbyssOracle, "W") => Spells[13],
        (HeroClass.AbyssOracle, "E") => Spells[14],
        _ => Rune
    };

    private static BitmapSource[] Slices(int left, int top, int width, int height, int cap) =>
    [
        Sprite(Main, left, top, cap, height),
        Sprite(Main, left+cap, top, width-2*cap, height),
        Sprite(Main, left+width-cap, top, cap, height)
    ];

    internal static readonly BitmapSource[] Panel = Slices(22, 57, 1492, 276, 222);
    internal static readonly BitmapSource[] Ribbon = Slices(10, 401, 1516, 100, 103);
}

public sealed class HudPlate : Grid
{
    public bool Ribbon { get; set; }
    protected override void OnRender(DrawingContext dc)
    {
        var slices = Ribbon ? HudArt.Ribbon : HudArt.Panel;
        double w = ActualWidth, h = ActualHeight;
        if (w < 4 || h < 4) return;
        // Only the straight part stretches. Gems and corners keep their proportions.
        double cap = Math.Min(Math.Floor(w/3), Math.Round(h*slices[0].PixelWidth/slices[0].PixelHeight));
        dc.DrawImage(slices[1], new Rect(cap-1, 0, w-2*cap+2, h));
        dc.DrawImage(slices[0], new Rect(0, 0, cap, h));
        dc.DrawImage(slices[2], new Rect(w-cap, 0, cap, h));
        base.OnRender(dc);
    }
}
