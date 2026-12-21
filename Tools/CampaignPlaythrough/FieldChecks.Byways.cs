#nullable disable
using System.Windows;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;

internal sealed partial class FieldChecks
{
    private void BywayJourney()
    {
        PickDifficulty("Мечник",JourneyDifficulty.Medium);
        var nav=(WorldNavigation)get("navigation");
        var sites=State.Routes.ToArray();
        Test(State.Has(Byways.Storm) && Byways.Coasts[0].Lit(State) && !Byways.Coasts[1].Lit(State),
            "journey to Tarva lights only the copper coast");
        void FindTrader()
        {
            Go("Сайра · Дорожная лавка");
            Test(State.AtPeddler && State.RoadShop,"contact at moving feet");
            Shot("trail-trader");
        }
        FindTrader();
        int copper=State.Coins,stock=State.Get("Кварц");
        Pick("Кварц");
        Test(State.Coins==copper-12 && State.Get("Кварц")==stock+1,"road purchase");
        Pick("Уйти");
        Shot("trail-trader-street");
        Reload();
        Test(sites.SequenceEqual(State.Routes) && State.Coins==copper-12 && State.Get("Кварц")==stock+1,"shop and layout restored");

        foreach(int c in new[]{Byways.Copper,Byways.Rune})
        {
            var site=Byways.Lock(State,c);
            bool west=c==Byways.Copper;
            int x=west?82:120;
            var coast=Byways.Coast(c);
            if(!west)
            {
                Walk(116,36);
                Test(!nav.CanStand(State,new Point(c,36)) && !nav.CanStand(State,new Point(c,14)),"storm before east crossing");
                Shot("ford-closed-east");
            }
            Walk(c,Byways.CoastCross);
            Test(coast.Lit(State) && nav.CanStand(State,new Point(c,36)) && nav.CanStand(State,new Point(c,14)),
                "both footbridges opened by the signal "+c);
            Reload();Shot("coast-signal-"+c);
            Test(coast.Lit(State) && new Point(State.X,State.Y)==new Point(c,Byways.CoastCross),"reload on the causeway");
            Go(coast.Beacon.Title);
            Pick("На поиски груза");Hike();
            Test(Trail.Nearby(State,coast.Cargo),"walk from beacon to cargo");
            Back();Shot("coast-cache-"+c);
            Go(coast.Cargo.Title);
            string item=west?coast.First:coast.Second;
            int count=State.Get(item);
            Pick("Забрать   ·   "+item);
            Reload();
            Test(coast.Looted(State) && State.Get(item)==count+1 && !coast.Take(State,coast.First) &&
                !coast.Take(State,coast.Second) && State.Get(item)==count+1,"one bundle on coast "+c);
            Walk(x,25);Shot("ford-raised-"+c);
            Test(!nav.CanStand(State,new Point(c,25)) && !Byways.Open(State,c),"raised bridge "+c);
            Go(west?"Переправа · Медный":"Переправа · Дорога");
            Shot("ford-routes-"+c);
            if(west)
            {
                Pick("Через дамбу");tick(2);
                Test(get("displayedStop") is Landmark {Id:"map.walk",Title:"Дамба"} &&
                    ((List<Point>)get("guideLine")).Last()==new Point(c+2,Byways.CoastCross),"follow sign to southern dam");
                Hike();
                Test(State.X==c+2 && State.Y==Byways.CoastCross,"crossed by choice at sign");
                Walk(x,25);Go("Переправа · Медный");
            }
            Pick("По северной тропе");Hike();
            Test(State.Y==14 && State.X==(west?c+2:c-1),"northern detour "+c);
            Shot("ford-north-"+c);
            Walk(x,25);
            Go(west?"Переправа · Медный":"Переправа · Дорога");
            Pick("К арке");Hike();
            Test(State.Surveyed(site) && Trail.Nearby(State,site.Door),"found "+site.Id);
            Back();Shot("ford-lock-"+c);
            ClimbGear();Pin(site.Id);VaultRun(site);
            Reload();
            Test(Byways.Open(State,c) && nav.CanStand(State,new Point(c,25)) && State.Routes.SequenceEqual(sites),"bridge fixed after reload "+site.Id);
            Walk(x,25);Shot("ford-down-"+c);
            Walk(c,25);Walk(west?c+2:c-1,25);
        }

        foreach(var site in Byways.Sites.Skip(4))
        {
            int river=site.Door.X>100?134:70;
            Walk(river,55);Shot("coast-bridge-"+river);
            Walk(site.Door.X,54);Shot("coast-"+site.Id);
            Test(State.Surveyed(site),"found "+site.Name);
            ClimbGear();
            Pin(site.Id);VaultRun(site);
            Walk(river,55);
            var position=new Point(State.X,State.Y);Reload();
            Test(new Point(State.X,State.Y)==position && State.Completed(site),"coast and victory persist");
        }
        KeyPress(Key.M);
        var pins=Pins().Select(b=>RoadDungeon.Find((string)b.Tag)).Where(d=>d!=null).ToHashSet();
        Test(pins.SetEquals(State.Routes.Where(d=>d.Door.Region==State.Region && State.Surveyed(d))) &&
            pins.Count(State.Completed)==4,"only revealed arches on map");
        Shot("byway-map");KeyPress(Key.M);
        Walk(81,26);
        if(State.HoursOpen==0)
        {
            Go("Личный дом");Go("Постель");Pick("Спать до");Go("Выйти на улицу");
        }
        FindTrader();int money=State.Coins,sale=State.TrophyPurse();
        Test(sale>0,"trophies for sale "+sale);
        Pick("Выбрать трофеи");CheckPrice("Продать выбранное",sale,true);
        Shot("loot-wayside");
        Pick("К товарам Сайры");
        Test(State.TrophyPurse()==sale && State.Coins==money,"Saira preview does not sell");
        Pick("Продать все трофеи");Shot("trail-trader-paid");
        Test(State.Coins==money+sale && State.TrophyPurse()==0 && !State.SellTrophies(),"one bulk sale");
        Pick("Уйти");Reload();
        Test(State.Coins==money+sale && State.TrophyPurse()==0 && sites.SequenceEqual(State.Routes),"no sale on reload");
        // Twelve paid gates deplete the worn mail. Have Saira take it
        // directly from the pack, where a broken item cannot be re-equipped.
        var mail=State.Bag.Single(g=>g.Worn && g.Slot==Chronicle.CoatSlot);
        Test(mail.Durability==0,"mail broke after twelve rooms");
        KeyPress(Key.I);Pick("Снять   ·   "+mail.Name);Back();
        Test(!mail.Worn && !State.Equip(mail),"cannot wear a broken coat");
        FindTrader();
        Test(Option("Ремонт из рюкзака"),"the unequipped item is serviceable");
        Pick("Ремонт из рюкзака");Shot("trail-trader-repair");
        int cash=State.Coins;
        Pick("Починить   ·   "+mail.Name);
        Test(!mail.Worn && mail.Durability==12 && State.Coins==cash-27 && !State.MendOnRoute(mail),"only one repair, gear stays off");
        Pick("Уйти");Reload();
        Test(State.Bag.Single(g=>g.Id==mail.Id) is { Worn:false,Durability:12 } && State.Coins==cash-27,"road repair persists");
        Walk(55,25);Exit();
    }
}
