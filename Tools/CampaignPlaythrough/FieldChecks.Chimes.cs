#nullable disable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;

internal sealed partial class FieldChecks
{
    private void Chimes()
    {
        w.Width=w.MinWidth;w.Height=w.MinHeight;w.UpdateLayout();
        void Hover(GridPosition p)
        {
            w.GetType().GetField("cursor",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
                .SetValue(w,call("Arena",p));
            tick(2);
        }
        void Press(string id)
        {
            var b=(Button)w.FindName(id);
            w.UpdateLayout();
            var rect=b.TransformToAncestor(w).TransformBounds(new Rect(b.RenderSize));
            bool active=w.IsHitTestVisible;
            try
            {
                w.IsHitTestVisible=true;
                var hit=w.InputHitTest(new Point(rect.Left+rect.Width/2,rect.Top+rect.Height/2)) as DependencyObject;
                Test(b.IsVisible && b.IsEnabled && new Rect(w.RenderSize).Contains(rect) && hit!=null &&
                    (hit==b || b.IsAncestorOf(hit)),"clickable at "+w.Width+" · "+id);
            }
            finally{w.IsHitTestVisible=active;}
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));tick(2);
        }
        void Study(ChimeVoice tune)
        {
            Canvas Stage()=>Options.Children.OfType<Canvas>().Single(c=>c.Tag is ChimeStudy);
            ChimeStudy Current()=>(ChimeStudy)Stage().Tag;
            void Hit(GridPosition p)
            {
                var stage=Stage();
                var b=stage.Children.OfType<Button>().Single(button=>Equals(button.Tag,p));
                b.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice,0){RoutedEvent=Mouse.MouseEnterEvent});
                tick(2);
                if(Current().Room.ChimeAim)Shot("study-aim-"+tune);
                var enabled=w.IsHitTestVisible;
                try
                {
                    w.IsHitTestVisible=true;
                    var point=b.TranslatePoint(new Point(b.ActualWidth/2,b.ActualHeight/2),stage);
                    var hit=stage.InputHitTest(point) as DependencyObject;
                    Test(b.IsVisible && b.IsEnabled && hit!=null && (hit==b || b.IsAncestorOf(hit)),"lesson target "+p);
                }
                finally{w.IsHitTestVisible=enabled;}
                b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                tick(24);
            }
            var owner=State;
            int gold=owner.Coins,xp=owner.Experience,hp=owner.BearHp;
            var scroll=(ScrollViewer)w.FindName("SheetScroll");
            Shot("study-start-"+tune);
            Test(scroll.ScrollableWidth==0 && scroll.ScrollableHeight==0,"lesson fits minimum window");
            if(tune==ChimeVoice.Clear)
            {
                Hit(new(3,6));Test(Current().Retry,"took practice hit");
                KeyPress(Key.R);
            }
            Hit(tune==ChimeVoice.Hush?new(3,6):new(2,5));
            Test(Current().Room.ChimeReady && !Current().Retry,"captured in practice");
            KeyPress(Key.R);
            Test(Current().Room.ChimeAim,"practice aim");
            Hit(tune==ChimeVoice.Hush?new(4,6):new(5,5));
            Test(Current().Won && State.Has(ChimeStudy.Mark(tune)) && State.Battle==null &&
                gold==State.Coins && State.Experience==xp && State.BearHp==hp,"practice isolated "+tune);
            Shot("study-result-"+tune);
            Test(scroll.ScrollableHeight==0,"all actions fit");
        }

        foreach(string role in new[]{"Мечник","Друид","Крюкарь"})
        {
            New(role);
            int start=State.Coins;
            var cub=State.BearId;
            if(role=="Друид"){Go("Угол героя");Pick("Покормить Мороша");}
            Go("Выйти на улицу");Teach();
            Go("Наставница Эйра");Pick("Уроки Эйры");Pick("Чистый звон");
            Study(ChimeVoice.Clear);
            Back();Reload();Test(State.Has(ChimeStudy.Mark(ChimeVoice.Clear)),"saved lesson stamp");
            Go("Доска заказов");Pick("Принять заказ «Пропавший");
            Go("Засов заставы");Pick("Поднять засов");
            Go("Пещера звона");Pick("Войти в пещеру");
            if(role=="Друид")KeyPress(Key.Q);
            Tile(new(4,6));
            var f=Combat;
            Test(f.Marked(f.Player) && !f.ChimeReady,"incoming strike · "+role);
            if(role=="Мечник")ReadyShot("bell-danger");
            var dodge=f.Steps().Keys.Where(p=>p!=f.Player && !f.Marked(p) && !f.RouteTo(p).Contains(CaveEncounter.Trap))
                .OrderBy(p=>f.RouteTo(p).Count).ThenBy(p=>Math.Abs(p.X-f.Enemy.GridX)+Math.Abs(p.Y-f.Enemy.GridY)).First();
            int hp=f.State.Hp;
            Tile(dodge);
            Test(f.ChimeReady && f.State.Hp==hp && f.CaughtReply==0 && f.State.ChimePattern==0,"charge through movement · "+role);
            ReadyShot("bell-ready-"+role);
            int n=f.State.Turn;
            Press("ChimeButton");Tile(new(0,0));KeyPress(Key.Escape);
            Test(!f.Aiming && f.ChimeReady && n==f.State.Turn,"invalid then cancel, no turn");
            Reload();f=Combat;
            Test(f.ChimeReady && !f.Aiming && f.State.Turn==n,"charge survives reload");
            KeyPress(Key.R);Hover(f.Enemy.Position);
            var cast=f.ChimePreview;
            Test(cast!=null && cast.Targets.Single()==f.Enemy && cast.Cells.Single()==f.Enemy.Position,"exact point forecast");
            Shot("bell-aim-"+role);
            int life=f.FocusLife;
            Tile(cast.Centre);
            Test(f.FocusLife==Math.Max(0,life-cast.Power) && !f.ChimeReady && f.State.ChimeSpent && f.State.Turn==n+1,
                "reflected once · "+role);
            if(role=="Мечник")ReadyShot("bell-after");
            Reload();f=Combat;KeyPress(Key.R);
            Test(!f.Aiming && !f.ChimeReady && f.State.ChimeSpent && f.State.Turn==n+1,"cannot refill on load");
            for(int i=0;i<30 && !Combat.Won;i++)FightTurn(Combat);
            Test(Combat.Won && !State.Has("watch.badge"),"manual departure");
            if(!Combat.CanExit)Tile(Combat.Grid.Room.Exit);
            KeyPress(Key.F);
            Go("Гильдия");Pick("Сдать жетон");Back();Reload();
            Test(State.Has("watch.paid") && State.BearId==cub && State.Reputation==3 && State.Coins==start+65+Chronicle.WatchPay,
                "one contract payout after rebound · "+role);
            if(role=="Крюкарь")RoadSong();
            Exit();
        }

        void RoadSong()
        {
            int money=State.Coins;
            foreach(var leg in Highway.Both)
            {
                // Start at the second bridge with a D-rank fixture. The first
                // walk starts in Velis after the unmodified guild hand-in.
                if(leg==Highway.Rune)
                {
                    State.Rank=2;
                    call("PlaceTraveller",new Point(leg.Cut,25));
                }
                var stop=TrailStop.All[16*leg.Index];
                string to=PostHouse.Stops[leg.Index+1].Id;
                call("Approach",to);
                int budget=600;
                while((State.Road!=leg || State.X<stop.Place.X-11) && budget-->0)tick(1);
                Test(budget>0 && get("destination") is Landmark marker && marker.Id==to,"no forced stop · "+leg.Title);
                Shot("bell-road-"+leg.Index);
                if(leg==Highway.Copper)Press("BellInvite");
                else
                {
                    KeyPress(Key.M);
                    Shot("bell-atlas");
                    var link=Options.Children.OfType<Panel>().Single(p=>Equals(p.Tag,"atlas.stops"))
                        .Children.OfType<Button>().Single(b=>Equals(b.Tag,stop.Place.Id));
                    link.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                }
                Hike();
                Test(stop.InRange(State) && State.RoadDestination==to,"walk up to bellpost");
                Pick("Выучить напев");
                var voice=leg.Tune();
                KeyPress(Key.D2);
                Test(!State.Knows(voice),"wrong note, no voice");
                Shot("bell-retry-"+leg.Index);
                Pick("Послушать ещё");
                WaitForBoard(340);
                Shot("bell-score-"+leg.Index);
                foreach(int i in voice.Notes())KeyPress(Key.D1+i);
                Test(State.Knows(voice) && State.Voice==voice,"played "+voice.Title());
                Shot("bell-result-"+leg.Index);
                Pick("Испытать напев");
                Study(voice);
                Pick("Продолжить путь");
                Test(get("destination") is Landmark p && p.Id==to,"resumed original route");
                Reload();
                Test(State.Voice==voice && State.Coins==money && State.Knows(ChimeVoice.Roll),"permanent tune, no farm");
            }

            // Reproducible group with two adjacent escorts and a telegraph.
            Test(ChimeStudy.Mastered(State),"all three bells");
            var site=RoadDungeon.All[0];
            State.X=site.Door.X;State.Y=site.Door.Y+1;
            State.Values["floor."+site.Id]=1;
            Test(State.Descend(site)!=null,"group room");
            var room=State.Battle;
            room.Player=new(3,6);room.Guards[0].At=new(4,6);room.Guards[1].At=new(4,5);
            room.Guards[0].Strike=room.Player;
            room.Turn=1;room.ChimePattern=0;
            call("Begin",State);tick(3);
            Reload();KeyPress(Key.R);Hover(new(4,6));
            Test(Combat.ChimePreview?.Silenced.Length==1,"hush silences the marked windup");
            Shot("bell-hush");
            Press("ChimeSwitch");KeyPress(Key.Tab);Hover(new(4,6));
            Test(State.Voice==ChimeVoice.Roll && Combat.ChimePreview?.Targets.Length==2,"roll catches both escorts");
            w.Width=1340;w.Height=840;w.UpdateLayout();tick(3);Hover(new(4,6));
            Shot("bell-roll");
            Tile(new(4,6));
            Test(Combat.HitsThisTurn.Count(h=>h.Source==HitSource.Action)==2,"one hit per forecast foe");
            if(get("turnMotion") is TurnMotion m)
            {
                m.Started=System.Diagnostics.Stopwatch.GetTimestamp()-
                    (long)(System.Diagnostics.Stopwatch.Frequency*((m.Contact+62)/1000d));
                tick(1);capture("bell-cast");
            }
            Reload();
            Test(State.Voice==ChimeVoice.Roll && Combat.State.ChimeSpent,"chosen tune and spent charge restored");
        }
    }
}
