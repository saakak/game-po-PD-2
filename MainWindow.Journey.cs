using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private Chronicle story = new();
    private readonly List<Landmark> places = new()
    {
        new("Дом",9,11,"street","Выйти на улицу","props-3"),
        new("Дом",4,5,"sleep","Постель"),
        new("Дом",4,10,"kilnHome","Домашняя кузница"),
        new("Дом",13,10,"garden","Грядка Друида"),
        new("Дом",13,5,"training","Угол героя"),
        new("Долина",VelisQuarter.Home,VelisQuarter.Door,"home","Личный дом","props-3"),
        new("Долина",14,25,"mentor","Наставница Эйра","person2"),
        new("Долина",VelisQuarter.WellX,VelisQuarter.WellY+1,"well","Старый колодец"),
        new("Долина",VelisQuarter.Forge,VelisQuarter.Door,"forge","Кузница Торна","person1"),
        new("Долина",36,22,"archive","Архив Леты","person2"),
        new("Долина",42,27,"guild","Гильдия","person0"),
        new("Долина",45,27,"nera","Дозорная Нэра"),
        new("Долина",41,28,"oren","Дозорный Орен"),
        new("Долина",46,22,"board","Доска заказов"),
        new("Долина",49,26,"rift","Трещина","props-4"),
        new("Долина",EastWatch.Column,EastWatch.Road,"door","Засов заставы","props-2"),
        new("Долина",64,21,"cave","Пещера звона","props-3"),
        new("Долина",64,14,"cache","Старый сундук","props-0"),
        NorthBank.Fishing,NorthBank.Bakery,
        Market.Mira,
        new("Долина",Market.Courier,23,"courier","Тарва · Почта Рен"),
        new("Долина",108,21,"inn","Тарва · Постоялый двор"),
        new("Долина",100,21,"exchange","Тарва · Дом весов"),
        Market.Lian,
        new("Долина",Chronicle.MineX,Chronicle.MineY,"mine","Кристальная штольня"),
        new("Долина",149,25,"eastgate","Врата Ирдена · ранг D"),
        Artisan.College,
        new("Долина",164,22,"tutor","Ирден · Рунница Сена")
    };
    private readonly string[] careers = { "Мечник", "Друид", "Крюкарь" };
    private bool showing, activeJourney;
    private string savePath = "";
    private string? lastSnapshot;
    private bool pendingSave,saveConflict;
    private string SaveNotice=>saveConflict
        ? "Слот изменился. Esc → Сохранить и выйти, чтобы сохранить обе версии."
        : "Файл сохранения занят. Повторяем запись…";
    private long previousTick, savedAt, noticeUntil;
    private string notice = "";
    private Point camera;
    private Queue<Point> route = new();
    private Landmark? destination;
    private double walkCycle;
    private const double TileSize = VelisQuarter.Tile * VelisQuarter.Scale;
    private string District => DistrictOf(story);
    private static string DistrictOf(Chronicle story) => story.Road is {} stretch?stretch.Location(story.X):story.Hall is {} hall?hall.Title+"   ·   "+hall.Label(story):story.Overseas ? IslandDistrict(story) :
        story.Region != "Долина" ? story.Region : story.X is >=5 and <55.5 && story.Y<15.5 ?
        "Велис · Яблоневая набережная" : story.Y>=37 && story.X<55 ?
        story.X<30.5?"Велис · Медовый луг":"Велис · Сад имён" :
        story.Y>=65 ? (story.X<100?"Залив барж":"Бухта смолокуров"):
        story.Y>=57 && story.X is >78 and <125 ? (story.X<100?"Медный маяк":"Рунный маяк"):
        story.Y>45.5 ? (story.X<100?"Медный тракт · Соляная коса":"Дорога рун · Смоляной мыс"):
        story.X is >=86 and <116 && story.Y<=14?"Тарва · Красильный двор":
        story.X>=151 && story.Y<=14?"Ирден · Северная терраса":
        story.X>=151 && story.Y>=37?"Ирден · Сад ветра":
        story.X is >=86 and <116 && story.Y>=37 ? "Тарва · Южный причал" : story.X switch
    {
        < 19 => "Велис · Жилой квартал", < 33 => "Велис · Ремесленные ряды",
        < 55 => "Велис · Старая площадь", < 86 => "Медный тракт", < 116 => "Тарва · Рынок",
        < 150 => "Дорога рун", _ => "Ирден · Город мастеров"
    };
    private int sheetRevision;
    private void Sheet(string title, string body = "")
    {
        sheetRevision++;
        EndPointer(false);
        HideConversation();
        helpOpen=false;
        atlasOpen=false;
        FirstSteps.Visibility=BellInvite.Visibility=Visibility.Collapsed;
        HideDirections();
        route.Clear();
        destination = null;
        if(activeJourney)
        {
            PlacePrompt.Visibility=Visibility.Collapsed;
            UpdateJourneyHud(fight);
        }
        Shade.Background=activeJourney ? Ink("#AE050714"):MainMenuOverlay.Background;
        TitleVeil.Visibility=activeJourney?Visibility.Collapsed:Visibility.Visible;
        Shade.Visibility = Visibility.Visible;
        EndBeat();
        EndDrill();
        lessonKey=null;
        choosePiece=null;
        miniFrame=null;
        fishing=null;
        noticeUntil=0;
        SheetTitle.Text = title;
        SheetFrame.MaxWidth=736;
        Options.Children.Clear();
        SheetScroll.ScrollToTop();
        if (body.Length > 0) Say(body);
    }

    private void Say(string text) => Options.Children.Add(new TextBlock
    {
        Text = text, Tag="spoken",TextWrapping = TextWrapping.Wrap, Foreground = Brushes.AntiqueWhite,
        FontSize = 16, LineHeight=23, Margin = new Thickness(2,4,8,10)
    });
    private Button Choice(string label, Action act, bool enabled = true)
    {
        var button = new Button { Content = new TextBlock { Text=label, TextWrapping=TextWrapping.Wrap },
            Style=(Style)FindResource("SheetChoice"), Margin=new Thickness(0,3,7,3), Padding=new Thickness(12,9,12,9), FontSize=15,
            HorizontalContentAlignment=HorizontalAlignment.Left, IsEnabled=enabled };
        // Ignore a second routed event from a sheet that was replaced by the
        // first press. In-place actions (rhythm, puzzles) remain repeatable.
        int revision=sheetRevision;
        button.Click += (_,_) =>
        {
            if(revision!=sheetRevision || !button.IsEnabled)return;
            act();
            SaveJourney();
        };
        Options.Children.Add(button);
        return button;
    }
    private void Back()
    {
        var link=Choice(activeJourney ? "Вернуться   Esc" : "Главное меню", CloseSheet);
        link.HorizontalContentAlignment=HorizontalAlignment.Center;
        link.Background=Ink("#3C2726");
        link.Foreground=Ink("#F1D2AB");
    }
    private void CloseSheet()
    {
        sheetRevision++;
        if (!activeJourney) { ExitJourney(); return; }
        if(coachTrip!=null)
        {
            coachTrip=null;
            gameAudio.PlayCue("threshold");
            Tell($"Прибытие   ·   {District}   ·   {story.Hour:00}:{story.Minutes%60:00}.");
        }
        HideConversation();
        EndBeat();
        EndDrill();
        lessonKey=null;
        choosePiece=null;
        miniFrame=null;
        fishing=null;
        Shade.Visibility = Visibility.Collapsed;
        atlasOpen=helpOpen=false;
        lastReadout=null;
        if(fight==null)WorldAmbience();
        previousTick = System.Diagnostics.Stopwatch.GetTimestamp();
        Field.Focus();
        SaveJourney();
    }
    private void Tell(string text)
    {
        notice = text;
        noticeUntil = Environment.TickCount64 + 3800;
    }
    private void FinishAction(string message)
    {
        Tell(message);
        CloseSheet();
    }
    private string Slot(string name) => System.IO.Path.Combine(AppContext.BaseDirectory, "SaveData", "world-v1-" + name + ".json");
    private void Campaign_Click(object sender,RoutedEventArgs e) => ChooseHero(false,false);
    private void ResumeCampaign_Click(object sender,RoutedEventArgs e) => ChooseHero(true,false);
    private void Showcase_Click(object sender,RoutedEventArgs e) => ChooseHero(false,true);
    private void ShowJourney()
    {
        // The story fills the viewport, including its own title artwork on the selection sheet.
        // Remove the full-screen menu and its effects from WPF composition until FinishExit.
        MainMenuOverlay.Visibility=Visibility.Collapsed;
        Journey.Visibility=Visibility.Visible;
    }
    private void ChooseHero(bool resume, bool demo)
    {
        if(!resume && !demo)PreparePaper(default);
        showing = demo;
        ShowJourney();
        if (demo) Sheet("Показ на защите    ·    5–10 минут",
            "Без сохранения. Нажми на золотую метку. Эпизоды в меню Esc.");
        else Sheet(resume ? "Продолжить путь" : "Выбери героя");
        int cap=40;
        JourneyDifficulty difficulty=JourneyDifficulty.Medium;
        if(!resume && !demo)
        {
            var modes=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Margin=new Thickness(0,0,5,9),Tag="difficulty"};
            void Choose(JourneyDifficulty value)
            {
                difficulty=value;
                foreach(Button choice in modes.Children)
                {
                    bool current=Equals(choice.Tag,value);
                    choice.Background=Ink(current?"#236448":"#653F34");
                    choice.BorderBrush=Ink(current?"#AEF1A2":"#C38B61");
                    choice.BorderThickness=new Thickness(current?2:1);
                    choice.Foreground=Ink(current?"#F2FFE3":"#FFE9BB");
                    var label=(TextBlock)choice.Content;
                    var title=(Run)label.Inlines.FirstInline!;
                    title.Text=(current?"✓   ":"")+(string)label.Tag;
                }
            }
            foreach(var (mode,name,tip) in new[]{
                (JourneyDifficulty.Easy,"Лёгкий","Для знакомства · до 2 врагов"),
                (JourneyDifficulty.Medium,"Средний","Обычные отряды и урон"),
                (JourneyDifficulty.Hard,"Сложный","Новые залы и подмога")})
            {
                var caption=new TextBlock{Tag=name,TextWrapping=TextWrapping.Wrap,TextAlignment=TextAlignment.Center,LineHeight=21};
                caption.Inlines.Add(new Run(name){FontWeight=FontWeights.Bold,FontSize=17});
                caption.Inlines.Add(new LineBreak());
                caption.Inlines.Add(new Run(tip){FontWeight=FontWeights.Normal});
                var b=new Button{Content=caption,Margin=new Thickness(3),Tag=mode,MinHeight=65,FontSize=15,
                    Padding=new Thickness(5,6,5,6)};
                b.Click+=(_,_)=>{Choose(mode);gameAudio.PlayCue("page",gain:.55f);};
                modes.Children.Add(b);
            }
            Choose(difficulty);
            Options.Children.Add(modes);
            var row=new DockPanel{Margin=new Thickness(2,0,9,9)};
            var expand=new Button{Content="Предел уровня   ·   40   ›",Style=(Style)FindResource("SheetChoice"),
                FontSize=14,Padding=new Thickness(9,4,9,5),Margin=new Thickness(0,0,12,0),MinWidth=173,
                HorizontalAlignment=HorizontalAlignment.Left,ToolTip="Изменить предел уровня для этой кампании"};
            var slider=new Slider{Minimum=30,Maximum=50,Value=40,TickFrequency=1,IsSnapToTickEnabled=true,Visibility=Visibility.Collapsed,
                SmallChange=1,LargeChange=5,VerticalAlignment=VerticalAlignment.Center,
                ToolTip="Только для новой кампании. Выбери предел от 30 до 50.",Focusable=true};
            System.Windows.Automation.AutomationProperties.SetName(slider,"Предел уровня новой кампании");
            void Caption()=>expand.Content=$"Предел уровня   ·   {cap}   "+(slider.Visibility==Visibility.Visible?"‹":"›");
            expand.Click+=(_,_)=>{
                slider.Visibility=slider.Visibility==Visibility.Visible?Visibility.Collapsed:Visibility.Visible;
                Caption();
                if(slider.IsVisible)slider.Focus();
            };
            slider.ValueChanged+=(_,_)=>{cap=(int)slider.Value;Caption();};
            row.Children.Add(expand);row.Children.Add(slider);
            Options.Children.Add(row);
        }
        foreach (var name in careers)
        {
            string path = Slot(name);
            bool exists = !demo && File.Exists(path);
            var preview=exists ? ReadStory(name) : null;
            string label=preview!=null ? resume
                ? $"{name}   ·   Ур. {preview.Level}   ·   {preview.Badge}   ·   {StoryPlace(preview)}"
                : $"{name}   ·   Есть сохранение, ур. {preview.Level}"
                : name+(exists ? "   ·   Не удалось прочитать файл" : resume ? "   ·   Пустой слот" : "");
            var choice=Choice(label, () =>
            {
                if (demo || !exists) { Begin(Chronicle.NewJourney(name,cap,difficulty,demo)); return; }
                try
                {
                    var existing = Chronicle.Load(path);
                    if (existing.Name != name) throw new InvalidDataException();
                    if (resume) Begin(existing);
                    else
                    {
                        Sheet("Начать заново?", $"{name}   ·   Ур. {existing.Level}   ·   {StoryPlace(existing)}\nПеред новой игрой создадим копию сохранения.");
                        Choice("Продолжить текущую историю",()=>Begin(existing));
                        Choice("Начать новую историю", () =>
                        {
                            try { File.Copy(path,path+"."+Guid.NewGuid()+".bak"); }
                            catch(Exception error) when (error is IOException or UnauthorizedAccessException)
                            {
                                Sheet("Не удалось сделать копию","Проверь доступ к папке SaveData. Предыдущая история сохранена.");
                                Back();
                                return;
                            }
                            Begin(Chronicle.NewJourney(name,cap,difficulty,demo));
                        });
                        Back();
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidDataException)
                {
                    Sheet("Не удалось прочитать историю", "Файл сохранён без изменений.");
                    Back();
                }
            },!resume || exists && preview!=null);
            int stage=resume && preview!=null ? preview.TrainingStage : 0;
            var copy=(TextBlock)choice.Content;
            string detail=resume && preview!=null?preview.DifficultyName+"   ·   "+StoryLead(preview):Specialty(name);
            copy.Inlines.Clear();
            copy.Inlines.Add(new Run(label){FontWeight=FontWeights.Bold,FontSize=resume?16:18});
            copy.Inlines.Add(new LineBreak());
            copy.Inlines.Add(new Run(detail){FontWeight=FontWeights.Normal});
            copy.LineHeight=23;
            choice.Foreground=Ink("#472632");
            choice.Background=Ink(name switch {"Мечник"=>"#F4A163","Друид"=>"#9BC97D",_=>"#80C9B6"});
            choice.Tag=HeroBadge(name,stage,resume && preview!=null ? preview.WeaponArt : "starter");
            choice.Template=(ControlTemplate)FindResource("TravellerChoice");
        }
        Back();
    }
    private void Begin(Chronicle state)
    {
        turnMotion=null;
        story=state;
        story.ShortTrip=showing;
        if(!showing)PreparePaper(ChartTerrain.Of(story));
        ResetPromotion();
        HideDirections();
        suggestedStop=null;
        chartOrigin=null;
        shownTip=null;
        latchRaisedAt=double.NegativeInfinity;
        FirstSteps.Visibility=Visibility.Collapsed;
        savePath=showing ? string.Empty : Slot(state.Name);
        walkCycle=0;
        savedAt=Environment.TickCount64;
        lastSnapshot=null;
        pendingSave=saveConflict=false;
        activeJourney=true;
        noticeUntil=0;
        // Prepare the street outside while the player is still at home.
        if(state.Region=="Дом")WarmArrival(VelisQuarter.Home,VelisQuarter.Door+2);
        PlaceTraveller(Traveller);
        fight=state.Battle==null ? null : new CaveEncounter(state);
        ApplyZoom();
        CloseSheet();
        if(fight==null) WorldAmbience();
        else
        {
            gameAudio.SetBiome(fight.Ambience,fight.IsKeeper);
            if(fight.Won)gameAudio.Calm();
        }
    }
    private bool SaveJourney()=>PersistJourney(false);

    // A cached snapshot only describes what this window last wrote. A second
    // copy of the game or a sync client can replace the slot between turns.
    private bool PersistJourney(bool exiting,bool keepBoth=false)
    {
        if(!activeJourney || showing) return true;
        savedAt=Environment.TickCount64;
        try
        {
            var snapshot=story.Snapshot();
            bool exists=File.Exists(savePath);
            if(exists && !exiting && !pendingSave && lastSnapshot==snapshot)return true;
            string? disk=exists && lastSnapshot!=null ? File.ReadAllText(savePath) : null;
            bool conflict=disk!=null && disk!=lastSnapshot && disk!=snapshot;
            if(conflict && !keepBoth)
            {
                pendingSave=saveConflict=true;
                return false;
            }
            if(disk!=snapshot)
                Chronicle.WriteSnapshot(savePath,snapshot,conflict ? savePath+"."+Guid.NewGuid()+".bak" : null);
            lastSnapshot=snapshot;
            if(exiting && disk!=snapshot && File.ReadAllText(savePath)!=snapshot)
            {
                pendingSave=saveConflict=true;
                return false;
            }
            pendingSave=saveConflict=false;
            return true;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException)
        {
            pendingSave=true;
            System.Diagnostics.Debug.WriteLine(ex);
            return false;
        }
    }

    private void SaveWarning(bool copyFailed=false)
    {
        if(saveConflict)
        {
            Sheet(copyFailed?"Не удалось сделать копию":"Сохранение изменилось",
                "В слоте другой прогресс. Сохраним его в папке SaveData как файл .bak. В игру ты вернёшься с текущего места.");
            Choice("Сохранить с копией и выйти",()=>
            {
                if(PersistJourney(true,true))FinishExit();
                else SaveWarning(true);
            });
        }
        else
        {
            Sheet("Не удалось сохранить","Проверь, что папка SaveData доступна для записи. Игра остаётся открытой, чтобы можно было повторить попытку.");
            Choice("Повторить сохранение и выйти в меню",ExitJourney);
        }
        Choice("Вернуться в игру",CloseSheet);
        Choice("Выйти без сохранения последних изменений",FinishExit);
    }

    private void ExitJourney()
    {
        if(!PersistJourney(true)) { SaveWarning();return; }
        FinishExit();
    }

    private void FinishExit()
    {
        fight=null;
        ResetFightHud();
        activeJourney=false;
        showing=false;
        Journey.Visibility=Visibility.Collapsed;
        SwitchScreen(GameScreenState.MainMenu);
    }
    private void JourneyMenu_Click(object sender,RoutedEventArgs e)
    {
        if(showing)
        {
            Sheet("Показ на защите", "Временная история. Сохранения кампании останутся без изменений.");
            if(fight==null && story.Has("watch.paid"))
            {
                Choice("Эпизод   ·   Склеп дозора   ·   бой с отрядом",PreviewWatch);
                Choice("Эпизод   ·   Три печати   ·   к святилищу Древнего",PreviewFinalChapter);
            }
            else if(!story.Has("watch.paid")) Say("Сдай жетон Вельту, чтобы открыть эпизоды склепа и финала.");
            Choice("Перезапустить показ",()=>{
                ResetFightHud();
                Begin(new Chronicle { Name=story.Name });
            });
            Choice("Завершить показ",FinishExit);
        }
        else
        {
            Sheet("Путешествие");
            Choice("Сохранить и выйти",ExitJourney);
        }
        Choice("Как играть   ·   H",()=>Guide());
        Choice("Звук и настройки",()=>OpenSettings_Click(this,new()));
        Back();
    }
    private void JourneyKey(Key key)
    {
        if(Shade.IsVisible)
        {
            if(fishing!=null && key is Key.Space or Key.F){PullLine();return;}
            if(lessonKey!=null){lessonKey(key);return;}
            if(AnswerKey(key) || DrillKey(key))return;
            if(choosePiece!=null && key is >=Key.D1 and <=Key.D9)
            { choosePiece(key-Key.D1);return; }
            if(choosePiece!=null && key is >=Key.NumPad1 and <=Key.NumPad9)
            { choosePiece(key-Key.NumPad1);return; }
            if(rhythm!=null && key==Key.Space) HammerDown();
            else if(activeJob is {} job && key==Key.Escape) job.Return();
            else if(key==Key.Escape || atlasOpen && key==Key.M || helpOpen && key==Key.H) CloseSheet();
            return;
        }
        if (key is Key.OemPlus or Key.Add or Key.OemMinus or Key.Subtract or Key.D0 or Key.NumPad0)
        {
            ChangeZoom(key is Key.D0 or Key.NumPad0?0:key is Key.OemPlus or Key.Add?1:-1);
            return;
        }
        if (fight!=null && (key==Key.R || key==Key.Escape && fight.ChimeAim)){Chime_Click(this,new());return;}
        if (fight?.ChimeAim==true && key==Key.Tab){ChimeSwitch_Click(this,new());return;}
        if (key==Key.Escape) JourneyMenu_Click(this,new());
        if (key==Key.T){Dressing_Click(this,new());return;}
        if (key==Key.H) Guide();
        if (key==Key.I) Pack_Click(this,new());
        if (key==Key.K && fight==null) TrainingPanel();
        if (fight==null && key==Key.R) BellInvite_Click(this,new());
        if (fight==null && key==Key.M) OpenAtlas();
        if (fight==null && key==Key.J) Journal_Click(this,new());
        if (fight==null && key==Key.L) ReadLeaves();
        if (fight!=null && key==Key.Q) BattleSkill_Click(this,new());
        if (fight!=null && key==Key.E) BattleMastery_Click(this,new());
        if (key==Key.F) Interact_Click(this,new());
    }
    private void Pack_Click(object sender,RoutedEventArgs e)
    {
        gameAudio.PlayCue("pouch");
        OpenPack();
    }

    private void Journal_Click(object sender,RoutedEventArgs e)
    {
        if (fight!=null) return;
        gameAudio.PlayCue("page");
        OpenJournal();
    }
    private bool roadTheme;
    private void WorldAmbience()
    {
        if(story.Hall is {} corridor)
        {
            gameAudio.SetBiome(corridor.Dungeon?.Climate(corridor.Next)??BiomeType.CrystalMine,safe:true);
            return;
        }
        if(story.Overseas || story.Region=="Долина" && story.X is >=86 and <116 && story.Y>=37)
        {
            gameAudio.SetShore(story.Overseas,story.Hour<7 || story.Hour>=18,(float)Math.Clamp((story.Y-37)/6,0,1));
            return;
        }
        if(story.InChambers)
        {
            gameAudio.SetBiome(story.Region switch {
                SealMap.Sky=>BiomeType.SunkenTemple,SealMap.Forge=>BiomeType.HallOfTartarus,_=>BiomeType.ForgottenCatacombs},safe:true);
            return;
        }

        bool indoors=story.Region=="Дом";
        if(indoors || story.X<54)roadTheme=false;
        else if(story.X>=56)roadTheme=true;
        bool night=story.Hour<7 || story.Hour>=18;
        if(indoors)
        {
            gameAudio.SetValley(true,night,false);
            return;
        }

        // Distance to the two bridge spans and the curved western bank, in world cells.
        double x=story.X, y=story.Y;
        double river=x<36 ? VelisQuarter.Bank(y) : x<100 ? 70 : 133.5;
        double bank=Math.Abs(river-x)-(x<36?0:x<100?2.5:3);
        if(x is >=5 and <68 && y<13)
        {
            double lake=Math.Max(0,y-NorthBank.FirstGrass((int)Math.Round(x)));
            if(lake<bank){bank=lake;river=x;}
        }
        double fireX=VelisQuarter.Forge-x,fireY=VelisQuarter.Door-y;
        double fire=Math.Sqrt(fireX*fireX+fireY*fireY);
        static float NearbyGain(double distance,double limit)
        {
            double w=Math.Clamp(1-distance/limit,0,1);
            return (float)(w*w*(3-2*w));
        }
        if(story.Road is {} road)
        {
            var stop=TrailStop.All[16*road.Index+road.Part(x)];
            double dist=Distance(stop.Place);
            if(stop.Kind==Wayside.Camp && !stop.Collected(story) && dist<6)
            {
                gameAudio.SetValley(false,night,true,"hearth",NearbyGain(dist,6),(float)((stop.Place.X-x)*.11));
                return;
            }
            (bank,double pan)=road.WaterAt(x,y);
            river=x+pan;
        }
        if(!night && fire<7)
            gameAudio.SetValley(false,false,roadTheme,"hearth",NearbyGain(fire-1.6,5.4),(float)(fireX*.11));
        else if(bank<6)
            gameAudio.SetValley(false,night,roadTheme,"river",NearbyGain(bank,6),(float)((river-x)*.095));
        else gameAudio.SetValley(false,night,roadTheme);
    }

    private void Travel(string area,int x,int y)
    {
        story.Region=area;
        PlaceTraveller(new Point(x,y));
        if (story.Flags.Add("visited"+area)) story.Gain(28);
        WorldAmbience();
        CloseSheet();
        gameAudio.PlayCue("threshold");
    }
    private IEnumerable<Landmark> LocalPlaces() => places.Where(IsLocal);
    private bool IsLocal(Landmark p) => p.Art=="road.fight"?RoadThreat.ById[p.Id].Visible(story) :
        p.Art is "road" or "river" ? story.Overland : p.Region==story.Region && Byways.Active(story,p.Id) && story.SiteVisible(p.Id) && story.ExcursionVisible(p.Id) && p.Id switch
    {
        "wanderer"=>story.RoadShop,
        "hall.shop"=>story.Hall?.Shop(story)==true,
        "garden"=>story.Name=="Друид",
        "rope.west" or "rope.east"=>story.Name=="Крюкарь" && story.Has("awake") && !story.Has("rope.bridge"),
        "kilnHome"=>story.Has("home.furnace") || story.Has("home.anvil"),
        "cache" or "copper.crate" or "rune.crate"=>!story.Has(p.Id),
        "float"=>story.Has("harbour.taken") && !story.Has("lens"),
        "westLight"=>story.Has("lens") && !story.Has("beacon"),
        "drift"=>!story.Has("drift.open"),
        "well"=>story.RescueActive && !story.WatchReturned || story.WellRoute,
        "nera"=>story.WatchReturned,
        "oren"=>story.Ended,
        "stair"=>story.Has("bell.restored"),
        "watchman"=>!story.Ended,
        _=>true
    };
    private double Distance(Landmark p) => story.Between(Traveller,PositionOf(p)).Length;
    private Landmark? Nearby()
    {
        // Check near objects first. Quest eligibility and line-of-sight checks
        // are unnecessary for distant stops; moving residents use their live feet.
        var from=Traveller;
        if(story.Road is {} leg && destination?.OnRoad!=true)
        {
            // A conversation in reach takes priority over an optional
            // encounter several tiles away.
            if(RiverHouse.At(leg,(int)story.X) is {} house &&
                navigation.CanInteract(story,from,PositionOf(house.Seat)))return house.Seat;
            foreach(var camp in RoadThreat.VisibleCamps(story,leg))
                if(!story.Closed(camp.Trip) && Distance(camp.Place)<=7)return camp.Place;
            var stop=TrailStop.All[leg.Index*16+leg.Part(story.X)];
            if(stop.InRange(story) && navigation.CanInteract(story,from,PositionOf(stop.Place)))return stop.Place;
            // A horse covers the normal interaction radius in a fraction of
            // a second. Offer to approach while the stop is in sight, but
            // never reveal a distant cache or grant anything from the road.
            if(!stop.Collected(story) && Distance(stop.Place)<=7 && stop.Kind!=Wayside.Cache)
                return stop.Place;
        }
        // A journal, map or object click names a particular destination.
        // F and its prompt must agree with that destination, even when the
        // path bisects another marker. Stopping restores free interaction.
        if(destination is {} target)
            return navigation.CanInteract(story,from,PositionOf(target)) &&
                LocalPlaces().Concat(Neighbours()).Contains(target) ? target : null;
        Landmark? closest=null;
        double best=WorldNavigation.Reach*WorldNavigation.Reach;
        void Consider(Landmark p,bool passer)
        {
            var spot=PositionOf(p);
            double d=story.Between(from,spot).LengthSquared;
            if(d>=best || !passer && !IsLocal(p) || !navigation.CanInteract(story,from,spot))return;
            closest=p;best=d;
        }
        foreach(var p in places)if(p.Region==story.Region)Consider(p,false);
        if(closest==null)foreach(var p in Neighbours())Consider(p,true);
        return closest;
    }
    private void ActionButton_Click(object sender,RoutedEventArgs e)
    {
        if(fight is {State.Hp:<=0})return;
        if(fight!=null && !fight.Won) LeaveFight();
        else Interact_Click(sender,e);
    }
    private void Interact_Click(object sender,RoutedEventArgs e)
    {
        if(fight!=null) { if(fight.CanLoot)TakeDungeonChest();else if(fight.CanExit) LeaveFight();return; }
        if (Nearby() is Landmark p)
        {
            if(p.OnRoad && !navigation.CanInteract(story,Traveller,PositionOf(p)))
                Approach(p.Id);
            else if(destination==p)ArriveAtStop(p);else Visit(p);
        }
    }
    private void Visit(Landmark p)
    {
        OpenPlace(p);
        SpeakAt(p);
    }

    private void OpenPlace(Landmark p)
    {
        route.Clear(); destination=null;
        if(story.InPassage){HallAction(p);return;}
        if(p==Byways.Trader){WaysideShop();return;}
        if(TrailStop.ById.TryGetValue(p.Id,out var sight)){VisitTrail(sight);return;}
        if(RiverHouse.ById.TryGetValue(p.Id,out var bank))
        {
            Sheet(p.Title,bank.Line);
            ResumeLink();
            Back();
            return;
        }
        if(Byways.Posts.Contains(p)){ReadFord(p);return;}
        foreach(var coast in Byways.Coasts)
        {
            if(p==coast.Beacon){ReadSignal(coast);return;}
            if(p==coast.Cargo){InspectCargo(coast);return;}
        }
        Sheet(p.Id=="door" && story.Has("door")?"Восточная застава":p.Title);
        if(p.Id!="masters" && story.DutyLine(p.Id) is {} line)Say(line);
        LetterAt(p.Id);
        if(RoadDungeon.Find(p.Id) is {} site){AtDungeon(site);return;}
        if(WatchLight.Find(p.Id) is {} light){AtLight(light);return;}
        if(Routine.Passers.Contains(p)){HearNeighbour(p.Id);return;}
        if(p.Art=="road.fight" || Excursion.Places.Contains(p)){ExcursionCard(p);return;}
        if(Notice.Places.Contains(p)){NoticePlace(p.Id);return;}
        if(Trail.Shrubs.Contains(p) || Trail.Anchors.Contains(p)) { AtWayside(p);return; }
        if(Tideway.Sights.Contains(p)) { Seaside(p.Id);return; }
        switch (p.Id)
        {
            case "street": Travel("Долина",8,24); return;
            case "home": Travel("Дом",9,9); return;
            case "mentor": Mentor();break;
            case "well": AtWell();break;
            case "nera": TalkToNera();break;
            case "oren":
                Choice("Перечитать   ·   "+story.EndingName,()=>ReadLeaves("after"));
                break;
            case "training": HomeCorner();break;
            case "garden": GardenBed();return;
            case "kilnHome":
                if(story.HomeForge && story.Smith) {Workshop();return;}
                Say(!story.Smith?"Вещи на месте. Чтобы снова ковать, вернись к профессии кузнеца у Торна.":
                    story.Has("home.furnace")?"Печь готова. У Торна ещё нужно купить наковальню.":
                    "Наковальня готова. У Торна ещё нужно купить печь.");
                break;
            case "board":
                WatchCard();
                if(story.Has("watch.paid")) BladeCard();
                if(story.Has("watch.badge") && !story.Has("watch.paid"))Choice("Отнести жетон Вельту",()=>Approach("guild"));
                else if(story.Has("watch.taken") && !story.Has("watch.paid"))Choice("Продолжить поиски",()=>Approach(NextOnFoot("cave")));
                TownBoard("board");
                break;
            case "lake": LakeJetty();return;
            case "mill": MillOven();return;
            case "archive": Archive();break;
            case "guild": Guild();break;
            case "door":
                if(story.Has("door"))
                {
                    bool east=story.X<EastWatch.Column || story.X==EastWatch.Column && !lookLeft;
                    Say("Обе створки раздвинуты. Можно идти по дороге в любую сторону.");
                    Choice("Пройти через заставу   ·   "+(east?"На Медный тракт":"В Велис"),()=>{
                        CloseSheet();
                        Walk(EastWatch.Column+(east?3:-3),EastWatch.Road,null);
                    });
                }
                else Choice("Поднять засов",()=>{
                    if(!story.Flags.Add("door"))return;
                    latchRaisedAt=Seconds;
                    gameAudio.PlayCue("gate");
                    FinishAction("Застава открыта. Проходи между фонарями.");
                });
                break;
            case "cache":
                if(!story.Flags.Add("cache")) { FinishAction("Сундук пуст.");return; }
                story.Coins+=45;
                gameAudio.PlayCue("chest");
                FinishAction("В старом сундуке 45 медных.");
                return;
            case "cave": Dungeon();return;
            case "mine": Shaft();return;
            case "rift": HearSignal();break;
            case "sleep":
                DeadlineWarning(story.Day*1440+480-story.Minutes);
                Choice("Спать до 08:00",()=>{story.Rest();FinishAction("Ты отдохнул.");});break;
            case "masters": College();return;
            case "tutor": Inlay();break;
            case "eastgate":
                if(story.Rank>=2) Say("Знак D зажёгся на камне. Путь по дороге на восток открыт.");
                else
                {
                    Say("Нужен ранг D. Сдай «Пропавший дозор» и «Клинок Леты». Затем подтверди заслуги у Вельта в гильдии Велиса.");
                    Choice("К гильдии Велиса",()=>Approach("guild"));
                }
                break;
            case "grocer": MarketStall(false);break;
            case "courier": MarketStall(true);break;
            case "inn": Inn();break;
            case "exchange": Exchange();break;
            case "atelier": Atelier();break;
            case "forge": Smith();break;
            case "post.velis":case "post.tarva":case "post.irden":
                AtStation(PostHouse.Stops.Single(s=>s.Id==p.Id));break;
            default: ChamberVisit(p.Id);break;
        }
        Back();
    }

    private void Walk(int x,int y,Landmark? target) =>
        WalkTo(target==null ? new Point(x,y) : PositionOf(target),target);

    // Free ground clicks keep guiding the quest. A trip explicitly selected
    // on the map or at a sign owns the compass only while its queue runs.
    private (Queue<Point> Route,Landmark Pin)? markedWalk;
    private Landmark? ActivePin=>route.Count>0 && markedWalk is {} trip && trip.Route==route ? trip.Pin : null;
    private void WalkToPin(int x,int y,string caption)
    {
        CloseSheet();
        Walk(x,y,null);
        if(route.Count!=0)markedWalk=(route,new(story.Region,x,y,"map.walk",caption));
    }

    private void WalkTo(Point goal,Landmark? target)
    {
        route.Clear();destination=null;
        int x=WorldNavigation.Cell(goal.X), y=WorldNavigation.Cell(goal.Y);
        if(story.Region=="Долина" && Highway.IsIrden(goal.X) && story.Rank<2)
        {
            Tell("До Ирдена нужен ранг D. Сдай два заказа Велиса и подтверди заслуги у Вельта.");
            return;
        }
        var path=navigation.TravelPath(story,Traveller,goal,target!=null);
        if(path!=null)
        {
            route=path;
            destination=target;
            if(target!=null && !target.OnRoad && story.Overland &&
                (story.Road!=null || Highway.Side(story.X)!=Highway.Side(target.X)))story.RoadDestination=target.Id;
            return;
        }
        Tell(story.Overseas ? land.Tile(story.Region,x,y)=='+' && !story.Has("causeway")
            ? "Отмель под водой. Помоги Ильте восстановить карту приливов." : "Здесь нет прохода. Ищи мост."
            : story.InChambers ? (SealMap.Locked(story,x,y) ? SealMap.Obstacle(story) : "Здесь нет прохода.") :
            Byways.Channel(x) is >0 and var c ? (Byways.Footpaths(story,c) ?
                "Перейди реку по мосткам севернее или южнее." : "Иди на юг вдоль реки до маяка. Там есть мост.") :
            !story.Has("door") && x>56 ? "Подними засов у заставы (56, 25)." :
            Highway.IsIrden(x) && story.Rank<2 ? "Ирден • нужен ранг D за два заказа. Обратись к Вельту в гильдии Велиса." : "Проход закрыт.");
    }
    private static double QuarterViewY(double x,double y,double height)
    {
        double inland=Math.Clamp((32-x)/5,0,1);
        double market=Math.Clamp((15-Math.Abs(x-100))/6,0,1);
        double masters=Math.Clamp((17-Math.Abs(x-168))/7,0,1);
        double rise=Math.Min(108,height*.22)*inland+Math.Min(178,height*.24)*Math.Max(market,masters);
        var tower=RoadDungeon.HighTower.Door;
        double approach=Math.Clamp((8-Math.Abs(x-tower.X))/5,0,1)*Math.Clamp((8-Math.Abs(y-tower.Y-2))/5,0,1);
        return height/2+Math.Max(rise*Math.Clamp((13-Math.Abs(y-25))/5,0,1),Math.Min(117,height*.18)*approach);
    }
    private double ViewCentreY => story.Region=="Долина" ? QuarterViewY(camera.X,camera.Y,Viewport.ActualHeight) : Viewport.ActualHeight/2;
    private Point Screen(double x,double y) => new(Viewport.ActualWidth/2+(story.GroundX(x)-story.GroundX(camera.X))*TileSize,ViewCentreY+(y-camera.Y)*TileSize);
    private void FieldClick(object sender,MouseButtonEventArgs e)
    {
        if(Shade.IsVisible || !activeJourney)return;
        Field.Focus();
        e.Handled=true;
        cursor=e.GetPosition(Field);
        if(fight!=null){SelectCell(cursor);return;}
        if(StartPointer(cursor,Seconds) && !Field.CaptureMouse())EndPointer(true);
    }

    private Landmark? PickPlace(Point pos) =>
        LocalPlaces().Concat(Neighbours()).FirstOrDefault(p=>{
            var at=PlaceAnchor(p);
            if(WatchLight.Find(p.Id) is {} light)
            {
                double half=light.Width==1?43:78;
                return new Rect(at.X-half,at.Y-177,half*2,167).Contains(pos);
            }
            if(p.Art=="road.fight")return new Rect(at.X-77,at.Y-166,154,166).Contains(pos);
            if(p.Art=="road")
            {
                double tall=TrailStop.ById[p.Id].Kind==Wayside.Mill?287:166;
                return new Rect(at.X-55,at.Y-tall,110,tall+20).Contains(pos);
            }
            if(p.Id is "copper.fire" or "rune.fire")return new Rect(at.X-43,at.Y-177,86,180).Contains(pos);
            if(p.Id is "copper.crate" or "rune.crate")return new Rect(at.X-43,at.Y-100,86,110).Contains(pos);
            if(p.Id==RoadDungeon.Spire)return new Rect(at.X-76,at.Y-201,152,225).Contains(pos);
            if(RoadDungeon.Find(p.Id)!=null)return new Rect(at.X-76,at.Y-112,152,138).Contains(pos);
            if(p.Id is "hall.in" or "hall.out")return PassageOpening(at).Contains(pos);
            if(p.Id=="hall.shop")return new Rect(at.X-75,at.Y-126,150,144).Contains(pos);
            if(p.Id is "garden" or "kilnHome")return new Rect(at.X-76,at.Y-132,152,146).Contains(pos);
            if(p.Id=="mailSouth" && TessaAtPost && new Rect(at.X+TileSize-25,at.Y-58,50,78).Contains(pos))return true;
            if(Excursion.ForSite(p.Id)!=EncounterId.None)return new Rect(at.X-53,at.Y-78,106,108).Contains(pos);
            if(p.Id=="seaway")return new Rect(at.X-53,at.Y-40,106,82).Contains(pos);
            if(p.Id=="float")return new Rect(at.X-76,at.Y-140,152,154).Contains(pos);
            if(p.Id is "fireglass" or "tideMark" or "westLight" or "bunk" or "shells") return new Rect(at.X-42,at.Y-132,84,150).Contains(pos);
            if(p.Id is "harp" or "winch")return new Rect(at.X-58,at.Y-106,116,124).Contains(pos);
            if(story.InChambers || p.Id=="stair") return new Rect(at.X-42,at.Y-93,84,119).Contains(pos);
            if(p.Id=="street") return new Rect(at.X-72,at.Y-8,144,92).Contains(pos);
            if(p.Id is "courier" or "grocer") return new Rect(at.X-70,at.Y-140,140,159).Contains(pos);
            if(p.Id=="tutor" && PositionOf(p)==new Point(p.X,p.Y)) return new Rect(at.X-42,at.Y-162,84,178).Contains(pos);
            if(p.Id=="atelier" && story.Service!=null && new Rect(at.X+17,at.Y-85,69,60).Contains(pos))return true;
            if(p.Id is "inn" or "exchange" or "atelier") return new Rect(at.X-38,at.Y-110,76,122).Contains(pos);
            if(p.Id=="mill")return new Rect(at.X-53,at.Y-138,106,147).Contains(pos);
            if(p.Id=="lake")return new Rect(at.X-67,at.Y-48,134,96).Contains(pos);
            if(p.Id=="mine") return new Rect(at.X-57,at.Y-125,114,144).Contains(pos);
            if(p.Id=="well") return new Rect(at.X-55,at.Y-138,110,132).Contains(pos);
            if(p.Id=="door")
            {
                double halfHeight=(EastWatch.SouthPier-EastWatch.NorthPier)*TileSize*.5;
                var extent=new Rect(at.X-TileSize*.52,at.Y-halfHeight-TileSize,TileSize*1.04,halfHeight*2+1.5*TileSize);
                // Open ground between the piers remains a movement target.
                return extent.Contains(pos) && (!story.Has("door") || Math.Abs(pos.Y-at.Y)>=halfHeight-.5*TileSize);
            }
            if(p.Id=="home") return new Rect(at.X-42,at.Y-113,84,124).Contains(pos);
            return new Rect(at.X-27,at.Y-70,54,94).Contains(pos);
        });
    private void FieldMove(object sender,MouseEventArgs e) { cursor=e.GetPosition(Field); }
    private Point cursor;
    private bool advancingJourney;
    private void JourneyTick()
    {
        if(advancingJourney || composingScene)return;
        advancingJourney=true;
        try { AdvanceJourney(); }
        finally { advancingJourney=false; }
    }

    private void AdvanceJourney()
    {
        if(activeJourney)UpdatePromotion();
        long stamp=System.Diagnostics.Stopwatch.GetTimestamp();
        double dt=Math.Clamp(System.Diagnostics.Stopwatch.GetElapsedTime(previousTick,stamp).TotalSeconds,0,.06);
        previousTick=stamp;
        if(Shade.IsVisible) { UpdateBeat();drillFrame?.Invoke(dt);miniFrame?.Invoke(dt);RefreshFishing();UpdateCoach();return; }
        if(!activeJourney || Viewport.ActualWidth<=0) return;
        long now=Environment.TickCount64;
        if(!showing && now-savedAt>(pendingSave?1200:12000)) SaveJourney();
        if (fight!=null)
        {
            FollowAction(fight,dt);
            if(fight.State.Hp<=0 && (turnMotion==null || turnMotion.Age>=turnMotion.Duration))
            {
                LeaveFight(true);
                DrawProvince(false);
                return;
            }
            if(fight!=previewBattle || saveNoticeShown!=pendingSave)DrawFight();
            else PaintFightFrame(fight);
            return;
        }
        int Held(Key a,Key b) => IsActive && IsHitTestVisible && IsKeyboardFocusWithin &&
            (Keyboard.IsKeyDown(a) || Keyboard.IsKeyDown(b)) ? 1:0;
        Vector v=new(Held(Key.D,Key.Right)-Held(Key.A,Key.Left),Held(Key.S,Key.Down)-Held(Key.W,Key.Up));
        double x=story.X,y=story.Y;
        int previousHour=story.Hour;
        if(pointerDown && (v.LengthSquared!=0 || !IsActive || !Field.IsMouseCaptured || Mouse.LeftButton!=MouseButtonState.Pressed))
            EndPointer(false);
        MoveWorld(v,dt);
        if(Shade.IsVisible || fight!=null) return;
        if(story.X!=x || story.Y!=y || previousHour!=story.Hour)WorldAmbience();
        if(story.Region=="Долина" && story.HoursOpen==1 && Math.Abs(story.X-VelisQuarter.Forge)<7)
            gameAudio.SmithAtWork();
        if(story.TimeNotice is string expired)
        {
            story.TimeNotice=null;
            Tell(expired);
            gameAudio.PlayCue("page");
            SaveJourney();
        }
        SurveyRoad();
        RefreshTip();
        var near=Nearby();
        RefreshWorldReadout();
        QuarterHud(true,near);
        RefreshDirections(near);
        UseButton.IsEnabled=near!=null;
        // A receipt or a discovery should never replace the next action.
        StatusLine.Text=currentGoal;
        if(pendingSave || now<noticeUntil)
        {
            TrailMessage.Text=pendingSave ? SaveNotice : notice;
            TrailNotice.VerticalAlignment=Waymark.IsVisible && Canvas.GetTop(Waymark)<112
                ? VerticalAlignment.Bottom : VerticalAlignment.Top;
            TrailNotice.Visibility=Visibility.Visible;
        }
        else TrailNotice.Visibility=Visibility.Collapsed;
    }
}
