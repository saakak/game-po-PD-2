namespace LabyrinthOfAncients.Engine;

// Shore, bridges and buildings share one footprint for navigation and drawing.
internal static class Tideway
{
    internal const string Isle = "Лиор";
    internal const int Fare = 30, Hours = 3;
    internal const int LandingX=100, LandingY=42;
    internal static readonly Landmark[] Sights =
    [
        new("Долина",100,28,"seaway","Корабль в Лиор · Южный причал"),
        new("Долина",100,43,"harbour","Тарва · Причал Таль"),
        new("Долина",111,40,"float","Склад сигнальных стёкол"),
        new("Долина",90,40,"westLight","Западный створ"),
        new(Isle,8,22,"pier","Шхуна в Тарву"),
        new(Isle,12,17,"chart","Картограф Ильта"),
        new(Isle,5,16,"bunk","Дом моряков"),
        new(Isle,9,10,"shells","Лавка Кела"),
        new(Isle,24,7,"tideMark","Северный мерный столб"),
        new(Isle,36,16,"fireglass","Маяк Ракушечного мыса"),
        new(Isle,27,22,"salter","Солевар Нис"),
        new(Isle,20,24,"drift","Сундук отлива")
    ];
    internal static readonly Building Lodge = new(5,15,5,4), Charts = new(12,16,5,4),
        Tower = new(36,15,3,3), Shed = new(27,21,5,4);
    internal static readonly (int X,int Y)[] Palms = [(3,11),(12,9),(15,12),(4,20),(14,20),
        (22,5),(27,6),(30,9),(33,14),(39,16),(24,24),(31,20),(32,24),(23,19)];

    internal static char Terrain(int x,int y)
    {
        if(x is <1 or >41 || y is <2 or >27) return '~';
        bool Bay(int cx,int cy,int rx,int ry) =>
            Math.Abs(x-cx)<=rx && Math.Abs(y-cy)<=ry && Math.Abs(x-cx)+Math.Abs(y-cy)<=rx+ry-3;
        if(x==24 && y==6 || Lodge.Contains(x,y) || Charts.Contains(x,y) || Tower.Contains(x,y) || Shed.Contains(x,y) ||
            y==9 && x is >=8 and <=10) return '#';
        if(RoadDungeon.At(Isle,x,y)?.Solid(x,y)==true)return '#';
        if(Palms.Contains((x,y))) return 't';
        if(x is >=7 and <=9 && y is >=22 and <=25) return 'b';
        if(Bay(9,15,7,7) || Bay(25,8,5,5) || Bay(36,14,4,4) || Bay(27,22,6,4))
        {
            if(y is 11 or 12 or 18 or 19 || x is 8 or 9 or 25 or 26 or 35 or 36) return '=';
            return '.';
        }
        if(y is 11 or 12 && x is >=15 and <=22 ||
            y is 11 or 12 && x is >=28 and <=35 ||
            x is 35 or 36 && y is >=16 and <=21 ||
            y is 20 or 21 && x is >=31 and <=36 ||
            y is 24 or 25 && x is >=19 and <=25) return 'b';
        if(y is 18 or 19 && x is >=15 and <=23) return '+';
        return '~';
    }
    internal static bool IsDock(int x,int y) => x is >=99 and <=101 && y is >=42 and <=45;
    internal static bool IsCrossing(Chronicle state,int x,int y) =>
        state.Region==Isle && state.Has("causeway") && Terrain(x,y)=='+';
    internal static bool At(Chronicle state,string id)
    {
        var sign=Sights.First(s=>s.Id==id);
        return state.Region==sign.Region && state.InReachOf(id,sign.X,sign.Y);
    }
}

public sealed partial class Chronicle
{
    internal bool Overseas => Region==Tideway.Isle;
    internal int Readings => (Has("chart.north")?1:0)+(Has("chart.east")?1:0);
    internal int SaltCount => Get("Лунная соль");
    internal int SaltShortfallCost=>Math.Max(0,2-SaltCount)*IslandStock.Single(g=>g.Name=="Лунная соль").Price;
    internal (string Place,string Task) SaltGoal()
    {
        int missing=2-SaltCount;
        if(missing<=0)return ("salter","Белая вода   ·   Отдай Нису две мерки лунной соли.");
        if(!Has("drift.open"))return ("drift","Белая вода   ·   Проверь сундук отлива на дощатом настиле южнее солеварни.");
        int cost=SaltShortfallCost;
        if(Coins<cost)return ("pier",$"Белая вода   ·   На соль у Кела не хватает {cost-Coins} м. Обратный рейс в Тарву с западного пирса уже оплачен.");
        if(HoursOpen==0)return ("bunk","Белая вода   ·   Кел откроется в 08:00. Бесплатный ночлег в Доме моряков у западной пристани.");
        return ("shells",$"Белая вода   ·   Купи у Кела лунную соль ×{missing} за {cost} м. Лавка на севере гавани открыта до 18:00.");
    }

    internal (string Place,string Task)? SeaGoal()
    {
        if(Region=="Долина" && Has("harbour.taken") && !Has("harbour.paid"))
        {
            if(!Has("lens")) return ("float","Два огня   ·   Возьми янтарное стекло на складе к востоку от причала Тарвы.");
            if(!Has("beacon")) return ("westLight","Два огня   ·   Установи стекло в западный створ на берегу Тарвы.");
            return ("harbour","Два огня   ·   У огня появилась вторая тень. Вернись к Таль на причал за платой.");
        }
        if(!Overseas) return null;
        if(!Has("chart.taken")) return ("chart","Королевство Лиор   ·   Найди картографа Ильту у синей крыши над причалом.");
        if(!Has("chart.north")) return ("tideMark","Стёртое имя   ·   Иди по северному мосту к мерному столбу. Сними оттиск.");
        if(!Has("chart.east")) return ("fireglass","Стёртое имя   ·   Прочти надпись у маяка на восточном мысе.");
        if(!Has("chart.paid")) return ("chart","Стёртое имя   ·   Верни оттиски Ильте у западной пристани.");
        if(!Has("salt.paid"))
        {
            if(Has("salt.taken"))return SaltGoal();
            return ("salter","Нис на южном острове ждёт у солеварни. Обратная шхуна ходит круглосуточно.");
        }
        return ("pier","Шхуна Таль ждёт у западного пирса. Обратный путь оплачен.");
    }

    internal bool HarbourAction(string id)
    {
        if(!Tideway.At(this,id) || Has("harbour.paid")) return false;
        if(id=="harbour" && !Has("harbour.taken")) return Flags.Add("harbour.taken");
        if(!Has("harbour.taken")) return false;
        if(id=="float") return Flags.Add("lens");
        if(id=="westLight") return Has("lens") && Flags.Add("beacon");
        if(id!="harbour" || !Has("beacon") || !Flags.Add("harbour.paid")) return false;
        Coins+=Tideway.Fare;
        Reputation++;
        Gain(35);
        return true;
    }

    internal bool Sail(bool returning)
    {
        // A round trip costs one silver. Even an empty purse, a tired hero or a
        // closed market cannot trap a traveller overseas.
        if(!Tideway.At(this,returning?"pier":"harbour")) return false;
        if(!returning)
        {
            if(!Has("harbour.paid") || Coins<Tideway.Fare) return false;
            Coins-=Tideway.Fare;
        }
        Elapse(Tideway.Hours*60);
        Region=returning?"Долина":Tideway.Isle;
        X=returning?Tideway.LandingX:8;
        Y=returning?Tideway.LandingY:21;
        if(Flags.Add("visited"+Region)) Gain(28);
        return true;
    }

    internal bool Survey(string id)
    {
        if(!Tideway.At(this,id) || Has("chart.paid")) return false;
        if(id=="chart" && !Has("chart.taken")) return Flags.Add("chart.taken");
        if(!Has("chart.taken")) return false;
        if(id=="tideMark") return Flags.Add("chart.north");
        if(id=="fireglass") return Flags.Add("chart.east");
        if(id!="chart" || Readings<2 || !Flags.Add("chart.paid")) return false;
        Flags.Add("causeway");
        Coins+=75;
        Reputation+=2;
        Gain(90);
        return true;
    }

    internal bool OpenDriftChest()
    {
        if(!Tideway.At(this,"drift") || !Flags.Add("drift.open"))return false;
        Add("Лунная соль",3);
        Add("Перламутр",2);
        Gain(30);
        return true;
    }
    internal bool SaltOrder()
    {
        if(!Tideway.At(this,"salter") || Has("salt.paid"))return false;
        if(Flags.Add("salt.taken"))return true;
        if(SaltCount<2 || !Flags.Add("salt.paid")) return false;
        Add("Лунная соль",-2);
        Add("Парусная нить",2);
        Coins+=45;
        Reputation++;
        Gain(55);
        return true;
    }
    internal static readonly (string Name,int Price,string Purpose)[] IslandStock=[
        ("Лунная соль",25,"Солеварня и ремесло"),("Парусная нить",16,"Усиленная подкладка"),
        ("Перламутр",24,"Редкая вставка для снаряжения"),("Лимонник",8,"Восстанавливает 18 энергии вне боя")];
    internal bool BuyIslandGood(string name)
    {
        if(!Tideway.At(this,"shells") || HoursOpen==0) return false;
        var offer=IslandStock.FirstOrDefault(s=>s.Name==name);
        if(offer.Price<=0 || Coins<offer.Price) return false;
        Coins-=offer.Price;
        Add(name);
        return true;
    }
    internal bool DrinkLemon() => Eat("Лимонник");
}
