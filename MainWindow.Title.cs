using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private string? latestStory;
    private readonly List<System.Windows.Shapes.Rectangle> titleLights=new();
    private long nextLightFrame;

    private void PrepareTitle()
    {
        TitleBell.Source=Icon=Art("velis-bell",32,32,a=>a.BellBadge());
        var art=new ImageBrush(new BitmapImage(new Uri("pack://application:,,,/Assets/Visuals/Interface/velis-belfry.png")))
        {
            Stretch=Stretch.UniformToFill,AlignmentY=AlignmentY.Center,AlignmentX=AlignmentX.Center
        };
        art.Freeze();
        MainMenuOverlay.Background=RecordsOverlay.Background=SettingsOverlay.Background=art;
        var arch=new ImageBrush(Art("title-valley",448,256,a=>a.TitleValley())){Stretch=Stretch.UniformToFill};
        arch.Freeze();
        SetupRunOverlay.Background=arch;
        for(int i=0;i<34;i++)
        {
            var dot=new System.Windows.Shapes.Rectangle{
                Fill=Ink(i%3==0?"#95FFF3":"#FFE39D"),Width=2+i%3,Height=2+i%3,Opacity=0
            };
            TitleSparks.Children.Add(dot);
            titleLights.Add(dot);
        }
        // Keep the 1120×720 logical layout on smaller laptops or high-DPI
        // displays. Scaling the root also preserves all local hit coordinates.
        Rect area=SystemParameters.WorkArea;
        MinWidth=Math.Min(MinWidth,area.Width);
        MinHeight=Math.Min(MinHeight,area.Height);
        Width=Math.Min(Width,area.Width);
        Height=Math.Min(Height,area.Height);
        SizeChanged+=(_,_)=>{
            double scale=Math.Min(1,Math.Min(ActualWidth/1120d,ActualHeight/720d));
            if(scale>0) GameRoot.LayoutTransform=scale>=1 ? Transform.Identity : new ScaleTransform(scale,scale);
        };
    }

    private void UpdateTitleLights()
    {
        long now=Environment.TickCount64;
        if(now<nextLightFrame || !IsActive || TitleSparks.ActualHeight<=0) return;
        nextLightFrame=now+67;
        for(int i=0;i<titleLights.Count;i++)
        {
            var dot=titleLights[i];
            double t=(now/(8100d+i%7*940)+i*.618034)%1;
            double x=.405+i*43%57*.01+Math.Sin(t*5+i)*.019;
            double y=1.05-.57*t-(i*7%25)*.008;
            Canvas.SetLeft(dot,Math.Round(x*TitleSparks.ActualWidth));
            Canvas.SetTop(dot,Math.Round(y*TitleSparks.ActualHeight));
            dot.Opacity=Math.Sin(t*Math.PI)*(.6+.25*Math.Sin(t*14+i));
        }
    }

    private Chronicle? ReadStory(string name)
    {
        try
        {
            var h=Chronicle.Load(Slot(name));
            return h.Name==name ? h : null;
        }
        catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    private static string StoryPlace(Chronicle state) => state.Battle is { Site:not null } room &&
        RoadDungeon.Find(room.Site) is {} site ? $"{site.Name} · {room.Floor}/{state.RoomCount(site)}" :
        state.Battle is { Trip:not EncounterId.None } road ? Excursion.ById(road.Trip).Name :
        state.Battle is { Seal:not SealRoom.None } trial ?
        SealArena.For(trial.Seal).Title : state.Battle?.MineDepth switch
    {
        0=>"Пещера звона",1=>"Свод эха",2=>"Старая клеть",3=>"Подземная звонница",
        _=>state.Region=="Дом"?"Дом в Велисе":DistrictOf(state)
    };

    private static string StoryLead(Chronicle state) => state.Battle switch
    {
        {AllDefeated:true}=>"Врата открыты. Подойди к ним и нажми F, чтобы выйти.",
        {Guards:not null} battle=>$"Ход {battle.Turn+1}   ·   Врагов {battle.EnemiesLeft}   ·   Замахов {battle.Windups}. Врата ещё закрыты.",
        {Strike:not null}=>"Враг замахнулся. На следующем ходу удар придётся по отмеченным клеткам.",
        { } fight=>$"Ход {fight.Turn+1}   ·   Здоровье {fight.Hp}. Бой продолжится с сохранённой позиции.",
        _=>JourneyObjective(state)
    };

    private void RefreshStoryCards()
    {
        var slots=careers.Where(n=>File.Exists(Slot(n))).OrderByDescending(n=>File.GetLastWriteTimeUtc(Slot(n))).ToArray();
        var last=slots.Select(ReadStory).FirstOrDefault(h=>h!=null);
        latestStory=last?.Name;
        QuickContinueButton.Visibility=last!=null?Visibility.Visible:Visibility.Collapsed;
        ResumeJourneyButton.Visibility=slots.Length>0?Visibility.Visible:Visibility.Collapsed;
        ResumeJourneyButton.IsEnabled=slots.Length>0;
        NewCampaignTitle.Text=slots.Length>0 ? "Новая кампания":"Начать кампанию";
        if(last!=null)
        {
            if(last.Region=="Долина" && last.Battle==null)WarmArrival(last.X,last.Y);
            QuickContinueButton.Tag=Art($"{last.Name}0/{last.TrainingStage}",32,25,a=>a.CampaignActor(last.Name,0,last.TrainingStage));
            QuickTitle.Text=$"Продолжить   ·   {last.Name}";
            QuickDetail.Text=$"Ур. {last.Level}   ·   {StoryPlace(last)}   ·   День {last.Day}";
            MenuChapter.Text=last.Battle==null?"КАМПАНИЯ    /    ТЕКУЩАЯ ЦЕЛЬ":"КАМПАНИЯ    /    "+StoryPlace(last).ToUpperInvariant();
            MenuQuote.Text=StoryLead(last);
        }
        else
        {
            MenuChapter.Text="ВЕЛИС    /    ПЕРВЫЙ ЗВОН";
            MenuQuote.Text=slots.Length==0
                ? "Башня молчит уже семь лет. Сегодня на рассвете её колокол снова зазвонил под площадью."
                : "Сохранённые истории недоступны. Файлы оставлены на месте. Проверь версию игры и доступ к папке SaveData.";
        }
    }

    private void QuickContinue_Click(object sender,RoutedEventArgs e)
    {
        if(latestStory==null || ReadStory(latestStory) is not { } last)
        {
            RefreshStoryCards();
            DescentLoadNote.Text="Не удалось открыть выбранную историю. Выбери другой файл.";
            DescentLoadNote.Visibility=Visibility.Visible;
            return;
        }
        showing=false;
        ShowJourney();
        gameAudio.PlayCue("page");
        Begin(last);
    }

    private bool TitleKey(Key key)
    {
        if(EncyclopediaOverlay.IsVisible || SkillPreviewOverlay.IsVisible || HeroGuideOverlay.IsVisible) return false;
        if(key==Key.Escape && currentScreen == GameScreenState.Records)
        {
            RecordsBack_Click(this,new RoutedEventArgs());
            return true;
        }
        if(key==Key.Escape && currentScreen is GameScreenState.Settings or GameScreenState.SetupRun)
        {
            BackToMainMenu_Click(this,new RoutedEventArgs());
            return true;
        }
        if(currentScreen!=GameScreenState.MainMenu || key is not (Key.Down or Key.Up or Key.Enter)) return false;
        if(Keyboard.FocusedElement is Button b && b.IsVisible && b.IsEnabled)
        {
            if(key==Key.Enter) return false;
            return b.MoveFocus(new TraversalRequest(key==Key.Down?FocusNavigationDirection.Next:FocusNavigationDirection.Previous));
        }
        var primary=latestStory!=null?QuickContinueButton:StartCampaignButton;
        if(key==Key.Enter) primary.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        else primary.Focus();
        return true;
    }
}
