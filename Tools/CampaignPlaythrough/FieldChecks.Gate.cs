#nullable disable
using System.Windows;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;

internal sealed partial class FieldChecks
{
    private void LakeRun()
    {
        w.Width=1340;w.Height=840;w.UpdateLayout();
        var nav=(WorldNavigation)get("navigation");
        foreach(string role in new[]{"Мечник","Друид","Крюкарь"})
        {
            New(role);
            if(role=="Друид"){Go("Угол героя");Pick("Покормить");}
            Go("Выйти на улицу");Teach();
            bool photo=role=="Мечник";
            if(photo)
            {
                Walk(48,10);
                call("WalkTo",new Point(48.55,9.95),null);Hike();tick(24);
                Shot("lake-north");KeyPress(Key.M);Shot("lake-map");KeyPress(Key.Escape);
            }
            Test(!State.Has("door") && nav.TravelPath(State,new Point(State.X,State.Y),new Point(60,8))==null,
                role+" north shore not a gate bypass");
            Pin("lake");
            Test(Trail.Nearby(State,NorthBank.Fishing),"at jetty");
            Pick("Забросить удочку");KeyPress(Key.F);
            Test(!State.FishedToday && State.Get(NorthBank.Perch)==0,"miss costs nothing");
            Pick("Ловить без спешки");Pick("Смотать леску");
            Test(get("fishing")==null && !State.FishedToday,"cancel costs nothing");
            Pick("Забросить удочку");
            if(photo)Shot("lake-cast");
            var watch=get("fishing");
            var clock=System.Diagnostics.Stopwatch.StartNew();
            int Frame()=>(int)watch.GetType().GetField("Prior",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(watch);
            while(Frame() is not (>=21 and <29) && clock.ElapsedMilliseconds<5500){System.Threading.Thread.Sleep(22);tick(1);}
            if(photo)Shot("lake-bite");
            if(photo)KeyPress(Key.Space);else if(role=="Друид")Pick("Подсечь");else KeyPress(Key.F);
            Test(State.FishedToday && State.Get(NorthBank.Perch)==1 && !State.LandPerch(),"one perch "+role);
            if(photo)Shot("lake-fish");
            Back();Reload();Test(State.Get(NorthBank.Perch)==1 && State.FishedToday,"fishing day saved");
            KeyPress(Key.F);Test(!Option("Забросить удочку"),"no second catch");
            Pick("К мельнице");Hike();Pick("Испечь   ·   Расстегай");
            Test(State.Get(NorthBank.Perch)==0 && State.Get(NorthBank.FishPie)==1 && !State.Bake(NorthBank.FishPie),"one fish pie");
            Pick("В сад за ягодами");Hike();Pick("Собрать ягоды");
            Pin("mill");Pick("Испечь   ·   Булочка");
            if(photo)Shot("lake-oven");
            Pick("На Старую площадь");Hike();Back();Reload();
            Test(State.Get(NorthBank.FishPie)==1 && State.Get(NorthBank.Bun)==1 && State.Picked(NorthBank.Orchard),"food and harvest persist");
            // An exhausted backpack is a separate fixture from the trip to the baker.
            State.Energy=20;
            KeyPress(Key.I);Pick(NorthBank.FishPie);Pick(NorthBank.Bun);Back();Reload();
            Test(State.Energy==58 && State.Get(NorthBank.FishPie)==0 && State.Get(NorthBank.Bun)==0,"bakery food from backpack after reload +24 and +14");
            Go("Личный дом");Go("Постель");Pick("Спать до");Go("Выйти на улицу");Pin("lake");
            Test(Option("Забросить удочку") && !State.Picked(NorthBank.Orchard),"new day, new catch");
            Back();Walk(44,2);Reload();Test(State.Y==2 && !nav.CanStand(State,new Point(44,1)),"dock save and water boundary");
            Walk(48,10);
            if(photo)
            {
                var gardener=Town["gardener"];
                int timeout=1600;
                while(gardener.Position.Y>10.9 && timeout-->0)CheckStreets(1);
                Test(gardener.Visible && gardener.Position.Y<=10.9,"gardener reached the orchard via the alley");
                Talk("gardener","lake-gardener");
                Walk(13,10);Shot("lake-west");
                Walk(48,20);Shot("lake-alley");
            }
            Walk(48,25);Exit();
        }
    }

    private void EastGate()
    {
        w.Width=1340;w.Height=840;w.UpdateLayout();
        var nav=(WorldNavigation)get("navigation");
        New("Друид");Go("Выйти на улицу");
        Walk(53,25);Shot("gate-shut");
        Test(!nav.CanStand(State,new Point(56,25)),"latch blocks the crossing");
        var cub=State.BearId;
        Walk(55,25);KeyPress(Key.F);Pick("Поднять засов");
        Test(State.Has("door"),"gate opened");
        Walk(53,25);System.Threading.Thread.Sleep(430);Shot("gate-open");
        Walk(57,25);Shot("gate-through");
        KeyPress(Key.F);Pick("Пройти через заставу");Hike();Test(State.X==53,"westbound gate button");
        Walk(55,25);KeyPress(Key.F);Pick("Пройти через заставу");Hike();Test(State.X==59,"eastbound gate button");
        Walk(59,25);Walk(48,10);
        call("WalkTo",new Point(48.55,9.95),null);Hike();tick(24);Shot("gate-north");
        Walk(44,3);Shot("gate-pier");
        Walk(39,10);Shot("gate-garden");
        Walk(51,10);Shot("gate-mill");
        Test(!nav.CanStand(State,new Point(56,10)),"north fence remains closed");
        Walk(55,9);
        var stop=nav.Move(State,new Point(55,9),new Vector(8,1));
        Test(stop.X<55.21,"diagonal cannot cross far from the opening");
        Walk(55,25);Reload();
        Test(State.Has("door") && State.BearId==cub && nav.CanStand(State,new Point(56,25)) &&
            !nav.CanStand(State,new Point(56,10)),"open latch and permanent fence after reload");
        Walk(59,25);Walk(53,25);Shot("gate-loaded");
        Walk(61,25);
        KeyPress(Key.J);Pick("Все маршруты");Pick("Гильдия");
        int timeout=300;
        var post=new Point(EastWatch.Column,EastWatch.Road);
        while(State.X>57 && timeout-->0)tick(1);
        Test(timeout>0 && nav.CanInteract(State,new Point(State.X,State.Y),post),"crossing the open post on the way to Velt");
        var prompt=(System.Windows.Controls.Button)w.FindName("PlacePrompt");
        bool offered=prompt.IsVisible;
        Shot("route-post");
        KeyPress(Key.F);
        Test(!offered && get("destination") is Landmark {Id:"guild"} &&
            !((FrameworkElement)w.FindName("Shade")).IsVisible,"F cannot divert the guild route to the gate");
        while(get("destination")!=null && timeout-->0)tick(1);
        Test(timeout>0 && ((System.Windows.Controls.TextBlock)w.FindName("SpeakerName")).Text=="Вельт" &&
            ((FrameworkElement)w.FindName("Shade")).IsVisible,"Velt receives the traveller");
        Shot("route-velt");
        Back();
        Walk(59,25);KeyPress(Key.J);Pick("Все маршруты");Pick("Гильдия");
        while(State.X>57 && timeout-->0)tick(1);
        call("RouteButton_Click",null,new RoutedEventArgs());tick(2);
        Test(timeout>0 && get("destination")==null && prompt.IsVisible,"stop restores nearby prompts");
        KeyPress(Key.F);
        Test(((System.Windows.Controls.TextBlock)w.FindName("SheetTitle")).Text=="Восточная застава","gate still usable after stopping");
        Back();
        Exit();
    }
}
