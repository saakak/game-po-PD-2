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
        _ when id.StartsWith("trail.guard.",StringComparison.Ordinal)=>HudArt.Skull,
        _ when id.StartsWith("trail.",StringComparison.Ordinal) && TrailStop.ById.TryGetValue(id,out var stop)=>StopIcon(stop),
        _ when WatchLight.Find(id)!=null=>HudArt.Bell,
        "lake" or "map.walk"=>HudArt.Map,"mill"=>HudArt.House,
        "copper.fire" or "rune.fire"=>HudArt.Bell,
        "cache" or "copper.crate" or "rune.crate"=>HudArt.Chest, "exchange"=>HudArt.Coins,
        "rift" or "well" or "stair"=>HudArt.Bell, "tutor"=>HudArt.Rune,
        "wanderer"=>HudArt.Coins,
        "harp" or "glass"=>HudArt.Rune,"winch" or "valves"=>HudArt.Forge,
        "prism" or "ember" or "choir" or "kiln" or "heart"=>HudArt.Skull,
        _ when Byways.Find(id)!=null=>HudArt.Skull,
        RoadDungeon.Spire or "crypt" or "kilnRoad" or "tideVault" or "mine" or "cave" or "ancient" or "hunting" or "lookout" or "challenge" or "mailNorth"=>HudArt.Skull,
        "festival"=>HudArt.Shield,
        _=>HudArt.Steps
    };

    private void JournalTrail(Landmark? target)
    {
        if(story.Has("blade.paid") || story.CurrentJob()!=null || story.SeaGoal()!=null ||
            story.Region is not ("Долина" or "Дом") || story.Road!=null || target==null ||
            target.Id is not ("street" or "home" or "sleep" or "training" or "mentor" or "board" or
                "door" or "cave" or "guild" or "forge" or "archive"))return;
        (ImageSource art,string title,bool done)[] phases=story.Has("watch.paid")?
        [
            (HudArt.Order,"Заказ",story.Has("blade.taken")),
            (HudArt.Forge,"Урок Торна",story.Smith || story.OrderBlade!=null),
            (ToolArt("leta"),"Клинок",story.OrderBlade!=null),
            (HudArt.Book,"Лета",false)
        ] :
        [
            story.Name=="Друид" && !story.Has("cub.fed")?(HudArt.Paw,"Миска",false):
                (story.Name switch {"Крюкарь"=>HudArt.Hook,"Друид"=>HudArt.Paw,_=>HudArt.Shield},"Эйра",story.Has("awake")),
            (HudArt.Order,"Доска",story.Has("watch.taken")),
            (HudArt.Steps,"Застава",story.Has("door")),
            (HudArt.Skull,"Пещера",story.Has("watch.badge")),
            (HudArt.Crown,"Вельт",false)
        ];
        var path=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Margin=new Thickness(0,4,7,9)};
        bool next=true;
        foreach(var (art,title,done) in phases)
        {
            bool active=!done && next;
            if(active)next=false;
            // Getting out of the house or resting comes before the next
            // mission. Link only the stop we can actually reach right now.
            bool via=active && target.Id is "street" or "home" or "sleep";
            string label=via ? target.Id switch {"street"=>"На улицу","sleep"=>"Отдых",_=>"Домой"} : title;
            var stage=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center};
            var icon=BadgeImage(via?HudArt.House:art,32);
            icon.Margin=new Thickness(0,1,0,2);
            icon.HorizontalAlignment=HorizontalAlignment.Center;
            stage.Children.Add(icon);
            stage.Children.Add(Line((done?"✓  ":active?"➤  ":"")+label,15,active?"#4E282D":done?"#D6F8BC":"#FBD9A9",true));
            if(active)
            {
                var button=new Button{Content=stage,Style=(Style)FindResource("JournalStep"),
                    Tag="journal.step."+target.Id,ToolTip="Идти   ·   "+MarkerName(target)};
                System.Windows.Automation.AutomationProperties.SetName(button,"Идти   ·   "+label);
                button.Click+=(_,_)=>Approach(target.Id);
                path.Children.Add(button);
                continue;
            }
            path.Children.Add(new TrailPanel{Finish=done?TrailFinish.Green:TrailFinish.Cocoa,
                Child=stage,Margin=new Thickness(2,0,2,0),Padding=new Thickness(3,8,3,9)});
        }
        Options.Children.Add(path);
    }

    private void OpenJournal()=>JournalView(false);
    private void JournalView(bool routes)
    {
        if(story.InPassage){PassageMap();return;}
        Sheet(routes?"Куда идём?":"Журнал");
        SheetFrame.MaxWidth=786;
        var target=CurrentStop();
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
                "copper.fire" or "rune.fire"=>story.Has(p.Id)?"   ·   горит":"   ·   перейти реку",
                "mill"=>"   ·   печь для рыбы и ягод",
                "door" when story.Has("door")=>"   ·   проход открыт",
                "forge"=>"   ·   Ковка и продажа вещей",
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
                "harp" or "winch" when SealMap.Extended(story)=>"   ·   мост открыт",
                "harp" when !story.Has("choir.free")=>"   ·   после Галереи ветра",
                "winch" when !story.Has("valves.open")=>"   ·   после клапанов",
                "harp" or "winch"=>"   ·   короткий путь назад",
                "mine" when !story.Has("mine.taken") => "   ·   поручение Леты",
                "mine" => $"   ·   пройдено {story.MineProgress}/3",
                _ => ""
            };
            if(residents.TryGetValue(p.Id,out var npc) && npc.Plan.Available(story) &&
                npc.Plan.Whereabouts(story) is {Length:>0} label)annotation+="   ·   "+label;
            bool onFoot=selected && p.Id is "forge" or "courier" && ParcelRide()!=null;
            string caption=selected?p.Title+(onFoot?"   ·   Пешком":"   ·   Идти"):p.Title+annotation;
            var link=Choice(caption,()=>Approach(selected?p.Id:NextOnFoot(p.Id)));
            link.ToolTip=$"{p.Title}   ·   {at.X:0}, {at.Y:0}"+annotation;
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

        if(!routes)
        {
            JournalTrail(target);
            if(target!=null)
            {
                var instruction=new TrailPanel{Finish=TrailFinish.Parchment,Padding=new Thickness(18,10,18,12),
                    Margin=new Thickness(0,0,7,3),Child=Line(ShortDirection(),18,"#472737",true)};
                Options.Children.Add(instruction);
                AddDestination(target,true);
                OfferParcelRide(target);
            }
            else Options.Children.Add(Description(HudArt.Book,"Путешествие",Goal()));
            if(story.CurrentJob()!=null)
            {
                var main=Illustrated(Choice("Вернуться к сюжету   ·   Сохранить поручение",()=>{
                    if(!story.FollowJob(""))return;
                    SaveJourney();
                    OpenJournal();
                }),HudArt.Book);
                main.ToolTip="Поручение останется в журнале. Его срок продолжит идти.";
            }
            else if(story.Has("watch.paid") && !story.Has("blade.paid"))
                OfferTrophyRoute();
            if(!SealMap.Extended(story))
            {
                if(story.Region==SealMap.Sky && story.Has("choir.free"))
                    Illustrated(Choice("Облачная арфа   ·   Мост к лестнице",()=>Approach("harp")),HudArt.Steps);
                if(story.Region==SealMap.Forge && story.Has("valves.open"))
                    Illustrated(Choice("Цепная лебёдка   ·   Настил к подъёмнику",()=>Approach("winch")),HudArt.Steps);
            }
            Illustrated(Choice("Все маршруты",()=>JournalView(true)),HudArt.Steps);
            Illustrated(Choice("Карта мира   ·   M",OpenAtlas),HudArt.Map);
            NoticeJournal(false);
            if(story.LetterAvailable)JournalLetter();
            if(story.Rank>=2)
                Illustrated(Choice($"Заслуги гильдии   ·   Ранг {story.Badge}",()=>GuildLedger(false)),HudArt.Crown);
            Illustrated(Choice("Поручения и открытия",()=>{
                Sheet("Поручения и открытия");
                Illustrated(Choice("К журналу заданий",OpenJournal),HudArt.Book);
                Options.Children.Add(Description(HudArt.Order,"Цель",Goal(),true));
                JournalQuests();
                if(story.Region=="Долина")WatchLink();
                Back();
            }),HudArt.Order);
            Illustrated(Choice("Летопись Велиса   ·   L",()=>ReadLeaves()),HudArt.Book);
            Back();
            return;
        }
        Illustrated(Choice("К журналу заданий",OpenJournal),HudArt.Book);
        var other=LocalPlaces().Where(p=>!p.OnRoad &&
            (RoadDungeon.Find(p.Id) is not {} site || story.Surveyed(site)) &&
            (p.Id is not ("copper.crate" or "rune.crate") || Byways.Coast(p.X<100?Byways.Copper:Byways.Rune).Lit(story)));
        foreach(var group in other.GroupBy(p=>p.Region!="Долина" ? p.Region :
            p.Id is "copper.fire" or "copper.crate"?"Медный тракт":
            p.Id is "rune.fire" or "rune.crate"?"Дорога рун и Ирден":
            p.Id is "mill" or "lake" or "orchard"?"Велис   /   Яблоневая набережная":p.X switch {
            <33=>"Велис   /   Жилой квартал и кузница", <55=>"Велис   /   Старая площадь",
            <86=>"Медный тракт",<116=>"Тарва", _=>"Дорога рун и Ирден" }))
        {
            Heading(group.Key);
            foreach(var destination in group) AddDestination(destination,false);
        }
        Illustrated(Choice("К журналу заданий",OpenJournal),HudArt.Order);
        Back();
    }
}
