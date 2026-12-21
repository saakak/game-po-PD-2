namespace LabyrinthOfAncients.Engine;

// Each cottage stands on one bank of an existing crossing. The resident
// rests under a tree on the other side. Neither footprint touches a road.
internal sealed record RiverHouse(Highway Road,Building Home,Landmark Seat,int Style,string Line)
{
    internal static readonly RiverHouse[] All=Highway.Both.SelectMany(Place).ToArray();
    internal static readonly Dictionary<string,RiverHouse> ById=All.ToDictionary(p=>p.Seat.Id);
    private static readonly RiverHouse?[] Sections=IndexBySection();

    private static RiverHouse?[] IndexBySection()
    {
        RiverHouse?[] result=new RiverHouse?[32];
        foreach(var p in All)result[p.Road.Index*16+p.Road.Part(p.Home.X)]=p;
        return result;
    }

    internal static RiverHouse? At(Highway road,int x)=>Sections[road.Index*16+road.Part(x)];
    internal bool Tree(int x,int y)=>x==Seat.X && y==Seat.Y-1;
    internal bool Yard(int x,int y)=>Math.Abs(x-Home.X)<=3 && y>=Home.Front-2 && y<=Home.Front+4 ||
        Math.Abs(x-Seat.X)<=1 && Math.Abs(y-Seat.Y)<=2;

    private static IEnumerable<RiverHouse> Place(Highway road)
    {
        (int Part,string Name,string Words)[] neighbours=road==Highway.Copper ?
        [
            (1,"Уна · Рыбачка","Вон та старая лодка была отцовской. До звона он каждое утро ходил на ней за окунем."),
            (3,"Тир · Паромщик","Как увидишь красные платки, держись тропы. Сами они на дорогу не выходят."),
            (6,"Вил · Садовник","Спрячься за камнем, пока лучник тянет тетиву. После выстрела успеешь сблизиться."),
            (9,"Кира · Прачка","Вода здесь солёная даже весной. Под мостом иногда слышно, как бьётся колокол."),
            (11,"Ольт · Медовар","У Миры в Тарве беру полотно. Ей же продаю всё, что нахожу в дороге."),
            (14,"Вея · Почтальон","Впереди Тарва. Когда откроешь тракт, на карте можно будет перемотать поездку.")
        ] :
        [
            (1,"Дан · Сплавщик","До Ирдена далеко. За мостом есть родник, там можно передохнуть."),
            (3,"Сола · Камнерез","Чёрный кварц прячу под порогом. С тех пор разбойники дважды уносили пустую шкатулку."),
            (6,"Урт · Кузнец","Щит спасает один раз. После блока лучше отойти или ответить клинком."),
            (9,"Ива · Собирательница","Больше всего ягод на боковой тропке. И на большой дороге, и там мосты крепкие."),
            (11,"Ярн · Охотник","Красные платки раньше возили почту. Теперь караулят обозы у костра."),
            (14,"Ниа · Стеклодув","Если на воротах попросят знак D, за ним к Вельту. Он в гильдии Велиса.")
        ];
        foreach(var (part,name,words) in neighbours)
        {
            int river=road.First+part*Highway.Stage+road.StreamColumn(part);
            int side=road.StreamColumn(part)<64?1:-1;
            int x=river+side*7;
            int Lane(int col)=>Math.Min(road.Centre(col),road.Fork(col));
            int front=Enumerable.Range(x-2,5).Min(Lane)-3;
            int seat=river-side*4;
            yield return new(road,new Building(x,front,5,2),
                new Landmark("Долина",seat,Lane(seat)-1,$"river.{road.Index}.{part}",name,"river"),
                (part+road.Index*2)%4,words);
        }
    }
}
