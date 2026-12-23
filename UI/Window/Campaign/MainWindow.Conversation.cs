using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private readonly List<string> speechPages=new();
    private readonly List<Button> replies=new();
    private int currentPage;
    private static readonly Dictionary<string,string> Voices=new()
    {
        ["hall.shop"]="Сайра",["wanderer"]="Сайра",["mentor"]="Эйра",["forge"]="Торн",["archive"]="Лета",["guild"]="Вельт",
        ["grocer"]="Мира",["courier"]="Рен",["atelier"]="Лиан",["tutor"]="Сена",
        ["masters"]="Рута",["nera"]="Нэра",["oren"]="Орен",["tessa"]="Тесса",
        ["harbour"]="Таль",["pier"]="Таль",["chart"]="Ильта",["salter"]="Нис",["shells"]="Кел"
    };
    private void HideConversation()
    {
        if(Speech.Visibility!=Visibility.Visible)return;
        speechPages.Clear();
        replies.Clear();
        Speech.Visibility=Respondent.Visibility=Visibility.Collapsed;
        SheetRibbon.Visibility=Visibility.Visible;
        SpeechWidth.Width=new GridLength(0);
        AnswerColumn.VerticalAlignment=VerticalAlignment.Stretch;
        SheetFrame.Padding=new Thickness(20,14,20,14);
        SheetFrame.Margin=new Thickness(30,20,30,20);
        SheetFrame.MaxHeight=740;
        SheetFrame.MinHeight=0;
        SheetFrame.VerticalAlignment=VerticalAlignment.Center;
        SheetFrame.RenderTransform=Transform.Identity;
    }
    private void SpeakAt(Landmark p)
    {
        if(!activeJourney || Shade.Visibility!=Visibility.Visible || fight!=null ||
           drill!=null || choosePiece!=null || rhythm!=null || fishing!=null || coachTrip!=null)return;
        var id=p.Id switch {"mailSouth" or "mailNorth" when TessaAtPost=>"tessa",_=>p.Id};
        bool offDuty=Routine.ById.TryGetValue(id,out var npc) && npc.Merchant && story.HoursOpen==0;
        if(!offDuty && (Voices.ContainsKey(id) || npc?.Passer==true))
            Conversation(id,p.Title,opening:true);
        else if(id is not ("street" or "home" or "kilnHome") && SheetTitle.Text==p.Title ||
            id=="door" && SheetTitle.Text=="Восточная застава")
            Conversation(id,p.Title,true);
    }
    private void Conversation(string who,string title,bool thing=false,bool opening=false)
    {
        if(Speech.Visibility==Visibility.Visible)return;
        string name=thing?title:Voices.GetValueOrDefault(who,title.Split('·')[0].Trim());
        ImageSource face;
        if(thing)face=who switch
        {
            "training"=>story.Name switch {"Мечник"=>HudArt.Shield,"Друид"=>HudArt.Paw,_=>HudArt.Hook},
            "board" or "tarvaBoard" or "irdenBoard"=>HudArt.Order,
            "sleep" or "inn" or "bunk"=>HudArt.House, "garden"=>HudArt.Potion,
            "cave" or "mine"=>HudArt.Skull, "door" or "eastgate"=>HudArt.Steps,
            "well" or "rift"=>HudArt.Bell, "exchange" or "atelier" or "grocer" or "shells"=>HudArt.Coins,
            _ when RoadThreat.ById.TryGetValue(who,out var danger)=>story.Closed(danger.Trip)?HudArt.Shield:
                Art($"trail-guard/{danger.Event}/0",32,30,a=>a.RoadOpponent(danger.Trip,false,false)),
            _ when RiverHouse.ById.TryGetValue(who,out var hut)=>SeatedSprite(hut.Style,0),
            _ when TrailStop.ById.TryGetValue(who,out var stop)=>StopIcon(stop),
            _=>RoadDungeon.Find(who)!=null?HudArt.Skull:HudArt.Map
        };
        else face=Routine.ById.GetValueOrDefault(who) is {Passer:true} person?PasserFrame(person.Sprite,0):
            Art(who+"0/0",32,25,a=>a.CampaignActor(who,0,0));

        speechPages.Clear();replies.Clear();
        foreach(var line in Options.Children.OfType<TextBlock>().Where(t=>Equals(t.Tag,"spoken")).ToArray())
        {
            WriteLine(line.Text,name);
            Options.Children.Remove(line);
        }
        // Keep the action and all answers available before the optional pages.
        // Leave lore, warnings, prices and results of later choices untouched.
        if(opening)
        {
            string? lead=who switch
            {
                "guild" when story.Has("watch.badge") && !story.Has("watch.paid")=>"Жетон у тебя? Покажи. Награду выдам сразу.",
                "guild" when story.MayCertify=>"Два заказа выполнены. Подтверди ранг D, чтобы войти в Ирден.",
                "archive" when story.OrderBlade!=null=>"Это мой клинок? Передай его мне.",
                "forge" when story.Has("parcel.taken") && !story.Has("parcel.signed")=>"Клейма от Рен? Давай посылку, я подпишу расписку.",
                "forge" when story.OrderBlade!=null=>"Клинок готов. Отнеси Лете в архив.",
                "forge" when !story.Has("awake")=>"За первым приёмом иди к Эйре. Она у колодца.",
                "forge" when story.ApprenticeEligible=>"Покажу, как ковать. Первая заготовка за мой счёт.",
                "forge" when story.Smith=>"Что будем делать у горна?",
                _=>null
            };
            if(lead!=null)speechPages.Insert(0,lead);
        }
        if(speechPages.Count==0)speechPages.Add(who switch
        {
            "sleep" or "bunk"=>"Сон до утра восстановит силы.",
            "door"=>"Подними засов, чтобы пройти на тракт.",
            "forge"=>"Что будем ковать?",
            "mentor"=>"Покажешь, чему научился?",
            "archive"=>"Какую запись ищем?",
            "guild"=>"За поручением или за наградой?",
            "grocer" or "shells"=>"Что ищешь в дорогу?",
            "atelier"=>"Починить снаряжение или нанести руну?",
            _=>thing?"Выбери действие.":"Слушаю тебя."
        });
        SheetFrame.MaxWidth=1376;
        SheetFrame.Margin=new Thickness(18,8,18,14);
        SheetFrame.MaxHeight=306;
        SheetFrame.MinHeight=202;
        SheetFrame.Padding=new Thickness(10,12,10,12);
        SheetFrame.VerticalAlignment=VerticalAlignment.Bottom;
        AnswerColumn.VerticalAlignment=VerticalAlignment.Center;
        SheetRibbon.Visibility=Visibility.Collapsed;
        SpeechWidth.Width=new GridLength(1.05,GridUnitType.Star);
        Speech.Visibility=Respondent.Visibility=Visibility.Visible;
        SpeakerName.Text=name;
        SpeakerArt.Width=thing?96:138;
        SpeakerArt.Margin=thing?new Thickness(4,0,18,0):new Thickness(-6,0,-1,0);
        SpeakerArt.Source=face;
        RenderOptions.SetBitmapScalingMode(SpeakerArt,thing && !RoadThreat.ById.ContainsKey(who) && !RiverHouse.ById.ContainsKey(who)?BitmapScalingMode.HighQuality:BitmapScalingMode.NearestNeighbor);
        AnswerArt.Source=EquippedPortrait();
        AnswerName.Text=story.Name;
        foreach(var b in Options.Children.OfType<Button>())
        {
            if(b.Content is not TextBlock label || b.Visibility!=Visibility.Visible)continue;
            bool leave=label.Text.Contains("Вернуться   Esc");
            if(!leave && replies.Count<9)replies.Add(b);
            string key=leave?"‹":replies.Count>0 && replies[^1]==b?replies.Count.ToString():"›";
            b.CommandParameter=key;
            if(CurrencyStrip.GetPrice(b)==null)AutomationProperties.SetName(b,label.Text);
            AutomationProperties.SetAcceleratorKey(b,leave?"Esc":key=="›"?"":key);
            b.Template=(ControlTemplate)FindResource("AnswerChoice");
            b.Margin=new Thickness(0,2,7,2);
            b.Padding=new Thickness(7,6,9,6);
            b.MinHeight=36;
            if(replies.Count==1 && !leave && b.IsEnabled)
            {
                b.Background=Ink("#246047");
                b.BorderBrush=Ink("#8ACF7C");
            }
        }
        Shade.Background=new LinearGradientBrush(Color.FromArgb(8,3,7,17),Color.FromArgb(130,3,7,17),90);
        ShowPage(0);
        var rise=new TranslateTransform();
        SheetFrame.RenderTransform=rise;
        rise.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(14,0,TimeSpan.FromMilliseconds(150))
            {EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});
    }
    private void WriteLine(string source,string name)
    {
        foreach(string value in source.Split('\n',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries))
        {
            string s=value;
            int by=s.IndexOf('·');
            if(by>=0 && s[..by].TrimEnd().EndsWith(name,StringComparison.Ordinal))s=s[(by+1)..].TrimStart();
            while(s.Length>130)
            {
                int stop=s.LastIndexOfAny(['.','!','?'],124);
                if(stop<55)stop=s.LastIndexOf(' ',124);
                if(stop<1)stop=124;
                speechPages.Add(s[..(stop+1)].Trim());
                s=s[(stop+1)..].TrimStart();
            }
            if(s.Length>0)speechPages.Add(s);
        }
    }
    private void ShowPage(int index)
    {
        if(speechPages.Count==0)return;
        currentPage=Math.Clamp(index,0,speechPages.Count-1);
        SpeechLine.Text=speechPages[currentPage];
        SpeechScroll.ScrollToTop();
        SpeechPager.Visibility=speechPages.Count>1?Visibility.Visible:Visibility.Collapsed;
        bool opening=currentPage==0;
        PageNext.Content=opening?"Подробнее  ›":"Дальше  ›";
        PageStart.Visibility=PagePrevious.Visibility=SpeechCount.Visibility=opening?Visibility.Collapsed:Visibility.Visible;
        SpeechCount.Text=$"{currentPage+1} / {speechPages.Count}";
        PagePrevious.IsEnabled=currentPage>0;
        PageNext.IsEnabled=currentPage+1<speechPages.Count;
        SpeechLine.BeginAnimation(OpacityProperty,new DoubleAnimation(.55,1,TimeSpan.FromMilliseconds(100)));
    }
    private void PageStart_Click(object sender,RoutedEventArgs e)=>ShowPage(0);
    private void PageNext_Click(object sender,RoutedEventArgs e)=>ShowPage(currentPage+1);
    private void PagePrevious_Click(object sender,RoutedEventArgs e)=>ShowPage(currentPage-1);
    private void RemoveReply(Button button)
    {
        Options.Children.Remove(button);
        if(!replies.Remove(button))return;
        for(int i=0;i<replies.Count;i++)
        {
            string key=(i+1).ToString();
            replies[i].CommandParameter=key;
            AutomationProperties.SetAcceleratorKey(replies[i],key);
        }
    }

    private bool AnswerKey(Key key)
    {
        if(Speech.Visibility!=Visibility.Visible)return false;
        int n=key switch
        {
            >=Key.D1 and <=Key.D9=>key-Key.D1,
            >=Key.NumPad1 and <=Key.NumPad9=>key-Key.NumPad1,
            _=>-1
        };
        if(key is Key.Space or Key.Right){ShowPage(currentPage+1);return true;}
        if(key==Key.Home){ShowPage(0);return true;}
        if(key==Key.Left){ShowPage(currentPage-1);return true;}
        if(n<0 || n>=replies.Count)return false;
        var button=replies[n];
        if(button.IsEnabled && button.IsVisible)button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,button));
        return true;
    }
}
