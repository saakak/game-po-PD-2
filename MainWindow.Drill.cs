using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private TrainingDrill? drill;
    private Action<int>? drillPress;
    private Action? drillBack;
    private Action<double>? drillFrame;

    private void EndDrill()
    {
        drill=null;drillPress=null;drillBack=null;drillFrame=null;
    }
    private bool DrillKey(Key key)
    {
        if(drill==null)return false;
        int choice=key switch
        {
            Key.D1 or Key.NumPad1=>0, Key.D2 or Key.NumPad2=>1, Key.D3 or Key.NumPad3=>2,_=>-1
        };
        if(key==Key.Escape){drillBack?.Invoke();return true;}
        if(choice<0)return false;
        drillPress?.Invoke(choice);
        return true;
    }

    private void SkillDrill(string id,int page,double offset)
    {
        int rank=story.Get(id);
        if(!story.CanStudy(id))return;
        void Previous()=>TrainingTab(page,offset,true);
        void Spend(bool trained)
        {
            if(rank!=story.Get(id) || !story.Study(id)){Previous();return;}
            int rest=trained?Math.Min(5,story.MaxEnergy-story.Energy):0;
            story.Energy+=rest;
            gameAudio.PlayCue("resonance");
            TrainingTab(page,0,true,$"{id}   ·   {rank} → {rank+1}     Очко потрачено."+(rest>0?$" Энергия +{rest}.":""));
        }
        BeginDrill("Занятие   ·   "+id,rank,"Освоить   ·   "+id+"   ·   1 очко",
            "Бонус за серию   ·   до +5 энергии",
            ()=>Spend(true),Previous,()=>Spend(false),travel:page==2?id:null);
    }

    private void BeginDrill(string title,int rank,string accept,string info,Action reward,Action back,
        Action? skip=null,bool nursery=false,bool boxing=false,string? travel=null)
    {
        Sheet(title);
        SheetFrame.MaxWidth=780;
        var sequence=drill=new TrainingDrill(rank,Random.Shared,boxing?story:null);
        drillBack=back;
        string[] names=nursery?["Свист","Корм","Лапа"]:story.Name switch
        {
            "Друид"=>["Шипы","Зов","Натиск"],"Мечник"=>["Удар","Щит","Таран"],_=>["Болт","Крюк","Отскок"]
        };
        string[] sounds=nursery?["bear-command","heal","bear-return"]:story.Name switch
        {
            "Друид"=>["thorn","bear-command","rush"],"Мечник"=>["sword","guard","bash"],_=>["bolt","hook","spring-bolt"]
        };
        ImageSource[] signs=nursery?[HudArt.Paw,HudArt.Potion,HudArt.Heart]:story.Name switch
        {
            "Мечник"=>[HudArt.Sword,HudArt.Shield,HudArt.Armour],
            "Друид"=>[HudArt.Rune,HudArt.Paw,HudArt.Steps],
            _=>[HudArt.Sword,HudArt.Hook,HudArt.Steps]
        };
        if(travel!=null)
        {
            names=travel switch
            {
                "Сбор"=>["Ягоды","Спелые","Лист"],"Торг"=>["Медь","Серебро","Золото"],
                "Следопыт"=>["Влево","Вперёд","Вправо"],_=>["Ткань","Груши","Мёд"]
            };
            sounds=travel=="Торг"?["pouch","trade","gold"]:["wood","pouch","page"];
            signs=Enumerable.Range(0,3).Select(i=>(ImageSource)Art($"prop/{travel}/{i}",24,24,
                a=>a.TrailPiece(travel,i))).ToArray();
        }
        if(info.Length>0)Say(info);
        var pending=new Queue<(int Key,bool Last)>();
        int last=-1,shown=-100;
        double age=0;
        var stage=PixelScene(Pose(-1,0),660,231);
        ImageSource Pose(int move,int f)=>Art($"lesson/{story.Name}/{story.TrainingStage}/{story.BearStage}/{move}/{f}/{nursery}/{travel}",
            240,84,a=>{
                if(travel!=null)a.TrailDrill(story.Name,story.TrainingStage,travel,move,f);
                else a.DrillFrame(story.Name,story.TrainingStage,story.BearStage,move,f,nursery);
            });
        if(travel!=null)
        {
            stage.Cursor=Cursors.Hand;
            stage.MouseLeftButtonDown+=(_,e)=>{
                var point=e.GetPosition(stage);
                double x=point.X*240/stage.ActualWidth,y=point.Y*84/stage.ActualHeight;
                int index=(int)Math.Round((x-79)/41);
                if(index is <0 or >2 || y is <18 or >71 || Math.Abs(x-79-index*41)>19)return;
                e.Handled=true;
                if(drill==sequence)drillPress?.Invoke(index);
            };
        }
        // Fast taps should form a combination instead of repeatedly erasing
        // the wind-up. The logical buttons respond even during playback.
        void ClearPlayback()
        {
            pending.Clear();
            age=0;last=-1;shown=-100;
            stage.Source=Pose(-1,0);
        }
        drillFrame=dt=>{
            if(last>=0)age+=dt*(pending.Count>0?1.8:1);
            if(age>=.36){age=0;last=-1;}
            if(last<0 && pending.TryDequeue(out var beat))
            {
                last=beat.Key;age=0;shown=-100;
                gameAudio.PlayCue(sounds[last],gain:.68f);
                if(beat.Last)gameAudio.PlayCue("resonance",175,gain:.52f);
            }
            int frame=last<0?0:Math.Min(8,(int)(age*25));
            int token=last*10+frame;
            if(token==shown)return;
            stage.Source=Pose(last,frame);shown=token;
        };
        var row=new UniformGrid{Rows=1,Columns=sequence.Pattern.Length,Margin=new Thickness(0,0,0,3)};
        var cells=new Border[sequence.Pattern.Length];
        for(int i=0;i<cells.Length;i++)
        {
            var tile=Framed(new Grid(),padding:5);
            tile.MinHeight=42;cells[i]=tile;row.Children.Add(tile);
        }
        Options.Children.Add(row);
        var status=Line("",16,"#FFDE97",true);
        status.HorizontalAlignment=HorizontalAlignment.Center;status.Margin=new Thickness(0,4,0,5);
        Options.Children.Add(status);
        var controls=new UniformGrid{Columns=3};
        for(int i=0;i<3;i++)
        {
            int k=i;
            var face=new StackPanel{Orientation=Orientation.Horizontal};
            face.Children.Add(BadgeImage(signs[k],25));
            face.Children.Add(Line($"{k+1}   {names[k]}",16,"#FFF4C9",true));
            var button=new Button{Content=face,Margin=new Thickness(2),Padding=new Thickness(6),
                Background=Ink("#684332"),FontSize=16,Tag=k};
            button.Click+=(_,_)=>{if(drill==sequence)drillPress?.Invoke(k);};
            controls.Children.Add(button);
        }
        Options.Children.Add(controls);
        var confirm=Choice(accept,()=>{
            if(drill!=sequence || !sequence.Complete)return;
            reward();
            if(drill==sequence)EndDrill();
        });
        confirm.Background=Ink("#17534B");
        Button start=null!,easy=null!;
        start=Choice("Начать по памяти",()=>{ClearPlayback();sequence.Begin(false);Refresh();});
        easy=Choice("С подсказкой",()=>{ClearPlayback();sequence.Begin(true);Refresh();});
        if(skip!=null)Choice("Без упражнения   ·   1 очко",skip);
        Choice("Назад   ·   Esc",back);
        drillPress=key=>{
            if(!sequence.Running || drill!=sequence)return;
            int position=sequence.Done;
            bool ok=sequence.Input(key);
            if(ok)
            {
                pending.Enqueue((key,sequence.Complete));
                drillFrame?.Invoke(0);
            }
            else
            {
                ClearPlayback();
                gameAudio.PlayCue("wood",gain:.67f);
            }
            Refresh();
            Flutter(cells[position],ok);
        };
        Refresh();
        void Refresh()
        {
            for(int i=0;i<cells.Length;i++)
            {
                bool done=i<sequence.Done;
                bool error=sequence.Failed && i==sequence.Done;
                int move=sequence.Pattern[i];
                var strip=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
                bool visible=sequence.Revealed || done;
                if(visible)strip.Children.Add(BadgeImage(signs[move],26));
                strip.Children.Add(Line(visible?$"{move+1}  {names[move]}":"?",15,done?"#96F9CE":"#FFDA9C",true));
                cells[i].Child=strip;
                cells[i].Background=Ink(done?"#23523F":error?"#762D25":"#462C28");
                cells[i].BorderBrush=Ink(done?"#6AD5AC":error?"#F37775":sequence.Running && i==sequence.Done?"#FFDB84":"#966046");
            }
            for(int i=0;i<controls.Children.Count;i++)
            {
                bool next=sequence.Running && sequence.Revealed && i==sequence.Pattern[sequence.Done];
                var pick=(Button)controls.Children[i];
                pick.Background=Ink(next?"#1D6648":"#684332");
                pick.BorderBrush=Ink(next?"#FFE58C":"#AE774F");
                pick.BorderThickness=new Thickness(2);
            }
            string set=boxing?$"Раунд  {sequence.Round}/{sequence.Rounds}     ·     ":"";
            status.Text=set+(sequence.Complete?"Готово!":
                sequence.Failed?$"Нужен приём «{names[sequence.Pattern[sequence.Done]]}». Ещё раз?":
                sequence.Running?$"{sequence.Done+1}/{sequence.Pattern.Length}   ·   "+(travel==null?"Кнопки или 1, 2, 3":"Нажимай на предметы или 1, 2, 3"):
                travel==null?"Повтори ряд слева направо":"Запомни ряд и выбери предметы по порядку");
            controls.Visibility=sequence.Running?Visibility.Visible:Visibility.Collapsed;
            confirm.Visibility=sequence.Complete?Visibility.Visible:Visibility.Collapsed;
            start.Visibility=sequence.Complete || sequence.Running?Visibility.Collapsed:Visibility.Visible;
            easy.Visibility=sequence.Complete || sequence.Running && sequence.Revealed?Visibility.Collapsed:Visibility.Visible;
            ((TextBlock)start.Content).Text=sequence.Failed?"Повторить по памяти":"Начать по памяти";
            ((TextBlock)easy.Content).Text=sequence.Running?"Заново с подсказкой":"С подсказкой";
        }
    }
}
