namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    // Measurements on the smith's 140 × 46 canvas, from the crossguard.
    // The small sprites use the same sweep, curve and blade profile.
    private readonly record struct WeaponPattern(int Reach,int Guard,int Sweep,int Curve=0,bool Winged=false)
    {
        internal int Offset(double t)=>(int)Math.Round(Curve*t*t*t);
    }

    private static WeaponPattern PatternFor(string id)=>id switch
    {
        "starter"=>new(60,11,0),
        "leta"=>new(72,14,6),
        "ore"=>new(75,16,-6),
        "steel"=>new(90,11,3),
        "dawn"=>new(80,14,10,-9),
        "twin"=>new(84,15,7,Winged:true),
        "echo"=>new(89,15,10,Winged:true),
        "vigil"=>new(82,17,-3,Winged:true),
        "brand"=>new(81,14,-7,-3,true),
        "abysmal"=>new(85,16,9,3,true),
        "watchfire"=>new(84,16,4,Winged:true),
        "moonbow"=>new(92,16,11,-6,true),
        "redsky"=>new(92,17,-5,-4,true),
        "zenith"=>new(92,18,8,Winged:true),
        _=>new(80,13,3)
    };

    // Half-width at a station along the unshortened blade. The final taper
    // is applied separately so even a short, receding tip gets a sharp point.
    private static int BladeRadius(string id,int i)=>id switch
    {
        "starter"=>i<10?5:i is 24 or 25 or 42?3:4,
        "ore"=>i<14?9:i<51?7:Math.Max(1,9-(i-51)/3),
        "steel"=>i<12?6-i/3:3,
        "leta"=>i<12 || i is >47 and <56?6:4,
        "dawn"=>i<12?6:i<36?4:i<65?6:5,
        "twin"=>i<15?9:7,
        "echo"=>5+(int)Math.Round(1.7*Math.Sin(i*.21)),
        "vigil"=>i<18?8:i<25?6:5,
        "brand"=>i<12?8:i is >18 and <64?7-i%14/4:5,
        "abysmal"=>6+(int)Math.Round(2*Math.Sin(i*.18)),
        "watchfire"=>i<10?9:i<22?7:i is >48 and <63?6:4,
        "moonbow"=>i<16?7:i is >40 and <68?6:4,
        "redsky"=>i<15?8:i is >20 and <65 && i%15<5?7:5,
        "zenith"=>i<15?9:i<22?7:i is >50 and <69?7:5,
        _=>i<13?6:4
    };

    private static int Alloy(int a,int b)=>((a&0xfefefe)+(b&0xfefefe))>>1;

    private readonly record struct WeaponMetal(int Light,int Metal,int Shade,int Gold,int Jewel)
    {
        internal int Rim=>Alloy(Gold,0x70342e);
        internal int Dark=>Alloy(Shade,0x24172f);
        internal int Glint=>Alloy(Light,Metal);
    }
}
