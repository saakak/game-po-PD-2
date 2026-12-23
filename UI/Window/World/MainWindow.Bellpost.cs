using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private TrailStop? NearbyBell()
    {
        if(fight!=null || story.Road is not {} road || story.Knows(road.Tune()))return null;
        var stop=TrailStop.All[16*road.Index+road.Part(story.X)];
        return stop.Kind==Wayside.Sign && Math.Abs(story.X-stop.Place.X)<=42 && destination!=stop.Place?stop:null;
    }

    private void BellInvite_Click(object sender,RoutedEventArgs e)
    {
        if(Shade.IsVisible || NearbyBell() is not {} stop)return;
        if(stop.InRange(story))VisitTrail(stop);
        else Walk(stop.Place.X,stop.Place.Y,stop.Place);
    }

    private void ShowBellInvite()
    {
        var stop=story.Has("help.off")?null:NearbyBell();
        if(stop==null){BellInvite.Visibility=Visibility.Collapsed;return;}
        if(!ReferenceEquals(BellInvite.Tag,stop))
        {
            BellInvite.Tag=stop;
            var tune=stop.Leg.Tune();
            InviteIcon.Source=BellIcon((int)tune);
            InviteTitle.Text="К звоннице  ·  R";
            InviteBody.Text=tune==ChimeVoice.Roll?"Удар по группе":"Срыв замаха";
            BellInvite.ToolTip=tune.Title()+" · "+tune.Rule();
        }
        BellInvite.Visibility=Visibility.Visible;
    }

    private void BellLesson(TrailStop stop)
    {
        if(!stop.InRange(story) || stop.Kind!=Wayside.Sign || fight!=null)return;
        var lesson=new ChimeLesson(stop);
        var voice=lesson.Voice;
        int[] phrase=voice.Notes().ToArray();
        Sheet("Звонница   ·   "+voice.Title());
        var header=AtlasText("Повтори напев слева направо",19,"#FFEDBA");
        Options.Children.Add(header);
        var staff=new UniformGrid{Rows=1,Columns=phrase.Length,HorizontalAlignment=HorizontalAlignment.Center,
            Margin=new Thickness(0,14,0,14)};
        var frames=new Border[phrase.Length];
        for(int i=0;i<phrase.Length;i++)
        {
            int note=phrase[i];
            var noteBox=new StackPanel();
            noteBox.Children.Add(AtlasImage(BellIcon(note),38,38));
            noteBox.Children.Add(AtlasText((note+1).ToString(),19,"#FFF9D1"));
            frames[i]=new Border{Width=72,Child=noteBox,Padding=new Thickness(1,6,1,6),Margin=new Thickness(4),
                BorderThickness=new Thickness(2),CornerRadius=new CornerRadius(5)};
            staff.Children.Add(frames[i]);
        }
        Options.Children.Add(staff);
        var rack=new UniformGrid{Rows=1,Columns=3,HorizontalAlignment=HorizontalAlignment.Center};
        var bells=new Button[3];
        var icons=new Image[3];
        int revision=sheetRevision;
        for(int i=0;i<3;i++)
        {
            var face=new StackPanel();
            icons[i]=AtlasImage(BellIcon(i),76,76);
            face.Children.Add(icons[i]);
            face.Children.Add(AtlasText((i+1).ToString(),20,"#FFEEB4"));
            var button=bells[i]=new Button{Content=face,Padding=new Thickness(21,8,21,6),Margin=new Thickness(6,0,6,0),
                BorderThickness=new Thickness(2),Background=Ink("#453042"),BorderBrush=Ink("#DC975D"),Tag="bell."+i};
            System.Windows.Automation.AutomationProperties.SetName(button,"Колокол "+(i+1));
            rack.Children.Add(button);
        }
        Options.Children.Add(rack);
        var result=AtlasText("Перезвон   ·   "+voice.Rule(),16,"#FFDC9D");
        result.Margin=new Thickness(0,15,0,10);
        Options.Children.Add(result);
        var listen=Choice("Послушать ещё раз",Listen);
        listen.HorizontalContentAlignment=HorizontalAlignment.Center;
        var practice=Choice("Испытать напев   ·   Два хода",()=>StudyChime(voice,stop));
        practice.Visibility=Visibility.Collapsed;
        ResumeLink();
        Choice("К указателю",()=>VisitTrail(stop));
        Back();
        for(int i=0;i<bells.Length;i++)
        {
            int index=i;
            bells[i].Click+=(_,_)=>Play(index);
        }
        choosePiece=Play;
        Refresh();
        Listen();

        void Refresh()
        {
            for(int i=0;i<phrase.Length;i++)
            {
                bool lit=i<lesson.Played;
                frames[i].Background=Ink(lit?"#206052":i==lesson.Played?"#76452E":"#382738");
                frames[i].BorderBrush=Ink(lit?"#9AFFCC":i==lesson.Played?"#FFE789":"#72505B");
            }
        }
        void Play(int i)
        {
            if(i is <0 or >2 || revision!=sheetRevision || lesson.Complete)return;
            miniFrame=null;
            foreach(var icon in icons)icon.Opacity=1;
            Flutter(icons[i],true);
            gameAudio.PlayCue("bell-"+i,0,(i-1)*.25f);
            bool ok=lesson.Strike(story,i);
            Refresh();
            header.Text=ok?"Повтори напев слева направо":"Ещё раз с первой ноты";
            if(!ok){Flutter(frames[0],false);return;}
            Flutter(frames[lesson.Played-1],true);
            if(!lesson.Complete)return;
            header.Text="Напев «"+voice.Title()+"» выбран";
            header.Foreground=Ink("#A3FFCA");
            result.Text="В бою уйди с красного → R → выбери цель.   Tab меняет напев.";
            listen.Visibility=Visibility.Collapsed;
            if(story.Has("awake"))practice.Visibility=Visibility.Visible;
            choosePiece=null;
            foreach(var bell in bells)bell.IsEnabled=false;
            SaveJourney();
            gameAudio.PlayCue("bell-catch",142,0,.7f);
        }
        void Listen()
        {
            if(lesson.Complete || revision!=sheetRevision)return;
            int last=-1;
            PlayMini(phrase.Length*.43,phrase.Length*18,t=>{
                int n=(int)(t*phrase.Length);
                if(last==n)return;
                last=n;
                for(int i=0;i<3;i++)icons[i].Opacity=n==phrase.Length || phrase[n]==i?1:.64;
                if(n>=phrase.Length)return;
                int pitch=phrase[n];
                Flutter(icons[pitch],true);
                Flutter(frames[n],true);
                gameAudio.PlayCue("bell-"+pitch,0,(pitch-1)*.25f,.76f);
            },true);
        }
    }
}
