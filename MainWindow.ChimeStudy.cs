using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void StudyList()
    {
        if(fight!=null || !story.Has("awake"))return;
        Sheet("Уроки Перезвона");
        foreach(var voice in Enum.GetValues<ChimeVoice>())
        {
            if(!story.Knows(voice))
            {
                string where=voice==ChimeVoice.Roll?"между Велисом и Тарвой":"между Тарвой и Ирденом";
                Options.Children.Add(Description(BellIcon((int)voice,false),voice.Title(),"Звонница "+where+"."));
                continue;
            }
            var mark=story.Has(ChimeStudy.Mark(voice))?"  ✓":"";
            Illustrated(Choice(voice.Title()+mark+"   ·   "+voice.Rule(),()=>StudyChime(voice)),BellIcon((int)voice));
        }
        Say(ChimeStudy.Mastered(story)?"Три звезды украшают твой колокол.":"Пройди три урока, чтобы украсить колокол звёздами.");
        Back();
    }

    private void StudyChime(ChimeVoice voice,TrailStop? stop=null)
    {
        if(fight!=null || !story.Has("awake") || !story.Knows(voice))return;
        Sheet("Перезвон   ·   "+voice.Title());
        var lesson=new ChimeStudy(story,voice);
        var room=lesson.Room;
        const int zoom=3;
        var hint=AtlasText("",17,"#FFEDBA");
        hint.Margin=new Thickness(0,0,0,4);
        Options.Children.Add(hint);
        var stage=new Canvas{Width=VelisArt.YardWidth*zoom,Height=VelisArt.YardHeight*zoom,
            HorizontalAlignment=HorizontalAlignment.Center,Tag=lesson,ClipToBounds=true};
        var art=new Image{Width=stage.Width,Height=stage.Height,IsHitTestVisible=false};
        RenderOptions.SetBitmapScalingMode(art,BitmapScalingMode.NearestNeighbor);
        var board=new WriteableBitmap(VelisArt.YardWidth,VelisArt.YardHeight,96,96,PixelFormats.Bgra32,null);
        var frame=new VelisArt(VelisArt.YardWidth,VelisArt.YardHeight);
        art.Source=board;
        stage.Children.Add(art);
        Options.Children.Add(stage);
        var note=AtlasText("",15,"#FFE3A9");
        note.Margin=new Thickness(0,4,0,3);
        Options.Children.Add(note);
        bool busy=false;
        Button primary=null!;
        primary=Choice("",Primary);
        primary.HorizontalContentAlignment=HorizontalAlignment.Center;
        primary.Background=Ink("#206048");
        primary.Padding=new Thickness(10,6,10,6);
        if(stop!=null)ResumeLink();
        else if(!story.Has("watch.taken"))Choice("Иду к доске",()=>Approach("board"));
        Back();
        lessonKey=Input;
        Refresh();

        void Draw(TurnMotion? motion=null,double ms=0)=>frame.StudyFrame(board,story,lesson,motion,ms);
        void Primary()
        {
            if(busy || lessonKey!=Input)return;
            if(lesson.Retry){StudyChime(voice,stop);return;}
            if(lesson.Won)
            {
                if(stop!=null)VisitTrail(stop);
                else StudyList();
                return;
            }
            lesson.Aim();
            if(room.ChimeAim)gameAudio.PlayCue("bell-"+(int)voice,gain:.64f);
            Refresh();
        }
        void Refresh()
        {
            hint.Text=lesson.Prompt;
            hint.Foreground=Ink(lesson.Won?"#98FFC5":"#FFEDBA");
            note.Text=lesson.Won?ChimeStudy.Mastered(story)?"Все три звезды на колоколе!":"Урок пройден   ·   "+voice.Title():
                lesson.Retry?lesson.Note:room.ChimeAim?"Наведи на номер — увидишь весь удар.":
                room.ChimeReady?"Колокол запомнил узор.":"Нажми на следы или их номер.";
            note.Foreground=Ink(lesson.Retry?"#FFB99A":"#FFE3A9");
            primary.Visibility=lesson.Retry || lesson.Won || room.ChimeReady?Visibility.Visible:Visibility.Collapsed;
            ((TextBlock)primary.Content).Text=lesson.Retry?"R   ·   Ещё раз":lesson.Won?
                stop==null?"К урокам Эйры":"К указателю":room.ChimeAim?"R   ·   Убрать прицел":"R   ·   Перезвон";
            if(stage.Children.Count>1)stage.Children.RemoveRange(1,stage.Children.Count-1);
            Draw();
            int number=0;
            foreach(var p in lesson.Picks)
            {
                bool dummy=room.OpponentAt(p)!=null;
                int above=dummy && !lesson.Picks.Contains(new(p.X,p.Y-1))?28:14;
                var b=new Button{Style=(Style)FindResource("LessonTarget"),Tag=p,Width=27*zoom,Height=(above+6)*zoom};
                AutomationProperties.SetName(b,(room.ChimeAim?"Удар ":"Шаг ")+(++number));
                Canvas.SetLeft(b,(VelisArt.YardX(p)-14)*zoom);
                Canvas.SetTop(b,(VelisArt.YardY(p)-above)*zoom);
                b.Content=new Border{Background=Ink(dummy?"#472338":"#472D25"),CornerRadius=new CornerRadius(5),
                    Padding=new Thickness(5,0,5,1),Child=Line(number.ToString(),14,"#FFF9D1",true)};
                b.Click+=(_,_)=>Perform(p);
                b.MouseEnter+=(_,_)=>{
                    if(busy || lessonKey!=Input || !room.ChimeAim)return;
                    room.PreviewChime(p);Draw();
                    var cast=room.ChimePreview;
                    if(cast!=null)note.Text=voice==ChimeVoice.Hush?$"Замахи   ·   {cast.Silenced.Length} / 2":
                        $"Мишени   ·   {cast.Targets.Length} / 3";
                };
                stage.Children.Add(b);
            }
        }
        void Perform(GridPosition p)
        {
            if(busy || lessonKey!=Input)return;
            var origin=TurnOrigin.Capture(room);
            if(!lesson.Choose(p))return;
            busy=true;
            var move=new TurnMotion(room,origin,null);
            primary.Visibility=Visibility.Collapsed;
            stage.Children.RemoveRange(1,stage.Children.Count-1);
            if(lesson.Won && story.Flags.Add(ChimeStudy.Mark(voice)))SaveJourney();
            if(move.Chime is {} chime)SoundChime(chime,0,move.Contact);
            else
            {
                gameAudio.PlayCue("stone");
                gameAudio.PlayCue(lesson.Retry?"wood":"miss",move.ReturnHit,0,.7f);
                if(move.Caught>=0)gameAudio.PlayCue("bell-catch",move.ReplyAt(move.Caught)+22);
            }
            hint.Text=move.Chime!=null?"Перезвон":room.ChimeReady?"Промах!":"Замах";
            note.Text="";
            PlayMini(.69,42,t=>{
                if(lessonKey!=Input)return;
                Draw(move,690*t);
                if(t<1)return;
                busy=false;
                Refresh();
            },true);
        }
        void Input(Key key)
        {
            if(key==Key.Escape){CloseSheet();return;}
            if(busy || lessonKey!=Input)return;
            if(key==Key.R && !lesson.Won){Primary();return;}
            int digit=key switch {>=Key.D1 and <=Key.D9=>key-Key.D1,>=Key.NumPad1 and <=Key.NumPad9=>key-Key.NumPad1,_=>-1};
            var picks=lesson.Picks;
            if(digit>=0 && digit<picks.Length)Perform(picks[digit]);
        }
    }
}
