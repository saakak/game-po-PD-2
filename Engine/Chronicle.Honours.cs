namespace LabyrinthOfAncients.Engine;

internal readonly record struct Merit(string Title,bool Earned,string Place,string Hint);

public sealed partial class Chronicle
{
    // One source for the guild panel and the actual promotion check. Wins
    // are counted by order type, never by the number of daily repetitions.
    internal string NextRank=>Rank switch { 0=>"E",1=>"D",2=>"C",3=>"B",4=>"A",_=>"" };
    internal int UniqueOrders=>Contracts.Values.Count(j=>j.Wins>0);
    internal Merit[] Merits()
    {
        switch(Rank)
        {
            case 0:
                return [new("Урок Эйры",Has("awake"),"mentor","На площади у колодца")];
            case 1:
                return [new("Пропавший дозор",Has("watch.paid"),"board","Верни жетон Вельту"),
                    new(Commission,Has("blade.paid"),"archive","Отдай клинок Лете в архиве")];
            case 2:
                return [new(MineTitle,Has("mine.paid"),"archive","Верни осколок в архив Велиса"),
                    new("Турнир на Старой площади",Get("wins.Festival")>0,"festival","Победи Ланна с 08:00 до 18:00"),
                    new($"Разные поручения горожан   ·   {Math.Min(2,UniqueOrders)}/2",UniqueOrders>=2,
                        Job("kindness")?.Wins>0?"tarvaBoard":"board","Повторы одного заказа не считаются")];
            case 3:
                return [new($"Печати   ·   {Seals}/3",Seals==3,NextSealStep()?.Place??"rift",Seals==3?"Печати собраны":MissingSeals),
                    new("Эхо рун",Get("wins.Challenge")>0,"challenge","Победи Айру в Зале испытаний Ирдена")];
            case 4:
                return [new("Судьба Сердца",Ended,"rift","Вернись к последней двери и сделай выбор"),
                    new("Стёртое имя",Has("chart.paid"),"harbour","Верни имя Савеля на карту вместе с Ильтой в Лиоре"),
                    new("Затерянная почта",Has("postern.open"),Job("search")?.Wins>0?"mailNorth":"tarvaBoard",
                        Job("search")?.Wins>0?"Открой проход у северного лаза":"В Тарве возьми «Девушка с синим шарфом»")];
            default:return [];
        }
    }

    internal (string Rank,string Need,bool Ready) NextBadge()
    {
        if(Rank is <2 or >=5)return ("","",false);
        var tasks=Merits();
        return (NextRank,string.Join("\n",tasks.Select(m=>m.Earned?"✓  "+m.Title:"◇  "+m.Title+"   ·   "+m.Hint)),
            tasks.All(m=>m.Earned));
    }

    // The epilogue releases the main quest marker. Offer a real unfinished
    // goal unless a different job, region or service owns it.
    internal (string Place,string Task)? AfterwordGoal()
    {
        if(!Ended || !Has("witness.home") || Rank<2 || Region!="Долина")return null;
        // Optional correspondence is tracked by CurrentJob. Once the player
        // unpins it, the guild must not silently put it back on the map.
        if(Rank>=5)return null;
        var task=Merits().FirstOrDefault(m=>!m.Earned);
        if(task.Place==null)return ("guild","Гильдия Велиса   ·   Подтверди у Вельта ранг "+NextRank+".");
        string lead="Ранг "+NextRank+"   ·   ";
        if(task.Place=="festival" && HoursOpen==0)
            return ("home",lead+"Турнир с 08:00 до 18:00. Переночуй дома у площади.");
        if(Excursion.ForSite(task.Place) is var id && id!=EncounterId.None &&
            (Tired || Energy<EntryPrice(Excursion.ById(id))))
            return X>84 && Coins>=InnPrice ? ("inn",lead+"Перед испытанием отдохни в Тарве."):
                ("home",lead+"Перед испытанием отдохни дома.");
        if(Rank==2 && task.Place is "board" or "tarvaBoard")
            return (task.Place,lead+"Сдай два разных заказа горожан. Зачтено "+UniqueOrders+" из 2.");
        if(task.Place=="harbour" && !Has("harbour.paid"))
            return ("harbour",lead+"Помоги Таль зажечь огни на южном причале Тарвы.");
        return (task.Place,lead+task.Hint+".");
    }
}
