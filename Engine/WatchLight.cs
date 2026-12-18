namespace LabyrinthOfAncients.Engine;

// The interaction point is on the path directly in front of the solid base.
// The two trail beacons use a narrower base than the garden landmarks.
internal sealed record WatchLight(Landmark Sign,int Width,string District,string Action,string Item,
    string Before,string Source,string Note)
{
    internal string Id=>Sign.Id;
    internal string Flag=>"light."+Id;
    internal Building Footing=>new(Sign.X,Sign.Y-1,Width,1);
    internal Building Side(int dir)=>new(Sign.X+dir*5,Sign.Y-1,Id=="dyeworks"?3:1,1);
    internal static readonly WatchLight[] All=[
        new(new("Долина",16,39,"hives","Пасека Ольмы"),3,"Велис · Медовый луг","Снять чехол с фонаря",Chronicle.Tonic,
            "Под яблонями пахнет дымком. На крышу большого улья надет мешок. Под ним что-то жужжит в такт колоколу.",
            "Пчёлы и первый удар",
            "На бирке Ольма записала время. Пчёлы вернулись в ульи среди ясного дня, за час до первого удара. В тёплой поилке до сих пор дрожат круги."),
        new(new("Долина",44,39,"names","Сад имён"),3,"Велис · Сад имён","Зажечь поминальный огонь","Медный лом",
            "На постаменте стоят пустые чашки. Под каждой выцарапано имя. Дождь залил лампаду, но запасной фитиль сухой.",
            "Чашка без имени",
            "Ветер с воды задувает все огни, кроме одного. Воск на безымянной чашке затёк снизу, сквозь камень. Под садом раньше шёл ход из архива к реке."),
        new(new("Долина",62,10,"coalpan","Караульная жаровня"),1,"Медный тракт · Северный берег","Раздуть угли","Уголь",
            "У северного моста стоит жаровня дозора. Дно ещё тёплое. На борту начерчен план стрельбы из бойниц.",
            "Сухой уголь",
            "Дозорный мелом отметил безопасный угол за колонной. За мостом, у арки склепа, он велел смотреть за луком, даже если копейщик уже рядом."),
        new(new("Долина",100,10,"dyeworks","Красильный двор"),3,"Тарва · Красильный двор","Вывесить сигнальное полотно","Полотно",
            "На верёвках сушатся ленты для кораблей. Одно полотно выцвело только с изнанки. На кромке нашито семь маленьких огоньков.",
            "Краска на ветру",
            "Краска пахнет йодом. Такими полосами в Тарве отмечали дома, где видели пропавших. Каждый вечер полосы стирали. К утру проступали новые имена."),
        new(new("Долина",143,39,"windpost","Ветряной указатель"),1,"Дорога рун · Южная тропа","Освободить стрелку","Железо",
            "Ржавая скоба мешает флюгеру повернуться. Под скобой клеймо мастеров горна.",
            "Ветер из штольни",
            "Ветер дует к морю, а медная стрелка тянется на запад. За рекой она указывает на Угольные своды. На обратной стороне выгравировано «После первого рыка уходи с креста»."),
        new(new("Долина",168,10,"spyglass","Звёздная труба"),3,"Ирден · Северная терраса","Навести трубу на башню","Кварц",
            "Сквозь мутный кварц видно два горизонта. Латунное кольцо поворачивается на один зубец.",
            "Второй горизонт",
            "В трубе виден весь город, перевёрнутый, как отражение. Только у звонницы есть тень и вверху, и внизу. На стекле тонкая риска ровно между ними."),
        new(new("Долина",168,39,"windharp","Арфа ветра"),3,"Ирден · Сад ветра","Отпустить струны","Янтарь",
            "Струны из стекла перевязаны лоскутом. Узел знакомый, таким же перевязывают лампы у западной заставы.",
            "Голос из камня",
            "Шесть струн звенят от ветра. Седьмая уходит в камень. От неё идёт низкий звук, и вслед за ним из-под города слышно, как кто-то берёт дыхание.")
    ];
    private static readonly Dictionary<string,WatchLight> Lookup=All.ToDictionary(p=>p.Id);
    internal static WatchLight? Find(string id)=>Lookup.GetValueOrDefault(id);

    internal static readonly (int X,int Y)[] Trees=[
        (6,40),(10,43),(21,42),(26,40),(29,44),
        (32,38),(34,42),(37,44),(40,37),(50,37),(53,41),(48,44),
        (87,7),(91,6),(97,6),(103,6),(109,7),(113,7),
        (154,7),(155,12),(164,6),(173,6),(177,8),(182,10),(185,7),
        (153,39),(156,43),(161,43),(170,44),(178,42),(181,38),(185,44)
    ];
    internal static readonly (int X,int Y,int Length)[] Rails=[
        (9,39,3),(20,39,2),(24,38,2),(34,38,3),(51,38,2),
        (90,8,2),(94,7,2),(110,8,3),(158,8,2),(174,9,2),(179,9,2),
        (157,39,3),(177,39,3)
    ];
    internal static readonly (int X,int Y)[] Seats=[(11,42),(39,39),(48,39),(92,7),(107,11),(157,9),(174,11),(164,42),(172,42)];
    private static readonly Dictionary<(int X,int Y),char> Ground=Build();

    private static Dictionary<(int X,int Y),char> Build()
    {
        var tiles=new Dictionary<(int,int),char>();
        foreach(var p in All)
        {
            var b=p.Footing;
            if(p.Width==1)
            {
                // Keep a small clearing in the forest on the walking side.
                for(int y=b.Front-1;y<=b.Front+3;y++)
                for(int x=b.X-2;x<=b.X+2;x++)tiles[(x,y)]='.';
            }
            for(int x=b.X-b.Width/2;x<=b.X+b.Width/2;x++)tiles[(x,b.Front)]='#';
            if(p.Width>1)
                foreach(int dir in new[]{-1,1})
                {
                    var side=p.Side(dir);
                    for(int x=side.X-side.Width/2;x<=side.X+side.Width/2;x++)tiles.Add((x,side.Front),'#');
                }
            tiles[(p.Sign.X,p.Sign.Y)]='=';
        }
        foreach(var xy in Trees)tiles.Add(xy,'t');
        foreach(var (x,y,n) in Rails)
            for(int i=0;i<n;i++)tiles.Add((x+i,y),'#');
        foreach(var (x,y) in Seats){tiles.Add((x,y),'#');tiles.Add((x+1,y),'#');}
        return tiles;
    }
    internal static bool Tile(int x,int y,out char kind)=>Ground.TryGetValue((x,y),out kind);
}

public sealed partial class Chronicle
{
    internal int LitCount=>WatchLight.All.Count(light=>Has(light.Flag));
    internal bool LightWatch(WatchLight light)
    {
        if(WatchLight.Find(light.Id)!=light || !Trail.Nearby(this,light.Sign) ||
           light.Sign.X>=150 && Rank<2 || light.Sign.X>EastWatch.Column && !Has("door") ||
           !Flags.Add(light.Flag))return false;
        Add(light.Item);
        Gain(8);
        return true;
    }
}
