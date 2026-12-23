#nullable disable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

internal sealed partial class FieldChecks
{
    private void OpeningRecovery()
    {
        void Follow(string id)
        {
            tick(3);
            var button=(Button)w.FindName("RouteButton");
            Test(button.IsVisible && button.IsEnabled && get("displayedStop") is Landmark target && target.Id==id,
                "retry route "+id+" · "+((TextBlock)w.FindName("StatusLine")).Text);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            tick(2);
            int budget=800;
            while(get("destination")!=null && budget-->0)tick(1);
            Test(budget>0,"retry arrival");
        }
        foreach(string role in new[]{"Мечник","Друид","Крюкарь"})
        {
            New(role);
            int money=State.Coins;
            var cub=State.BearId;
            if(role=="Друид"){Follow("training");Pick("Покормить Мороша");}
            Follow("street");
            Teach();
            if(role!="Крюкарь"){Follow("board");Pick("Принять заказ «Пропавший");}
            if(role=="Крюкарь")Go("Засов заставы");else Follow("door");
            Pick("Поднять засов");
            if(role=="Крюкарь")
            {
                // Exploring before signing is legal. The badge must remain
                // obtainable without another kill or a second cave payout.
                Go("Пещера звона");FinishRecovery(false);
                Reload();Follow("board");Pick("Принять заказ «Пропавший");
                Reload();Follow("cave");
                Pick("Осмотреть вещи и забрать жетон");
            }
            else
            {
                Follow("cave");Pick("Войти в пещеру");
                if(role=="Мечник")
                {
                    Tile(new(4,6));KeyPress(Key.Q);
                    int left=Combat.FocusLife;
                    for(int i=0;i<60 && Combat!=null && Combat.State.Hp>0;i++)
                    {
                        KeyPress(Key.Q);
                        if(Combat!=null && Combat.FocusLife!=left)throw new Exception("progress from repeated shields");
                    }
                    ReadyShot("retry-sword");
                    Test(Combat==null && ((TextBlock)w.FindName("TrailMessage")).Text.Contains("Поражение"),"loss at entrance");
                    Reload();
                }
                else
                {
                    for(int i=0;i<12 && Combat.Deployed;i++)
                        Tile(Combat.Player.Y==6?new(1,5):new(1,6));
                    Test(Combat.BearDown && State.BearHp==0,"bear injured through ordinary play");
                    var abandon=(Button)w.FindName("UseButton");
                    Test(abandon.IsVisible && abandon.IsEnabled,"retreat available");
                    abandon.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));tick(4);
                    Reload();Shot("retry-rest");
                    Follow("home");Follow("sleep");Pick("Спать до");
                    Reload();
                    Test(State.Day==2 && State.BearHp==State.BearMax && State.BearId==cub,"same companion after rest");
                    Follow("street");
                }
                Test(Combat==null && !State.Has("cave") && State.Energy==100 && State.Coins==money &&
                    State.Reputation==0 && State.Has("watch.taken"),"no fee or reward for loss/retreat");
                Follow("cave");FinishRecovery(true);
            }
            Follow("guild");Pick("Сдать жетон");Back();Reload();
            Test(State.Has("watch.paid") && State.Reputation==3 && State.Energy==75 && State.BearId==cub &&
                State.Coins==money+65+Chronicle.WatchPay,"recovered with one payout "+role);
            Exit();
        }
        void FinishRecovery(bool signed)
        {
            Pick("Войти в пещеру");
            Test(get("patrolHint") is PatrolHint hint && ((TextBlock)w.FindName("StatusLine")).Text==hint.Text,
                "contextual advice active even after dismissing the one-time card");
            for(int i=0;i<30 && !Combat.Won;i++)FightTurn(Combat);
            Test(Combat.Won && State.Has("watch.taken")==signed && !State.Has("watch.badge"),"manual departure on recovery");
            if(!Combat.CanExit)Tile(Combat.Grid.Room.Exit);
            KeyPress(Key.F);
            Test(Combat==null && State.Has("cave") && State.Has("watch.badge")==signed,"badge only if signed");
        }
    }

    // Use visible actions, never the all-destinations list or a prepared hero.
    // Tick accelerates walking. ReadyShot waits for the real combat animation.
    private void Opening(string singleRole=null)
    {
        bool live=singleRole!=null;
        var clock=System.Diagnostics.Stopwatch.StartNew();
        int minute=1;
        void Observe(string stage)
        {
            if(!live)return;
            Console.WriteLine($"TIME {clock.Elapsed:mm\\:ss} · {State.Name} · {stage} · {State.Hour:00}:{State.Minutes%60:00}");
            if(clock.Elapsed.TotalMinutes>=minute)capture($"minute-{minute++:00}");
        }
        var routeButton=(Button)w.FindName("RouteButton");
        var shade=(Grid)w.FindName("Shade");
        var nav=(WorldNavigation)get("navigation");
        var status=(TextBlock)w.FindName("StatusLine");
        void Tap(Button b)
        {
            if(live)tick(40); // short reading interval before a menu decision
            w.UpdateLayout();
            Test(b.IsVisible && b.IsEnabled,"active "+b.Name);
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            tick(2);
        }
        void Choose(string caption)=>Tap(OnScreen(caption));
        void Arrive(bool inside=true)
        {
            int budget=live?11000:900;
            while(get("destination")!=null && budget-->0)
            {
                tick(1);
                if(live && clock.Elapsed.TotalMinutes>=minute)Observe(status.Text);
                if(!nav.CanStand(State,new Point(State.X,State.Y)))throw new Exception("solid on the marked route");
            }
            tick(3);
            Test(budget>0 && shade.IsVisible==inside,"arrival");
        }
        void Follow(string id,string label)
        {
            tick(3);
            var caption=(string)routeButton.Content;
            Observe(status.Text);
            Test(get("displayedStop") is Landmark p && p.Id==id && (caption==label || caption.EndsWith("  F")) &&
                status.Text.Length>0,$"{id} • {status.Text} → {caption}");
            if(!live && !State.Has("blade.paid"))
            {
                KeyPress(Key.J);w.UpdateLayout();
                var path=Options.Children.OfType<System.Windows.Controls.Primitives.UniformGrid>()
                    .Single(grid=>grid.Children.OfType<Button>().Any(b=>b.Tag is string t && t.StartsWith("journal.step.")));
                var current=path.Children.OfType<Button>().Single();
                Test(current.Tag as string=="journal.step."+id && current.ActualHeight>=44,"only current journal stop is actionable "+id);
                if(id=="mentor")Shot("этап-"+State.Name);
                if(State.Name=="Крюкарь" || id=="training")Tap(current);
                else { KeyPress(Key.Escape);Tap(routeButton); }
            }
            else Tap(routeButton);
            Arrive(id!="street" && id!="home");
        }
        void UseTicket(PostHouse from,PostHouse to)
        {
            int fare=from.FareTo(to),start=State.Coins;
            string town=to.Town=="Тарва"?"Тарву":to.Town;
            string label="Повозка в "+town;
            Test(State.CoachProblem(from,to)!=null && State.FareProblem(from,to)==null,
                "a quotation does not grant remote boarding");
            KeyPress(Key.J);OnScreen("К станции");CheckPrice(label,fare);
            Shot("journal-"+State.Name+"-"+to.Id);
            Choose("К станции");Arrive();
            Test(State.Coins==start && State.CoachProblem(from,to)==null,"station before payment");
            int time=State.Minutes;
            Choose(label);Choose("Остаться на станции");
            Test(State.Coins==start && State.Minutes==time,"cancelled fare free");
            Choose(label);Choose("Оплатить поездку");KeyPress(Key.Escape);Reload();
            Test(State.Coins==start-fare && State.Minutes==time+60*from.HoursTo(to) &&
                State.X==to.X && State.Y==to.Y+1,"one fare, time and location saved");
        }
        foreach(string role in new[]{"Мечник","Друид","Крюкарь"})
        {
            if(singleRole!=null && role!=singleRole)continue;
            w.Width=role=="Друид"?1920:role=="Мечник"?w.MinWidth:1326;
            w.Height=role=="Друид"?1080:role=="Мечник"?w.MinHeight:832;
            w.UpdateLayout();
            New(role);
            int wallet=State.Coins;
            var cub=State.BearId;
            Shot(role+"-дом");
            Observe("Дом");
            if(role=="Друид")
            {
                Follow("training","К миске");
                Choose("Покормить Мороша");
            }
            Follow("street","К двери");
            Shot(role+"-Велис");
            Follow("mentor","К Эйре");
            Choose("Начать урок");
            CampaignPlaythrough.Practice(role,key,tick);
            Test(State.Has("awake") && State.Level==2 && State.Rank==1,role+" · "+State.Technique);
            Choose("Иду к доске");Arrive();
            Test(State.Reputation==0 && !State.Has("watch.taken"),"preview is free");
            if(role=="Мечник")
            {
                // A tracked errand must not strand the player or incur a refusal.
                Pick(Notice.ByKey("kindness").Title);Pick("Подписать поручение");
                Test(State.CurrentJob()!=null,"local errand");
                KeyPress(Key.J);Shot("поручение");
                Choose("Вернуться к сюжету");
                KeyPress(Key.Escape);Reload();
                Test(State.OnJob("kindness") && State.Job("kindness").Failures==0 &&
                    State.CurrentJob()==null && State.Reputation==0,"switch without losing errand or charging a penalty");
                Follow("board","К доске");
            }
            Choose("Принять заказ «Пропавший дозор»");
            Follow("door","К заставе");Choose("Поднять засов");
            Reload();
            Follow("cave","К пещере");Shot(role+"-вход");Choose("Войти в пещеру");
            Test(Combat.State.BellCave && Combat.State.Turn==0,"entered patrol");
            if(role=="Мечник")
            {
                KeyPress(Key.H);Pick("Выключить подсказки");tick(3);
                Test(State.Has("help.off") && get("patrolCell")==null,"hints optional");
                KeyPress(Key.H);Pick("Включить подсказки");tick(3);
                Test(!State.Has("help.off") && get("patrolCell")!=null,"same turn after re-enabling");
            }
            var moves=new HashSet<PatrolMove>();
            int inputs=0,recalls=0;
            while(!Combat.Won)
            {
                var f=Combat;
                int turn=f.State.Turn;
                if(turn>=14 || f.State.Hp<=0 || ++inputs>18)throw new Exception("Stalled "+role);
                ReadyShot($"{role}-{turn+1:00}"+(f.Aiming?"-цель":""));
                if(live)tick(40);
                var hint=(PatrolHint)get("patrolHint");
            var skill=(Button)w.FindName("BattleSkill");
            Test((bool)get("patrolKey")==!hint.Cell.HasValue &&
                (skill.Style==(Style)w.FindResource("PatrolAction"))==!hint.Cell.HasValue,"one gold target "+hint.Move);
                Test(status.Text==hint.Text && (GridPosition?)get("patrolCell")==hint.Cell,
                    $"{role} · {turn+1} {hint.Move} · {hint.Text} · {f.Player}/{f.Enemy.Position}");
                moves.Add(hint.Move);
                if(hint.Move==PatrolMove.Recall)recalls++;
                bool joint=f.JointFinish;
                if(hint.Cell is {} at)
                {
                    if(hint.Move==PatrolMove.Walk)
                        Test(f.Steps().ContainsKey(at) && !f.Marked(at) && (!f.State.TrapArmed ||
                            !f.RouteTo(at).Contains(CaveEncounter.Trap)),"legal and safe");
                    if(hint.Move==PatrolMove.AimHook)
                    {
                        Tile(new(3,6));
                        Test(f.Aiming && turn==f.State.Turn && status.Text.Contains("Нет прямой"),"bad target free");
                    }
                    Tile(at);
                }
            else if(!live && hint.Move is PatrolMove.Hook or PatrolMove.Shield)Tap(skill);
            else KeyPress(Key.Q);
                if(hint.Move==PatrolMove.Hook)
                    Test(f.Aiming && f.State.Turn==turn,"aim does not spend the turn");
                else Test(f.State.Turn==turn+1 && f.State.Hp>0,"ordinary input accepted");
                if(hint.Move==PatrolMove.Shield && !f.Won && moves.Count==2)
                {
                    Test(f.Result==StrikeResult.Block && f.CounterDealt>0,"blocked");
                    ReadyShot("щит-ответ");Reload();
                    Test(Combat.State.OpenAfterGuard && Combat.CounterDamage==0 &&
                        Combat.AttackDamage==State.BasicDamage+CaveEncounter.OpeningBonus,"saved opening");
                }
                if(joint)Test(f.Won && f.BearStruck && f.Replies.Count==0,"joint finish before the reply");
                if(hint.Move==PatrolMove.AimHook)Test(f.TrapFired && !f.State.TrapArmed,"hook forced spikes");
            }
            Test(role switch
            {
                "Мечник"=>moves.Contains(PatrolMove.Shield) && moves.Contains(PatrolMove.Attack),
                "Друид"=>recalls==1 && moves.Contains(PatrolMove.Call) &&
                    State.BearId==cub && State.BearHp>0,
                _=>moves.Contains(PatrolMove.AimHook)
            },"used class lesson "+role);
            ReadyShot(role+"-арка");
            Observe("Пещера зачищена");
            Test(get("patrolCell")==null && !State.Has("watch.badge") && State.Energy==75 && State.Coins==wallet+65,
                $"VICTORY {role} · {Combat.State.Turn} turns · {Combat.State.Hp}/{Combat.State.MaxHealth} HP · cub {State.BearHp}");
            Reload();
            if(!Combat.CanExit)Tile(Combat.Grid.Room.Exit);
            Test(Combat.CanExit && !State.Has("watch.badge"),"approach only");
            KeyPress(Key.F);
            Test(Combat==null && State.Has("watch.badge") && !State.Has("watch.paid") &&
                status.Text.Contains("Вельту") && (string)get("shownTip")=="help.guild","badge before sale");
            Follow("guild","К Вельту");
            Choose("Сдать жетон");Shot(role+"-награда");
            Test(State.Coins==wallet+65+Chronicle.WatchPay && State.Reputation==3,"watch money");
            int price=State.TrophyPurse();
            Choose("К Торну");Arrive();
            Choose("Выбрать трофеи");Choose("Продать выбранное");Back();
            Reload();
            Test(price==12 && State.TrophyPurse()==0 && State.Get("Медный лом")==2 &&
                State.Coins==wallet+65+Chronicle.WatchPay+price,"sale without losing materials");
            Follow("board","К доске");Choose("Принять заказ «Клинок");
            Follow("forge","К Торну");Choose("Стать учеником");
            Choose("Разогреть");Choose("Придать форму");Choose("Закалить в масле");
            int money=State.Coins;
            Shot(role+"-ковка");
            Choose("Выковать клинок Леты");Back();Reload();
            Test(State.OrderBlade!=null && State.Coins==money && State.Smith,"free order, no hidden fee");
            Follow("archive","К Лете");Choose("Передать заказной");Shot(role+"-Лета");
            Back();Reload();
            Test(State.Has("blade.paid") && State.OrderBlade==null && State.Coins==money+Chronicle.CommissionPay &&
                State.Reputation==5 && State.BearId==cub && State.MayCertify,
                $"PAID {role} · L{State.Level} · {State.Experience} XP · {State.Coins} copper · {State.Reputation} trust");
            Follow("guild","К Вельту");
            Test(!Option("Сдать жетон"),"no second watch reward");
            Choose("Подтвердить два заказа");Back();Reload();
            Test(State.Rank==2 && State.Coins==money+Chronicle.CommissionPay && State.Reputation==5,"rank D after reload");
            if(!live)
            {
                var velis=PostHouse.Stops[0];var tarva=PostHouse.Stops[1];
                Test(State.FareProblem(velis,tarva)!=null,"ride unavailable before first crossing");
                Follow("courier","К Рен");Choose("Взять посылку");
                int before=State.Coins;
                UseTicket(tarva,velis);
                Follow("forge","К Торну");Choose("Отдать посылку");
                UseTicket(velis,tarva);
                Follow("courier","К Рен");Choose("Вернуть расписку");Back();Reload();
                Test(State.Has("parcel.paid") && State.Reputation==7 && State.BearId==cub &&
                    State.Coins==before+Chronicle.DeliveryPay-2*velis.FareTo(tarva),"delivery payout less both rides");
                KeyPress(Key.J);Test(!Option("К станции"),"ride suggestion ended");KeyPress(Key.Escape);
            }
            else
            {
                Observe("Ранг D");
                // Follow the same HUD on foot. No horse, waypoint injection,
                // forced day changes, shortened roads or simulated frame delta.
                Follow("courier","К Рен");Choose("Взять посылку");
                Follow("forge","К Торну");Choose("Отдать посылку");
                Follow("courier","К Рен");Choose("Вернуть расписку");Back();
                Reload();
                Test(State.Has("parcel.paid") && State.Reputation==7 && State.BearId==cub,
                    "real-time delivery complete and saved");
                Observe("Доставка подтверждена");
                if(clock.Elapsed.TotalMinutes<15)
                {
                    Follow("forge","К Торну");Choose("Открыть кузницу");
                    Pick("Выковать •");Back();
                    Test(State.Bag.Any(g=>g.Slot=="Оружие"),"forged weapon");
                    Observe("Первое личное оружие");
                }
            }
            Exit();
        }
    }
}
