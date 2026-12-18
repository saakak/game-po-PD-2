#nullable disable
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.IO;
using LabyrinthOfAncients;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;

internal static class DescentPlaythrough
{
    internal static void Run(MainWindow w,string output,int step,string selected,int seed)
    {
        string prefix=selected=="Swordsman" ? "descent-" : $"descent-{selected.ToLowerInvariant()}-";
        Console.WriteLine($"Hero {selected}, seed {seed}");
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var type=typeof(MainWindow);
        object Call(string method,params object[] values)=>type.GetMethod(method,flags).Invoke(w,values);
        object Get(string name)=>type.GetField(name,flags).GetValue(w);
        void Test(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        void Press(string method)=>Call(method,null,new RoutedEventArgs());
        void Capture(string name)
        {
            w.UpdateLayout();
            var root=(Grid)w.Content;
            var bitmap=new RenderTargetBitmap((int)root.ActualWidth,(int)root.ActualHeight,96,96,PixelFormats.Pbgra32);
            bitmap.Render(root);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var stream=File.Create(Path.Combine(output,prefix+name+".png"));encoder.Save(stream);
        }
        IEnumerable<Button> Buttons(DependencyObject root)
        {
            if (root is Button b) yield return b;
            else foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
                foreach (var action in Buttons(child)) yield return action;
        }
        Button Buy(Item item) => Buttons((Panel)w.FindName("MerchantItemsPanel")).First(b=>b.Tag==item);
        void Action(Button button)
        {
            w.UpdateLayout();
            Test(button.IsVisible && button.IsEnabled,"button unavailable "+button.Content);
            button.BringIntoView();
            w.UpdateLayout();
            var root=(FrameworkElement)w.Content;
            var at=button.TranslatePoint(new Point(),root);
            Test(at.X>=-1 && at.Y>=-1 && at.X+button.ActualWidth<=root.ActualWidth+1 &&
                at.Y+button.ActualHeight<=root.ActualHeight+1,"off-screen button "+button.Content);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        void KeyDown(Key key)
        {
            var args=new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(w),0,key)
                {RoutedEvent=Keyboard.KeyDownEvent};
            w.RaiseEvent(args);
            Test(args.Handled,"Key "+key+" not handled");
        }
        int[] stops={5,6,7,12,16};
        string slot=Path.Combine(AppContext.BaseDirectory,"SaveData","descent-v1.json");
        RunManager run;
        if(step>0)
        {
            var expected=System.Text.Json.JsonSerializer.Deserialize<DescentCheckpoint>(File.ReadAllText(slot));
            Test(w.FindName("ReturnToDescentButton")==null,"Legacy save must not restore a separate mode");
            Press("ResumeDescent_Click");
            w.UpdateLayout();Call("RenderBattle");
            run=(RunManager)Get("runManager");
            var scene=run.Combat.Grid.Room;
            Test(run.RoomNumber==stops[step-1] && !File.Exists(slot) && run.CanSuspend,"Could not resume cleared room");
            Test(run.Hero.Gold==expected.Gold && run.Hero.SkillPoints==expected.Points &&
                run.Hero.Inventory.Select(i=>i.Id).SequenceEqual(expected.Hero.Inventory) &&
                scene.ChestOpened==expected.Opened && !run.TryOpenChest(out _) &&
                (scene.Trial?.Claimed??false)==expected.TrialPaid && !run.TryClaimTrial(),"Restored rewards");
            Capture(run.RoomNumber+"-resumed");
            Console.WriteLine($"Real process restart: {run.CurrentBiome} • room {run.RoomNumber} • {run.Hero.Gold} gold");
        }
        else
        {
            run=new RunManager(new Random(seed));
            type.GetField("runManager",flags).SetValue(w,run);
            w.Width=w.MinWidth;w.Height=w.MinHeight;w.UpdateLayout();
            Capture("main-small");
            Press("OpenSetupRun_Click");
            ((RadioButton)w.FindName("ModeLongRadio")).IsChecked=true;
            ((RadioButton)w.FindName("Hero"+selected+"Radio")).IsChecked=true;
            Capture("setup");
            w.Width=1340;w.Height=840;w.UpdateLayout();
            Press("StartRunButton_Click");
            w.UpdateLayout();Call("RenderBattle");Capture("first");
            var g=run.Combat.Grid;
            var hint=run.Combat.GetTutorialSuggestedMoveCell();
            if(hint is { } tile)
            {
                Call("OrderAt",g.GridToScreen(tile.X,tile.Y));
                Test((int)Get("tutorialStep")==1,"floor click should teach targeting");
            }
            if(run.Combat.GetTutorialSuggestedEnemy() is { } firstFoe)
            {
                Call("OrderAt",g.GridToScreen(firstFoe.WorldX,firstFoe.WorldY));
                Test((int)Get("tutorialStep")==2 && Get("targetedEnemy")==firstFoe,"real-time skill hint");
                Capture("tutorial-skill");
                Call("OrderAt",g.GridToScreen(run.Hero.WorldX,run.Hero.WorldY));
            }
            Press("DismissTutorial_Click");
            w.Width=w.MinWidth;w.Height=w.MinHeight;w.UpdateLayout();Call("RenderBattle");Capture("hud-small");
            var slots=(StackPanel)w.FindName("SkillsStackPanel");
            var eSlot=(StackPanel)slots.Children[2];
            var preview=(Button)eSlot.Children[1];
            Call("UpdateHud");
            Test(((StackPanel)slots.Children[2]).Children[1]==preview,"Button was rebuilt during a tick");
            preview.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Test(((Grid)w.FindName("SkillPreviewOverlay")).IsVisible,"Skill preview button");
            void ExampleFrame(int ms)
            {
                type.GetField("previewPhase",flags).SetValue(w,ms/1850d);
                Call("RenderSkillPreview");
            }
            ExampleFrame(885);
            Capture("preview");
            Press("CloseSkillPreview_Click");
            var actor=run.Hero;
            int avatarLevel=actor.SkillPoints;
            double health=actor.CurrentHp;
            var atStart=actor.Position;
            int turn=run.Combat.TurnNumber;
            var commands=(Button[])slots.Children.Cast<StackPanel>().Select(s=>(Button)s.Children[1]).ToArray();
            for(int i=0;i<commands.Length;i++)
            {
                Action(commands[i]);
                Action((Button)w.FindName("ReplayExample"));
                foreach(int ms in new[]{50,310,525,633,855,1100,1580})
                {
                    ExampleFrame(ms);
                    if(ms==(i==2?855:633))Capture("move-"+i);
                }
                KeyDown(Key.Escape);
            }
            Press("OpenHeroGuide_Click");Capture("guide");
            Action((Button)w.FindName("FromGuideToCodex"));
            Test(((Grid)w.FindName("EncyclopediaOverlay")).IsVisible,"From guide to codex");
            KeyDown(Key.Escape);
            Test(actor.SkillPoints==avatarLevel && actor.CurrentHp==health && actor.Position==atStart &&
                run.Combat.TurnNumber==turn && actor.SkillCooldowns.Values.All(s=>s==0),"preview changed live state");
            var up=(Button)eSlot.Children[2];
            Test(up.IsVisible && up.IsEnabled,"No skill point on entry");
            up.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Capture("upgrade");
            int level=run.Hero.GetSkillLevel("E"),points=run.Hero.SkillPoints;
            Press("ConfirmUpgrade_Click");Press("CloseSkillPopup_Click");
            Test(run.Hero.GetSkillLevel("E")==level+1 && run.Hero.SkillPoints==points-1,"Upgrade did not cost a point");
            Press("ToggleDetails_Click");w.UpdateLayout();Call("RenderBattle");Capture("pack-small");
            Press("ToggleDetails_Click");
            KeyDown(Key.Escape);
            Test(((Grid)w.FindName("PauseOverlay")).IsVisible,"escape did not pause");
            Action((Button)w.FindName("AbandonRun"));
            Test(((Grid)w.FindName("PauseOverlay")).IsVisible,"abandon missing confirmation");
            Capture("pause-small");
            KeyDown(Key.Escape);
            Test(!((Grid)w.FindName("PauseOverlay")).IsVisible,"escape did not resume");
            w.Width=1340;w.Height=840;w.UpdateLayout();
            Console.WriteLine("Minimum HUD, preview, upgrade, inventory and persistent controls, pause & cancel passed.");
        }
        bool seenStore=false, transferred=false, seenForge=false;
        int buys=0,crafts=0;
        void Craft(string name)
        {
            foreach(var recipe in ItemCatalog.Recipes.Where(r=>r.CanCraft(run.Hero)))
            {
                bool pack=name=="HeroInventoryPanel";
                if(pack) Press("ToggleDetails_Click");
                var action=Buttons((Panel)w.FindName(name)).Single(b=>ReferenceEquals(b.Tag,recipe));
                int before=run.Hero.Inventory.Count;
                if(!seenForge)
                {
                    w.UpdateLayout();action.BringIntoView();
                    Capture("craft");
                    seenForge=true;
                }
                Action(action);
                Test(before-1==run.Hero.Inventory.Count && run.Hero.Inventory.Any(i=>i.Id==recipe.Result),"recipe");
                crafts++;
                if(pack) Press("ToggleDetails_Click");
            }
        }
        var dt=TimeSpan.FromSeconds(.1);
        // Same engine clock as the game, advanced in deterministic 100 ms steps.
        void Advance()
        {
            run.Combat.Grid.Room.AdvanceAnimation(.1);
            run.Combat.AdvanceRealtime(dt,run.GetRng());
            run.Combat.PendingVisualEvents.Clear();
        }
        var renderer=(IsometricRenderer)Get("renderer");
        var guide=(TextBlock)w.FindName("ExitGuide");
        var canvas=(Canvas)w.FindName("BattleCanvas");
        void CheckCamera()
        {
            var g=run.Combat.Grid;
            var exit=g.Room.Exit;
            var hero=run.Hero;
            var world=(hero.WorldX,hero.WorldY);
            var saved=(renderer.Zoom,renderer.PanX,renderer.PanY,w.Width,w.Height);
            foreach(var (w0,h0,zoom,dx,dy) in new[]{(1120,720,.72,-115.3,25.3),(1680,930,1.0,12.6,15.2),(1120,720,1.55,0d,0d)})
            {
                w.Width=w0;w.Height=h0;w.UpdateLayout();
                renderer.ZoomBy(zoom-renderer.Zoom);
                renderer.ResetPan();renderer.PanBy(dx,dy);Call("RenderBattle");
                var clip=renderer.SurfaceClip(g);
                foreach(var tile in g.Tiles)
                {
                    var centre=g.GridToScreen(tile.X,tile.Y);
                    Test(clip.FillContains(centre)==g.HasSurface(tile.X,tile.Y),"Shifted light clip");
                    if(g.HasSurface(tile.X,tile.Y))
                        Test(g.ScreenToGrid(centre.X,centre.Y)==new GridPosition(tile.X,tile.Y),"Shifted tile");
                }
                var matrix=IsometricRenderer.GateTransform(g,exit,1);
                var anchor=matrix.Transform(new Point(.5,32.0/34));
                var n=g.Room.ExitNormal;
                Test((anchor-g.GridToScreen(exit.X+.5*n.X,exit.Y+.5*n.Y)).Length<1e-6,"Floating gate");
                Test(guide.IsVisible && (hero.WorldX,hero.WorldY)==world,"Pan moved hero or lost gate");
                Capture($"{run.RoomNumber}-camera-{w0}-{(int)(zoom*100)}");
            }
            renderer.ResetPan();
            var p=g.GridToScreen(exit.X,exit.Y);
            renderer.PanBy(0,p.Y>=canvas.ActualHeight*.5?500:-500);
            Call("RenderBattle");w.UpdateLayout();
            var feet=g.GridToScreen(hero.WorldX,hero.WorldY);
            Test(new Rect(canvas.RenderSize).Contains(new Rect(feet.X-24,feet.Y-74,48,88)),"Camera lost traveller");
            Test(guide.IsVisible && guide.Text.EndsWith(" Выход") &&
                new Rect(canvas.RenderSize).Contains(new Rect(new Point(Canvas.GetLeft(guide),Canvas.GetTop(guide)),guide.DesiredSize)),"Offscreen guide");
            var landing=((GridPosition,List<GridPosition>))Call("FindApproach",exit);
            if(landing.Item2?.Count>0)
            {
                var next=landing.Item2[0];
                var v=g.GridToScreen(next.X,next.Y)-g.GridToScreen(hero.WorldX,hero.WorldY);
                string compass="→↘↓↙←↖↑↗";
                int idx=((int)Math.Round(Math.Atan2(v.Y,v.X)*4/Math.PI)+8)%8;
                Test(guide.Text[0]==compass[idx],"Exit guide ignores reachable path");
            }
            Capture(run.RoomNumber+"-arrow");
            renderer.ResetPan();renderer.PanBy(saved.PanX,saved.PanY);renderer.ZoomBy(saved.Zoom-renderer.Zoom);
            w.Width=saved.Width;w.Height=saved.Height;w.UpdateLayout();Call("RenderBattle");
            Console.WriteLine("Projection, light mask, gate anchor and route guide OK in room "+run.RoomNumber);
        }
        bool blockedTest=false,interruptedTest=false;
        void TestApproach()
        {
            var g=run.Combat.Grid;
            var exit=g.Room.Exit;
            if(run.CanInteractWith(RoomObject.Exit)) return;
            var cells=g.GetCellsInRadius(exit.X,exit.Y,1).Select(c=>g.Tiles[c.X,c.Y]).Where(t=>t.IsWalkable).ToArray();
            const string error="Не удаётся подойти";
            if(!blockedTest)
            {
                try
                {
                    foreach(var t in cells) t.Furnished=true;
                    Test((bool)Call("ApproachObject",RoomObject.Exit) && Get("pendingRoomObject")==null &&
                        (string)Call("GetRoomStatusText")==error && !g.Room.ExitConsumed,"Failed approach did not report blockage");
                    Call("RenderBattle");Capture("unreachable");blockedTest=true;
                }
                finally { foreach(var t in cells) t.Furnished=false; }
            }
            if(!interruptedTest)
            {
                Call("ApproachObject",RoomObject.Exit);
                Test(Get("pendingRoomObject")!=null,"Missing remote approach");
                Call("CompletePendingInteraction");
                type.GetField("pendingMovedAt",flags).SetValue(w,DateTime.UtcNow.AddSeconds(-3));
                Call("CompletePendingInteraction");
                Test(Get("pendingRoomObject")==null && (string)Call("GetRoomStatusText")==error,"Blocked en route");
                Call("ApproachObject",RoomObject.Exit);
                Call("TryClickRoomObject",new Point(-2000,-2000));
                Test(Get("pendingRoomObject")==null && (string)Call("GetRoomStatusText")!=error,"Normal cancellation");
                interruptedTest=true;
                Console.WriteLine("Blocked, interrupted and cancelled approach OK");
            }
        }
        void Interact(RoomObject kind)
        {
            var c=run.Combat;
            var g=c.Grid;
            var position=g.Room.PositionOf(kind).Value;
            if(!c.IsPositionVisible(position))
            {
                var approach=((GridPosition,List<GridPosition>))Call("FindApproach",position);
                Test(approach.Item2!=null,"approach out of sight");
                c.CommandWalkToWorld(new Point(approach.Item1.X,approach.Item1.Y));
                for(int i=0;i<180&&!c.IsPositionVisible(position);i++) Advance();
            }
            var p=kind==RoomObject.Exit?IsometricRenderer.GateTransform(g,position,1).Transform(new Point(.5,.46)):
                g.GridToScreen(position.X,position.Y)-new Vector(0,g.TileHeight*.35);
            Test((bool)Call("TryClickRoomObject",p),"click "+kind+" "+run.RoomNumber);
            for(int i=0;i<210 && Get("pendingRoomObject")!=null;i++){Advance();Call("CompletePendingInteraction");}
            if(Get("pendingRoomObject")!=null)
            {
                var landing=((GridPosition,List<GridPosition>))Call("FindApproach",position);
                Console.WriteLine($"Stall plan={g.LayoutPlan} mirror={g.Mirrored}, chest={g.Room.Chest}, trader={g.Room.Merchant}");
                foreach(var unit in c.Units.Where(u=>u.IsAlive)) Console.WriteLine($"{unit.Name} {unit.WorldX:R},{unit.WorldY:R}");
                Console.WriteLine("Path: "+string.Join(" -> ",landing.Item2??new List<GridPosition>()));
                Call("RenderBattle");Capture(run.RoomNumber+"-stall");
            }
            Test(Get("pendingRoomObject")==null,"stalled "+kind+" in "+run.RoomNumber+" "+run.Hero.Position+" -> "+position);
        }
        for(int room=run.RoomNumber;room<=run.PlannedRoomCount;room++)
        {
            var hero=run.Hero;var combat=run.Combat;var scene=combat.Grid.Room;
            Test(room==run.RoomNumber,"gate click did not advance");
            if(scene.IsCleared)
            {
                Interact(RoomObject.Exit);
                Test(scene.ExitConsumed, "Exit after resume");
                continue;
            }
            if(room!=1) hero.UpgradeSkill("E");
            if(hero is DruidHero d) Test(d.Bear.VisualStage==(room>=12?3:room>=7?2:1),"Guardian appearance");
            ((Canvas)w.FindName("BattleCanvas")).BeginAnimation(UIElement.OpacityProperty,null);
            Call("RenderBattle");
            Test(!guide.IsVisible,"Exit marker persisted into a new room");
            if(room is 1 or 2 or 5 or 6 or 7 or 11 or 12 or 16)Capture(room+"-entry");
            bool preview=false;
            int ticks=0;
            while(!combat.IsRoomCleared && !combat.IsHeroDefeated && ticks<1200)
            {
                if(ticks%6==0)
                {
                    var target=combat.Units.OfType<EnemyBase>().Where(e=>e.IsAlive)
                        .OrderBy(e=>Math.Pow(e.WorldX-hero.WorldX,2)+Math.Pow(e.WorldY-hero.WorldY,2)).First();
                    if(combat.IsPositionVisible(target.Position))
                    {
                        combat.CommandMoveToWorld(new Point(target.WorldX,target.WorldY));
                        void Use(string key)=>combat.UseHeroSkill(key,target,target.Position,run.GetRng(),out _,out _,out _);
                        if(hero is DruidHero druid)
                        {
                            if(!druid.Bear.IsAlive) Use("E");
                            if(!druid.Bear.IsAssaultMode) Use("R");
                            Use("W");
                        }
                        else if(hero is SwordsmanHero){Use("W");Use("E");}
                        else if(combat.GetRealtimeSkillCooldown("CAST")<=0)
                        {
                            Use("W");Use("E");Use("E");Use("CAST");
                        }
                    }
                    else
                    {
                        var path=combat.Grid.FindPath(hero.GridX,hero.GridY,target.GridX,target.GridY,combat.Units,hero,true);
                        if(path.Count>1)combat.CommandWalkToWorld(new Point(path[^2].X,path[^2].Y));
                    }
                }
                Advance();ticks++;
                if(!preview && combat.Units.OfType<EnemyBase>().Any(e=>e.IsAlive && e.HasPendingTelegraph && combat.IsPositionVisible(e.Position)))
                {
                    Call("RenderBattle");
                    if(!((Border)w.FindName("ThreatCard")).IsVisible) continue;
                    var text=((TextBlock)w.FindName("ThreatName")).Text;
                    var shown=combat.Units.OfType<EnemyBase>().First(e=>e.Name==text && e.IsAlive && e.HasPendingTelegraph && combat.IsPositionVisible(e.Position));
                    var bar=(ProgressBar)w.FindName("ThreatHealth");
                    Test(bar.Value==shown.CurrentHp && bar.Maximum==shown.EffectiveMaxHp &&
                        ((TextBlock)w.FindName("ThreatAction")).Text.Contains(shown.PendingTelegraphLabel) &&
                        ((ProgressBar)w.FindName("ThreatWindup")).IsVisible,"attack HUD mismatch");
                    Capture(room+"-danger");preview=true;
                }
            }
            Console.WriteLine($"Room {room} {run.CurrentBiome} • {ticks/10d}s • HP {hero.CurrentHp} • {hero.Gold} gold");
            Test(!combat.IsHeroDefeated && combat.IsRoomCleared,"failed room "+room);
            Call("HandlePostActionState",true,false);
            for(int i=0;i<10;i++)Advance();
            Call("RenderBattle");
            Test(!scene.ExitConsumed && run.RoomNumber==room,"no auto-exit");
            Test(!((Border)w.FindName("ThreatCard")).IsVisible,"lingering threat HUD");
            if(room is 1 or 2 or 5 or 6 or 7 or 11 or 12 or 16)
            {
                // Death fades use the animation clock instead of the simulated combat time.
                System.Threading.Thread.Sleep(480);
                Call("RenderBattle");Capture(room+"-cleared");
            }
            if(step<0 && selected=="Swordsman")
            {
                if(room is 2 or 6 or 7 or 12 or 16) CheckCamera();
                if(!blockedTest || !interruptedTest) TestApproach();
            }
            if(scene.Chest.HasValue)
            {
                Interact(RoomObject.Chest);
                Test(scene.ChestOpened && !run.TryOpenChest(out _),"chest");
            }
            Craft("HeroInventoryPanel");
            if(scene.Merchant.HasValue)
            {
                Interact(RoomObject.Merchant);
                Test(((Grid)w.FindName("MerchantOverlay")).IsVisible,"merchant");
                if(!seenStore)
                {
                    w.Width=w.MinWidth;w.Height=w.MinHeight;w.UpdateLayout();Capture("shop-small");
                    w.Width=1340;w.Height=840;w.UpdateLayout();Capture("shop");
                    seenStore=true;
                }
                foreach(var item in run.MerchantAssortment.OrderByDescending(item=>item.HpRegenPerTurn+item.DamageReductionBonus*25+item.LifestealPercent*20).ToArray())
                {
                    var buy=Buy(item);
                    Test(buy.IsEnabled==(hero.CanAddItem() && hero.Gold>=item.Price),"shop availability");
                    if (!buy.IsEnabled)continue;
                    int gold=hero.Gold;
                    Action(buy);
                    Test(!run.MerchantAssortment.Contains(item) && hero.Gold==gold-item.Price,"merchant charge");
                    buys++;
                    Craft("MerchantItemsPanel");
                }
                var heal=Buttons((Panel)w.FindName("MerchantItemsPanel")).Single(b=>b.Tag as string=="heal");
                Test(heal.IsEnabled==(hero.CurrentHp<hero.EffectiveMaxHp && hero.Gold>=RunManager.HealingPrice),"treatment availability");
                if (hero.CurrentHp<hero.EffectiveMaxHp*.8 && heal.IsEnabled)
                {
                    int gold=hero.Gold;
                    double hp=hero.CurrentHp;
                    Action(heal);
                    Test(hero.CurrentHp>hp && hero.Gold==gold-RunManager.HealingPrice,"healing price");
                }
                KeyDown(Key.Escape);
                Test(!((Grid)w.FindName("MerchantOverlay")).IsVisible,"shop exit");
                if(room<=6 || !transferred && hero is DruidHero)
                {
                    Press("ToggleDetails_Click");
                    w.UpdateLayout();
                    Capture(room+"-pack");
                    if(!transferred && hero is DruidHero trader && hero.Inventory.Count>0)
                    {
                        var last=hero.Inventory.Last();
                        var move=Buttons((Panel)w.FindName("HeroInventoryPanel")).Single(b=>b.Tag==last);
                        Call("UpdateHud");
                        Test(move.IsVisible && move.IsEnabled,"unstable transfer control");
                        Action(move);
                        Test(trader.Bear.Inventory.Count==1 && trader.Bear.Inventory.Last().Id==last.Id,"transfer to bear");
                        var back=Buttons((Panel)w.FindName("BearInventoryPanel")).Single();
                        w.UpdateLayout();back.BringIntoView();Capture("bear-pack");
                        Action(back);
                        Test(trader.Bear.Inventory.Count==0 && hero.Inventory.Last().Id==last.Id,"transfer to hero");
                        transferred=true;
                    }
                    Press("ToggleDetails_Click");
                }
            }
            if(scene.Trial is { } trial)
            {
                var button=(Button)w.FindName("ApproachTrialButton");
                var panel=(Grid)w.FindName("TrialOverlay");
                var wheels=(System.Windows.Controls.Primitives.UniformGrid)w.FindName("TrialWheels");
                void Click(UIElement control) => control.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (!combat.IsPositionVisible(scene.Exit) && !combat.IsPositionExplored(scene.Exit))
                {
                    var target=((GridPosition,List<GridPosition>))Call("FindApproach",scene.Exit);
                    combat.CommandWalkToWorld(new Point(target.Item1.X,target.Item1.Y));
                    for(int i=0;i<180&&!combat.IsPositionVisible(scene.Exit);i++) Advance();
                }
                Call("RenderBattle");
                if (!combat.IsPositionVisible(scene.Exit) && combat.IsPositionExplored(scene.Exit))
                    Capture(room+"-return");
                Test(button.IsVisible,"No trial prompt at "+room);
                int gold=hero.Gold;
                Click(button);
                for(int i=0;i<120&&!panel.IsVisible;i++){Advance();Call("CompletePendingInteraction");}
                Test(panel.IsVisible && run.CanInteractWith(RoomObject.Exit),"Trial approach");
                Click(wheels.Children[1]);
                Test(!trial.Claimed && hero.Gold==gold,"Wrong turn paid");
                Press("CloseTrial_Click");
                Test(!panel.IsVisible && run.CanInteractWith(RoomObject.Exit),"Trial cancellation blocked exit");
                Click(button);
                Press("TrialReset_Click");
                Press("TrialHint_Click");
                Capture(room+"-trial");
                Click(wheels.Children[0]);
                if(trial.IsSky)
                {
                    Click(wheels.Children[1]);
                    Click(wheels.Children[1]);
                }
                else Click(wheels.Children[2]);
                Test(trial.Claimed && hero.Gold==gold+GateTrial.Reward && !run.TryClaimTrial(),"Trial reward");
                Capture(room+"-solved");
                Press("CloseTrial_Click");
                Test(!button.IsVisible && run.CanInteractWith(RoomObject.Exit),"Repeated trial");
                Console.WriteLine($"Passed {trial.Title} · retry, hint, single reward and free exit.");
            }
            if (step>=0 && step<stops.Length && room==stops[step])
            {
                Press("OpenPause_Click");
                Test(((Button)w.FindName("SuspendRunButton")).IsEnabled,"No save button");
                Capture(room+"-pause");
                Press("SuspendRun_Click");
                Test(File.Exists(slot) && w.FindName("ReturnToDescentButton")==null,"Legacy save did not stay private");
                Capture("continue");
                w.Width=w.MinWidth;w.Height=w.MinHeight;w.UpdateLayout();
                Capture("continue-small");
                Console.WriteLine($"Suspended room {room} • {run.Hero.Gold} gold");
                return;
            }
            Interact(RoomObject.Exit);
            Test(scene.ExitConsumed,"exit not consumed "+room);
        }
        if(step<0 && selected=="Swordsman") Test(blockedTest && interruptedTest,"Approach cases missing");
        Capture("victory");
        Test(run.RunCompleted && ((Grid)w.FindName("VictoryOverlay")).IsVisible,"no victory");
        Console.WriteLine($"UI purchases={buys}, UI crafting={crafts}, bear transfer={transferred}");
        Console.WriteLine("All 16 rooms, manual gates, merchants, chests and victory passed.");
        if(step<0)
        {
            Test(buys>0 && (selected!="Druid"||transferred),"UI purchases/transfer not covered");
            Action((Button)w.FindName("EndlessModeButton"));
            Test(run.IsEndlessMode && !run.RunCompleted,"Endless cycle");
            if(run.Hero.SoulsCount>0)
            {
                int gold=run.Hero.Gold,all=run.TotalGoldEarned,price=run.Hero.SaleValue;
                Action((Button)w.FindName("SellSoulsTopButton"));
                Test(run.Hero.Gold==gold+price && run.TotalGoldEarned==all+price && run.Hero.SaleValue==0,"soul sale");
            }
            w.Width=w.MinWidth;w.Height=w.MinHeight;w.UpdateLayout();Call("RenderBattle");
            run.Hero.CurrentHp=0;
            Call("HandlePostActionState",false,true);
            Test(((Grid)w.FindName("DefeatOverlay")).IsVisible,"no defeat");
            Capture("defeat");
            Press("OpenSetupRun_Click");
            Test(((Grid)w.FindName("SetupRunOverlay")).IsVisible,"repeat run");
            Console.WriteLine("Endless continuation, forced defeat and repeat menu passed.");
        }
    }
}
