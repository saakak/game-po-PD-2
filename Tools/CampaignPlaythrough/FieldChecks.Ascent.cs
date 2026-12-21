#nullable disable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;

internal sealed partial class FieldChecks
{
    private void PickDifficulty(string role,JourneyDifficulty mode)
    {
        call("Campaign_Click",null,new RoutedEventArgs());w.UpdateLayout();
        var row=Options.Children.OfType<UniformGrid>().Single(x=>Equals(x.Tag,"difficulty"));
        Test(row.Children.Count==3,"three starting difficulties");
        row.Children.OfType<Button>().Single(b=>Equals(b.Tag,mode)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        tick(2);Shot("challenge-"+mode);
        Pick(role);
        Test(State.Name==role && State.Level==1 && State.Region=="Дом" && State.Difficulty==mode,"campaign choice "+role+" "+mode);
        Reload();Test(State.Difficulty==mode,"choice saved "+mode);
        if(State.Name=="Друид"){Go("Угол героя");Pick("Покормить Мороша");}
        Go("Выйти на улицу");Teach();
        Go("Доска заказов");Pick("Принять заказ");Go("Засов заставы");Pick("Поднять засов");
        EarnTravelGear();
        Go("Тарва · Мастерская");Pick("Лавка Лиана");Pick("Кольчуга дозора");Back();
        KeyPress(Key.I);Pick("Надеть   ·   Кольчуга");Back();
    }

    private void ClimbGear()
    {
        if(State.Points>0)
        {
            foreach(string k in new[]{State.HeroDiscipline,State.Mastery,"Стойкость","Закалка","Первый шаг"})
            {
                if(!State.CanStudy(k))continue;
                KeyPress(Key.K);
                Tab(k==State.HeroDiscipline || k=="Стойкость"?"Основы":"Тактика");
                while(State.CanStudy(k))Pick("Улучшить   ·   "+k);
                Back();
            }
        }
        var best=State.Bag.Where(g=>g.Durability>0 && g.Slot==Chronicle.WeaponSlot).OrderByDescending(g=>g.Power).FirstOrDefault();
        if(best!=null && !best.Worn)
        {
            KeyPress(Key.I);Pick("Надеть   ·   "+best.Name);
            Test(best.Worn,"equipped "+best.Name);
            if(State.Name=="Мечник" && best.Quality==GearQuality.Legendary)Shot("gear-"+best.Blueprint);
            Back();
        }
    }

    private void ClimbTower(bool tower)
    {
        var site=tower?RoadDungeon.HighTower:RoadDungeon.All[0];
        foreach(var (name,mode) in new[]{
            ("Мечник",tower?JourneyDifficulty.Medium:JourneyDifficulty.Hard),
            ("Друид",tower?JourneyDifficulty.Hard:JourneyDifficulty.Easy),
            ("Крюкарь",tower?JourneyDifficulty.Easy:JourneyDifficulty.Hard)})
        {
            string tag=mode+" "+name+" "+site.Id;
            PickDifficulty(name,mode);
            int total=State.RoomCount(site),coins=State.Coins;
            var cub=State.BearId;
            if(tower)
            {
                Walk(144,33);Shot("tower-road-"+name);
                KeyPress(Key.M);Shot("tower-map");
            }
            else Walk(78,25);
            Pin(site.Id);Pick("Пройти в коридор");
            int energy=State.Energy-State.DescentPrice(site);
            bool recovery=false,quick=false,braced=false,echo=false,injury=false;
            for(int i=1;i<=total;i++)
            {
                Test(State.Hall?.Next==i && State.Hall?.Dungeon==site && State.BearId==cub,tag+" corridor "+i);
                if(i==1 || i==10 || i==25 || i==30)
                {
                    bool here=State.Hall.Shop(State);Reload();
                    Test(State.Hall?.Next==i && State.Hall.Shop(State)==here && State.BearId==cub && State.Difficulty==mode,"passage resume "+i);
                }
                ClimbGear();
                if(State.Hall.Shop(State))
                {
                    if(i==1)
                    {
                        Walk(11,7);Shot("tower-stall-"+name);
                        KeyPress(Key.M);Shot("tower-corridor");Pick("Лавка Сайры");Hike();
                        Test(State.AtPeddler && State.Y>Passage.Merchant.Y+.5 && new WorldNavigation().CanStand(State,new(State.X,State.Y)),"talk across counter");
                        Shot("tower-shop");
                        Pick("Вяленые груши");
                        Test(State.Coins==coins-10 && State.Get("Вяленые груши")==1,"travelling shop sale");
                    }
                    else Go("Лавка Сайры");
                    while(Option("Починить"))Pick("Починить");
                    if(i>10 && Option("Продать все трофеи"))
                    {
                        int due=State.TrophyPurse(),start=State.Coins;
                        Pick("Продать все трофеи");
                        Test(State.Coins==start+due && State.TrophyPurse()==0 && !State.SellTrophies(),"single trade-in "+i);
                    }
                    Pick("Уйти");
                }
                if(State.Name=="Друид" && State.BearHp<=0)
                {
                    Go("Обратно к выходу");Pin(site.Id);Pick("К ночлегу");Hike();Pick("Спать до 08:00");
                    energy=State.MaxEnergy;Pin(site.Id);Pick("Пройти в коридор");
                }
                Go("Войти в зал");
                Test(Combat?.Dungeon==site && Combat.State.Floor==i && State.Energy==energy && Combat.State.Difficulty==mode,tag+" start "+i);
                if(mode==JourneyDifficulty.Easy)Test(Combat.Foes.Count<=2,"easy 1–2");
                if(tower && i>=25)Test(Combat.IsKeeper && Combat.Foes.Count==1,"duel "+i);
                bool warn=Combat.Incoming>0;
                if(warn && (i==1 || i==4 || i==11))
                {
                    Test(((TextBlock)w.FindName("TimeText")).Text.Contains("Подмога"),"arrival warning "+i);
                    Shot("wave-"+site.Id+"-"+i);
                }
                if(tower && i==26)
                {
                    Test(State.VisibleWeapon=="redsky",tag+" redsky in combat");
                    ReadyShot("weapon-fight-"+name);
                }
                if(tower && (i==1 || i==10 || i==15 || i==23 || i>=25) && name=="Мечник")Shot("spire-"+i);
                int initial=State.Coins;
                int arrivals=0,waiting=Combat.Incoming;
                for(int t=0;t<80 && Combat!=null && !Combat.Won && Combat.State.Hp>0;t++)
                {
                    var f=Combat;
                    int turn=f.State.Turn;
                    AscentPilot.Turn(State,f,Tile,()=>KeyPress(Key.Q),()=>KeyPress(Key.E),()=>KeyPress(Key.T));
                    Test(f.State.Turn==turn+1 && f.State.Hp>0,$"{tag} {i} turn {t+1} health {f.State.Hp} · {f.Feedback}");
                    if(f.ArrivedThisTurn!=null)
                    {
                        arrivals++;
                        if(arrivals==1 && (i==1 || i==11))
                        {
                            ReadyShot("arrived-"+site.Id+"-"+i);int n=f.Remaining;
                            Reload();Test(Combat.Remaining==n && Combat.Incoming==waiting-1,"wave after save");
                        }
                    }
                    if(!injury && f.BearDown && !f.Won)
                    {
                        injury=true;
                        var skill=(Button)w.FindName("BattleSkill");
                        Test(!skill.IsEnabled && skill.Content.ToString().Contains("ранен") &&
                            !((Button)w.FindName("BattleMastery")).IsVisible,"no false bear commands");
                        KeyPress(Key.E);KeyPress(Key.Q);
                        Test(!f.Aiming && f.State.Turn==turn+1,"injury hotkeys do not cost a turn");
                    }
                    if(f.EchoActive && !echo)
                    {
                        echo=true;
                        ReadyShot("summit-echo-"+name);
                        var marks=f.Steps().Keys.Where(f.Marked).ToHashSet();
                        var message=(TextBlock)w.FindName("FoeThreat");
                        Test(message.Text.Contains("Эхо") && f.State.Floor>=25 && f.Resonating && marks.Any(f.EchoAt),
                            "real echo sign "+tag);
                        Reload();
                        Test(Combat.EchoActive && Combat.State.Echo==f.State.Echo &&
                             Combat.Steps().Keys.Where(Combat.Marked).ToHashSet().SetEquals(marks),"same echo and danger after restart");
                    }
                    if(f.State.QuickFollow && !quick)
                    {
                        quick=true;
                        ReadyShot("summit-combo");
                        Test(((TextBlock)w.FindName("FoeThreat")).Text.Contains("Серия"),"series sign");
                        var mark=f.State.Strike;
                        Reload();
                        Test(Combat.State.QuickFollow && Combat.State.Strike==mark,"same series after reload");
                    }
                    if(f.State.HookBraced && !braced && !f.Won)
                    {
                        braced=true;
                        ReadyShot("summit-hook");
                        var q=(Button)w.FindName("BattleSkill");
                        Test(!q.IsEnabled && q.Content.ToString().Contains("1 ход"),"hook one-turn cooldown");
                        Reload();
                        int beforeKey=Combat.State.Turn;
                        KeyPress(Key.Q);
                        Test(!Combat.Aiming && Combat.State.HookBraced && Combat.State.Turn==beforeKey,"Q cannot bypass brace on reload");
                    }
                    if(f.State.Recovering && i>=25 && !recovery && !f.Won)
                    {
                        recovery=true;
                        ReadyShot("summit-dodge-"+name);
                        Reload();Test(Combat.State.Recovering && !Combat.WindingUp,"breather persists");
                    }
                    if(tower && i==30 && name=="Мечник" && Combat.Resonating && Combat.WindingUp)ReadyShot("summit-finale");
                }
                Test(Combat?.Won==true && State.Coins==initial && arrivals==waiting && State.DepthOf(site)==i-1,tag+" manual exit "+i);
                if(tower && (i==1 || i==10 || i>=25))WallOpening();
                if(!Combat.CanLoot)Tile(Combat.Grid.Room.Chest.Value);
                if(tower && i is 1 or 30)
                {
                    ArrivalShot("spire-chest-"+i);
                    Test(((TextBlock)w.FindName("ActionDetail")).Text==Combat.ChestSummary && Combat.ChestSummary.Contains(Chronicle.Money(Combat.ChestMoney)),"actual chest summary "+Combat.ChestMoney);
                }
                int before=State.Get(Combat.ChestTrophy),pay=Combat.ChestMoney+Combat.GateMoney;
                KeyPress(Key.F);
                Test(Combat.State.ChestTaken && State.Get(Combat.ChestTrophy)==before+1 && !State.TakeDungeonChest(Combat),tag+" single chest "+i);
                if(!Combat.CanExit)Tile(Combat.Grid.Room.Exit);
                if(tower && i==30 && name=="Мечник")ArrivalShot("spire-threshold");
                KeyPress(Key.F);
                Test(Combat==null && State.Coins==initial+pay && State.DepthOf(site)==i && State.BearId==cub,tag+" gate "+i);
            }
            var receipt=Options.Children.OfType<UniformGrid>().Single(p=>Equals(p.Tag,"spoils"));
            var drops=Treasury.BossBundle(site,total);
            Test(receipt.Children.OfType<Border>().Select(b=>(string)b.Tag).SequenceEqual(drops) &&
                drops.All(s=>State.Get(s)>0) && receipt.Children.OfType<Border>().All(b=>{
                    var row=(StackPanel)b.Child;
                    var good=Chronicle.Goods.Single(g=>g.Name==(string)b.Tag);
                    return row.Children.OfType<Image>().Single().Source!=null &&
                        row.Children.OfType<LabyrinthOfAncients.UI.CurrencyStrip>().Single().Value==State.Sale(good);
                }),"boss drop images and resale values "+tag);
            if(tower)
            {
                Test(echo==(mode!=JourneyDifficulty.Easy),"summit echo by difficulty "+tag);
                Shot("summit-clear-"+name);
            }
            Pick("Выйти на дорогу");Reload();
            Test(State.Completed(site) && State.BearId==cub && State.Difficulty==mode && Trail.Nearby(State,site.Door) &&
                State.Descend(site)==null,tag+" complete "+total);
            if(tower)
            {
                ClimbGear();
                Test(State.Bag.Count(g=>g.Quality==GearQuality.Legendary)==4 && State.Wears("zenith"),"4 legendaries, equipped crown");
                Walk(144,33);Shot("tower-lit-"+name);KeyPress(Key.I);Shot("tower-rewards-"+name);Back();
                Reload();
                Test(State.VisibleWeapon=="zenith",tag+" zenith in world after reload");
                for(int n=0;n<3;n++)KeyPress(Key.Add);
                Shot("weapon-world-"+name);
                KeyPress(Key.NumPad0);
            }
            Exit();
        }
    }
}
