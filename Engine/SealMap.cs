namespace LabyrinthOfAncients.Engine;

// Footprints are shared by the overworld renderer, manual movement, approach
// routing, bear movement and spawn recovery. Water/void is never a tile of road.
internal static class SealMap
{
    internal const string Sky="Рай", Forge="Ад";
    internal const int Width=29,Height=21;
    internal static readonly Landmark[] Sights=
    [
        new("Долина",168,23,"stair","Звонница Ирдена"),
        new(Sky,4,15,"skyBack","Лестница в Ирден"),
        new(Sky,11,9,"choir","Галерея ветра"),
        new(Sky,19,8,"glass","Замок витража"),
        new(Sky,24,5,"prism","Сад призм"),
        new(Forge,24,14,"fireBack","Подъёмник в штольню"),
        new(Forge,17,12,"kiln","Литейная"),
        new(Forge,9,11,"valves","Клапаны Тартара"),
        new(Forge,5,5,"ember","Жерло"),
        new(Chronicle.Sanctuary,14,17,"belowBack","Лестница на Старую площадь"),
        new(Chronicle.Sanctuary,14,11,"circle","Ритуальный круг"),
        new(Chronicle.Sanctuary,9,8,"watchman","Четвёртый фонарь"),
        new(Chronicle.Sanctuary,14,4,"heart","Дверь Сердца")
    ];

    internal static bool IsInner(string region) => region is Sky or Forge or Chronicle.Sanctuary;
    internal static char Terrain(string region,int x,int y)
    {
        if(x<1 || y<1 || x>=Width-1 || y>=Height-1) return '~';
        bool Court(int cx,int cy,int rx,int ry) =>
            Math.Abs(x-cx)<=rx && Math.Abs(y-cy)<=ry && Math.Abs(x-cx)+Math.Abs(y-cy)<rx+ry;
        if(region==Sky)
        {
            if((x,y) is (4,13) or (8,7) or (14,7) or (18,5) or (21,11) or (26,7)) return '#';
            if(Court(5,15,3,2) || Court(11,9,4,3) || Court(20,8,3,4) || Court(24,5,3,3)) return 'p';
            if(x is >=7 and <=10 && y is >=12 and <=15 || y is 8 or 9 && x is >=15 and <=18) return 'b';
            return '~';
        }
        if(region==Forge)
        {
            if((x,y) is (25,12) or (20,10) or (17,15) or (14,13) or (11,9) or (3,7) or (8,4)) return '#';
            if(Court(23,14,3,3) || Court(17,12,3,3) || Court(9,11,3,3) || Court(5,5,3,3)) return 'p';
            if(x is >=11 and <=16 && y is 10 or 11 || x is 6 or 7 && y is >=6 and <=12) return 'b';
            return '~';
        }
        if((x,y) is (8,11) or (20,11) or (10,6) or (18,6) or (11,15) or (17,15)) return '#';
        if(Court(14,10,7,5) || Court(14,4,3,2) || Court(14,17,3,2)) return 'p';
        return '~';
    }

    internal static bool Locked(Chronicle story, int x,int y) => story.Region switch
    {
        Sky=>x>=16 && !story.Has("choir.free") || x>=22 && y<=7 && !story.Has("glass.open"),
        Forge=>x<=13 && !story.Has("foundry.free") || y<=7 && !story.Has("valves.open"),
        Chronicle.Sanctuary=>y<=5 && !story.Has("circle.ready"),
        _=>false
    };

    internal static string Obstacle(Chronicle story) => story.Region switch
    {
        Sky=>story.Has("choir.free") ? "Поверни руны витража на средней террасе." : "Сначала пройди Галерею ветра.",
        Forge=>story.Has("foundry.free") ? "Снизь давление у клапанов." : "Смотритель запер мост. Иди в Литейную.",
        _=>"Сначала восстанови круг у трёх печатей."
    };
}
