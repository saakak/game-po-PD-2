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
    private Action<Key>? lessonKey;

    private void BeginEiraLesson()
    {
        if(!EiraLesson.Available(story))return;
        var lesson=new EiraLesson(story);
        var room=lesson.Room;
        Sheet("Урок Эйры   ·   "+story.Technique);
        const int zoom=3;
        var stage=new Canvas{Width=VelisArt.YardWidth*zoom,Height=VelisArt.YardHeight*zoom,
            HorizontalAlignment=HorizontalAlignment.Center,Tag=lesson,ClipToBounds=true};
        var art=new Image{Width=stage.Width,Height=stage.Height,IsHitTestVisible=false};
        RenderOptions.SetBitmapScalingMode(art,BitmapScalingMode.NearestNeighbor);
        var frame=new VelisArt(VelisArt.YardWidth,VelisArt.YardHeight);
        var board=new WriteableBitmap(VelisArt.YardWidth,VelisArt.YardHeight,96,96,PixelFormats.Bgra32,null);
        art.Source=board;
        stage.Children.Add(art);
        var guidance=new DockPanel{Margin=new Thickness(10,4,8,7)};
        var step=Line("",16,"#FFCA71",true);
        step.Margin=new Thickness(0,0,14,0);
        guidance.Children.Add(step);
        var hint=Line("",16,"#FFF4D9",true);
        guidance.Children.Add(hint);
        Options.Children.Add(guidance);
        Options.Children.Add(stage);
        var note=Line("",15);
        note.TextAlignment=TextAlignment.Center;
        note.Margin=new Thickness(0,6,0,5);
        Options.Children.Add(note);
        bool busy=false;
        var cells=new List<Button>();
        Button action=null!;
        action=Choice("",Primary);
        action.HorizontalContentAlignment=HorizontalAlignment.Center;
        action.FontSize=16;
        Back();
        void Target(GridPosition cell,int number,string label)
        {
            bool footprints=cell==EiraLesson.Step;
            var button=new Button{Style=(Style)FindResource("LessonTarget"),Tag=cell,
                Width=27*zoom,Height=(footprints?20:30)*zoom};
            AutomationProperties.SetName(button,label+"   "+number);
            Canvas.SetLeft(button,(VelisArt.YardX(cell)-13)*zoom);
            Canvas.SetTop(button,(VelisArt.YardY(cell)-(footprints?14:28))*zoom);
            button.Content=new Border{Background=Ink("#492E23"),CornerRadius=new CornerRadius(5),
                Padding=new Thickness(5,0,5,1),Child=Line(number.ToString(),14,"#FFF6CE",true)};
            button.Click+=(_,_)=>Perform(cell);
            cells.Add(button);stage.Children.Add(button);
        }
        if(lesson.Sword)Target(EiraLesson.Step,1,"Подойти к чучелу");
        if(lesson.Hook)
        {
            Target(EiraLesson.BehindWall,1,"Мишень за стеной");
            Target(EiraLesson.Diagonal,2,"Мишень по диагонали");
        }
        Target(lesson.Target,lesson.Hook?3:1,lesson.Sword?"Атаковать чучело":"Выбрать мишень");

        void Draw(TurnMotion? motion=null,double ms=0)=>
            frame.LessonFrame(board,lesson,story.TrainingStage,story.BearStage,story.WeaponArt,motion,ms);
        void Refresh()
        {
            bool second=lesson.Second;
            step.Text=lesson.Finished?"Готово":lesson.Retry?"Ещё раз":second?"2 / 2":"1 / 2";
            hint.Text=lesson.Finished?"Отлично!":lesson.Retry?"Поймай момент замаха.":lesson.Prompt;
            note.Text=lesson.Note.Length>0?lesson.Note:lesson.Sword && second?
                $"Без щита −{room.Enemy.EffectiveDamage}     ·     Со щитом −{room.GuardLoss}     ·     Ответ −{room.CounterDamage}":
                lesson.Hook && second?"Бирюзовая рамка показывает, куда упадёт мишень.":
                !lesson.Hook && !lesson.Sword && second?$"Морош уже ударил на {room.Bear!.EffectiveDamage}. Следующий удар нанесёте вместе.":
                "Тренировка безопасна. Время на ход не ограничено.";
            note.Foreground=Ink(lesson.Finished?"#A4F5BE":lesson.Note.Length>0?"#FFB28A":"#F9D89F");
            foreach(var b in cells)
            {
                bool offered=((GridPosition)b.Tag==EiraLesson.Step)!=second;
                b.Visibility=!busy && offered && !lesson.Retry && !lesson.Finished?Visibility.Visible:Visibility.Collapsed;
            }
            action.IsEnabled=!busy;
            action.Background=Ink(lesson.Hook && second?"#6C4734":"#206048");
            ((TextBlock)action.Content).Text=lesson.Retry?"Повторить   ·   R":lesson.Finished?"Получилось!":
                lesson.Sword && !second?"1   ·   Шагнуть на следы":
                !lesson.Hook && !lesson.Sword && second?"1   ·   Ударить вместе":"Q   ·   "+room.Skill;
        }
        void Primary()
        {
            if(busy || lesson.Finished || lessonKey!=Input)return;
            if(lesson.Retry){BeginEiraLesson();return;}
            if(lesson.Sword && !lesson.Second){Perform(EiraLesson.Step);return;}
            if(!lesson.Sword && !lesson.Hook && lesson.Second){Perform(lesson.Target);return;}
            Perform(null);
        }
        void Perform(GridPosition? cell)
        {
            if(busy || lesson.Finished || lesson.Retry || lessonKey!=Input)return;
            var origin=TurnOrigin.Capture(room);
            if(!(cell is {} p?lesson.Choose(p):lesson.Skill()))
            {
                gameAudio.PlayCue("wood",gain:.55f);Refresh();Flutter(note,false);return;
            }
            if(lesson.Hook && cell==null)
            {
                gameAudio.PlayCue("pouch",gain:.6f);
                Draw();Refresh();return;
            }
            var move=new TurnMotion(room,origin,null);
            // Commit once, before the first frame, even when Esc interrupts the lesson.
            if(lesson.Claim())SaveJourney();
            busy=true;
            Refresh();
            hint.Text=move.Act switch
            {
                HeroAct.Walk=>"Шаг на следы",HeroAct.Guard=>"Щит и ответный удар",
                HeroAct.Pull=>"Крюк и шипы",HeroAct.Rise=>"Морош спешит на помощь",
                HeroAct.Thorn=>"Совместный удар",_=>"Атака без щита"
            };
            step.Text=lesson.Finished || lesson.Retry?"2 / 2":"1 / 2";
            ((TextBlock)action.Content).Text=hint.Text;
            note.Foreground=Ink("#F9D89F");
            void Life(int ms)
            {
                var hp=move.LifeAt(ms);
                note.Text=lesson.Sword?$"Твоё здоровье  {hp.Hero}     ·     Чучело  {hp.Enemy}":
                    $"Мишень  {hp.Enemy}";
            }
            Life(0);
            gameAudio.PlayCue(room.Sound,gain:.78f);
            // Slow the real combat clock down for the tutorial. A dropped paint
            // crosses each cue once, and closing the board cancels unfired cues.
            double end=move.Act switch
            {
                HeroAct.Walk=>320,HeroAct.Rise=>380,HeroAct.Guard=>505,
                HeroAct.Pull=>520,HeroAct.Thorn=>515,_=>411
            };
            double seconds=lesson.Finished?.94:lesson.Retry?.72:.51;
            double previous=-1;
            PlayMini(seconds,(int)Math.Ceiling(seconds*60),t=>
            {
                if(lessonKey!=Input)return;
                double ms=end*t;
                Draw(move,ms);
                void On(int at,string cue,float gain)
                {
                    if(previous>=at || ms<at)return;
                    gameAudio.PlayCue(cue,gain:gain);
                    Life((int)ms);
                }
                if(move.Act is HeroAct.Slash or HeroAct.Thorn or HeroAct.Pull)On(move.Contact,"wood",.61f);
                if(move.Result!=StrikeResult.None)On(move.ReturnHit,room.ImpactCue,.85f);
                else if(move.Act==HeroAct.Walk)On(move.ThreatAt,"intent",.65f);
                if(move.BearAttacks)On(move.BearHit,story.BearStage>=3?"maul":"claw",.74f);
                if(move.Counter>0)On(move.CounterAt(0),"counter",.78f);
                if(move.TrapFired)On(move.TrapAt,"trap",.74f);
                previous=ms;
                if(t<1)return;
                busy=false;
                if(lesson.Finished){LessonResult(lesson);return;}
                Draw();Refresh();
            },linear:true);
        }
        void Input(Key key)
        {
            if(key==Key.Escape){CloseSheet();return;}
            if(busy)return;
            if(lesson.Retry){if(key==Key.R)Primary();return;}
            if(key==Key.Q){Perform(null);return;}
            int digit=key switch
            {
                >=Key.D1 and <=Key.D3=>key-Key.D1+1,
                >=Key.NumPad1 and <=Key.NumPad3=>key-Key.NumPad1+1,
                _=>0
            };
            if(digit==0)return;
            if(lesson.Hook)Perform(digit switch {1=>EiraLesson.BehindWall,2=>EiraLesson.Diagonal,_=>lesson.Target});
            else if(digit==1)Perform(lesson.Sword && !lesson.Second?EiraLesson.Step:lesson.Target);
        }
        lessonKey=Input;
        Draw();Refresh();
    }
}
