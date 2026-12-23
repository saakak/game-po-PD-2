using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.Persistence;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients
{
    public partial class MainWindow : Window
    {
        private RunManager runManager = new();
        private readonly SaveService saveService = new();
        private readonly IsometricRenderer renderer = new();
        private readonly GameAudio gameAudio = new();
        private readonly List<ActiveVisualEffect> activeEffects = new();
        // WPF may temporarily stop requesting frames while the compositor
        // is busy or the viewport is covered. Don't let a continuous stream of
        // render jobs starve walking and input when composition is suspended.
        private readonly DispatcherTimer frameFallback = new(DispatcherPriority.Render);
        private TimeSpan lastComposition=TimeSpan.MinValue;
        private FramePacer framePacer;

        private GameSettings settings;
        private WindowState previousWindowState;
        private double stepDistance;
        private GameScreenState currentScreen = GameScreenState.MainMenu;
        private GridPosition? hoveredCell;
        private UnitBase? hoveredUnit;
        private GridPosition? targetedCell;
        private UnitBase? targetedEnemy;
        private bool currentRunRecorded;
        private bool isEnemyPhaseAnimating;
        private double hudRefreshAccumulator;
        private long lastAnimationFrame = Stopwatch.GetTimestamp();
        private bool isPanningCamera;
        private Point lastPanPoint;

        private bool tutorialActive;
        private int tutorialStep;
        private double tutorialOutro;
        private string previewSkillKey = string.Empty;
        private HeroClass previewHeroClass;
        private double previewPhase;

        public MainWindow()
        {
            InitializeComponent();
            places.AddRange(SealMap.Sights);
            places.AddRange(Tideway.Sights);
            places.AddRange(Notice.Places);
            places.AddRange(Excursion.Places);
            places.AddRange(Trail.Shrubs);
            places.AddRange(Trail.Anchors);
            places.AddRange(RoadDungeon.KnownRoutes.Select(site=>site.Door));
            places.AddRange(Byways.Posts);
            places.AddRange(TrailStop.All.Select(s=>s.Place));
            places.AddRange(RoadThreat.All.Select(s=>s.Place));
            places.AddRange(RiverHouse.All.Select(s=>s.Seat));
            foreach(var coast in Byways.Coasts){places.Add(coast.Beacon);places.Add(coast.Cargo);}
            places.Add(Byways.Trader);
            places.AddRange(Passage.Doors);
            places.AddRange(WatchLight.All.Select(site=>site.Sign));
            places.AddRange(PostHouse.Stops.Select(stop=>stop.Sign));
            PrepareTitle();
            SwordsmanPortrait.Source = Art("class-blade",86,48,a=>a.ClassCard(0));
            BearCard.Source = Art("class-bear",86,48,a=>a.ClassCard(1));
            OracleCard.Source = Art("class-oracle",86,48,a=>a.ClassCard(2));
            Shopkeeper.Source = VelisArt.Descent("party-4");
            settings = saveService.LoadSettings();
            if(!Enum.IsDefined(settings.Walking))settings.Walking=WalkingMode.Smart;
            Deactivated+=(_,_)=>EndPointer(false);
            gameAudio.Start(settings);
            Loaded += (_, _) => SetFullscreen(settings.Fullscreen);

            Loaded+=(_,_)=>{
                CompositionTarget.Rendering-=PresentFrame;
                CompositionTarget.Rendering+=PresentFrame;
                frameFallback.Start();
            };
            frameFallback.Interval=TimeSpan.FromMilliseconds(15);
            frameFallback.Tick+=FallbackFrame;

            ApplyDefaultSetupSelections();
            SwitchScreen(GameScreenState.MainMenu);
        }

        private void PresentFrame(object? sender,EventArgs args)
        {
            if(args is RenderingEventArgs frame)
            {
                if(frame.RenderingTime==lastComposition)return;
                lastComposition=frame.RenderingTime;
            }
            PumpFrame(false);
        }

        private void FallbackFrame(object? sender,EventArgs args)=>PumpFrame(true);

        private void PumpFrame(bool fallback)
        {
            long now=Stopwatch.GetTimestamp();
            if(WindowState==WindowState.Minimized)
            {
                framePacer=default;
                previousTick=lastAnimationFrame=now;
                return;
            }
            if(!framePacer.Accept(now,fallback))return;
            if(SkillPreviewOverlay.IsVisible){AdvanceExample();return;}
            if (Journey.IsVisible) { JourneyTick(); return; }
            if(currentScreen==GameScreenState.MainMenu) { UpdateTitleLights();return; }
            if (currentScreen != GameScreenState.Battle ||
                TrialOverlay.IsVisible ||
                PauseOverlay.Visibility == Visibility.Visible ||
                EncyclopediaOverlay.Visibility == Visibility.Visible ||
                HeroGuideOverlay.Visibility == Visibility.Visible ||
                SkillPreviewOverlay.Visibility == Visibility.Visible) return;

            TimeSpan frameElapsed=Stopwatch.GetElapsedTime(lastAnimationFrame,now);
            lastAnimationFrame = now;
            activeEffects.RemoveAll(fx => fx.IsFinished);
            runManager.Combat.Grid.Room.AdvanceAnimation(frameElapsed.TotalSeconds);
            var hero = runManager.Hero;
            double previousX = hero.WorldX, previousY = hero.WorldY;
            runManager.Combat.AdvanceRealtime(frameElapsed, runManager.GetRng());
            double dx = hero.WorldX - previousX, dy = hero.WorldY - previousY;
            stepDistance += Math.Min(0.5, Math.Sqrt(dx * dx + dy * dy));
            if (stepDistance >= 1.1)
            {
                gameAudio.PlayStep();
                stepDistance = 0;
            }
            if (!isPanningCamera && (dx != 0 || dy != 0))
                TrackTraveller(Math.Sqrt(dx*dx + dy*dy));
            if (CompletePendingInteraction()) return;
            DrainVisualEvents();
            if (tutorialActive && tutorialStep == 3 && (tutorialOutro -= frameElapsed.TotalSeconds) <= 0)
            {
                tutorialActive = false;
                UpdateTutorialBanner();
            }
            RenderCanvasOnly();
            hudRefreshAccumulator += Math.Min(frameElapsed.TotalSeconds, 0.1);
            if (runManager.Combat.IsHeroDefeated || runManager.Combat.IsRoomCleared && !runManager.Combat.Grid.Room.IsCleared)
            {
                HandlePostActionState(runManager.Combat.IsRoomCleared, runManager.Combat.IsHeroDefeated);
                return;
            }
            if (hudRefreshAccumulator >= 0.25)
            {
                hudRefreshAccumulator = 0;
                UpdateHud();
                UpdateHoverInspector();
            }
        }

        private void DrainVisualEvents()
        {
            int chain=0,contact=0;
            while(runManager.Combat.PendingVisualEvents.TryDequeue(out var evt))
            {
                bool swing=evt.Sound is "sword" or "critical" or "dragon-breath";
                if(swing)chain++;
                bool landing=evt.Kind==VisualEventKind.Burst && string.IsNullOrEmpty(evt.Sound) && evt.TargetId!=null;
                int delay=evt.IsContact || landing ? contact : swing ? (chain-1)*155 :
                    evt.Sound is "gold" or "heal" ? Math.Max(148,contact) : 0;
                var fx=new ActiveVisualEffect(evt,delay,swing && chain>1);
                if(evt.Kind is VisualEventKind.Projectile or VisualEventKind.Slash ||
                    evt.Kind==VisualEventKind.Burst && !string.IsNullOrEmpty(evt.Sound))
                    contact=delay+fx.Contact;
                activeEffects.Add(fx);
                if(string.IsNullOrEmpty(evt.Sound))continue;
                var from=evt.From;
                var hero=runManager.Hero;
                float pan=(from.X-hero.GridX-from.Y+hero.GridY)*.059f;
                gameAudio.PlayCue(evt.Sound,delay,pan);
            }
        }

        private void SwitchScreen(GameScreenState state)
        {
            if (currentScreen == GameScreenState.Settings && state!=currentScreen) gameAudio.SetVolumes(settings);
            if (currentScreen != state) gameAudio.PlayCue(state switch
            {
                GameScreenState.Defeat => "death", GameScreenState.Victory => "victory",
                GameScreenState.SkillPopup => "level", _=>"ui"
            });
            if (state == GameScreenState.Battle)
            {
                gameAudio.SetBiome(runManager.CurrentBiome,runManager.IsCurrentRoomBoss);
                if(runManager.Combat.Grid.Room.IsCleared)gameAudio.Calm();
            }
            if (state is GameScreenState.Defeat or GameScreenState.Victory) gameAudio.Calm();
            if (state == GameScreenState.MainMenu) gameAudio.SetBiome(null);
            currentScreen = state;
            TrialOverlay.Visibility = Visibility.Collapsed;
            PauseOverlay.Visibility = Visibility.Collapsed;
            EncyclopediaOverlay.Visibility = Visibility.Collapsed;
            HeroGuideOverlay.Visibility = Visibility.Collapsed;
            SkillPreviewOverlay.Visibility = Visibility.Collapsed;

            MainMenuOverlay.Visibility = state == GameScreenState.MainMenu ? Visibility.Visible : Visibility.Collapsed;
            SetupRunOverlay.Visibility = state == GameScreenState.SetupRun ? Visibility.Visible : Visibility.Collapsed;
            BattleGrid.Visibility = state == GameScreenState.Battle || state == GameScreenState.Merchant || state == GameScreenState.SkillPopup || state == GameScreenState.Victory || state == GameScreenState.Defeat
                ? Visibility.Visible
                : Visibility.Collapsed;
            MerchantOverlay.Visibility = state == GameScreenState.Merchant ? Visibility.Visible : Visibility.Collapsed;
            BattleGrid.IsEnabled = state != GameScreenState.SkillPopup;
            SkillPopupOverlay.Visibility = state == GameScreenState.SkillPopup ? Visibility.Visible : Visibility.Collapsed;
            VictoryOverlay.Visibility = state == GameScreenState.Victory ? Visibility.Visible : Visibility.Collapsed;
            DefeatOverlay.Visibility = state == GameScreenState.Defeat ? Visibility.Visible : Visibility.Collapsed;
            RecordsOverlay.Visibility = state == GameScreenState.Records ? Visibility.Visible : Visibility.Collapsed;
            SettingsOverlay.Visibility = state == GameScreenState.Settings ? Visibility.Visible : Visibility.Collapsed;

            if (state == GameScreenState.MainMenu)
                RefreshMainMenuSummary();

            if (state == GameScreenState.Battle)
            {
                lastAnimationFrame = Stopwatch.GetTimestamp();
                RenderBattle();
                BattleCanvas.Focus();
            }
            else if (state == GameScreenState.MainMenu)
            {
                DetailsPane.Visibility = Visibility.Collapsed;
                DetailsButton.Content = "Рюкзак";
            }
        }

        private void RefreshMainMenuSummary()
        {
            RefreshStoryCards();
            DescentLoadNote.Visibility = Visibility.Collapsed;
        }

        private void ApplyDefaultSetupSelections()
        {
            ModeFastRadio.IsChecked = settings.DefaultMode == GameMode.Fast;
            ModeMediumRadio.IsChecked = settings.DefaultMode == GameMode.Medium;
            ModeLongRadio.IsChecked = settings.DefaultMode == GameMode.Long;

            HeroSwordsmanRadio.IsChecked = settings.DefaultHeroClass == HeroClass.Swordsman;
            HeroDruidRadio.IsChecked = settings.DefaultHeroClass == HeroClass.Druid;
            HeroOracleRadio.IsChecked = settings.DefaultHeroClass == HeroClass.AbyssOracle;
            UpdateSetupPreview();
        }

        private void SetupOption_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;
            UpdateSetupPreview();
        }

        private void UpdateSetupPreview()
        {
            if (SetupPreviewText == null) return;

            string modeInfo = ModeFastRadio.IsChecked == true
                ? "5 залов   ·   Преддверие и Катакомбы. Один босс. Повышенные награды."
                : ModeMediumRadio.IsChecked == true
                    ? "11 залов   ·   Катакомбы, Кристальная штольня и Чертог Тартара. Два босса."
                    : "16 залов   ·   Катакомбы, Кристальная штольня, Чертог Тартара и Обитель сумерек. Три босса.";

            string heroInfo = HeroSwordsmanRadio.IsChecked == true
                ? "Мечник: высокий запас HP, реген (Q), Защитный Щит (W открыт со старта!) и облик Дракона (E)."
                : HeroDruidRadio.IsChecked == true
                    ? "Друид: управление героем и Духом Медведя (Tab), Телепорт (Q), Взаимный Рык (W открыт со старта!)."
                    : "Оракул Бездны: комбинируйте 3 сферы Q/W/E над головой и применяйте 10 заклинаний кнопкой R.";

            SetupPreviewText.Text = $"{modeInfo}\n{heroInfo}";
        }

        private void OpenSetupRun_Click(object sender, RoutedEventArgs e)
        {
            ApplyDefaultSetupSelections();
            SwitchScreen(GameScreenState.SetupRun);
        }

        private void StartRunButton_Click(object sender, RoutedEventArgs e)
        {
            GameMode mode = ModeFastRadio.IsChecked == true
                ? GameMode.Fast
                : ModeMediumRadio.IsChecked == true
                    ? GameMode.Medium
                    : GameMode.Long;

            HeroClass heroClass = HeroSwordsmanRadio.IsChecked == true
                ? HeroClass.Swordsman
                : HeroDruidRadio.IsChecked == true
                    ? HeroClass.Druid
                    : HeroClass.AbyssOracle;

            currentRunRecorded = false;
            isEnemyPhaseAnimating = false;
            targetedCell = null;
            targetedEnemy = null;
            activeEffects.Clear();
            runManager.StartNewRun(mode, heroClass);
            renderer.ResetPan();
            pendingRoomObject = null;
            BattleCanvas.BeginAnimation(OpacityProperty, null);

            tutorialActive = true;
            tutorialStep = 0;
            UpdateTutorialBanner();
            SwitchScreen(GameScreenState.Battle);
        }

        private void UpdateTutorialBanner()
        {
            if (!tutorialActive || runManager.ClearedRoomsHidden > 0)
            {
                tutorialActive = false;
                TutorialBannerBorder.Visibility = Visibility.Collapsed;
                return;
            }

            TutorialBannerBorder.Visibility = Visibility.Visible;

            (TutorialStepTitle.Text,TutorialStepBody.Text) = tutorialStep switch
            {
                0 => ("1 / 3   ·   ДВИЖЕНИЕ", "Щёлкни по полу или нажми стрелку. Колесо меняет масштаб, средняя кнопка двигает камеру."),
                1 => ("2 / 3   ·   ЦЕЛЬ", "Щёлкни по врагу. Герой подойдёт и продолжит атаковать. Клик по полу прерывает погоню."),
                2 => ("3 / 3   ·   ПРИЁМ", runManager.Hero switch
                {
                    AbyssOracleHero => "Собери три сферы клавишами Q, W и E. Нажми R для заклинания. Список сочетаний есть в Кодексе.",
                    DruidHero => "Нажми W для взаимного рыка. Клавиша Tab передаёт управление медведю и обратно.",
                    _ => "Подними щит клавишей W, чтобы заблокировать три удара. Время восстановления видно внизу."
                }),
                _ => ("ПРИЁМ ПРИМЕНЁН", "Уходи с красных клеток до удара. После победы обыщи сундук и щёлкни по открытым воротам.")
            };
        }

        private void AdvanceMovementHint()
        {
            if (!tutorialActive || tutorialStep > 1) return;
            int step = runManager.Combat.RealtimeAttackTarget != null ? 2 : 1;
            if (step <= tutorialStep) return;
            tutorialStep = step;
            UpdateTutorialBanner();
        }

        private GridPosition? GetTutorialPulseCell()
        {
            if (!tutorialActive || runManager.ClearedRoomsHidden > 0) return null;

            if (tutorialStep == 0)
                return runManager.Combat.GetTutorialSuggestedMoveCell();
            if (tutorialStep == 1)
                return runManager.Combat.GetTutorialSuggestedEnemy()?.Position;

            return null;
        }

        private void DismissTutorial_Click(object sender, RoutedEventArgs e)
        {
            tutorialActive = false;
            TutorialBannerBorder.Visibility = Visibility.Collapsed;
            RenderCanvasOnly();
        }

        private void BattleCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (currentScreen == GameScreenState.Battle)
                RenderBattle();
        }

        private void BattleCanvas_MouseMove(object sender, MouseEventArgs e)
        {
            if (currentScreen != GameScreenState.Battle) return;
            Point pos = e.GetPosition(BattleCanvas);
            if (isPanningCamera)
            {
                renderer.PanBy(pos.X - lastPanPoint.X, pos.Y - lastPanPoint.Y);
                lastPanPoint = pos;
                RenderCanvasOnly();
                UpdateExitGuide();
                return;
            }
            if (SetBattleHover(pos)) RenderCanvasOnly();
        }

        private void BattleCanvas_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            renderer.ZoomBy(e.Delta > 0 ? 0.08 : -0.08);
            renderer.UpdateOrigin(runManager.Combat.Grid, BattleCanvas.ActualWidth, BattleCanvas.ActualHeight,runManager.Hero);
            TrackTraveller(.2);
            RenderBattle();
            e.Handled = true;
        }

        private void BattleCanvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Middle) return;
            isPanningCamera = true;
            lastPanPoint = e.GetPosition(BattleCanvas);
            BattleCanvas.CaptureMouse();
            e.Handled = true;
        }

        private void BattleCanvas_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Middle) return;
            isPanningCamera = false;
            BattleCanvas.ReleaseMouseCapture();
            e.Handled = true;
        }

        private void UpdateHoverInspector()
        {
            if (!hoveredCell.HasValue || hoveredUnit is not { IsAlive: true } ||
                !hoveredUnit.IsPlayerTeam && !runManager.Combat.IsPositionVisible(hoveredUnit.Position))
            {
                HoverInspectorBorder.Visibility = Visibility.Collapsed;
                return;
            }

            var unit = hoveredUnit;
            HoverInspectorText.Text = runManager.Combat.GetUnitTooltipInfo(unit);
            HoverInspectorBorder.BorderBrush = Ink(unit.IsPlayerTeam ? "#66BB6A" : "#EF5350");
            var point = runManager.Combat.Grid.GridToScreen(unit.WorldX, unit.WorldY);
            HoverInspectorBorder.HorizontalAlignment = point.X > BattleCanvas.ActualWidth * .5
                ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            HoverInspectorBorder.Visibility = Visibility.Visible;
        }

        private void BattleCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => OrderAt(e.GetPosition(BattleCanvas));
        private void BattleCanvas_MouseRightButtonDown(object sender, MouseButtonEventArgs e) => OrderAt(e.GetPosition(BattleCanvas));

        private void OrderAt(Point pos)
        {
            if (currentScreen != GameScreenState.Battle || TryClickRoomObject(pos)) return;
            var combat = runManager.Combat;
            Point worldPoint = combat.Grid.ScreenToWorld(pos.X, pos.Y);
            if (combat.Grid.WorldToGrid(worldPoint.X, worldPoint.Y) is not { } cell) return;
            targetedCell = cell;
            combat.CommandMoveToWorld(worldPoint);
            targetedEnemy = combat.RealtimeAttackTarget;
            AdvanceMovementHint();
            RenderBattle();
        }

        private void OpenPause_Click(object sender, RoutedEventArgs e)
        {
            var hero = runManager.Hero;
            PauseSummary.Text = $"{DescentStep.Text}   ·   {hero.Name}   ·   {hero.CurrentHp:0} / {hero.EffectiveMaxHp:0} HP";
            confirmAbandon = false;
            AbandonRun.Content = "Завершить спуск без сохранения";
            bool occupied = saveService.HasSuspendedRun;
            SuspendRunButton.IsEnabled = runManager.CanSuspend && !occupied;
            SuspendNote.Text = occupied ? "В меню уже ждёт другой спуск. Его сохранение защищено."
                : runManager.IsEndlessMode ? "В бесконечном цикле привал без сохранения."
                : runManager.CanSuspend ? "Вернёшься в этот же зал. Загрузка использует сохранение один раз."
                : "Сохранить спуск можно после зачистки зала.";
            PauseOverlay.Visibility = Visibility.Visible;
            PauseOverlay.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        }

        private void ResumeBattle_Click(object sender, RoutedEventArgs e)
        {
            PauseOverlay.Visibility = Visibility.Collapsed;
            lastAnimationFrame = Stopwatch.GetTimestamp();
            BattleCanvas.Focus();
        }

        private void SetFullscreen(bool enabled)
        {
            if (enabled == (WindowStyle == WindowStyle.None)) return;
            if (enabled)
            {
                previousWindowState = WindowState;
                WindowState = WindowState.Normal;
                ResizeMode = ResizeMode.NoResize;
                WindowStyle = WindowStyle.None;
                WindowState = WindowState.Maximized;
            }
            else
            {
                WindowState = WindowState.Normal;
                WindowStyle = WindowStyle.SingleBorderWindow;
                ResizeMode = ResizeMode.CanResize;
                WindowState = previousWindowState;
            }
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if(SettingsOverlay.IsVisible && e.Key!=Key.F11)
            {
                if(e.Key==Key.Escape)
                {
                    if(!e.IsRepeat) ExitSettings_Click(sender,e);
                    e.Handled=true;
                }
                return;
            }
            if (Journey.IsVisible && e.Key != Key.F11)
            {
                if(Shade.IsVisible && (e.Key is Key.Tab or Key.Enter or Key.PageUp or Key.PageDown ||
                    e.Key==Key.Space && rhythm==null && fishing==null && Speech.Visibility!=Visibility.Visible)) return;
                if (!e.IsRepeat) JourneyKey(e.Key);
                e.Handled = true;
                return;
            }
            if (e.Key != Key.F11) return;
            e.Handled = true;
            if (e.IsRepeat) return;
            settings.Fullscreen = !settings.Fullscreen;
            SetFullscreen(settings.Fullscreen);
            SettingFullscreenCheck.IsChecked = settings.Fullscreen;
            saveService.SaveSettings(settings);
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if(SettingsOverlay.IsVisible) return;
            if(Journey.IsVisible) return;
            if(!e.IsRepeat && TitleKey(e.Key)) { e.Handled=true;return; }
            if (e.Key == Key.Escape && e.IsRepeat) { e.Handled = true; return; }
            if (TrialOverlay.IsVisible)
            {
                if (e.Key == Key.Escape) CloseTrial_Click(sender, e);
                else if (e.Key is >= Key.D1 and <= Key.D4 && !e.IsRepeat) TurnGateWheel(e.Key - Key.D1);
                e.Handled = e.Key != Key.Tab && e.Key != Key.Enter && e.Key != Key.Space;
                return;
            }
            if (PauseOverlay.Visibility == Visibility.Visible)
            {
                if (e.Key == Key.Escape) ResumeBattle_Click(sender, e);
                e.Handled = e.Key != Key.Tab && e.Key != Key.Enter && e.Key != Key.Space;
                return;
            }
            if (SkillPreviewOverlay.Visibility == Visibility.Visible)
            {
                if (e.Key == Key.Escape) CloseSkillPreview_Click(this, new RoutedEventArgs());
                e.Handled = e.Key is not (Key.Tab or Key.Enter or Key.Space or Key.PageUp or Key.PageDown);
                return;
            }
            if (HeroGuideOverlay.Visibility == Visibility.Visible)
            {
                if (e.Key == Key.Escape) CloseHeroGuide_Click(this, new RoutedEventArgs());
                e.Handled = e.Key is not (Key.Tab or Key.Enter or Key.Space or Key.PageUp or Key.PageDown);
                return;
            }
            if (EncyclopediaOverlay.Visibility == Visibility.Visible)
            {
                if (e.Key == Key.Escape) CloseEncyclopedia_Click(this, new RoutedEventArgs());
                e.Handled = e.Key is not (Key.Tab or Key.Enter or Key.Space or Key.PageUp or Key.PageDown);
                return;
            }

            if (e.Key == Key.Escape)
            {
                if (currentScreen == GameScreenState.SkillPopup) SwitchScreen(GameScreenState.Battle);
                else if (currentScreen == GameScreenState.Merchant) LeaveMerchantButton_Click(sender, e);
                else if (currentScreen == GameScreenState.Battle) OpenPause_Click(sender, e);
                else return;
                e.Handled = true;
                return;
            }

            if (currentScreen != GameScreenState.Battle) return;

            if (e.Key == Key.I)
            {
                if (!e.IsRepeat) ToggleDetails_Click(sender,e);
                e.Handled = true;
                return;
            }
            if (e.Key == Key.G && ApproachTrialButton.IsVisible)
            {
                if (!e.IsRepeat) ApproachTrial_Click(sender,e);
                e.Handled = true;
                return;
            }
            if (e.Key == Key.F)
            {
                if (!e.IsRepeat) InteractNearby();
                e.Handled = true;
                return;
            }
            if (e.Key is Key.Up or Key.Down or Key.Left or Key.Right or Key.Tab) pendingRoomObject = null;
            if (e.Key is Key.Q or Key.W or Key.E or Key.R) { e.Handled = true; if (e.IsRepeat) return; }
            if (e.Key == Key.Q) ExecuteSkillKey("Q");
            else if (e.Key == Key.W) ExecuteSkillKey("W");
            else if (e.Key == Key.E) ExecuteSkillKey("E");
            else if (e.Key == Key.R) ExecuteSkillKey(runManager.Hero is AbyssOracleHero ? "CAST" : "R");
            else if (e.Key == Key.Up) runManager.Combat.CommandMoveBy(0, -1);
            else if (e.Key == Key.Down) runManager.Combat.CommandMoveBy(0, 1);
            else if (e.Key == Key.Left) runManager.Combat.CommandMoveBy(-1, 0);
            else if (e.Key == Key.Right) runManager.Combat.CommandMoveBy(1, 0);
            else if (e.Key == Key.Space)
            {
                e.Handled = true;
            }
            else if (e.Key == Key.Tab && runManager.Hero is DruidHero)
            {
                e.Handled = true;
                ToggleSelectedDruidUnit();
            }
            if (e.Key is Key.Up or Key.Down or Key.Left or Key.Right) AdvanceMovementHint();
        }

        private void ExecuteSkillKey(string key)
        {
            if (runManager.Combat.Grid.Room.IsCleared && !(runManager.Hero is AbyssOracleHero && key is "Q" or "W" or "E")) return;
            if (targetedEnemy != null && !targetedEnemy.IsAlive)
                targetedEnemy = null;

            string feedback = runManager.Combat.UseHeroSkill(key, targetedEnemy, targetedCell, runManager.GetRng(),
                out bool roomCleared, out bool heroDefeated, out bool skillSucceeded);
            if (skillSucceeded)
            {
                failedRoom = null;
            }
            else if (!string.IsNullOrEmpty(feedback)) RoomNotice(feedback);

            if (tutorialActive && skillSucceeded && tutorialStep <= 2 && (runManager.Hero is not AbyssOracleHero || key == "CAST"))
            {
                tutorialStep = 3;
                tutorialOutro = 3.8;
                UpdateTutorialBanner();
            }

            DrainVisualEvents();
            HandlePostActionState(roomCleared, heroDefeated);
        }

        private void EndTurnButton_Click(object sender, RoutedEventArgs e)
        {
            EndTurnAction();
        }

        private async void EndTurnAction()
        {
            if (currentScreen != GameScreenState.Battle || isEnemyPhaseAnimating) return;

            isEnemyPhaseAnimating = true;
            EndTurnButton.IsEnabled = false;
            TurnStatusText.Text = $"Ход {runManager.Combat.TurnNumber} • Ход врагов...";

            var enemiesToAct = runManager.Combat.BeginEndPlayerTurn(runManager.GetRng(), out bool clearedEarly);
            DrainVisualEvents();
            RenderBattle();

            if (clearedEarly)
            {
                isEnemyPhaseAnimating = false;
                EndTurnButton.IsEnabled = true;
                HandlePostActionState(true, false);
                return;
            }

            foreach (var enemy in enemiesToAct)
            {
                if (currentScreen != GameScreenState.Battle || !runManager.Hero.IsAlive) break;
                if (!enemy.IsAlive) continue;

                TurnStatusText.Text = $"Ход врага: {enemy.Name}...";
                runManager.Combat.ExecuteSingleEnemyTurn(enemy, runManager.GetRng());
                DrainVisualEvents();
                RenderBattle();

                await Task.Delay(480);
            }

            if (currentScreen != GameScreenState.Battle)
            {
                isEnemyPhaseAnimating = false;
                EndTurnButton.IsEnabled = true;
                return;
            }

            await Task.Delay(260);
            runManager.Combat.FinishEnemyTurnPhase(runManager.GetRng(), out bool roomCleared, out bool heroDefeated);
            DrainVisualEvents();

            isEnemyPhaseAnimating = false;
            EndTurnButton.IsEnabled = true;

            HandlePostActionState(roomCleared, heroDefeated);
        }

        private void HandlePostActionState(bool roomCleared, bool heroDefeated)
        {
            if (heroDefeated)
            {
                RecordRunResult(isVictory: false);
                ShowRunResults(DefeatResults, false);
                RenderBattle();
                SwitchScreen(GameScreenState.Defeat);
                return;
            }

            if (roomCleared && !runManager.Combat.Grid.Room.IsCleared)
            {
                targetedCell = null;
                targetedEnemy = null;
                runManager.OnCurrentRoomCleared(out _, out _);
                tutorialActive = false;
                UpdateTutorialBanner();
                gameAudio.Calm();
                gameAudio.PlayCue("gate",247);
                runManager.Combat.CombatLog.Add("Зал очищен. Каменные врата поднимаются.");
            }

            RenderBattle();
        }

        private void RenderCanvasOnly()
        {
            renderer.UpdateOrigin(runManager.Combat.Grid, BattleCanvas.ActualWidth, BattleCanvas.ActualHeight,runManager.Hero);
            SetBattleHover(BattleCanvas.IsMouseOver && !isPanningCamera ? Mouse.GetPosition(BattleCanvas) : null);
            renderer.Render(
                BattleCanvas,
                runManager.Combat,
                runManager.CurrentBiome,
                hoveredCell,
                targetedCell,
                GetTutorialPulseCell(),
                activeEffects,
                settings.ShowGridCoordinates,
                settings.ShowStatusLabels);
            UpdateThreatCard(runManager.Combat);
        }

        private void RenderBattle()
        {
            RenderCanvasOnly();
            UpdateHud();
            UpdateHoverInspector();
        }

        private void ToggleDetails_Click(object sender, RoutedEventArgs e)
        {
            bool open = DetailsPane.Visibility != Visibility.Visible;
            DetailsPane.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            DetailsButton.Content = open ? "Скрыть" : "Рюкзак";
            if (open)
            {
                DetailsScroll.ScrollToTop();
                UpdateHud();
                gameAudio.PlayCue("page");
            }
            else BattleCanvas.Focus();
        }

        private void UpdateHud()
        {
            UpdateExitGuide();
            RoomHintText.Text = GetRoomStatusText();
            RoomHintText.Visibility = RoomHintText.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            UpdateTrialPrompt();
            var hero = runManager.Hero;
            BiomeTitleText.Text = runManager.GetCurrentBiomeTitle();
            DescentStep.Text = runManager.IsEndlessMode ? $"Цикл  ·  Зал {runManager.RoomNumber}" :
                $"Зал {runManager.RoomNumber} из {runManager.PlannedRoomCount}";

            if (runManager.IsCurrentRoomBoss)
            {
                BossBadgeBorder.Visibility = Visibility.Visible;
                BossBadgeText.Text = runManager.IsSecretChronosEncounter ? "ХРОНОС" : "БОСС";
            }
            else
            {
                BossBadgeBorder.Visibility = Visibility.Collapsed;
            }

            GoldText.Text = $"{hero.Gold}";
            GoldText.ToolTip = "Золото";
            SoulsText.Text = $"Души {hero.SoulsCount}";
            SellSoulsTopButton.Visibility = hero.SoulsCount > 0 ? Visibility.Visible : Visibility.Collapsed;
            SellSoulsTopButton.ToolTip = $"Продать все души · {hero.SoulsCount} × {HeroBase.SoulPrice} = {hero.SaleValue} зол.";
            SkillPointsText.Text = $"Очки {hero.SkillPoints}";

            TurnStatusText.Text = $"События   ·   {TimeSpan.FromSeconds(Math.Max(0,runManager.Combat.TurnNumber-1)):mm\\:ss}";

            HeroHeaderText.Text = hero.Name;
            HudPortrait.Source = renderer.Portrait(hero);
            HeroHpText.Text = $"Жизнь  {hero.CurrentHp:0} / {hero.EffectiveMaxHp:0}";
            ManaStrip.Visibility = hero.EffectiveMaxMana > 0 ? Visibility.Visible : Visibility.Collapsed;
            ManaBar.Maximum = Math.Max(1, hero.EffectiveMaxMana);
            ManaBar.Value = Math.Clamp(hero.CurrentMana, 0, ManaBar.Maximum);
            ManaCaption.Text = $"Мана  {hero.CurrentMana:0} / {hero.EffectiveMaxMana:0}";
            ClassHudText.Text = hero switch
            {
                DruidHero d => (d.Bear.VisualStage==3 ? "Страж" : "Медведь") +
                    $"  {d.Bear.CurrentHp:0} / {d.Bear.EffectiveMaxHp:0}" +
                    (runManager.Combat.SelectedUnit == d.Bear ? "  ◂" : ""),
                AbyssOracleHero o => o.GetSpheresCode(),
                SwordsmanHero sword => $"Блоки щита  {sword.ShieldBlockCharges}",
                _ => ""
            };
            HeroHpBar.Maximum = Math.Max(1, hero.EffectiveMaxHp);
            HeroHpBar.Value = Math.Clamp(hero.CurrentHp, 0, HeroHpBar.Maximum);
            UpdateSkillsPanel(hero);
            if (DetailsPane.IsVisible) UpdatePack(hero);
        }

        private static ImageSource SkillIcon(HeroClass heroClass, string key) => HudArt.Skill(heroClass,key);

        private static HeroClass GetHeroClass(HeroBase hero) => hero switch
        {
            DruidHero => HeroClass.Druid,
            AbyssOracleHero => HeroClass.AbyssOracle,
            _ => HeroClass.Swordsman
        };

        private HeroClass GetHeroClassForGuide()
        {
            if (currentScreen == GameScreenState.Battle || currentScreen == GameScreenState.SkillPopup)
                return GetHeroClass(runManager.Hero);
            if (HeroDruidRadio?.IsChecked == true) return HeroClass.Druid;
            if (HeroOracleRadio?.IsChecked == true) return HeroClass.AbyssOracle;
            return HeroClass.Swordsman;
        }

        private static string GetSkillDisplayName(HeroClass heroClass, string key, string fallback) => (heroClass, key) switch
        {
            (HeroClass.Swordsman, "Q") => "Ярость берсерка",
            (HeroClass.Swordsman, "W") => "Защитный щит",
            (HeroClass.Swordsman, "E") => "Облик дракона",
            (HeroClass.Druid, "Q") => "Телепорт зверя",
            (HeroClass.Druid, "W") => "Взаимный рык",
            (HeroClass.Druid, "E") => "Зов медведя",
            (HeroClass.Druid, "R") => "Тактика зверя",
            (HeroClass.AbyssOracle, "Q") => "Ледяная сфера",
            (HeroClass.AbyssOracle, "W") => "Сфера молний",
            (HeroClass.AbyssOracle, "E") => "Сфера огня",
            _ => fallback
        };

        private static string GetOracleSpellName(OracleSpell spell) => spell switch
        {
            OracleSpell.QQQ_FrostTouch => "Ледяное касание",
            OracleSpell.WWW_VoidSphere => "Сфера пустоты",
            OracleSpell.EEE_AbyssGaze => "Взгляд Бездны",
            OracleSpell.QQW_ShadowShroud => "Покров тени",
            OracleSpell.WEE_HeavenlyWrath => "Небесная кара",
            OracleSpell.QWE_TitanEye => "Око титана",
            OracleSpell.QQE_MoltenArmor => "Расплавленная броня",
            OracleSpell.QWW_PhantomDouble => "Фантомный двойник",
            OracleSpell.WWE_StormSurge => "Штормовой разряд",
            OracleSpell.QEE_LavaSeal => "Лавовая печать",
            _ => "Заклинание Оракула"
        };

        private static string GetSkillPreviewDescription(HeroClass heroClass, string key) => (heroClass, key) switch
        {
            (HeroClass.Swordsman, "Q") => "Чем меньше здоровья у Мечника, тем больнее его удары. При низком запасе он бьёт дважды. Приём действует сам.",
            (HeroClass.Swordsman, "W") => "Подними щит до попадания. Каждый блок поглощает один удар и расходует заряд.",
            (HeroClass.Swordsman, "E") => "На три секунды Мечник получает дальнюю атаку. Пламя задевает цель и врагов рядом с ней.",
            (HeroClass.Druid, "Q") => "Переносит живого медведя на свободную клетку около Друида. Помогает вывести зверя из-под удара.",
            (HeroClass.Druid, "W") => "Рык друида и медведя расходится кругами и пугает противников рядом с обоими союзниками.",
            (HeroClass.Druid, "R") => "Переключает духа медведя между охраной друида и самостоятельным наступлением.",
            (HeroClass.Druid, "E") => "Возвращает павшего медведя в бой, пока у него остались жизни. Для переноса живого спутника нажми Q.",
            (HeroClass.AbyssOracle, "Q") => "Добавляет ледяную сферу. Три таких сферы дают «Ледяное касание». Нажми R для применения.",
            (HeroClass.AbyssOracle, "W") => "Добавляет сферу молнии в комбинацию. Сочетай её с Q и E, чтобы выбрать заклинание для R.",
            (HeroClass.AbyssOracle, "E") => "Добавляет огненную сферу в комбинацию. Сочетай её с Q и W, чтобы выбрать заклинание для R.",
            (HeroClass.AbyssOracle, "CAST") => "Применяет заклинание из трёх последних сфер. Порядок сфер в сочетании роли не играет.",
            _ => "Короткий анимированный пример эффекта навыка."
        };

        private void OpenHeroGuide_Click(object sender, RoutedEventArgs e)
        {
            HeroClass heroClass = GetHeroClassForGuide();
            HeroGuideTitleText.Text = heroClass switch
            {
                HeroClass.Swordsman => "Мечник • передовая",
                HeroClass.Druid => "Друид • связка с медведем",
                _ => "Оракул Бездны • сферы и комбо"
            };
            GuideHero.Source=renderer.ExampleSprite($"party-{(int)heroClass}");
            GuideScroll.ScrollToTop();
            HeroGuideBodyText.Text=heroClass switch
            {
                HeroClass.Swordsman => "Прикажи атаковать правой кнопкой мыши. Перед вражеским ударом подними щит. Из красных клеток выходи до конца замаха.",
                HeroClass.Druid => "Tab переключает Друида и медведя. Пока выбран Друид, зверь действует сам. Нажми Q, чтобы вытащить его из опасной зоны.",
                _ => "В комбинацию входят три последние сферы. Важен состав, порядок свободный. Нажми R для применения. Все десять сочетаний есть в Кодексе."
            };
            HeroGuideSkillsPanel.Children.Clear();
            var skills = SkillCatalog.GetSkillsForClass(heroClass);
            foreach (var skill in skills)
            {
                string name = GetSkillDisplayName(heroClass, skill.Key, skill.Value.Name);
                AddGuideSkillCard(skill.Key, name, GetSkillPreviewDescription(heroClass, skill.Key), heroClass);
            }
            if (heroClass == HeroClass.AbyssOracle)
                AddGuideSkillCard("R", "Заклинание комбинации", GetSkillPreviewDescription(heroClass, "CAST"), heroClass, "CAST");
            HeroGuideOverlay.Visibility = Visibility.Visible;
            HeroGuideOverlay.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        }

        private void CloseHeroGuide_Click(object sender, RoutedEventArgs e)
        {
            HeroGuideOverlay.Visibility = Visibility.Collapsed;
            lastAnimationFrame = Stopwatch.GetTimestamp();
            if (currentScreen == GameScreenState.Battle) BattleCanvas.Focus();
        }

        private void AddGuideSkillCard(string key,string name,string details,HeroClass heroClass,string? previewKey=null)
        {
            string binding=previewKey??key;
            var button=new Button{Content="▶  Пример",ToolTip="Показать приём со звуком"};
            button.Click+=(_,_)=>OpenSkillPreview(heroClass,binding,name,details);
            HeroGuideSkillsPanel.Children.Add(CodexCard(key,$"{key}    {name}",details,"#547688",
                SkillIcon(heroClass,binding),false,button));
        }

        private void OpenEncyclopedia_Click(object sender, RoutedEventArgs e)
        {
            HeroGuideOverlay.Visibility = Visibility.Collapsed;
            SkillPreviewOverlay.Visibility = Visibility.Collapsed;
            string tab=sender==FromGuideToCodex ? "controls" :
                currentScreen==GameScreenState.MainMenu?"lore":"items";
            BuildEncyclopediaContent(tab);
            EncyclopediaOverlay.Visibility = Visibility.Visible;
            EncyclopediaOverlay.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        }

        private void CloseEncyclopedia_Click(object sender, RoutedEventArgs e)
        {
            EncyclopediaOverlay.Visibility = Visibility.Collapsed;
            lastAnimationFrame = Stopwatch.GetTimestamp();
            if (currentScreen == GameScreenState.Battle) BattleCanvas.Focus();
        }

        private void EncyclopediaTab_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: string tab }) BuildEncyclopediaContent(tab);
        }

        private void BuildEncyclopediaContent(string tab)
        {
            EncyclopediaContentPanel.Children.Clear();
            CodexScroll.ScrollToTop();
            foreach (var button in EncyclopediaTabsPanel.Children.OfType<Button>())
            {
                bool selected = Equals(button.Tag, tab);
                button.Background = new SolidColorBrush(selected ? Color.FromRgb(111, 86, 34) : Color.FromRgb(34, 44, 61));
                button.BorderBrush = new SolidColorBrush(selected ? Color.FromRgb(255, 213, 79) : Color.FromRgb(75, 90, 112));
            }

            switch (tab)
            {
                case "lore":
                    AddEncyclopediaCard("I", "Что услышал Велис", "В Велисе не бьют в колокола. Уже семь лет торговцы открывают лавки по тени от башни. Но сегодня, когда первые телеги выехали к мосту, под площадью раздался удар. Во всех домах разом зазвенели ложки.", "#F4BC6F");
                    AddEncyclopediaCard("II", "Сердце Разлома", "Под городом был камень, от которого грели горны и зажигали фонари вдоль тракта. В ночь, когда он раскололся, каждый пятый фонарь остался гореть. С тех пор даже старые защитники заново учатся владеть силой.", "#76DFCD");
                    AddEncyclopediaCard("III", "Три города на одной дороге", "Велис хранит имена пропавших. В Тарве на обороте почтовых расписок ищут их подписи. В Ирдене рунники научились слушать голоса в кварце. До сих пор никто не договорился, можно ли этим голосам верить.", "#B7AAF2");
                    AddEncyclopediaCard("IV", "Сказка у закрытой двери", "«Если мама зовёт из подвала, спроси, что она готовит на ужин». Так старшие пугают детей Древним, который знает тысячи голосов. Дозорные смеются над сказкой, а потом меняют пароль. Каждый вечер.", "#EB9C88");
                    break;
                case "campaign":
                    AddEncyclopediaCard("J","Велис и дороги", "Двигайся мышью, стрелками или WASD. F рядом с дверью или собеседником открывает действие. M открывает карту с путями к городам и Лиору. J показывает задания, L открывает найденные записи. У каждого героя свой файл кампании.", "#91DEC9");
                    AddEncyclopediaCard("Q","Первое испытание", "Эйра ждёт у колодца. Мечник учится встречать удар щитом. Друиду сперва нужно покормить Мороша дома. Крюкарь учится стягивать врага по прямой на свободную клетку.", "#F6C972");
                    AddEncyclopediaCard("!", "Пошаговая вылазка", "Щелчок по врагу атакует, по свободной клетке перемещает на расстояние до трёх шагов. Красная рамка показывает следующий удар. Встань в стороне или блокируй его. После победы подойди к вратам и нажми F.", "#F5917E");
                    AddEncyclopediaCard("K","Путь героя", "Вложи очко уровня сразу или повтори серию из 3–5 действий для небольшого восстановления энергии. Ночлег в Тарве стоит 12 медных. В своей постели можно спать бесплатно.", "#AAC9EB");
                    AddEncyclopediaCard("I","Книга мастеров", "В рюкзаке открой книгу и выбери наставника. Начни с кузнеца Торна. После клинка Леты и ранга D доступны алхимик Мира и механик Лиан в Тарве, а также рунница Сена в Ирдене. При смене ремесла сохраняется половина его очков.", "#FFD287");
                    break;
                case "items":
                    foreach(var plan in Outfitting.Plans)
                    {
                        var cost=plan.Materials.Select(m=>$"{m.Item} ×{m.Count}").Concat(plan.Parts.Select(id=>Outfitting.Find(id)!.Title));
                        var source=plan.Rune?"Руны":"Ковка";
                        if(plan.Price>0)source+=" или лавка Лиана за "+Chronicle.Money(plan.Price);
                        if(RoadDungeon.All.FirstOrDefault(d=>d.Relic==plan.Id) is {} site)source+="   ·   Награда за «"+site.Name+"»";
                        AddEncyclopediaCard("",plan.Title+$"   ·   {plan.Slot} {plan.Tier}",plan.Effects()+"\n"+source+"   ·   "+string.Join(", ",cost),
                            plan.Unique?"#D6A9FF":"#F9CA83",DesignArt(plan),true);
                    }
                    foreach(var recipe in Chronicle.BenchRecipes)
                    {
                        string unlock=recipe.Needed==0?"После урока":$"{recipe.Skill} {recipe.Needed}";
                        string ingredients=$"{recipe.Main} ×{recipe.Units}, {recipe.Extra} ×{recipe.Extras}";
                        AddEncyclopediaCard("",recipe.Product+"   ·   "+recipe.Trade,recipe.Effect+"\n"+unlock+
                            "   ·   Базовый рецепт   ·   "+ingredients,"#91DEC9",ProductBadge(recipe.Product),true);
                    }
                    break;
                case "heroes":
                    foreach(string name in careers)
                    {
                        var profile=new Chronicle{Name=name};
                        string cue=name switch{"Мечник"=>"bash","Друид"=>"rush",_=>"spring-bolt"};
                        AddEncyclopediaCard("",name+"   ·   "+profile.Technique,Specialty(name)+"\nE   ·   "+profile.Mastery+". "+profile.MasterRule,
                            "#82DABD",Art(name+"0/0",32,25,a=>a.CampaignActor(name,0,0)),true,cue);
                    }
                    break;
                case "dungeons":
                    AddEncyclopediaCard("M","Арки на дорогах", "Арки в стороне от дороги отмечаются на карте. Нажми F у порога. В переходе правая арка ведёт в бой, левая возвращает к дороге.", "#85D6CB");
                    foreach(var site in RoadDungeon.KnownRoutes)
                        AddEncyclopediaCard("",site.Name+"   ·   ур. "+site.Level,site.Road+". "+site.Warning+
                            "\n"+(site.Tower?"1–10   ·   Караул     11–20   ·   Прилив     21–30   ·   Горнило":
                            string.Join("   →   ",site.Rooms.Select(f=>f.Name))+"   ·   "+Outfitting.Find(site.Relic)!.Title),
                            "#FFCD82",Art($"stairs/{site.Id}/0/False",51,56,a=>a.DescentDoor(site.Stone,0,false)),true);
                    AddEncyclopediaCard("F","После боя","Щёлкни по сундуку или вратам, чтобы подойти. Нажми F рядом или щёлкни снова. Можно пропустить сундук. Между залами можно уйти на дорогу и вернуться позже.", "#8CD9BE");
                    break;
                case "enemies":
                    AddEnemiesToCodex();
                    break;
                case "world":
                    AddEncyclopediaCard("I", "Велис и Медный тракт", "У колодца ждёт Эйра. Дальше на восток стоят кузница Торна, доска гильдии и застава. За ней перед мостом ищи Пещеру звона.", "#ECC68A");
                    AddEncyclopediaCard("II", "Тарва и королевство Лиор", "От Дома весов иди на юг к шхуне Таль. Помоги зажечь два огня. Одна серебряная монета покрывает переправу туда и обратно. В Лиоре ищи Ильту под синей крышей.", "#7ADACC");
                    AddEncyclopediaCard("III","Дорога рун и Ирден","К северу от тракта перед рунным мостом стоит Кристальная штольня. Архив Леты хранит её историю. За мостом лежит город мастеров. Для входа нужен ранг D.", "#BEB4FB");
                    AddEncyclopediaCard("IV", "За чертой", "Рунники говорят, что по звуку восстановленного колокола можно взойти в Рай. Шахтёры шепчутся о подъёмнике, который спускается в Ад. Следи за записями в журнале.", "#FFA371");
                    break;
                case "controls":
                    AddEncyclopediaCard("ЛКМ","Путешествие","Нажми на землю для пути в точку или удерживай ЛКМ и веди курсор. Режим мыши меняется в настройках. WASD и стрелки работают по диагонали. Щелчок по объекту — подойти, F — действие рядом.", "#80CBC4");
                    AddEncyclopediaCard("M","Карта","Нажми метку, чтобы пойти пешком. Если на пути застава, подними засов и снова выбери цель. M или Esc закрывает карту.", "#F9CE82");
                    AddEncyclopediaCard("J / L","История","J показывает активные задания, цели и список мест. В летописи L остаются следы прежних событий.", "#90CAF9");
                    AddEncyclopediaCard("I / K","Герой","I открывает сумку, карточку героя и книгу мастеров. Вне боя K открывает развитие навыков с упражнениями. H показывает справку и настройки подсказок.", "#95C7DB");
                    AddEncyclopediaCard("Q / E","Бой","Щёлкни по противнику для атаки или по клетке для шага. Q применяет первый приём после урока Эйры. С уровня 6 можно изучить приём E. Красная рамка предупреждает о следующем ударе.", "#F39983");
                    AddEncyclopediaCard("Esc","Меню","Можно сохранить историю и выйти, в том числе в середине пошагового боя. Показ на защите не записывается.", "#C4B7F5");
                    break;
            }
        }

        private string inspectedSkill = "Q";

        private void OpenSkills_Click(object sender, RoutedEventArgs e) => OpenUpgradePanel("Q");

        private void OpenUpgradePanel(string key)
        {
            if (currentScreen != GameScreenState.Battle || isEnemyPhaseAnimating) return;
            SwitchScreen(GameScreenState.SkillPopup);
            InspectSkill(key);
            SkillPopupOverlay.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        }

        private void InspectSkill(string key)
        {
            inspectedSkill = key;
            var hero = runManager.Hero;
            var def = hero.Skills[key];
            var heroClass = GetHeroClass(hero);
            int rank = hero.GetSkillLevel(key);
            UpgradeChoices.Children.Clear();
            foreach (var (choice, ability) in hero.Skills)
            {
                int level = hero.GetSkillLevel(choice);
                string title = GetSkillDisplayName(heroClass, choice, ability.Name);
                var content = new StackPanel();
                content.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.SemiBold });
                content.Children.Add(new TextBlock { Text = $"{choice}   ·   {level} / 3", FontSize = 12, Foreground = Brushes.Wheat });
                var button = new Button { Content=content, Tag=SkillIcon(heroClass,choice), Style=(Style)FindResource("HudCommand"),
                    Padding = new Thickness(7,8,8,8), Margin = new Thickness(0,0,0,6) };
                if (choice == key) { button.Background=Ink("#274159");button.BorderBrush=Ink("#ECC67A"); }
                button.Click += (_, _) => InspectSkill(choice);
                UpgradeChoices.Children.Add(button);
            }

            UpgradeIcon.Source = SkillIcon(heroClass, key);
            UpgradeTitle.Text = GetSkillDisplayName(heroClass, key, def.Name);
            UpgradeKind.Text = def.IsPassive ? $"{key}   ·   Пассивный навык" : $"{key}   ·   Активный навык";
            UpgradeDescription.Text = GetSkillPreviewDescription(heroClass, key);
            UpgradePoints.Text = $"Очки навыков: {hero.SkillPoints}";
            CurrentRank.Text = rank == 0 ? "Ещё не изучен" : $"Текущий уровень  {rank} / 3";
            CurrentEffect.Visibility = rank == 0 ? Visibility.Collapsed : Visibility.Visible;
            string Effect(int level)
            {
                var seconds=SkillCatalog.RealtimeSeconds(heroClass,key,level);
                string wait=seconds==0 ? "" : $"   ·   Повтор через {seconds} с";
                return def.FormulaByLevel[level]+"\n"+def.RadiusByLevel[level]+wait;
            }
            CurrentEffect.Text = rank==0 ? "" : Effect(rank);
            NextRankCard.Visibility = rank < 3 ? Visibility.Visible : Visibility.Collapsed;
            if (rank < 3)
            {
                NextRank.Text = $"После улучшения  ·  Уровень {rank + 1}";
                NextEffect.Text = Effect(rank+1);
            }
            ConfirmUpgrade.IsEnabled = rank < 3 && hero.SkillPoints > 0;
            ConfirmUpgrade.Content = rank == 3 ? "Максимальный уровень" : hero.SkillPoints == 0 ? "Нужно 1 очко"
                : rank == 0 ? "Изучить  ·  1 очко" : "Улучшить  ·  1 очко";
        }

        private void ConfirmUpgrade_Click(object sender, RoutedEventArgs e)
        {
            if (currentScreen != GameScreenState.SkillPopup || runManager.Hero.UpgradeSkill(inspectedSkill) == null) return;
            gameAudio.PlayCue("ui");
            UpdateHud();
            InspectSkill(inspectedSkill);
        }

        private void PreviewUpgrade_Click(object sender, RoutedEventArgs e)
        {
            var heroClass = GetHeroClass(runManager.Hero);
            OpenSkillPreview(heroClass, inspectedSkill, UpgradeTitle.Text, UpgradeDescription.Text);
        }

        private void CloseSkillPopup_Click(object sender, RoutedEventArgs e)
        {
            SwitchScreen(GameScreenState.Battle);
        }

        private void SwitchUnitButton_Click(object sender, RoutedEventArgs e)
        {
            ToggleSelectedDruidUnit();
        }

        private void ToggleSelectedDruidUnit()
        {
            if (isEnemyPhaseAnimating || runManager.Hero is not DruidHero druid) return;
            pendingRoomObject = null;
            if (runManager.Combat.SelectedUnit == druid && druid.Bear.IsAlive)
                runManager.Combat.SelectUnit(druid.Bear);
            else
                runManager.Combat.SelectUnit(druid);

            RenderBattle();
        }

        private void SellSoulsButton_Click(object sender, RoutedEventArgs e)
        {
            int earned = runManager.Combat.SellAllSouls();
            if (earned > 0)
            {
                gameAudio.PlayCue("gold");
                runManager.Combat.CombatLog.Add($"Души проданы · +{earned} золота.");
                if (currentScreen == GameScreenState.Merchant)
                {
                    MerchantMessageText.Text = $"Души проданы за +{earned} золота.";
                    RefreshMerchantItems();
                }
                else
                {
                    UpdateHud();
                }
            }
        }

        private void OpenMerchantView()
        {
            MerchantScroll.ScrollToTop();
            Shopkeeper.Source ??= VelisArt.Descent("party-4");
            MerchantMessageText.Text = "Выберите снаряжение или восстановите здоровье.";
            RefreshMerchantItems();
            SwitchScreen(GameScreenState.Merchant);
            MerchantOverlay.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        }

        private void LeaveMerchantButton_Click(object sender, RoutedEventArgs e)
        {
            SwitchScreen(GameScreenState.Battle);
        }

        private void EnterEndlessMode_Click(object sender, RoutedEventArgs e)
        {
            currentRunRecorded = false;
            runManager.EnterEndlessMode();
            renderer.ResetPan();
            SwitchScreen(GameScreenState.Battle);
        }

        private void RecordRunResult(bool isVictory)
        {
            if (currentRunRecorded) return;
            currentRunRecorded = true;

            saveService.AddRecord(new RunRecord
            {
                DateText = DateTime.Now.ToString("dd.MM.yyyy HH:mm"),
                ModeName = GetModeName(runManager.Mode),
                HeroName = runManager.Hero.Name,
                IsVictory = isVictory,
                BossesDefeated = runManager.BossesDefeated,
                EnemiesKilled = runManager.TotalEnemiesKilled,
                GoldEarned = runManager.TotalGoldEarned
            });
        }

        private static string GetModeName(GameMode mode)
        {
            return mode switch
            {
                GameMode.Fast => "Быстрый",
                GameMode.Medium => "Средний",
                _ => "Длинный"
            };
        }

        private void OpenSettings_Click(object sender, RoutedEventArgs e)
        {
            MasterVolumeSlider.Value = settings.MasterVolume;
            MusicVolumeSlider.Value = settings.MusicVolume;
            EffectsVolumeSlider.Value = settings.EffectsVolume;
            AmbientVolumeSlider.Value = settings.AmbientVolume;
            SettingFullscreenCheck.IsChecked = settings.Fullscreen;
            ShowWalkingChoice(settings.Walking);
            SettingsSavedText.Foreground=Ink("#B4C7DC");
            SettingsSavedText.Text = "Нажми «Сохранить», чтобы запомнить управление и звук.";
            if(Journey.IsVisible || PauseOverlay.IsVisible) SettingsOverlay.Visibility=Visibility.Visible;
            else SwitchScreen(GameScreenState.Settings);
            RefreshMusicPreview();
            SettingFullscreenCheck.Focus();
        }

        private void SaveSettings_Click(object sender, RoutedEventArgs e)
        {
            if(settings.Walking!=pendingWalking && shownTip is "help.home" or "help.cub")shownTip=null;
            settings.Walking=pendingWalking;
            settings.Fullscreen = SettingFullscreenCheck.IsChecked == true;
            SetFullscreen(settings.Fullscreen);
            settings.MasterVolume = MasterVolumeSlider.Value;
            settings.MusicVolume = MusicVolumeSlider.Value;
            settings.EffectsVolume = EffectsVolumeSlider.Value;
            settings.AmbientVolume = AmbientVolumeSlider.Value;
            gameAudio.SetVolumes(settings);
            gameAudio.PlayCue("ui");
            bool saved=saveService.SaveSettings(settings);
            SettingsSavedText.Foreground=Ink(saved ? "#93E9C0" : "#FFD290");
            SettingsSavedText.Text = saved ? "Настройки сохранены" :
                "Изменения действуют до выхода. Проверь доступ к папке SaveData.";
        }

        private bool confirmAbandon;
        private void BackToMenuFromBattle_Click(object sender, RoutedEventArgs e)
        {
            if (!confirmAbandon)
            {
                confirmAbandon = true;
                AbandonRun.Content = "Точно выйти и потерять прогресс?";
                return;
            }
            isEnemyPhaseAnimating = false;
            SwitchScreen(GameScreenState.MainMenu);
        }

        private void BackToMainMenu_Click(object sender, RoutedEventArgs e)
        {
            isEnemyPhaseAnimating = false;
            SwitchScreen(GameScreenState.MainMenu);
        }

        private void ExitApp_Click(object sender, RoutedEventArgs e)
        {
            gameAudio.Dispose();
            Application.Current.Shutdown();
        }

        private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            if(!PersistJourney(true))
            {
                e.Cancel=true;
                SaveWarning();
                return;
            }
            CompositionTarget.Rendering-=PresentFrame;
            frameFallback.Stop();
            gameAudio.Dispose();
        }
    }
}
