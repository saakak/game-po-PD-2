#nullable disable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LabyrinthOfAncients;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

internal sealed partial class FieldChecks
{
    private void AtlasDetails()
    {
        var tabs=Options.Children.OfType<WrapPanel>().SingleOrDefault(x=>Equals(x.Tag,"atlas.tabs"));
        var local=tabs?.Children.OfType<Button>().Single(x=>Equals(x.Tag,"world.local"));
        if(local?.Focusable==true)
        {
            Test(AtlasShown && local.IsVisible && local.IsEnabled,"local sheet is reachable");
            local.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            tick(2);
        }
    }

    private IEnumerable<Button> Pins()
    {
        AtlasDetails();
        return ((Canvas)Options.Children.OfType<Viewbox>().Single().Child).Children.OfType<Button>();
    }
    private bool AtlasShown=>(bool)get("atlasOpen");
    private void Hike()
    {
        int left=1500;
        var nav=(WorldNavigation)get("navigation");
        while((get("destination")!=null || ((Queue<Point>)get("route")).Count!=0) && left-->0)
        {
            tick(1);
            if(!nav.CanStand(State,new Point(State.X,State.Y)) || State.Name=="Друид" && !nav.CanStand(State,(Point)get("bearPosition")))
                throw new Exception("Atlas route crossed water or stone");
        }
        tick(2);
        if(left<=0)throw new Exception("Atlas path timed out");
    }
    private void Pin(string id)
    {
        if(!AtlasShown)KeyPress(Key.M);
        var pin=Pins().Single(p=>Equals(p.Tag,id));
        if(!pin.IsVisible || !pin.IsEnabled)throw new Exception("Hidden map pin "+id);
        pin.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Hike();
        Test(!AtlasShown && ((Grid)w.FindName("Shade")).IsVisible,"walked from map to "+id);
    }
    private void SeaLink()
    {
        KeyPress(Key.M);AtlasDetails();Pick("В Лиор за море");Hike();
        Test(!AtlasShown && ((Grid)w.FindName("Shade")).IsVisible,"sea route");
    }
    // Use legal clicks for a group instead of continuing to click a dead
    // leader. Prefer removing a visible threat that is one hit from death.
    internal static bool GroupChoice(CaveEncounter f,string role,Action<GridPosition> click,Action skill)
    {
        if(role=="Мечник" && f.Marked(f.Player) && f.Foes.Any(e=>f.Affects(e,f.Player) && f.CounterAgainst(e)>0)){skill();return true;}
        var current=f.Enemy;
        var active=f.Foes.Where(e=>e.IsAlive).OrderByDescending(e=>f.Affects(e,f.Player))
            .ThenBy(e=>e.CurrentHp).ToArray();
        foreach(var foe in active)
        {
            f.Inspect(foe.Position);
            if(f.AttackProblem==null && f.FocusLife<=f.AttackDamage)
            {click(foe.Position);return true;}
        }
        if(role=="Крюкарь")
            foreach(var foe in active)
            {
                f.Inspect(foe.Position);
                if(f.Landing.HasValue)
                {skill();click(foe.Position);return true;}
            }
        foreach(var foe in active)
        {
            f.Inspect(foe.Position);
            if(f.AttackProblem==null){click(foe.Position);return true;}
        }
        f.Inspect(current.Position);
        if(role=="Друид" && f.Deployed)
        {
            // Sidestep the bear rather than recalling every time it intercepts a shot.
            var lane=f.Steps().Keys.Where(p=>p!=f.Player && !f.Marked(p) &&
                (!f.State.TrapArmed || !f.RouteTo(p).Contains(CaveEncounter.Trap)))
                .OrderBy(p=>active.Min(e=>Math.Abs(p.X-e.GridX)+Math.Abs(p.Y-e.GridY)))
                .FirstOrDefault();
            if(lane!=default){click(lane);return true;}
        }
        return false;
    }

    private void FightTurn(CaveEncounter f)
    {
        if(f.Dungeon!=null || f.Trip?.Id is EncounterId.CopperThieves or EncounterId.RuneThieves or EncounterId.Postern)
        {
            AscentPilot.Turn(State,f,Tile,()=>KeyPress(Key.Q),()=>KeyPress(Key.E),()=>KeyPress(Key.T));
            return;
        }
        if(f.HealAmount>0 && f.State.Hp*2<f.State.MaxHealth){KeyPress(Key.T);return;}
        if(f.Group && GroupChoice(f,State.Name,Tile,()=>KeyPress(Key.Q)))return;
        if(State.Name=="Крюкарь" && f.Landing.HasValue){KeyPress(Key.Q);Tile(f.Enemy.Position);}
        else if(State.Name=="Мечник" && f.Marked(f.Player) && f.CounterDamage>0)KeyPress(Key.Q);
        else if(f.AttackProblem==null)Tile(f.Enemy.Position);
        else if(f.Deployed && f.AttackProblem.Contains("Мороша"))KeyPress(Key.Q);
        else Tile(f.Steps().Keys.Where(x=>x!=f.Player).MinBy(x=>Math.Abs(x.X-f.Enemy.GridX)+Math.Abs(x.Y-f.Enemy.GridY)+(x==CaveEncounter.Trap && f.State.TrapArmed?2:0)));
    }

    private void FinishPatrol(bool demo)
    {
        Pick("Войти в пещеру");
        Test(((Viewbox)w.FindName("FirstSteps")).IsVisible!=demo,"first combat guidance in campaign only");
        if(!demo && State.Name=="Мечник")Shot("first-combat");
        for(int i=0;i<50 && Combat!=null && !Combat.Won;i++)FightTurn(Combat);
        Test(Combat?.Won==true && State.Has("cave") && !State.Has("watch.badge"),"first fight cleared on site");
        tick(3);
        Test(!((Viewbox)w.FindName("FirstSteps")).IsVisible &&
            ((TextBlock)w.FindName("ActionDetail")).Text.Contains("арку") &&
            ((TextBlock)w.FindName("StatusLine")).Text.Contains("65 м.") &&
            !((TextBlock)w.FindName("StatusLine")).Text.Contains("врат"),"one exit instruction and separate reward");
        if(!demo && State.Name=="Мечник")
        {
            ReadyShot("guide-cleared");tick(2);
            Test(((Viewbox)w.FindName("ActionBox")).Opacity==1 && Combat.Won,"direction visible after the gate opens");
        }
        for(int i=0;i<12 && !Combat.CanExit;i++)
        {
            var path=Combat.RouteTo(Combat.Grid.Room.Exit);
            Tile(path[Math.Min(2,path.Count-1)]);
        }
        Test(Combat.CanExit,"walk to the open gate after the last blow");
        KeyPress(Key.F);
        Test(Combat==null && State.Has("watch.badge"),"badge on leaving cave");
    }

    private void EarnTravelGear(bool demo=false)
    {
        Go("Пещера звона");
        FinishPatrol(demo);
        Go("Гильдия");Pick("Сдать жетон");Back();
        Go("Доска заказов");Pick("Принять заказ «Клинок");
        Go("Кузница Торна");Pick("Стать учеником");Pick("Разогреть");Pick("Придать форму");Pick("Закалить");
        Pick("Выковать клинок Леты");Pick("Выковать •");Back();
        KeyPress(Key.I);Pick("Надеть");Back();
        Go("Архив Леты");Pick("Передать заказной");Back();
        KeyPress(Key.K);Tab("Основы");Pick("Улучшить   ·   "+State.HeroDiscipline);
        Pick("Улучшить   ·   "+State.HeroDiscipline);Back();
        Test(State.Has("watch.paid") && State.Has("blade.paid") && State.Smith && State.Level>=5 &&
            State.TechniqueRank>=2 && State.Bag.Any(g=>g.Worn),"earned equipment, training and contracts "+State.Name);
        Go("Личный дом");Go("Постель");Pick("Спать до");Go("Выйти на улицу");
        Walk(55,25);
    }

    private void ArrivalShot(string name)
    {
        if((bool)get("walkingToAction"))
        {
            Test(((TextBlock)w.FindName("StatusLine")).Text.Contains("Идём"),"clear-room approach in progress");
            // Frame completion, without a second mouse movement.
            var anim=(LabyrinthOfAncients.UI.TurnMotion)get("turnMotion");
            anim.Started-=System.Diagnostics.Stopwatch.Frequency*3;tick(2);
            Test(!(bool)get("walkingToAction") && !((TextBlock)w.FindName("StatusLine")).Text.Contains("Идём"),"arrival updates without input");
        }
        Shot(name);
    }

    private void ReadyShot(string name)
    {
        if(get("turnMotion") is LabyrinthOfAncients.UI.TurnMotion motion)
        {
            // Let the real clock finish the incoming animation before
            // capturing the next turn. No change to combat time or input.
            var wait=new System.Windows.Threading.DispatcherFrame();
            var timer=new System.Windows.Threading.DispatcherTimer
            {
                Interval=TimeSpan.FromMilliseconds(Math.Max(1,motion.Duration-motion.Age+20))
            };
            timer.Tick+=(_,_)=>{timer.Stop();wait.Continue=false;};
            timer.Start();System.Windows.Threading.Dispatcher.PushFrame(wait);
        }
        Shot(name);
    }

    private void VerifyPortal(Landmark door)
    {
        var visible=(Point)call("Screen",(double)door.X,(double)door.Y);
        IEnumerable<System.Windows.Media.ImageDrawing> Images(System.Windows.Media.Drawing d)
        {
            if(d is System.Windows.Media.ImageDrawing image)yield return image;
            if(d is System.Windows.Media.DrawingGroup group)
                foreach(var child in group.Children)foreach(var imageChild in Images(child))yield return imageChild;
        }
        var drawings=Images((System.Windows.Media.DrawingGroup)get("scene")).ToArray();
        var sprites=((Dictionary<string,System.Windows.Media.Imaging.BitmapSource>)get("quarterSprites")).ToDictionary(k=>k.Value,k=>k.Key);
        string ID(System.Windows.Media.ImageDrawing img)=>img.ImageSource is System.Windows.Media.Imaging.BitmapSource source?sprites.GetValueOrDefault(source,""):"";
        var arch=drawings.Single(d=>ID(d).StartsWith("hall-portal/") && d.Rect.Contains(visible-new Vector(0,55)));
        Test(drawings.Where(d=>ID(d).StartsWith("corridor/")).All(d=>Rect.Intersect(arch.Rect,d.Rect).IsEmpty ||
            Rect.Intersect(arch.Rect,d.Rect).Size.Width*Rect.Intersect(arch.Rect,d.Rect).Size.Height==0),
            "No tiles behind portal "+door.Id);
        var nav=(WorldNavigation)get("navigation");
        Test(Math.Abs(arch.Rect.Bottom-visible.Y+24)<=.51 && nav.CanStand(State,new Point(door.X,door.Y)) &&
            !nav.CanStand(State,new Point(door.X,door.Y-1)) && Equals(call("PickPlace",visible-new Vector(0,63)),door),
            "Threshold, click and collision align "+door.Id);
    }

    private void VaultRun(RoadDungeon site)
    {
        bool photo=State.Name=="Мечник";
        string id=site.Id;
        if(State.DescentProblem(site)!=null)
        {
            Guid bear=State.BearId;
            Pick("К ночлегу");Hike();Pick("Спать до 08:00");
            Test(State.BearId==bear && State.BearHp==State.BearMax && State.DescentProblem(site)==null,"companion rested before "+id);
            Pin(id);
        }
        int prior=State.Bag.Count(piece=>piece.Blueprint==site.Relic);
        int energy=State.Energy-State.DescentPrice(site),rep=State.Reputation;
        Guid companion=State.BearId;
        if(photo) Shot("atlas-"+id+"-offer");
        Pick("Пройти в коридор");Go("Войти в зал");
        Test(Combat?.Dungeon==site && State.Energy==energy && !((Button)w.FindName("JourneyMap")).IsVisible,"entered "+id);
        if(id=="crypt")
        {
            call("ActionButton_Click",null,new RoutedEventArgs());tick(2);
            Reload();Pin(id);Pick("Пройти в коридор");Go("Войти в зал");
            Test(Combat.Dungeon==site && State.Energy==energy,"ticket after retreat");
        }
        for(int i=1;i<=site.Rooms.Length;i++)
        {
            string note=State.Name+" "+id+" "+i;
            var chest=Combat.Grid.Room.Chest.Value;
            int coins=State.Coins;
            Test(Combat.Group && Combat.Remaining==Combat.Foes.Count && Combat.Remaining is 2 or 3 &&
                Combat.Foes.Select(e=>e.Position).Distinct().Count()==Combat.Remaining,note+" · "+Combat.Remaining+" simultaneous enemies");
            Test(((Rect)get("gateSign")).IsEmpty,"no previous gate label");
            if(photo && i==1)Shot("atlas-"+id+"-battle");
            if(photo && i==2)Shot("group-"+id+"-formation");
            bool partial=false;
            bool restored=false,phase=false;
            for(int n=0;n<50 && Combat!=null && !Combat.Won;n++)
            {
                var f=Combat;
                if(f.Resonating && !phase)
                {
                    if(photo)ReadyShot("atlas-"+id+"-phase");
                    phase=true;
                }
                if(!partial && f.Remaining<f.Foes.Count)
                {
                    partial=true;
                    Test(!f.CanExit && !f.CanLoot && !State.LeaveDungeon(f) && !State.TakeDungeonChest(f),note+" no partial loot");
                    var roster=f.Foes.Select(e=>(e.Kind,e.Position,e.CurrentHp,f.Intent(e))).ToArray();
                    Reload();f=Combat;
                    Test(!f.Won && roster.SequenceEqual(f.Foes.Select(e=>(e.Kind,e.Position,e.CurrentHp,f.Intent(e)))),note+" casualties and marks persisted");
                    if(photo && i==2)Shot("group-"+id+"-remaining");
                }
                if(!restored && f.WindingUp)
                {
                    var aim=f.State.Strike;
                    if(photo && i==2)ReadyShot("group-"+id+"-aim");
                    if(photo && i==3)ReadyShot("atlas-"+id+"-boss");
                    Reload();f=Combat;restored=true;
                    Test(f.Dungeon==site && f.State.Floor==i && f.State.Strike==aim && f.Grid.Room.Chest==chest,note+" reload windup");
                }
                int turn=f.State.Turn;
                FightTurn(f);
                if(Combat==null || Combat.State.Turn==turn)throw new Exception(note+" "+f.Feedback+" hp="+f.State.Hp);
            }
            Test(Combat.Won && State.DepthOf(site)==i-1 && coins==State.Coins && (!Combat.IsKeeper || phase),note+" manual clearance");
            if(i==1)Reload();
            Test(Combat.Won && Combat.Grid.Room.Chest==chest,note+" chest");
            if(!Combat.CanLoot)Tile(chest);
            Test(Combat.CanLoot,note+" reach chest in one click");
            if(Combat.CanLoot)
            {
                if(photo && i==1)ArrivalShot("atlas-"+id+"-chest");
                KeyPress(Key.F);
                Test(Combat.State.ChestTaken && !((TextBlock)w.FindName("ActionName")).Text.Contains("Сундук"),
                    note+" chest prompt clears without pointer movement");
            }
            if(i==1)Reload();
            Tile(chest);
            Test(Combat?.State.ChestTaken==true && State.Coins==coins+12,note+" one chest payout");
            WallOpening();
            if(photo && i==1 && Combat.Grid.Room.ExitNormal.X==0)ZoomExit(id);
            var bounds=(Rect)call("ArchBounds",Combat);
            Test(new Rect(((FrameworkElement)w.FindName("Viewport")).RenderSize).Contains(bounds),note+" entire gate on screen");
            var gate=new Point(bounds.X+bounds.Width/2,bounds.Y+bounds.Height/2);
            if(!Combat.CanExit){call("SelectCell",gate);tick(2);}
            Test(Combat.CanExit && State.DepthOf(site)==i-1 && State.Coins==coins+12,note+" reach gate in one click, not forced through");
            if(photo && i==1)ArrivalShot("atlas-"+id+"-exit");
            int due=State.Coins+Combat.GateMoney;
            if(i==2){call("SelectCell",gate);tick(2);}
            else KeyPress(Key.F);
            Test(Combat==null && State.DepthOf(site)==i && State.Coins==due && State.Energy==energy,note+" paid at gate");
            if(i==site.Rooms.Length || i==1 || State.BearHp<=0 && State.Name=="Друид")
            {
                if(photo)
                {
                    if(i==1 && State.InPassage)
                    {
                        Walk(4,8);
                        VerifyPortal(Passage.Back);
                        Shot("atlas-"+id+"-landing-"+i);
                        Walk(20,5);VerifyPortal(Passage.Ahead);
                        Shot("arch-front-"+id);
                        Walk(3,8);Shot("arch-back-"+id);
                    }
                    else Shot("atlas-"+id+"-landing-"+i);
                }
                if(i==site.Rooms.Length)Pick(State.Overseas?"Выйти в Лиор":"Выйти на дорогу");
                else
                {
                    Test(State.InPassage && State.Hall.Next==i+1,"next corridor saves");
                    Reload();Go("Обратно к выходу");
                }
                Reload();
                Test(State.Coins==due && State.DepthOf(site)==i && State.BearId==companion &&
                    Trail.Nearby(State,site.Door),note+" resumed by same entrance");
                Pin(id);
                if(i==site.Rooms.Length) Back();
                else
                {
                    if(State.DescentProblem(site)!=null)
                    {
                        Pick("К ночлегу");Hike();Pick("Спать до 08:00");
                        Test(State.BearId==companion && State.BearHp==State.BearMax && State.DescentPrice(site)==0,"Morosh healed overnight, ticket saved");
                        energy=State.Energy;Pin(id);
                    }
                    Pick("Пройти в коридор");Go("Войти в зал");
                }
            }
            else Go("Войти в зал");
        }
        Test(State.Reputation==rep+1 && State.Bag.Count(piece=>piece.Blueprint==site.Relic)==prior+1 &&
            State.Descend(site)==null,site.Name+" relic once");
    }

    private void ZoomExit(string id)
    {
        var f=Combat;
        var room=f.Grid.Room;
        var far=f.Grid.Tiles.Cast<GridTile>().Where(t=>t.IsWalkable)
            .Select(t=>new GridPosition(t.X,t.Y)).OrderByDescending(p=>Math.Abs(p.Y-room.Exit.Y))
            .First(p=>p!=room.Exit && f.ClearedRoute(p).Count>0);
        Tile(far);
        ArrivalShot("lens-crossing-"+id);
        for(int i=0;i<5;i++)KeyPress(Key.Add);
        Shot("lens-way-"+id);
        Rect sign=(Rect)get("gateSign"),arch=(Rect)call("ArchBounds",f);
        Rect view=new(((FrameworkElement)w.FindName("Viewport")).RenderSize);
        var middle=new Point(sign.X+sign.Width/2,sign.Y+sign.Height/2);
        Point chest=(Point)call("Arena",room.Chest.Value);
        Test((bool)get("gateOffscreen") && !view.IntersectsWith(arch) && view.Contains(sign) &&
            !sign.Contains(chest) && (GridPosition)call("Aim",middle)==room.Exit,"edge arrow and chest clear "+id);
        var route=(List<GridPosition>)get("gateRoute");
        Test(route[^1]==room.ExitWall && route[^2]==room.Exit && route.Take(route.Count-1)
            .All(p=>f.Grid.Tiles[p.X,p.Y].IsWalkable),"walkable guide "+id);
        call("SelectCell",middle);tick(2);
        Test(Combat==f && f.CanExit && f.Player!=room.Exit,"arrow stops outside doorway "+id);
        ArrivalShot("lens-walk-"+id);
        call("FollowAction",f,1d);tick(2);
        Shot("lens-door-"+id);
        Test(!(bool)get("gateOffscreen") && view.Contains((Rect)get("gateSign")),"visible gate replaces arrow "+id);
        KeyPress(Key.NumPad0);
    }

    private void WallOpening()
    {
        var f=Combat;
        var bounds=(Rect)call("ArchBounds",f);
        Point At(GridPosition p)=>(Point)call("Arena",p);
        var room=f.Grid.Room;
        var exit=room.Exit;var normal=room.ExitNormal;
        var centre=At(new GridPosition(exit.X+normal.X,exit.Y+normal.Y));
        var side=At(new GridPosition(1,0)).X-At(new GridPosition(0,0)).X;
        foreach(var tile in f.Grid.Tiles)
        {
            if(!tile.IsWalkable)continue;
            var p=new GridPosition(tile.X,tile.Y);
            Point cell=At(p);
            var overlap=Rect.Intersect(bounds,new Rect(cell.X-side/2,cell.Y-side/2,side,side));
            if(!overlap.IsEmpty && overlap.Width*overlap.Height>.01)throw new Exception($"Gate overlaps floor {tile.X}/{tile.Y} by {overlap.Size}");
            if((GridPosition)call("Aim",cell)!=p)throw new Exception("Stolen input at "+p);
        }
        Test(bounds.Contains(centre) && (GridPosition)call("Aim",centre)==exit,"door in wall "+normal);
    }

    private void TileSeams()
    {
        foreach(int size in new[]{16,20})
        foreach(var room in Enum.GetValues<SealRoom>())
        for(int variant=0;variant<=10;variant++)
        {
            int[] Read(bool solid)
            {
                var art=new VelisArt(size,size);
                if(size==16)art.PassageTile(room,variant,solid,false,0);
                else if(room==SealRoom.Prism)art.TideMasonry(variant,solid,false);
                else if(room==SealRoom.None)art.MineStone(variant,false);
                else art.VaultTile(room,variant,solid,false);
                var pixels=new int[size*size];
                art.Image().CopyPixels(pixels,size*4,0);
                return pixels;
            }
            var tile=Read(false);
            Test(tile.All(c=>(uint)c>>24==255) && Enumerable.Range(0,size).All(i=>
                tile[i*size+size-1]==tile[^1] && tile[^(i+1)]==tile[^1]),$"{room}/{variant}/{size} floor seam");
            if(room is SealRoom.Foundry or SealRoom.Ember)
            {
                var wall=Read(true);
                int heat=room==SealRoom.Foundry?0xff9a47:0xff6435;
                Test(Enumerable.Range(0,size).All(i=>(wall[i*size+size-1]&0xffffff)!=heat && (wall[^(i+1)]&0xffffff)!=heat),
                    $"{room}/{variant}/{size} bars fit");
            }
        }
        Console.WriteLine("Tiles: 154 floor seams and 44 forge masonry panels fit their native pixel grid.");
    }
    private void Dungeons()
    {
        TileSeams();
        foreach(string role in new[]{"Мечник","Друид","Крюкарь"})
        {
            bool photo=role=="Мечник";
            New(role);
            if(role=="Друид"){Go("Угол героя");Pick("Покормить Мороша");}
            ((Button)w.FindName("JourneyMap")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));tick(2);
            Test(AtlasShown && Pins().All(b=>RoadDungeon.Find((string)b.Tag)==null),"clean personal map "+role);
            if(photo)Shot("atlas-home");
            KeyPress(Key.M);
            Go("Выйти на улицу");Teach();
            Go("Доска заказов");Back();Test(State.Reputation==0 && !State.Has("watch.taken"),"preview has no penalty");
            Go("Доска заказов");Pick("Принять заказ");
            KeyPress(Key.M);
            var valley=new SurveyGrid("Долина");
            void SetPin(int x,int y,bool ok=true)
            {
                AtlasDetails();
                var pixel=new Point(valley.X(x)*2,valley.Y(y)*2);
                string failure=call("PinGround",pixel) as string;
                Test(ok==(failure==null),"personal pin "+x+","+y+" "+failure);
            }
            Test(call("SavedMark")==null,"own pin does not come from another character");
            SetPin(70,25,false);
            Pin("harbour");
            Test(State.X<56 && !State.Has("door"),"map respects checkpoint");
            Pick("Поднять засов");
            EarnTravelGear();
            KeyPress(Key.M);
            SetPin(70,25);
            SetPin(70,22,false);
            SetPin(162,25,false);
            Test((Point)call("SavedMark")==new Point(70,25),"unreachable coordinates keep the bridge flag");
            KeyPress(Key.M);Reload();
            KeyPress(Key.M);
            AtlasDetails();
            if(photo)Shot("atlas-flag");
            var walk=Options.Children.OfType<DockPanel>().SelectMany(panel=>panel.Children.OfType<Button>()).Single(b=>Equals(b.Tag,"map.walk"));
            walk.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));tick(2);
            Test(((Landmark)get("displayedStop"))?.Id=="map.walk" &&
                ((TextBlock)w.FindName("WayName")).Text=="Моя метка" &&
                ((TextBlock)w.FindName("StatusLine")).Text.Contains("Моя метка") &&
                ((List<Point>)get("guideLine")).Last()==new Point(70,25),"arrow follows personal pin");
            Hike();tick(2);
            Test(((Landmark)get("displayedStop"))?.Id!="map.walk","resume quest after pin");
            Test(State.X==70 && State.Y==25,$"restored flag leads to bridge {State.X}, {State.Y}");
            Test(!State.Surveyed(RoadDungeon.All[0]),"undiscovered across bridge");
            Walk(78,25);Test(State.Surveyed(RoadDungeon.All[0]) && !State.Surveyed(RoadDungeon.All[1]),"sighted first entrance only");
            if(photo)Shot("atlas-crypt");
            Walk(79,23);if(photo)Shot("atlas-crypt-close");KeyPress(Key.F);
            VaultRun(RoadDungeon.All[0]);
            Go("Тарва · Мастерская");Pick("Лавка Лиана");Pick("Кольчуга дозора");Back();
            KeyPress(Key.I);Pick("Надеть   ·   Кольчуга");Back();
            Test(State.Bag.Any(g=>g.Blueprint=="guard" && g.Worn),"earned armour in Tarva");
            Pin("masters");Test(State.X<150 && State.Rank<2,"rank D retained");Back();
            Walk(124,25);
            if(photo)Shot("atlas-kilnRoad");
            Reload();
            Test(State.Level>=6,"earned level "+State.Level+" on way to the kiln");
            KeyPress(Key.M);
            var saved=Pins().Select(b=>RoadDungeon.Find((string)b.Tag)).Where(d=>d!=null).ToHashSet();
            Test(saved.Contains(RoadDungeon.All[0]) && saved.Contains(RoadDungeon.All[1]) &&
                saved.SetEquals(State.Routes.Where(d=>d.Door.Region==State.Region && State.Surveyed(d))),
                "both mainland dungeons and exactly the discovered byways saved");
            if(photo)
            {
                Shot("atlas-valley");
                double width=w.Width,height=w.Height;
                w.Width=w.MinWidth;w.Height=w.MinHeight;w.UpdateLayout();Shot("atlas-valley-small");
                w.Width=width;w.Height=height;w.UpdateLayout();
            }
            Pin("kilnRoad");VaultRun(RoadDungeon.All[1]);
            Walk(100,26);if(photo)Shot("atlas-sign");
            Walk(100,27);KeyPress(Key.F);
            if(photo)Shot("atlas-sign-close");
            Pick("Идти к причалу Таль");Hike();
            Test(Tideway.At(State,"harbour") && !State.Has("harbour.taken"),"brass pointer leads to teller without auto-accepting");
            Pick("Взяться за огни");
            SeaLink();Pick("Взять янтарное");
            SeaLink();Pick("Зажечь западный");
            SeaLink();Pick("Получить плату за огни");
            int paid=State.Coins;SeaLink();
            if(photo)Shot("atlas-ferry");
            Pick("Отплыть в Лиор");
            Test(State.Overseas && State.Coins==paid-Tideway.Fare,"arrived in Lior");
            Test(call("SavedMark")==null,"mainland marker hidden at sea");
            Walk(9,18);
            if(photo)Shot("atlas-lior");
            Pin("bunk");Pick("Спать до 08:00");
            Test(State.Level>=8,"earned level "+State.Level+" on way to the island vault");
            Walk(26,11);
            if(photo)Shot("atlas-tideVault");
            KeyPress(Key.M);
            if(photo)Shot("atlas-island");
            Pin("tideVault");VaultRun(RoadDungeon.All[2]);
            Pin("pier");
            Pick("Вернуться в Тарву");Reload();
            Test(!State.Overseas && RoadDungeon.All.All(State.Completed) && State.Battle==null,"round trip and 9 halls "+role);
            Test((Point)call("SavedMark")==new Point(70,25),"same hero keeps their flag after sailing");
            int pay=State.Coins,rep=State.Reputation;
            Go("Архив Леты");Pick("Сверить три записи");
            if(photo)Shot("atlas-bell");
            Back();Reload();
            Test(State.Leaves().Count(p=>p.Id.StartsWith("vault."))==4 && State.Coins==pay && State.Reputation==rep,
                "three discoveries, one conclusion, no duplicate reward");
            KeyPress(Key.M);call("ClearMark");KeyPress(Key.M);Reload();
            Test(call("SavedMark")==null,"flag erased on request");Exit();
        }
    }
}
