#nullable disable
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;

internal sealed partial class FieldChecks
{
    // Prepared equipment is intentionally crowded. Inspect actual pockets and
    // validate the prices and results of a swap in the smallest supported window.
    private void GearSwap()
    {
        w.Width=w.MinWidth;w.Height=w.MinHeight;w.UpdateLayout();
        New("Друид");
        State.Flags.UnionWith(["door","cub.fed","awake","blade.paid","watch.paid","chart.paid"]);
        State.Rank=2;State.Coins=525;
        Test(State.JoinSmiths(),"smith");
        Gear Piece(string key,int rune=0,int lining=0)
        {
            var p=Outfitting.Find(key);
            var piece=new Gear{Slot=p.Slot,Name=p.NameFor(State),Power=p.Power,Blueprint=p.Id,Rune=rune,Lining=lining,
                Quality=p.Tier==4?GearQuality.Legendary:GearQuality.Epic};
            State.Bag.Add(piece);
            return piece;
        }
        foreach(string key in new[]{"ore","sail","gather","leaves","quilt","mantle","claw","twin","redsky","fleece","coil","hourglass","glow","echo","silk","moonbow"})
            Piece(key);
        State.Add(Chronicle.RepairKit,2);State.Add("Перламутр",2);State.Add("Лунная соль");
        Test(State.Equip(Piece("zenith",2)) && State.Equip(Piece("plate",2,3)) && State.Equip(Piece("atlas",2)),"equipped set");
        var replacement=Piece("crest",3);
        var broken=Piece("shell");
        broken.Durability=0;
        var target=Piece("clouds",2,3);target.Durability=3;
        void CheckPortrait(string id)
        {
            var portrait=((Image)w.FindName("JourneyPortrait")).Source;
            Test(State.WeaponArt==id && ReferenceEquals(portrait,call("HeroBadge",State.Name,State.TrainingStage,id)),
                "HUD carries "+id);
        }
        Reload();
        CheckPortrait("zenith");
        KeyPress(Key.I);
        void Inspect(Gear piece,string shot)
        {
            var item=State.Bag.Single(g=>g.Id==piece.Id);
            var expected=State.CompareWithWorn(item);
            var before=State.Snapshot();
            var putOn=BagActions.Select(Options,"Надеть   ·   "+item.Name);
            Test(putOn!=null && State.Snapshot()==before,"free comparison "+shot);
            var details=(StackPanel)putOn.Parent;
            var total=GearStats.Of(item);
            var benefits=details.Children.OfType<StackPanel>().Single(x=>Equals(x.Tag,"bonuses"));
            Test(benefits.Children.OfType<StackPanel>().Select(p=>int.Parse(p.Children.OfType<TextBlock>().Single().Text))
                .SequenceEqual(new[]{total.Attack,total.Health,total.Energy}.Where(v=>v!=0)),"total stats "+shot);
            var chips=details.Children.OfType<StackPanel>().Single(x=>Equals(x.Tag,"comparison"));
            int[] read=chips.Children.OfType<StackPanel>().Select(p=>int.Parse(p.Children.OfType<TextBlock>().Single().Text)).ToArray();
            Test(read.SequenceEqual(new[]{expected.Attack,expected.Health,expected.Energy}.Where(v=>v!=0)),"stat preview "+shot);
            var viewport=(ScrollViewer)w.FindName("SheetScroll");
            var rect=putOn.TransformToAncestor(viewport).TransformBounds(new Rect(putOn.RenderSize));
            Test(new Rect(viewport.RenderSize).Contains(rect),"action visible at minimum width "+rect);
            Shot(shot);
            int damage=State.BasicDamage,hp=State.BattleHealth,energy=State.MaxEnergy;
            putOn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));tick(2);
            Test(item.Worn && new GearStats(State.BasicDamage-damage,State.BattleHealth-hp,State.MaxEnergy-energy)==expected,"equipped "+shot);
        }
        Inspect(target,"bag-armour");
        Inspect(replacement,"bag-charms");
        Inspect(State.Bag.Single(g=>g.Blueprint=="moonbow"),"bag-legend");
        var slot=BagActions.Select(Options,broken.Name);
        Test(slot==null && State.Bag.Single(g=>g.Id==broken.Id).Durability==0,"cannot equip damaged item");
        Shot("bag-broken");
        void OpenSlot(string key)
        {
            var b=BagActions.Select(Options,"Ячейка   ·   "+key);
            Test(b!=null && Equals(b.Tag,"equipped"),"quick view "+key);
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));tick(3);
        }
        Back();
        tick(2);
        CheckPortrait("moonbow");
        Test(((Button)w.FindName("JourneyPack")).Content.ToString().Contains("!") && ((Border)w.FindName("RepairBadge")).IsVisible,"wear warning by hotkey");
        KeyPress(Key.I);
        Test(BagActions.Select(Options,"Ремкомплект   ·   3 → 9")!=null,"I goes to damaged gear");
        var original=State.Snapshot();
        OpenSlot(Chronicle.WeaponSlot);
        Test(BagActions.Select(Options,"Снять   ·   "+State.Bag.Single(x=>x.Blueprint=="moonbow").Name)!=null,"same equipped weapon");
        OpenSlot(Chronicle.CharmSlot);
        Test(BagActions.Select(Options,"Снять   ·   "+replacement.Name)!=null,"same equipped charm");
        OpenSlot(Chronicle.CoatSlot);
        Test(State.Snapshot()==original && BagActions.Select(Options,"Снять   ·   "+target.Name)!=null,"no side effects while inspecting");
        var repair=BagActions.Select(Options,"Ремкомплект   ·   3 → 9");
        var scroll=(ScrollViewer)w.FindName("SheetScroll");
        Test(repair!=null && new Rect(scroll.RenderSize).Contains(repair.TransformToAncestor(scroll).TransformBounds(new Rect(repair.RenderSize))),"kit result visible");
        Shot("bag-wear");
        repair.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));tick(2);
        Shot("bag-repaired");
        Back();Reload();
        Test(!((Button)w.FindName("JourneyPack")).Content.ToString().Contains("!") && !((Border)w.FindName("RepairBadge")).IsVisible,"unequipped broken piece does not light the HUD");
        Test(State.Bag.Single(g=>g.Id==target.Id).Durability==9 && State.Get(Chronicle.RepairKit)==1 &&
            State.Bag.Single(g=>g.Id==broken.Id).Durability==0,"only marked coat repaired, one kit spent");
        Test(State.Wears("clouds") && State.Wears("crest") && State.Wears("moonbow"),"set after reload");
        CheckPortrait("moonbow");
        State.Flags.Add("mine.paid");
        w.Width=1340;w.Height=840;w.UpdateLayout();
        Go("Выйти на улицу");
        Walk(144,33);Reload();
        var paw=(Point)get("bearPosition");
        Test(State.BearStage==3 && (paw-new Point(144-1.95,33)).Length<.01,"mature bear under tree "+paw);
        for(int i=0;i<3;i++)KeyPress(Key.Add);
        Shot("bear-canopy");
        KeyPress(Key.NumPad0);
        Exit();
    }
}
