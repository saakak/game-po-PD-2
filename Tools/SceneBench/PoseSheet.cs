using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients;
using LabyrinthOfAncients.UI;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using static LabyrinthOfAncients.HeroAct;

internal static class PoseSheet
{
    internal static void Weapons(string path)
    {
        const int sw=VelisArt.PoseWidth,sh=VelisArt.PoseHeight,s=4;
        (string Name,HeroAct[] Actions)[] roles=[
            ("Мечник",[Rest,Walk,Slash,Guard,Bash,Hurt]),
            ("Друид",[Rest,Walk,Thorn,Call,Rush,Roar,Hurt]),
            ("Крюкарь",[Rest,Walk,Pull,Shoot,Spring,Hurt])
        ];
        var items=new List<string?>{null,"starter","basic"};
        items.AddRange(Outfitting.Plans.Concat(Treasury.Legends).Where(x=>x.Slot==Chronicle.WeaponSlot).Select(x=>x.Id));
        string?[] examples=["starter","steel","echo","moonbow","redsky","zenith"];
        int width=examples.Length*sw*s,height=roles.Length*sh*s;
        var sheet=new int[width*height];
        var a=new int[sw*sh];var b=new int[sw*sh];
        int total=0,portraits=0;
        const int pw=VelisArt.PortraitWidth,ph=VelisArt.PortraitHeight;
        var face=new int[pw*ph];var pose=new int[sw*sh];
        for(int r=0;r<roles.Length;r++)
        {
            var (hero,acts)=roles[r];
            var unique=new HashSet<string>();
            foreach(string? item in items)
            foreach(var act in acts)
            for(int frame=0;frame<9;frame++)
            {
                var cell=VelisArt.Fighter(hero,0,act,frame,weapon:item);
                cell.CopyPixels(a,sw*4,0);
                VelisArt.Fighter(hero,0,act,frame,true,weapon:item).CopyPixels(b,sw*4,0);
                for(int p=0;p<a.Length;p++)
                {
                    int x=p%sw,y=p/sw;
                    if(a[p]!=b[y*sw+sw-1-x])throw new Exception("Reflection shifted");
                    if(a[p]!=0 && (x==0 || x==sw-1 || y==0 || y==sh-1))
                        throw new Exception($"Touches frame {hero}/{item}/{act}/{frame} ({x},{y})");
                }
                total+=2;
                if(act!=Rest || frame!=0)continue;
                if(!unique.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan())))))
                    throw new Exception($"Duplicate weapon: {hero}/{item}");
                if(item!=null)
                for(int stage=0;stage<=(hero=="Мечник"?4:0);stage++)
                {
                    var icon=new VelisArt(pw,ph);
                    icon.Portrait(hero,stage,item);
                    icon.Image().CopyPixels(face,pw*4,0);
                    VelisArt.Fighter(hero,stage,Rest,0,weapon:item).CopyPixels(pose,sw*4,0);
                    for(int i=0;i<pose.Length;i++)
                    {
                        int x=i%sw-(VelisArt.FootX-20),y=i/sw-(VelisArt.FootY-25);
                        int pixel=(uint)x<pw && (uint)y<ph?face[y*pw+x]:0;
                        if(pose[i]!=pixel)throw new Exception($"Portrait cropped: {hero}/{item}/{stage} ({x},{y})");
                    }
                    portraits++;
                }
                int col=Array.IndexOf(examples,item);
                if(col<0)continue;
                int left=col*sw*s,top=r*sh*s;
                int backdrop=unchecked((int)((r+col)%2==0?0xff25354c:0xff33485d));
                for(int y=0;y<sh*s;y++)
                for(int x=0;x<sw*s;x++)
                {
                    int c=a[y/s*sw+x/s];
                    sheet[(top+y)*width+left+x]=c==0?backdrop:c;
                }
            }
        }
        var result=BitmapSource.Create(width,height,96,96,PixelFormats.Bgra32,null,sheet,width*4);
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(result));
        using var output=File.Create(path);
        encoder.Save(output);
        Console.WriteLine($"{items.Count} loadouts × 3 roles, {total} frames checked against edges and mirroring, {portraits} portraits checked against idle frames.");
    }

    internal static void Check(string path)
    {
        // Exercise near the upper edge where clamping two overlapping HP bars
        // used to put one directly on top of the other.
        foreach(int width in new[]{320,960,1920})
        {
            var boxes=new List<Rect>();
            for(int i=0;i<20;i++)
            {
                var desired=new Rect(i%2==0?width-24:-10,4+i%7,i%3==0?88:36,i%2==0?21:33);
                var actual=IsometricRenderer.PlaceReadout(boxes,desired,width);
                if(actual.Left<0 || actual.Right>width || actual.Top<0 || boxes.Any(x=>x.IntersectsWith(actual)))
                    throw new Exception($"Overlapping numbers at {width}");
                boxes.Add(actual);
            }
        }
        var first=new TurnMotion.Track(new(1,1),[new(1,2),new(2,2)],0,200,null,0);
        var next=new TurnMotion.Track(new(2,2),[new(2,3)],0,135,first,36);
        if(first.At(36)!=next.At(0))throw new Exception("Jump on quick input");
        for(int ms=0;ms<136;ms++)
        {
            var p=next.At(ms);
            if(p.X!=1 && p.X!=2 && p.Y!=2)throw new Exception("Cut a corner");
        }
        if(next.At(135)!=new Point(2,3) || next.Crossed(new GridPosition(1,2))<=0)
            throw new Exception("Track did not cross the trap cell");
        Console.WriteLine("60 labels at three widths and interrupted path without corner cuts passed");
        (string Hero,HeroAct[] Acts)[] roles=[
            ("Мечник",[Rest,Walk,Slash,Guard,Bash,Dragon,Breath,Hurt]),
            ("Крюкарь",[Walk,Shoot,Pull,Spring,Hurt]),
            ("Друид",[Walk,Thorn,Call,Rush,Roar,Rise,Hurt]),
            ("Оракул",[Walk,Orb,Frost,Volt,Fire,Spell,Hurt])
        ];
        const int sw=VelisArt.PoseWidth,sh=VelisArt.PoseHeight;
        int n=0,poses=0;
        var bad=new HashSet<string>();
        var paper=new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(paper,BitmapScalingMode.NearestNeighbor);
        using(var dc=paper.RenderOpen())
        {
            void Tile(BitmapSource image,int column)
            {
                int y=poses*sh*2,x=column*sw*2;
                dc.DrawRectangle((poses+column)%2==0?Brushes.DarkSlateGray:Brushes.SlateGray,null,new Rect(x,y,sw*2,sh*2));
                dc.DrawImage(image,new Rect(x+sw-image.PixelWidth,y+sh*2-2*image.PixelHeight,image.PixelWidth*2,image.PixelHeight*2));
            }
            foreach(var (hero,acts) in roles)
            foreach(var act in acts)
            {
                for(int stage=0;stage<=(hero=="Мечник"?4:0);stage++)
                {
                    var posesSeen=new HashSet<string>();
                    for(int i=0;i<9;i++)
                    {
                        bool dragon=act==Breath;
                        var sprite=VelisArt.Fighter(hero,stage,act,i,false,dragon);
                        if(stage==0)Tile(sprite,i);
                        if(!ReferenceEquals(sprite,VelisArt.Fighter(hero,stage,act,i,false,dragon)))throw new Exception("Uncached pose");
                        var px=new int[sw*sh];var mirrored=new int[px.Length];
                        sprite.CopyPixels(px,sw*4,0);
                        VelisArt.Fighter(hero,stage,act,i,true,dragon).CopyPixels(mirrored,sw*4,0);
                        for(int j=0;j<px.Length;j++)
                        {
                            int x=j%sw,y=j/sw;
                            if(px[j]!=mirrored[y*sw+sw-1-x])throw new Exception("Mirroring moved actor");
                            if(px[j]!=0 && (x==0||x==sw-1||y==0||y==sh-1))bad.Add($"{hero} {act} frame {i}");
                        }
                        posesSeen.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(px.AsSpan()))));
                        n+=2;
                    }
                    if(posesSeen.Count<4)bad.Add($"{hero} {act} only {posesSeen.Count} distinct poses");
                }
                poses++;
            }
            for(int stage=0;stage<=3;stage++)
            {
                var (w,h)=VelisArt.BearSize(stage);
                var bearPoses=new HashSet<string>();
                for(int i=0;i<=5;i++)
                {
                    var a=new VelisArt(w,h);
                    a.Morosh(stage,i);
                    var cel=a.Image();
                    Tile(cel,i);
                    byte[] pixels=new byte[w*h*4];
                    cel.CopyPixels(pixels,w*4,0);
                    if(!bearPoses.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(pixels))))
                        bad.Add($"Companion stage {stage} pose {i} repeated");
                }
                poses++;
            }
        }
        var bitmap=new RenderTargetBitmap(9*sw*2,poses*sh*2,96,96,PixelFormats.Pbgra32);
        bitmap.Render(paper);
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var output=File.Create(path);
        encoder.Save(output);
        Console.WriteLine($"{n} fighter cels checked, {poses} strips incl. four companion stages");
        if(bad.Count>0)throw new Exception("Cel bounds or repeated pose: "+string.Join(", ",bad));
    }
}
