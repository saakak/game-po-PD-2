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
            if(kind==EnemyType.GraveWalker) return Draw(30,25,a=>a.Walker(pose));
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
        Actor(key=="party-0"?"Мечник":"Друид",pose<3?pose:0,descentPose:pose);
        if(key=="party-0")return;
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
        switch(kind)
        {
            case EnemyType.Highwayman: case EnemyType.Poacher:
                Outlaw(kind==EnemyType.Poacher,pose); break;
            case EnemyType.ChthonicArcher: case EnemyType.HaloArcher:
                Marksman(kind==EnemyType.HaloArcher,pose); break;
            case EnemyType.CursedKnight: case EnemyType.BoneHoplite: case EnemyType.FallenSentinel:
                Legionary(kind,pose); break;
            case EnemyType.OssuaryCaller: case EnemyType.CinderMage:
            case EnemyType.TartarusPriest: case EnemyType.DuskSeraph:
                Magus(kind,pose); break;
            case EnemyType.MineWarden: case EnemyType.IronReaver:
                Breaker(kind==EnemyType.IronReaver,pose); break;
            case EnemyType.LavaGolem: case EnemyType.StoneColossus:
                Titan(kind==EnemyType.LavaGolem,pose); break;
            case EnemyType.GorgonSnake: Viper(pose); break;
            case EnemyType.ShadowHound: Hound(13,13,pose); break;
            case EnemyType.EchoWraith: Spirit(pose); break;
            case EnemyType.EmberImp: Fireling(pose); break;
            case EnemyType.BusinessCreep: Smuggler(pose); break;
            case EnemyType.GraveWalker: Walker(pose); break;
            default: throw new ArgumentOutOfRangeException(nameof(kind));
        }
    }

    private void Hound(int x,int y,int pose)
    {
        bool wind=pose==3,hit=pose==4;
        int u=x+(hit?1:0),v=y+(wind?2:0);
        for(int i=0;i<4;i++)
        {
            int k=u-9+i%2*12+i/2*4;
            int lift=pose==1+i%2?2:0;
            Box(k,y+6-lift,5,8,SteelDeep,Abyss);
            Bar(k+1,y+11-lift,4,2,SteelMid);Bar(k+3,y+11-lift,2,1,SteelFlash);
        }
        Stamp(u-13,v-6,[
            "...00................",
            "..0310...............",
            ".03210......000000...",
            "032100....012332210..",
            "0211000000123222210..",
            "01122233223322212110.",
            ".0123322222111111110.",
            "..012222111111111110.",
            "...0111101111111110..",
            "...0112111111212110..",
            "....01111001111110...",
            ".....0010..000000...."],[Abyss,SteelDeep,SteelMid,0x927c9f]);
        Ray(u-1,v+2,5,7,Wine,3);Ray(u,v+2,5,7,Ruby);
        WolfMuzzle(u+6,v-3,pose,SteelDeep,SteelMid,Sun);
        Emblem(u+5,v+6,Sun);
    }

    private void WolfMuzzle(int x,int y,int pose,int fur,int edge,int eye)
    {
        Stamp(x-8,y-7,[
            ".00..........00.",
            ".030........030.",
            ".03300000000330.",
            ".02112232221120.",
            "..0123322222110.",
            ".012322111122210",
            ".012100011000110",
            "0121005500055010",
            "0122100500050010",
            ".01110133333110.",
            ".01102321111230.",
            "..0101110000110.",
            "...00140111040..",
            ".....01002010...",
            "......000000...."],[Abyss,fur,edge,0xb7a3a5,Cream,eye]);
        if(pose is 3 or 4)
        {
            Bar(x-3,y+5,9,3,Abyss);Bar(x-2,y+7,7,1,Wine);
            for(int i=-2;i<=4;i+=6)Bar(x+i,y+5,1,2,Gleam);
            Bar(x,y+6,3,1,Ruby);
        }
    }

    private void Overlord(BossType boss,int pose)
    {
        switch(boss)
        {
            case BossType.AbyssMinotaur: BullKeeper(pose);break;
            case BossType.Cerberus: KennelKeeper(pose);break;
            case BossType.GorgonEuryale: CoilKeeper(pose);break;
            case BossType.ChronosTimeWeaver: TimeKeeper(pose);break;
            default: throw new ArgumentOutOfRangeException(nameof(boss));
        }
    }
}
