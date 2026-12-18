using System.Windows;
using System.Windows.Controls;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;
using System.Windows.Media;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private static ImageSource PlaceBadge(string id) => id switch
    {
        "pier" or "harbour" or "seaway" => HudArt.Ship, "chart" => HudArt.Book, "salter" or "shells" => HudArt.Coins,
        "fireglass" or "tideMark" or "westLight" => HudArt.Bell, "drift" or "float" => HudArt.Chest,
        "home" or "sleep" or "inn" or "bunk" => HudArt.House,
        "garden" or "orchard" or "briar.west" or "briar.mill" or "briar.mine" or "briar.rune"=>HudArt.Potion,
        "rope.west" or "rope.east"=>HudArt.Hook,
        "kilnHome" or "forge" or "atelier" or "masters" => HudArt.Forge, "training" or "mentor"=>HudArt.Shield,
        "grocer" => HudArt.Potion, "courier" or "board" or "tarvaBoard" or "irdenBoard"=>HudArt.Order,
        "guild"=>HudArt.Crown, "archive" or "nera"=>HudArt.Book,
        _ when WatchLight.Find(id)!=null=>HudArt.Bell,
        "lake"=>HudArt.Map,"mill"=>HudArt.House,
        "cache"=>HudArt.Chest, "exchange"=>HudArt.Coins,
        "rift" or "well" or "stair"=>HudArt.Bell, "tutor"=>HudArt.Rune,
        "wanderer"=>HudArt.Coins,
        _ when Byways.Find(id)!=null=>HudArt.Skull,
        RoadDungeon.Spire or "crypt" or "kilnRoad" or "tideVault" or "mine" or "cave" or "ancient" or "hunting" or "lookout" or "challenge" or "mailNorth"=>HudArt.Skull,
        "festival"=>HudArt.Shield,
        _=>HudArt.Steps
    };

    private void OpenJournal()
    {
        if(story.InPassage){PassageMap();return;}
        Sheet("Журнал   ·   Подземный звон");
        SheetFrame.MaxWidth=808;
        Options.Children.Add(Description(HudArt.Order,"Ближайшая цель",Goal(),true));
        var next=GoalPlace();
        void AddDestination(Landmark p,bool selected)
        {
            var at=PositionOf(p);
            string annotation=p.Id switch
            {
                _ when RoadDungeon.Find(p.Id) is {} site=>$"   ·   подземелье {story.DepthOf(site)}/{story.RoomCount(site)}",
                _ when WatchLight.Find(p.Id) is {} light=>story.Has(light.Flag)?"   ·   записано":"   ·   путевой огонь",
                _ when Trail.Shrubs.Contains(p) && story.Picked(p)=> "   ·   собрано сегодня",
                _ when Trail.Anchors.Contains(p)=>story.HookReach==6?"   ·   можно натянуть трос":"   ·   нужна катушка",
                "lake"=>story.FishedToday?"   ·   улов завтра":"   ·   рыбалка",
                "mill"=>"   ·   печь для рыбы и ягод",
                "door" when story.Has("door")=>"   ·   проход открыт",
                "garden"=>story.Ripe?"   ·   урожай созрел":story.Sprouting && !story.Watered?"   ·   нужен полив":"",
                "tarvaBoard" when story.MarketDay=>"   ·   ярмарка",
                "board" when story.HeardCall && story.Job("alarm")?.Wins is not >0=>"   ·   тревога",
                "mailSouth" when TessaAtPost=>"   ·   Тесса",
                "mailNorth" when story.Has("postern.open")=>"   ·   ход открыт",
                "festival" when story.HoursOpen==0=>"   ·   08:00–18:00",
                "challenge" when story.Rank<3=>"   ·   нужен C",
                _ when Excursion.ForSite(p.Id)!=EncounterId.None && story.Closed(Excursion.ById(Excursion.ForSite(p.Id)))=>"   ·   победа",
                "irdenBoard" when story.Rank<2=>"   ·   требуется D",
                "atelier" when story.Service!=null => "   ·   забрать заказ",
                "courier" or "grocer" or "atelier" => story.HoursOpen==1 ? "   ·   до 18:00" : "   ·   закрыто до 08:00",
                "inn" or "bunk" => "   ·   круглосуточно",
                "harbour" => story.Has("harbour.paid") ? "   ·   Лиор за 1 с." : "   ·   Два огня",
                "pier" => "   ·   оплачено",
                "shells" => story.HoursOpen==1 ? "   ·   до 18:00" : "   ·   закрыто до 08:00",
                "tutor" or "masters" when story.Rank<2 => "   ·   требуется D",
                "cave" when !story.Has("door") => "   ·   за заставой",
                "masters" => story.CompletedPractice ? "   ·   практика завтра":"   ·   практика и лицензии",
                "mine" when !story.Has("mine.taken") => "   ·   поручение Леты",
                "mine" => $"   ·   пройдено {story.MineProgress}/3",
                _ => ""
            };
            if(residents.TryGetValue(p.Id,out var npc) && npc.Plan.Available(story) &&
                npc.Plan.Whereabouts(story) is {Length:>0} label)annotation+="   ·   "+label;
            var link=Choice($"{p.Title}   ·   {at.X:0}, {at.Y:0}"+annotation+(selected?"    •    Цель":""),()=>Approach(p.Id));
            Illustrated(link,PlaceBadge(p.Id));
            if(selected)
            {
                link.Background=Ink("#37564C");
                link.Foreground=Ink("#E2FFED");
                link.BorderBrush=Ink("#96DCB8");
                link.FontSize=16;
            }
        }
        void Heading(string label) => Section(label);

        if(LocalPlaces().FirstOrDefault(p=>p.Id==next) is Landmark target) AddDestination(target,true);
        if(story.Rank>=2)
        {
            string rank=story.Rank>=5?"Ранг A   ·   Высший ранг":$"Ранг {story.Badge} → {story.NextRank}";
            Illustrated(Choice("Заслуги гильдии   ·   "+rank,()=>GuildLedger(false)),HudArt.Crown);
        }
        Illustrated(Choice("Карта   ·   M   ·   Дороги, подземелья и путь в Лиор",OpenAtlas),HudArt.Map);
        if(story.Region=="Долина")WatchLink();
        var pages=story.Leaves().ToList();
        Illustrated(Choice($"Летопись Велиса   ·   L   ·   Листов {pages.Count}   /   {pages[^1].Title}",()=>ReadLeaves()),HudArt.Book);
        UIElement? routeHeading=null;
        var routes=Choice("Все маршруты   ·   Перейти к списку мест",()=>{
            SheetScroll.UpdateLayout();
            if(routeHeading!=null) SheetScroll.ScrollToVerticalOffset(routeHeading.TranslatePoint(new Point(),Options).Y-7);
        });
        Illustrated(routes,HudArt.Steps);
        JournalQuests();
        Heading("Маршруты   ·   выбери место для подхода");
        routeHeading=Options.Children[Options.Children.Count-1];
        var other=LocalPlaces().Where(p=>p.Id!=next &&
            (RoadDungeon.Find(p.Id) is not {} site || story.Surveyed(site)));
        foreach(var group in other.GroupBy(p=>p.Region!="Долина" ? p.Region :
            p.Id is "mill" or "lake" or "orchard"?"Велис   /   Яблоневая набережная":p.X switch {
            <33=>"Велис   /   Жилой квартал и кузница", <55=>"Велис   /   Старая площадь",
            <86=>"Медный тракт",<116=>"Тарва", _=>"Дорога рун и Ирден" }))
        {
            Heading(group.Key);
            foreach(var destination in group) AddDestination(destination,false);
        }
        Illustrated(Choice("Вверх   ·   К текущей цели",SheetScroll.ScrollToTop),HudArt.Order);
        Back();
    }
}
