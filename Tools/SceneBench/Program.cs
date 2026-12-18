using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        if(args is ["--weapons",var sheetPath])
        {
            PoseSheet.Weapons(sheetPath);
            return;
        }
        if(args is ["--poses",var imagePath])
        {
            PoseSheet.Check(imagePath);
            return;
        }
        if(args is ["--icon",var output])
        {
            var art=new VelisArt(32,32);
            art.BellBadge();
            var image=art.Image();
            var encoder=new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using var png=new MemoryStream();
            encoder.Save(png);
            using var ico=new BinaryWriter(File.Create(output));
            ico.Write((ushort)0); ico.Write((ushort)1); ico.Write((ushort)1);
            ico.Write((byte)image.PixelWidth); ico.Write((byte)image.PixelHeight);
            ico.Write((ushort)0); ico.Write((ushort)1); ico.Write((ushort)32);
            ico.Write((int)png.Length); ico.Write(22); ico.Write(png.ToArray());
            return;
        }
        TestFloorCoverage();
        foreach (var biome in Enum.GetValues<BiomeType>())
        {
            var rng = new Random(117);
            var hero = new DruidHero();
            var combat = new CombatEngine(hero);
            var enemies = new List<EnemyBase> { EnemyFactory.CreateMob(EnemyType.BoneHoplite, 0), EnemyFactory.CreateMob(EnemyType.ChthonicArcher, 0) };
            if (biome is not BiomeType.Training and not BiomeType.ForgottenCatacombs)
                enemies = EnemyRoster.ForBiome(biome).Take(3).Select(k => EnemyFactory.CreateMob(k, 5)).ToList();
            combat.InitializeRoom(biome, enemies, hero, 1, rng);
            var canvas = new Canvas {
                Width = args.Length >= 3 ? int.Parse(args[1]) : 960,
                Height = args.Length >= 3 ? int.Parse(args[2]) : 640
            };
            var size = new Size(canvas.Width, canvas.Height);
            canvas.Measure(size);
            canvas.Arrange(new Rect(size));
            var renderer = new IsometricRenderer();
            renderer.UpdateOrigin(combat.Grid, size.Width, size.Height);
            var cpu = new List<double>();
            var logic = new List<double>();
            long allocated = 0;
            for (int i = 0; i < 145; i++)
            {
                long start = Stopwatch.GetTimestamp();
                long bytes = GC.GetAllocatedBytesForCurrentThread();
                combat.AdvanceRealtime(TimeSpan.FromSeconds(1.0/60), rng);
                long draw = Stopwatch.GetTimestamp();
                renderer.Render(canvas, combat, biome, null, null, null, Array.Empty<ActiveVisualEffect>(), false, true);
                canvas.UpdateLayout();
                if (i >= 25)
                {
                    cpu.Add(Stopwatch.GetElapsedTime(draw).TotalMilliseconds);
                    logic.Add(Stopwatch.GetElapsedTime(start,draw).TotalMilliseconds);
                    allocated += GC.GetAllocatedBytesForCurrentThread() - bytes;
                }
            }
            cpu.Sort();
            logic.Sort();
            Console.WriteLine($"{biome}: UI median {cpu[60]:F2} ms p95 {cpu[113]:F2} ms; logic p95 {logic[113]:F2} ms; {allocated/120} bytes/frame");
            if (args.Length == 0) continue;
            Directory.CreateDirectory(args[0]);
            var bitmap = new RenderTargetBitmap((int)size.Width,(int)size.Height,96,96,PixelFormats.Pbgra32);
            bitmap.Render(canvas);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var stream = File.Create(Path.Combine(args[0], biome + ".png"));
            encoder.Save(stream);
        }
    }

    private static void TestFloorCoverage()
    {
        var grid=new GridManager(12,12);
        int layouts=0,cameras=0,samples=0;
        foreach(var biome in Enum.GetValues<BiomeType>())
        for(int plan=0;plan<4;plan++)
        foreach(bool mirror in new[]{false,true})
        {
            grid.ApplyLayout(plan,mirror);
            layouts++;
            foreach(var (w,h,ox,oy) in new[]{(400,260,200,30),(247,149,48,-15),(236,121,199,-45)})
            {
                var art=new VelisArt(w,h);
                art.HallFloor(grid,biome,ox,oy);
                int[] pixels=new int[w*h];
                art.Image().CopyPixels(pixels,w*4,0);
                grid.TileWidth=32;grid.TileHeight=16;
                grid.OriginX=ox;grid.OriginY=oy;
                int painted=0;
                for(int y=0;y<h;y++)
                for(int x=0;x<w;x++)
                {
                    // The inverse used for clicks must agree at every pixel centre.
                    var cell=grid.ScreenToGrid(x+.5,y+.5);
                    bool floor=cell is { } p && grid.HasSurface(p.X,p.Y);
                    bool visible=(pixels[x+y*w]>>24)!=0;
                    if(visible!=floor) throw new Exception($"Floor leak/gap {biome}, plan={plan}, mirror={mirror}, sample {x},{y}, cell {cell}");
                    if(visible) painted++;
                    samples++;
                }
                if(w==400 && painted!=256*grid.Tiles.Cast<GridTile>().Count(t=>grid.HasSurface(t.X,t.Y)))
                    throw new Exception("Incomplete floor diamond");
            }
            var renderer=new IsometricRenderer();
            foreach(var (w,h,z,dx,dy) in new[]{(952,590,.72,-156.25,24.7),(1340,745,1d,0d,0d),(1780,919,1.55,214.75,-119.4)})
            {
                renderer.ZoomBy(z-renderer.Zoom);
                renderer.ResetPan();renderer.PanBy(dx,dy);
                renderer.UpdateOrigin(grid,w,h);
                var clip=renderer.SurfaceClip(grid);
                foreach(var tile in grid.Tiles)
                foreach(var bias in new[]{-.47,0,.47})
                {
                    var point=grid.GridToScreen(tile.X+bias,tile.Y-bias);
                    if(clip.FillContains(point)!=grid.HasSurface(tile.X,tile.Y))
                        throw new Exception($"Floor clip at {point} plan {plan}, mirrored {mirror}, zoom {z}");
                }
                cameras++;
            }
        }
        Console.WriteLine($"Floor coverage OK: {layouts} layouts, {samples} native pixel samples, {cameras} camera projections.");
    }
}
