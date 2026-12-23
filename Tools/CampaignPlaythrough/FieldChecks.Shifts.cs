#nullable disable
using LabyrinthOfAncients.Engine;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

internal sealed partial class FieldChecks
{
    private void Shifts()
    {
        New("Мечник");Go("Выйти на улицу");Teach();
        Walk(41,25);
        Test(!Town["nera"].Visible,"Nera absent before rescue");
        void AtHour(int hour)
        {
            State.Minutes=State.Day*1440+60*hour;
            tick(2);
        }
        void Find(string id,string title)
        {
            var n=Town[id];
            int frames=400;
            while((n.Position-n.Plan.Post).Length<2.1 && frames-->0)CheckStreets(1);
            Test(frames>0 && n.Visible && n.Nearby(State),id+" on rounds");
            var at=n.Position;
            var actual=State.ContactAt(id,n.Plan.Post);
            Test(actual==at && State.DutyLine(id)!=null,id+" marker follows feet");
            KeyPress(Key.J);Pick("Все маршруты");
            Test(Options.Children.OfType<Button>().Any(b=>b.Content is TextBlock t &&
                t.Text.Contains(title) && b.ToolTip?.ToString().Contains($"{at.X:0}, {at.Y:0}")==true && t.Text.Contains("Обход")),id+" journal position and hours");
            Pick(title);
            int steps=480;
            while(get("destination")!=null && steps-->0)CheckStreets(1);
            Test(steps>0 && State.InReachOf(id,(int)n.Plan.Post.X,(int)n.Plan.Post.Y) &&
                ((List<string>)get("speechPages")).Contains(State.DutyLine(id).Split('·').Last().Trim()),id+" talk on route");
            if(id is "guild" or "chart" or "masters" or "oren")Shot("shifts-"+id);
            // The pier also offers «Вернуться в Тарву». Close the sheet without sailing.
            KeyPress(Key.Escape);
        }

        AtHour(10);Find("archive","Архив Леты");
        AtHour(17);Find("guild","Гильдия");
        CheckStreets(3);
        var v=Town["guild"].Position;
        Reload();
        Test((Town["guild"].Position-v).Length<1,"Velt resumes walk");
        State.Flags.Add("rescue.taken");CheckStreets(160);
        Test(Town["guild"].Position==Town["guild"].Plan.Shelter &&
            Town["archive"].Position==Town["archive"].Plan.Shelter,"muster at board and archive");
        State.Flags.Add("rescue.square");AtHour(20);
        Find("nera","Дозорная Нэра");
        CheckStreets(120);
        Test(Town["guild"].Position==Town["guild"].Plan.Post,"evening guild service");

        State.Rank=2;State.Flags.Add("door");Walk(163,25);
        AtHour(11);Find("tutor","Рунница Сена");
        AtHour(14);Find("masters","Дом мастеров");
        Test(State.AtCollege,"Ruta accepts work on her rounds");
        Walk(100,41);AtHour(15);Find("harbour","Причал Таль");
        Go("Причал Таль");Pick("Взяться за огни");
        Go("Склад сигнальных");Pick("Взять янтарное");Go("Западный створ");Pick("Зажечь западный");
        Go("Причал Таль");Pick("Получить плату за огни");Go("Причал Таль");Pick("Отплыть в Лиор");
        AtHour(9);Find("chart","Картограф Ильта");
        Walk(10,12);
        State.Minutes=(State.Day-1)*1440+1079;CheckStreets(2);
        State.Elapse(1);CheckStreets(40);
        var kel=Town["shells"];
        Test(kel.Walking && State.HoursOpen==0,"Kel closes on time");
        Shot("shifts-shore");
        var shore=kel.Position;
        Reload();
        Test((kel.Position-shore).Length<1,"Kel resumes homeward trip");
        CheckStreets(160);
        Test(!kel.Visible && kel.Position==kel.Plan.Home,"Kel arrived at lodge");
        Go("Лавка Кела");Pick("К Дому моряков");
        int timeout=320;
        while(get("destination")!=null && timeout-->0)CheckStreets(1);
        Pick("Спать до 08:00");CheckStreets(2);
        Test(kel.Visible && kel.Position==kel.Plan.Post && State.HoursOpen==1,"Kel back next morning");
        Walk(27,23);Find("salter","Солевар Нис");
        Walk(8,21);AtHour(9);Find("pier","Шхуна в Тарву");
        Go("Шхуна в Тарву");Pick("Вернуться в Тарву");
        Test(!Town["chart"].Visible && !Town["salter"].Visible && !kel.Visible && !Town["pier"].Visible,
            "islanders do not leak into valley");
        Walk(92,23);
        var lian=Town["atelier"];
        AtHour(17);Test(lian.Visible && lian.Position==lian.Plan.Post,"Lian staffed before close");
        var blade=new Gear { Name="Клинок",Slot=Chronicle.WeaponSlot,Power=4,Worn=true };
        State.Coins=Chronicle.EnchantFee;State.Bag.Add(blade);
        State.Elapse(30);CheckStreets(2);
        Test(State.OrderRune(blade) && State.Minutes%1440==1080,"engraving ends at the closing bell");
        var justClosed=State.Snapshot();
        var resumed=System.Text.Json.JsonSerializer.Deserialize<Chronicle>(justClosed);
        var rejoin=new TownResident(lian.Plan);
        rejoin.Bind(new WorldNavigation(),resumed);
        Test(rejoin.Visible && rejoin.Position==lian.Plan.Post,"restoring before first step does not teleport Lian");
        CheckStreets(50);
        Test(lian.Walking && State.HoursOpen==0,"Lian leaves at closing time");
        Shot("shifts-lockbox");
        var left=lian.Position;
        Reload();
        Test((lian.Position-left).Length<1 && State.Service?.Id==blade.Id,"Lian and paid item after reload");
        CheckStreets(290);
        Test(!lian.Visible && lian.Position==lian.Plan.Home,"Lian indoors");
        var box=(Point)call("Screen",93.0,20.0);
        Test(call("PickPlace",box) is Landmark {Id:"atelier"},"lockbox opens the same service");
        Go("Тарва · Мастерская");
        Test(!Option("Лавка Лиана"),"only the lockbox is available after hours");
        Pick("Забрать заказ");Reload();
        Test(State.Bag.Single(g=>g.Id==blade.Id).Rune==Chronicle.EnchantGrade && !State.CollectRune() &&
            State.Coins==0,"night collection by ID, no second fee or copy");
        AtHour(8);
        Test(lian.Position==lian.Plan.Post && lian.Visible,"Lian returned next morning");
        Walk(78,14);
        Test(!Town["tessa"].Nearby(State),"Tessa hidden before clue");
        State.Contracts["search"]=new GuildJob{State=JobState.Active,Stage=1};
        AtHour(10);Find("tessa","Почтальон Тесса");
        Go("Почтальон Тесса");Pick("Взять записку");
        Test(State.StepOf("search")==2 && !Town["tessa"].Nearby(State),"note from mobile Tessa");
        Walk(42,25);
        Test(!Town["oren"].Nearby(State),"Oren hidden before heart choice");
        State.Flags.Add("heart.beats");
        AtHour(14);Find("oren","Дозорный Орен");
        var beats=State.DutyLine("oren");
        State.Flags.Remove("heart.beats");State.Flags.Add("heart.still");
        Test(State.DutyLine("oren") is {} still && still!=beats,"Oren reacts to both outcomes");
        Exit();
    }

    private void Lights()
    {
        foreach(string role in new[]{"Мечник","Друид","Крюкарь"})
        {
            New(role);
            if(role=="Друид"){Go("Угол героя");Pick("Покормить Мороша");}
            Go("Выйти на улицу");Teach();
            KeyPress(Key.M);AtlasDetails();Pick("Путевые огни");Pick("Красильный двор");Hike();
            Test(State.X<56 && Option("Поднять засов"),"light route respects watch gate");
            Back();
            Go("Доска заказов");Pick("Принять заказ");Go("Засов заставы");Pick("Поднять засов");
            EarnTravelGear();
            KeyPress(Key.M);AtlasDetails();Pick("Путевые огни");Pick("Арфа ветра");Hike();
            Test(State.Rank==1 && State.X<150 && !State.Has("light.windharp") &&
                ((TextBlock)w.FindName("SheetTitle")).Text.Contains("Врата Ирдена"),"no rank bypass");
            Back();
            Go("Гильдия");Pick("Подтвердить два заказа");Back();
            int xp=State.Experience,count=0;
            var order=role=="Друид"?WatchLight.All.Reverse():WatchLight.All.AsEnumerable();
            foreach(var lamp in order)
            {
                var sign=lamp.Sign;
                int before=State.Get(lamp.Item);
                if(count%2==0){KeyPress(Key.J);Pick("Поручения и открытия");}
                else {KeyPress(Key.M);AtlasDetails();}
                Pick("Путевые огни");Pick(sign.Title);Hike();
                Test(Option(lamp.Action) && Trail.Nearby(State,sign) && State.LitCount==count &&
                    State.Get(lamp.Item)==before && State.Experience==xp,role+" inspect "+lamp.Id);
                Back();
                Walk(sign.X,sign.Y+1);
                var nav=(WorldNavigation)get("navigation");
                var foot=new Point(sign.X,sign.Y-1);
                var from=new Point(State.X,State.Y);
                var click=(Point)call("Screen",(double)sign.X,sign.Y-1.6);
                Test((Landmark)call("Nearby")==sign && (Landmark)call("PickPlace",click)==sign &&
                    !nav.CanStand(State,foot) && nav.Move(State,from,new Vector(0,-5)).Y>=foot.Y+.74,
                    "live hitbox and solid base "+lamp.Id);
                KeyPress(Key.F);Pick(lamp.Action);count++;xp+=8;
                if(count==WatchLight.All.Length)
                {
                    Test(Option("Сложить карту"),"final page offered");
                    Pick("Сложить карту");if(role=="Мечник")Shot("lights-note");
                }
                Back();Reload();
                Test(State.Has(lamp.Flag) && State.Get(lamp.Item)==before+1 && State.Experience==xp && State.LitCount==count &&
                    State.Leaves().Count(p=>p.Id==lamp.Flag)==1,"item and page after reload "+lamp.Id);
                if(role=="Мечник")Shot("lit-"+lamp.Id);
                KeyPress(Key.F);
                Test(!Option(lamp.Action) && Option("Открыть запись") && State.Get(lamp.Item)==before+1,
                    "no repeat after F "+lamp.Id);
                Back();
            }
            KeyPress(Key.M);AtlasDetails();Pick("Путевые огни");
            if(role=="Мечник")Shot("lights-book");
            Test(Option("Восьмой огонь") && State.Leaves().Count(p=>p.Id=="watch.line")==1,"complete in book "+role);
            Back();Go("Личный дом");Go("Выйти на улицу");Reload();
            Test(State.LitCount==7 && State.Has("door") && State.Rank==2,"return to Velis "+role);
            Exit();
        }
    }

    private void Quarters()
    {
        New("Крюкарь");Go("Выйти на улицу");Teach();
        State.Rank=2;State.Flags.Add("door");
        foreach(var (name,x,y) in new (string Name,int X,int Y)[]{
            ("velis",16,40), ("old",43,40), ("copper",62,10), ("tarva",100,11),
            ("runeroad",144,38), ("irden",170,11), ("south",168,40)})
        {
            Walk(x,y);tick(12);Shot("quarters-"+name);
        }
        Exit();
    }
}
