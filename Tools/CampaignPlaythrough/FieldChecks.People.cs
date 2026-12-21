#nullable disable
using LabyrinthOfAncients.Engine;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

internal sealed partial class FieldChecks
{
    private Dictionary<string,TownResident> Town=>(Dictionary<string,TownResident>)get("residents");
    private void CheckStreets(int frames)
    {
        var nav=(WorldNavigation)get("navigation");
        var locals=Town.Values.ToArray();
        for(int i=0;i<frames;i++)
        {
            var previous=locals.Select(n=>n.Position).ToArray();
            tick(1);
            for(int j=0;j<locals.Length;j++)
            {
                var npc=locals[j];var at=npc.Position;
                if(!npc.Visible || !npc.Nearby(State))continue;
                if(!nav.CanStand(State,at))throw new Exception(npc.Plan.Id+" in obstacle "+at);
                if(npc.Walking && (Math.Abs(previous[j].X-at.X)>.0001 && Math.Abs(previous[j].Y-at.Y)>.0001 &&
                    !nav.Clear(State,previous[j],at) || (at-previous[j]).Length>npc.Plan.Speed*.061))
                    throw new Exception(npc.Plan.Id+" crossed a corner or jumped");
            }
        }
    }

    private void Talk(string id,string photo="")
    {
        var person=Routine.Passers.Single(p=>p.Id==id);
        int spoke=State.Get("talk."+id);
        call("Walk",person.X,person.Y,person);
        int timeout=520;
        while(get("destination")!=null && timeout-->0)CheckStreets(1);
        Test(State.Get("talk."+id)==spoke+1 && ((TextBlock)w.FindName("SheetTitle")).Text==person.Title,
            "speak to "+person.Title);
        if(photo!="")Shot(photo);
        Back();
    }

    private void People()
    {
        New("Мечник");Go("Выйти на улицу");
        Walk(19,26);
        KeyPress(Key.F);
        Test(State.Get("talk.baker")==1,"local prompt and F on the square");
        Shot("people-olma");Back();
        Teach();Talk("gardener");Go("Засов заставы");Pick("Поднять засов");
        Walk(100,26);Talk("mariner");Walk(100,38);
        bool seenPier=false,seenMarket=false;
        for(int i=0;i<960;i++)
        {
            CheckStreets(1);
            var sailor=Town["mariner"];
            if(!seenPier && sailor.Position.Y>40.7){seenPier=true;Shot("people-harbour");}
            if(seenPier && sailor.Position.Y<27.15){seenMarket=true;break;}
        }
        Test(seenMarket,"Finn passed the back houses and returned from the pier");
        Walk(100,25);
        // Set the clock and its fractional walking minute together. The
        // earlier hike varies with the route and the sailor's location.
        State.Minutes=17*60+59;State.WalkRemainder=Chronicle.WalkPerMinute-1.5;
        CheckStreets(2);
        var mira=Town["grocer"];var ren=Town["courier"];
        Test(mira.Position==mira.Plan.Post && ren.Position==ren.Plan.Post && State.HoursOpen==1,"both shops staffed until closing");
        Shot("people-open");
        Walk(101,25);
        Test(State.HoursOpen==1 && State.Minutes==17*60+59,"still open half a step before the bell");
        Walk(102,25);
        Test(State.Minutes==18*60,"walking advances to closing bell");
        CheckStreets(22);
        Test(State.HoursOpen==0 && mira.Visible && ren.Visible && (ren.Position-ren.Plan.Post).Length>.2,"shopkeepers close at 18 and walk home");
        var before=mira.Position;
        Shot("people-closing");
        Reload();
        Test((mira.Position-before).Length<1.2 && mira.Visible && mira.Walking,"resume commute mid-walk");
        CheckStreets(140);
        Test(!mira.Visible && !ren.Visible && mira.Position==mira.Plan.Home && ren.Position==ren.Plan.Home,"Mira and Ren reached separate doors");
        Shot("people-after");
        Go("Лавка Миры");
        Test(!Option("Купить пирог") && Option("К постоялому двору"),"closed sign, no trading");
        Pick("Вернуться   Esc");
        State.Minutes=1440+459;
        CheckStreets(1);
        State.Elapse(1);
        CheckStreets(22);
        Test(mira.Visible && ren.Visible && mira.Walking && ren.Walking && State.HoursOpen==0,"morning commute before opening");
        CheckStreets(140);
        Test(mira.Position==mira.Plan.Post && ren.Position==ren.Plan.Post,"opening positions");
        State.Elapse(20);CheckStreets(2);
        Go("Лавка Миры");
        Test(Option("Сырьё и еда") && State.HoursOpen==1 && State.MarketDay,"trading resumes on fair day");Back();
        Shot("people-fair");
        State.Rank=2;
        Walk(169,26);Talk("reader","people-reader");
        Reload();
        Test(Routine.Passers.All(p=>State.Get("talk."+p.Id)>0),"conversation state saved in all three towns");
        Exit();
    }

    private void Patrol()
    {
        New("Крюкарь");Go("Выйти на улицу");
        Test(State.X==8 && State.Y==24,"safe doorstep");
        var nav=(WorldNavigation)get("navigation");
        Walk(8,22);
        for(int i=0;i<15;i++)call("MoveWorld",new Vector(0,-1),.06);
        Test(State.Y is >=21.74 and <22,"head-on collision");
        for(int i=0;i<8;i++)call("MoveWorld",new Vector(1,-1),.06);
        Test(State.X>9 && State.Y>=21.74 && nav.CanStand(State,new Point(State.X,State.Y)),"slide along wall diagonally");
        Walk(4,17);Walk(13,17);Walk(13,24);
        Test(Town["mentor"].Position==new Point(14,25),"Eira waits before first training");
        Teach();Walk(9,24);
        bool north=false,west=false,returned=false;
        var mentor=Town["mentor"];
        for(int i=0;i<660;i++)
        {
            CheckStreets(1);
            if(!north && mentor.Position.Y<18 && mentor.Position.X<=8)
            {
                north=true;
                Shot("people-north");
                var at=mentor.Position;
                Reload();
                var restored=Chronicle.Load((string)get("savePath")).Residents["mentor"];
                Test((new Point(restored.X,restored.Y)-at).Length<1e-8 && (mentor.Position-at).Length<=.8 &&
                    mentor.Position.X<=at.X,$"Eira behind house after reload, saved {at}, five ticks later {mentor.Position}");
            }
            if(north && !west && mentor.Position.X<5 && mentor.Position.Y>19)
            {
                west=true;
                Shot("people-west");
            }
            if(west && (mentor.Position-mentor.Plan.Post).Length<.1){returned=true;break;}
        }
        Test(returned,"Eira walked around the cottage and returned");
        Go("Кузница Торна");Back();Go("Личный дом");
        Test(State.Region=="Дом" && nav.CanStand(State,new Point(State.X,State.Y)),"enter the house");
        Go("Выйти на улицу");
        Test(State.Region=="Долина" && State.X==8 && State.Y==24,"exit to the right street");
        Go("Доска заказов");Pick("Принять заказ");Go("Засов заставы");Pick("Поднять засов");
        Go("Пещера звона");Pick("Войти в пещеру");
        Test(Combat!=null,"battle accessible after the patrol");Exit();
    }
}
