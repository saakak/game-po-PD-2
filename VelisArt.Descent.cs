using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    internal static System.Windows.Media.Imaging.BitmapSource? Descent(string key)
    {
        static System.Windows.Media.Imaging.BitmapSource Draw(int width,int height,Action<VelisArt> paint)
        {
            var sprite=new VelisArt(width,height);paint(sprite);return sprite.Image();
        }
        int pose=0;
        int split=key.IndexOf("-pose-",StringComparison.Ordinal);
        if(split>=0)
        {
            int frame=key[^1]-'0';
            pose=frame+1;
            key=key[..split];
        }
        if(key.StartsWith("torch-")) return Draw(16,22,a=>a.Torch(key[^1]-'0'));
        if(key.StartsWith("quartz-")) return Draw(16,22,a=>a.CrystalLight(key[^1]-'0'));
        if(key.StartsWith("vent-")) return Draw(16,22,a=>a.FireVent(key[^1]-'0'));
        if(key.StartsWith("lamp-")) return Draw(16,22,a=>a.CelestialLamp(key[^1]-'0'));
        if(key.StartsWith("companion-"))
        {
            int stage=key[^1]-'0';
            var (width,height)=BearSize(stage);
            return Draw(width,height,a=>a.Morosh(stage,pose));
        }
        if(key.StartsWith("foe-"))
        {
            var kind=(EnemyType)int.Parse(key.AsSpan(4));
            if(kind==EnemyType.GraveWalker) return Draw(30,25,a=>a.Walker(pose>=3));
            return Draw(32,28,a=>a.Denizen(kind,pose));
        }
        if(key.StartsWith("chief-"))
            return Draw(40,36,a=>a.Overlord((BossType)int.Parse(key.AsSpan(6)),pose));
        return key switch {
            "props-0"=>Draw(22,18,a=>a.Chest()),
            "props-1"=>Draw(22,18,a=>{a.Chest();a.Box(1,0,20,10,Wood);a.Box(2,5,18,6,Abyss);a.Bar(4,4,14,2,Honey);}),
            "props-2" or "props-3"=>Draw(33,34,a=>a.Gate(key=="props-3")),
            "party-3"=>Draw(24,18,a=>a.Bear(pose)),
            "party-4"=>Draw(32,25,a=>a.Actor("courier",pose)),
            "party-0" or "party-1" or "party-2"=>Draw(32,25,a=>a.Traveller(key,pose)),
            _=>null
        };
    }

    private void Traveller(string key,int pose)
    {
        if(key=="party-2")
        {
            Hood(15,9,Cornflower,Lupine,0xc0fff0,pose);
            for(int i=0;i<2;i++)
            {
                Oval(6+i*18,16-i*(pose==3?6:1),3,3,Abyss);
                Oval(6+i*18,15-i*(pose==3?6:1),2,2,i==0?SeaLight:Sun);
            }
            return;
        }
        Actor(key=="party-0"?"Мечник":"Друид",pose<3?pose:0);
        if(key=="party-1")
        {
            Ray(24,20,2,-14,Ink,3);Ray(25,20,2,-14,Ochre);
            Branch(27,8,Lime,Deep);Bar(26,5,2,2,0xa0ffb3);
        }
        if(pose>=3)
        {
            int dx=pose==3?-3:8,dy=pose==3?-14:-2;
            Ray(21,17,dx,dy,Abyss,3);Ray(22,17,dx,dy,Chalk);
        }
    }

    private void Bear(int pose)
    {
        for(int i=0;i<4;i++)
        {
            int lift=pose is 1 or 2 && (pose+i)%2==0?2:0;
            Box(3+i*5,12-lift,4,6,Wood);
        }
        Oval(11,10,11,6,Ink);Oval(11,9,10,5,Wood);Oval(9,8,7,3,Oak);
        foreach(int x in new[]{10,20}){Oval(x,3,3,3,Ink);Oval(x,3,2,2,Ochre);}
        Box(8,3,16,11,Oak);Box(12,9,10,6,0xf5c281);
        foreach(int x in new[]{11,20})Bar(x,6,2,3,Abyss);
        Bar(15,10,4,2,Ink);Bar(14,4,5,2,Honey);
        if(pose==5)foreach(int x in new[]{11,20})Bar(x,6,2,2,Oak);
        if(pose is 3 or 4)
        {
            int px=pose==3?15:20,py=pose==3?9:13;
            Ray(11,12,px-13,py-10,Ink,5);Ray(12,13,px-13,py-10,Wood,3);
            Oval(px,py,3,3,Ink);Oval(px,py,2,2,Oak);
            for(int i=-1;i<=1;i++)Bar(px+1+Math.Abs(i),py+i*2,2,1,Cream);
        }
    }

    private void Hood(int x,int y,int cloth,int hem,int eyes,int pose,bool torso=false)
    {
        if(!torso)for(int k=0;k<2;k++) Box(x-6+k*7,y+9-(pose==k+1?2:0),6,7,Ink);
        for(int j=0;j<11;j++)
        {
            int r=5+j/3;
            Bar(x-r,y+3+j,2*r+1,1,Abyss);
            Bar(x-r+1,y+3+j,2*r-1,1,j>=9?hem:cloth);
            Bar(x-1,y+3+j,2,1,hem);
        }
        Oval(x,y,10,8,Abyss);Oval(x,y-1,9,7,cloth);Oval(x-1,y-2,7,6,hem);
        Box(x-8,y-2,17,8,Abyss,Abyss);Bar(x-6,y-3,13,2,Abyss);
        for(int i=-1;i<=1;i+=2)
        {
            Bar(x+4*i-1,y,3,3,eyes);Bar(x+4*i,y,1,2,Cream);
        }
        Box(x-2,y+5,5,5,Honey);Bar(x-1,y+6,3,2,eyes);
    }

    private void Denizen(EnemyType kind,int pose)
    {
        bool bow=kind is EnemyType.ChthonicArcher or EnemyType.HaloArcher;
        bool caster=kind is EnemyType.OssuaryCaller or EnemyType.CinderMage or EnemyType.TartarusPriest or EnemyType.DuskSeraph;
        bool ember=kind is EnemyType.EmberImp or EnemyType.CinderMage or EnemyType.IronReaver or EnemyType.LavaGolem;
        bool angel=kind is EnemyType.FallenSentinel or EnemyType.HaloArcher or EnemyType.TartarusPriest or EnemyType.StoneColossus or EnemyType.DuskSeraph;
        int cloth=angel?SeaShade:ember?Brick:bow?Wood:caster?Cornflower:Granite;
        int light=angel?Chalk:ember?0xb34a37:bow?Ochre:caster?Lupine:0xb4a6a6;
        int eye=angel?0x8bfaf6:ember?Sun:caster?0xe9a3ff:0xffbc5b;
        int hand=pose==3?9:pose==4?20:16;
        if(kind==EnemyType.BusinessCreep) {Actor("grocer",pose%3);Box(18,16,12,10,Ochre);Bar(22,17,3,7,Cream);return;}
        if(kind==EnemyType.GorgonSnake)
        {
            Oval(14,23,11,4,Abyss);Oval(14,22,10,3,Leaf);
            Ray(12,21,5,-12,Abyss,6);Ray(13,21,5,-12,Lime,3);
            Box(13,6,14,9,Leaf);Bar(21,8,3,3,Honey);Bar(23,13,8,1,Roof);return;
        }
        if(kind==EnemyType.ShadowHound) {Hound(13,13,pose);return;}
        if(kind==EnemyType.EchoWraith)
        {
            for(int j=-11;j<=11;j++)
            {
                int r=9-Math.Abs(j)*3/4;
                Bar(15-r,j+14,2*r+1,1,Granite);Bar(16-r,j+14,2*r-1,1,Lupine);
                Bar(16-r,j+14,r,1,SeaLight);
            }
            Box(10,11,12,6,Abyss);Bar(12,13,2,2,Cream);Bar(18,13,2,2,Cream);
            return;
        }
        if(angel || kind==EnemyType.EmberImp)
        {
            for(int s=-1;s<2;s+=2)
            for(int k=0;k<4;k++)
            {
                Ray(14+s*7,16+k,s*(7-k),-10+k*2,Granite,3);
                Ray(15+s*7,16+k,s*(7-k),-10+k*2,angel?Chalk:Roof,2);
            }
        }
        bool heavy=kind is EnemyType.LavaGolem or EnemyType.StoneColossus;
        if(heavy)
        {
            Box(4,6,23,18,cloth);Bar(6,7,19,4,light);
            for(int i=0;i<2;i++) { Box(i*20,11,11,15,Granite);Bar(2+20*i,12,7,4,light);Bar(3+20*i,17,2,6,eye); }
            Box(10,10,11,6,Abyss);Bar(12,12,7,2,eye);
            Ray(11,16,4,5,eye);Ray(19,16,-4,5,eye);
            Box(8,22,7,6,cloth);Box(16,22,7,6,cloth);
            return;
        }
        Hood(15,11,cloth,light,eye,pose);
        if(angel) {Oval(15,3,9,3,Ochre);Oval(15,2,8,2,Cream);Oval(15,2,5,1,Turquoise);}
        if(kind is EnemyType.BoneHoplite or EnemyType.CursedKnight or EnemyType.FallenSentinel)
        {
            Box(5,8,21,5,cloth);Bar(7,9,17,1,light);
            Box(12,1,6,12,light);Bar(14,2,2,9,Honey);
            Box(2,13,11,12,cloth);Bar(3,14,9,2,light);Bar(6,14,2,9,Honey);
            Ray(25,24,1,-20,Abyss,3);Ray(26,23,1,-19,Oak);Box(25,2,5,8,light);
            if(kind==EnemyType.CursedKnight) {Ray(14,1,-7,4,Brick,4);Bar(5,4,11,2,Roof);}
        }
        else if(bow)
        {
            Ray(23,6,6,9,Ink,2);Ray(23,24,6,-9,Ink,2);
            Ray(24,6,6,9,Honey);Ray(24,24,6,-9,Honey);
            Bar(23,7,1,17,Chalk);Bar(18,15,13,1,Chalk);
        }
        else if(caster)
        {
            Box(24,8,3,18,Ochre);Oval(25,hand-7,5,5,Ink);Oval(25,hand-8,4,4,eye);
            Bar(24,hand-10,2,3,Cream);
        }
        else if(kind is EnemyType.MineWarden or EnemyType.IronReaver)
        {
            Box(5,4,21,6,Stone);Box(12,3,7,7,Honey);Bar(14,4,3,3,Cream);
            Ray(21,23,5,-16,Wood,3);Box(20,5,12,kind==EnemyType.IronReaver?10:4,Stone);
            Bar(21,6,10,2,Chalk);
        }
        else if(ember) {Ray(8,7,-4,-6,Brick,3);Ray(20,7,4,-6,Brick,3);}
    }

    private void Hound(int x,int y,int step)
    {
        Box(x-9,y+3,17,9,Granite);Bar(x-7,y+9,4,5,Ink);Bar(x+3,y+8+(step&1),4,5,Ink);
        Ray(x-9,y+3,-4,-4,Granite,3);
        Box(x-3,y-6,14,14,Granite);Bar(x-2,y-9,3,5,Abyss);Bar(x+7,y-9,3,5,Abyss);
        Bar(x-1,y-2,3,2,Sun);Bar(x+6,y-2,3,2,Sun);Box(x+1,y+1,8,5,Slate);Bar(x+4,y+1,3,2,Abyss);
        Bar(x+2,y+5,2,2,Chalk);Bar(x+7,y+5,2,2,Chalk);
    }

    private void Overlord(BossType boss,int pose)
    {
        if(boss==BossType.Cerberus)
        {
            Hound(7,19,pose);Hound(24,19,pose);Hound(16,14,pose);
            Box(12,22,15,5,Brick);Box(16,21,7,7,Honey);return;
        }
        bool bull=boss==BossType.AbyssMinotaur,gorgon=boss==BossType.GorgonEuryale;
        int trim=bull?Roof:gorgon?Leaf:Cornflower;
        for(int i=0;i<2;i++)
        {
            Box(4+i*21,17,11,13,Granite);Box(4+i*21,22,11,4,Honey);
            Box(11+i*10,27,9,8,Abyss);
            if(bull)
            {
                int x=5+i*28;
                Box(x,2,4,13,Chalk);Box(5+i*20,10,12,6,Honey);
            }
            else if(gorgon)
            {
                for(int j=0;j<3;j++)
                {
                    int x=2+i*25+j*4;
                    Box(x,2+2*j,5,17,Leaf);Bar(x+1,3+j*2,2,2,Sun);
                }
            }
            else {Oval(6+i*27,10,6,7,Honey);Oval(6+i*27,10,4,5,Ink);Bar(6+i*27,6,1,5,Chalk);}
        }
        Hood(19,14,trim,bull?Ochre:gorgon?Lime:Lupine,Sun,pose);
        if(bull){Box(13,15,13,7,Oak);Oval(19,21,4,3,Honey);Oval(19,21,2,2,Ink);}
        else {Box(11,4,17,4,Honey);Box(16,1,7,8,Turquoise);}
    }
}
