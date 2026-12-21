#nullable disable
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

internal sealed partial class FieldChecks
{
    // Review the actual cached WPF frames at an integer zoom on two values
    // of ground. The sheet is a QA output, never a game resource.
    private void FoeSprites()
    {
        var renderer=(IsometricRenderer)get("renderer");
        var keys=Enum.GetValues<EnemyType>().Select(k=>$"foe-{(int)k}")
            .Concat(Enum.GetValues<BossType>().Where(k=>k!=BossType.None).Select(k=>$"chief-{(int)k}")).ToArray();
        string dir=Environment.GetCommandLineArgs()[1];
        var duplicates=new List<string>();var flat=new List<string>();
        var idle=new HashSet<string>();
        static string Signature(BitmapSource b)
        {
            byte[] p=new byte[b.PixelWidth*b.PixelHeight*4];b.CopyPixels(p,b.PixelWidth*4,0);
            int visible=0;
            for(int i=3;i<p.Length;i+=4)
            {
                if(p[i]==255)visible++;
                else if(p[i]!=0)throw new Exception("Stray alpha pixel");
            }
            if(visible<90)throw new Exception("Incomplete silhouette");
            return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(p));
        }
        foreach(var key in keys)
        {
            var poses=Enumerable.Range(0,5).Select(i=>renderer.ExampleSprite(key,i)).ToArray();
            Test(poses.All(b=>b.IsFrozen && b.PixelWidth==poses[0].PixelWidth && b.PixelHeight==poses[0].PixelHeight)
                && poses[3]==renderer.ExampleSprite(key,3),"cached pose "+key);
            if(!idle.Add(Signature(poses[0])))duplicates.Add(key);
            if(new[]{0,3,4}.Select(i=>Signature(poses[i])).Distinct().Count()!=3)flat.Add(key);
        }
        void Sheet(string name,List<BitmapSource> list,int columns,int scale,bool dark)
        {
            int pitch=44*scale,rowHeight=40*scale,width=columns*pitch,height=(list.Count+columns-1)/columns*rowHeight;
            int ground=unchecked((int)(dark?0xff392c41:0xffdec697));
            int[] canvas=Enumerable.Repeat(ground,width*height).ToArray();
            for(int i=0;i<list.Count;i++)
            {
                var b=list[i];
                int x=i%columns*pitch+(pitch-b.PixelWidth*scale)/2;
                int y=i/columns*rowHeight+(38-b.PixelHeight)*scale;
                var src=new int[b.PixelWidth*b.PixelHeight];
                b.CopyPixels(src,b.PixelWidth*4,0);
                for(int v=0;v<b.PixelHeight;v++)
                for(int u=0;u<b.PixelWidth;u++)
                {
                    int c=src[u+v*b.PixelWidth];
                    if(c==0)continue;
                    for(int j=0;j<scale;j++)
                        Array.Fill(canvas,c,(y+v*scale+j)*width+x+u*scale,scale);
                }
            }
            var frame=BitmapSource.Create(width,height,96,96,PixelFormats.Bgra32,null,canvas,width*4);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(frame));
            using var file=File.Create(Path.Combine(dir,name+".png"));encoder.Save(file);
        }
        Sheet("company",keys.Select(k=>renderer.ExampleSprite(k)).ToList(),5,4,true);
        Sheet("intent",keys.Select(k=>renderer.ExampleSprite(k,3)).ToList(),5,4,false);
        Sheet("release",keys.Select(k=>renderer.ExampleSprite(k,4)).ToList(),5,3,true);
        var guests=new List<BitmapSource>();
        void Special(string name,int w,int h,Action<VelisArt,int,bool> draw)
        {
            foreach(bool second in new[]{false,true})
            {
                var frames=new HashSet<string>();
                foreach(int pose in new[]{0,3,4})
                {
                    var a=new VelisArt(w,h);
                    draw(a,pose,second);
                    var frame=a.Image();
                    if(!second)guests.Add(frame);
                    if(!frames.Add(Signature(frame)))flat.Add($"{name}/{second}");
                }
            }
        }
        foreach(var e in Excursion.Events)
            Special(e.Id.ToString(),32,30,(a,p,r)=>a.RoadOpponent(e,p,r));
        foreach(var seal in Enum.GetValues<SealRoom>().Where(s=>s!=SealRoom.None))
            Special(seal.ToString(),40,36,(a,p,r)=>a.VaultFoe(seal,p,r));
        for(int d=1;d<=3;d++)
            Special($"depth {d}",d==3?40:32,d==3?34:28,(a,p,r)=>a.ShaftFoe(d,p,r));
        Sheet("specialists",guests,6,3,true);
        Test(duplicates.Count==0 && flat.Count==0,$"duplicate: {string.Join(",",duplicates)} / static: {string.Join(",",flat)}");
    }
}
