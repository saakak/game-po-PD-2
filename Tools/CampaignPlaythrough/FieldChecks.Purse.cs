#nullable disable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

internal sealed partial class FieldChecks
{
    private void CheckPrice(string label,int price,bool reward=false)
    {
        w.UpdateLayout();
        var button=Options.Children.OfType<Button>().First(b=>b.Content is TextBlock t && t.Text.Contains(label));
        button.BringIntoView();w.UpdateLayout();
        var strip=CurrencyStrip.GetPrice(button);
        var bounds=strip?.TransformToAncestor(button).TransformBounds(new Rect(strip.RenderSize))??Rect.Empty;
        Test(strip!=null && strip.IsVisible && strip.Value==price && bounds.Width>0 &&
            new Rect(button.RenderSize).Contains(bounds) && strip.Children.OfType<TextBlock>().Any(x=>x.Text=="+")==reward,
            "displayed price "+label+" "+price);
    }

    private void CheckPackQuote(string name,int expected,string shot)
    {
        BagActions.Select(Options,name);
        w.UpdateLayout();
        var bag=Options.Children.OfType<Grid>().Single(g=>Equals(g.Tag,"rucksack"));
        var pane=bag.Children.OfType<Border>().Single(c=>Grid.GetColumn(c)==2);
        var details=(StackPanel)pane.Child;
        var quote=details.Children.OfType<StackPanel>().SelectMany(p=>p.Children.OfType<CurrencyStrip>())
            .Single(q=>Equals(q.Tag,"sale.bid"));
        var bounds=quote.TransformToAncestor(pane).TransformBounds(new Rect(quote.RenderSize));
        Test(quote.IsVisible && expected>0 && quote.Value==expected && new Rect(pane.RenderSize).Contains(bounds) &&
            details.Children.OfType<TextBlock>().Any(t=>t.Text.Contains("Торн в Велисе") && t.Text.Contains("Мира в Тарве")),
            "local buyers and visible quote "+name+" "+expected);
        Shot(shot);
    }
    private void CounterTrip()
    {
        New("Крюкарь");Go("Выйти на улицу");Teach();
        Go("Доска заказов");Pick("Принять заказ");
        Go("Засов заставы");Pick("Поднять засов");
        EarnTravelGear();
        int cash=State.Coins,value=State.TrophyPurse();
        var trophy=State.TrophyStock().ToArray();
        Test(value>0 && !State.SellToThorn(trophy),"no remote sales");
        Go("Личный дом");
        KeyPress(Key.I);
        CheckPackQuote("Медный лом",State.Sale(Chronicle.Goods.Single(g=>g.Name=="Медный лом")),"buyer-scrap");
        Pick("Трофеи");CheckPackQuote("Бронзовая бляха",value,"buyer-bag");Pick("Продать   ·   Торн");
        int limit=560;
        while(get("destination")!=null && limit-->0)tick(1);
        Test(limit>0 && State.AtBuyer(true) && State.Coins==cash && Option("Выбрать трофеи"),"walk from home to buyer without selling");
        Shot("buyer-stall");Pick("Выбрать трофеи");Pick("Назад к списку");
        Test(State.TrophyPurse()==value && State.Coins==cash,"review only");
        Pick("Выбрать трофеи");Pick("Продать выбранное");
        Test(State.TrophyPurse()==0 && State.Coins==cash+value && !State.SellToThorn(trophy),"paid once");
        Back();Reload();Test(State.Coins==cash+value && State.TrophyPurse()==0,"receipts saved");
        Go("Кузница Торна");Pick("Открыть кузницу");
        Pick("Купить железо");
        var oldForge=Options.Children.OfType<Button>().Single(b=>b.Content is TextBlock t && t.Text.Contains("Выковать •"));
        int metalBefore=State.Get("Железо"),cashBefore=State.Coins;
        Pick("Выковать •");
        oldForge.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Test(metalBefore>=2 && State.Get("Железо")==metalBefore-1 && State.Coins==cashBefore-State.ForgeFee,
            "a second event from the previous forge sheet spends nothing");
        Back();
        var worn=State.Bag.Single(g=>g.Worn);
        var spare=State.Bag.Single(g=>!g.Worn);
        int quote=State.GearBid(spare);cash=State.Coins;
        Test(State.GearBid(worn)==0 && !State.SellGear(true,worn,quote) && quote>0,"equipped gear protected");
        KeyPress(Key.I);CheckPackQuote("Надеть   ·   "+spare.Name,quote,"buyer-spare");
        Pick("Продать   ·   Торн");tick(10);
        Pick(spare.Name);Shot("buyer-confirm");Pick("Оставить себе");
        Test(State.Bag.Count==2 && State.Coins==cash,"cancel spare sale");
        Pick(spare.Name);Pick("Подтвердить продажу");
        Test(State.Bag.Single()==worn && State.Coins==cash+quote && !State.SellGear(true,spare,quote),"selected gear removed once");
        Back();Reload();
        Test(State.Coins==cash+quote && quote<Chronicle.SupplyPrice+State.ForgeFee && State.Bag.Count==1,
            "buy, forge and sell is a net loss after reload");
        Exit();
    }

    private void CoinsAndContract()
    {
        CounterTrip();
        New("Мечник");
        var purse=(CurrencyStrip)w.FindName("JourneyPurse");
        void Balance(int amount)
        {
            tick(2);
            var pair=purse.Children.OfType<StackPanel>().ToArray();
            int[] counts=pair.Select(p=>int.Parse(p.Children.OfType<TextBlock>().Single().Text)).ToArray();
            Test(State.Coins==amount && purse.Value==amount && purse.IsVisible && pair.Length==3 &&
                counts[0]*300+counts[1]*30+counts[2]==amount && counts[2]<30 && counts[1]<10 &&
                pair.Select(p=>p.Children.OfType<Image>().Single().Source).Distinct().Count()==3,"three visible denominations · "+amount);
        }
        Balance(120);
        Go("Выйти на улицу");Teach();
        Go("Засов заставы");Pick("Поднять засов");
        Duty("kindness",false);Shot("coins-task");Back();
        Balance(120);
        Duty("kindness");Balance(120);Go("Куст у заставы");Pick("Собрать ягоды");
        TurnIn("kindness");Balance(132);
        Go("Доска заказов");
        var task=Options.Children.OfType<Button>().First();
        var gain=CurrencyStrip.GetPrice(task);
        Test(gain!=null && gain.IsVisible && gain.Value==Chronicle.WatchPay && gain.Children.OfType<TextBlock>().Any(t=>t.Text=="+"),"signed reward");
        Pick("Принять заказ");Balance(132);EarnTravelGear();
        int cash=State.Coins;
        Test(cash>=300 && cash%30!=0 && cash%300>=30,"mixed purse after first contracts");
        Walk(44,25);Balance(cash);Shot("coins-hud");
        KeyPress(Key.I);Shot("coins-pack");Back();
        Go("Тарва · Лавка");Pick("Сырьё и еда");
        var goods=Options.Children.OfType<Button>().Select(CurrencyStrip.GetPrice).Where(v=>v!=null).ToArray();
        Test(goods.Length>=8 && goods.All(v=>v.Value>0 && v.IsVisible && !v.Children.OfType<TextBlock>().Any()),"shop icons are prices");
        Shot("coins-trade");Pick("Янтарь");Shot("coins-units");
        var five=CurrencyStrip.GetPrice(Options.Children.OfType<Button>().First(b=>((TextBlock)b.Content).Text.Contains("Купить ×5")));
        Test(five.Value==5*State.Offer(Chronicle.Goods.Single(g=>g.Name=="Янтарь")) &&
            five.Children.OfType<StackPanel>().Count(p=>p.IsVisible)==2,"silver plus bronze quote");
        Pick("Назад к списку");Pick("Медный лом");Pick("Купить ×2");Back();
        int total=cash-2*State.Offer(Chronicle.Goods.Single(g=>g.Name=="Медный лом"));
        Balance(total);Reload();Balance(total);
        Go("Тарва · Постоялый двор");CheckPrice("Спать до",Chronicle.InnPrice);Back();
        Go("Тарва · Почта");CheckPrice("Взять посылку",Chronicle.DeliveryPay,true);Back();
        Go("Тарва · Лавка");CheckPrice("Купить пирог",Chronicle.LunchPrice);CheckPrice("Железо и уголь",Chronicle.SupplyPrice);
        Shot("coins-mira");Back();
        Go("Тарва · Мастерская");
        var weapon=State.Bag.Single(g=>g.Worn && g.Slot==Chronicle.WeaponSlot);
        if(Chronicle.RepairCost(weapon)>0)CheckPrice("Починить",Chronicle.RepairCost(weapon));
        Back();
        Go("Велис · Почтовая станция");CheckPrice("Нанять коня",State.Rental);
        var first=PostHouse.Stops.Single(s=>s.Town=="Велис");
        CheckPrice("Повозка в Тарву",first.FareTo(PostHouse.Stops.Single(s=>s.Town=="Тарва")));
        Shot("coins-rides");Back();Balance(total);
        w.Width=w.MinWidth;w.Height=w.MinHeight;w.UpdateLayout();
        // Pack a stress case after the unmodified early-game route.
        State.Add("Кварц",3);
        foreach(var g in Chronicle.Goods.Where(Chronicle.TrophyForSale))State.Add(g.Name,2);
        var icons=new HashSet<string>();
        foreach(var g in Chronicle.Goods.Where(Chronicle.TrophyForSale).Append(Chronicle.Goods.Single(g=>g.Name=="Кварц")))
        {
            var image=(BitmapSource)call("StockIcon",g.Name);
            var pixels=new byte[image.PixelHeight*image.PixelWidth*4];
            image.CopyPixels(pixels,image.PixelWidth*4,0);
            Test(icons.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(pixels))),"distinct stock "+g.Name);
        }
        int quartz=State.Shards,badge=State.Get("Бронзовая бляха"),due=State.TrophyPurse();
        KeyPress(Key.I);Pick("Трофеи");Shot("loot-pocket");
        Test(State.TrophyStock().Count()==34 && State.TrophyPurse()==due,"all 34 trophy stacks");
        Back();Go("Тарва · Лавка");Pick("Продать трофеи");CheckPrice("Выбрать трофеи",due,true);
        Pick("Выбрать трофеи");CheckPrice("Продать выбранное",due,true);
        Pick("Назад к списку");
        Test(State.TrophyPurse()==due && State.Coins==total,"preview and cancel do not sell");
        Pick("Выбрать трофеи");
        var tray=Options.Children.OfType<ScrollViewer>().Select(s=>s.Content).OfType<UniformGrid>().Single(t=>Equals(t.Tag,"trade-lots"));
        var toggles=tray.Children.OfType<Button>().ToArray();
        Test(toggles.Length==34 && toggles.All(t=>Chronicle.Goods.Any(g=>g.Name==(string)t.Tag && Chronicle.TrophyForSale(g))),"only tradeable stacks");
        var crown=toggles.Single(b=>Equals(b.Tag,"Корона зенита"));
        void Toggle(Button b){b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
        var all=Options.Children.OfType<DockPanel>().SelectMany(d=>d.Children.OfType<Button>()).Single(b=>Equals(b.Tag,"mark-lots"));
        Toggle(all);
        Test(!Options.Children.OfType<Button>().Single(b=>CurrencyStrip.GetPrice(b)!=null).IsEnabled,"empty trade blocked");
        Toggle(all);
        CheckPrice("Продать выбранное",due,true);
        Toggle(crown);
        tick(2);
        int pay=due-State.Get("Корона зенита")*State.Sale(Treasury.Loot[29]);
        var confirm=Options.Children.OfType<Button>().Single(b=>CurrencyStrip.GetPrice(b)!=null);
        var view=(ScrollViewer)w.FindName("SheetScroll");
        Test(new Rect(view.RenderSize).Contains(confirm.TransformToAncestor(view).TransformBounds(new Rect(confirm.RenderSize))),"quote fits minimum window");
        CheckPrice("Продать выбранное",pay,true);Shot("loot-trade");
        Pick("Продать выбранное");
        Test(State.Coins==total+pay && State.Shards==quartz && State.Get("Бронзовая бляха")==0 && badge>0 &&
            State.Get("Корона зенита")==2 && State.TrophyStock().Count()==1,"only the unchecked crowns and raw materials remain");
        Shot("loot-settled");
        Back();Reload();Balance(total+pay);
        Test(State.TrophyPurse()==due-pay && State.Shards==quartz,"selective sale persists");
        Exit();
    }
}
