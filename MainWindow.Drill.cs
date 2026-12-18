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
    private Action? drillBack,drillFrame;

    private void EndDrill()
    {
        drill=null;drillPress=null;drillBack=drillFrame=null;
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
            ()=>Spend(true),Previous,()=>Spend(false));
    }

    private void BeginDrill(string title,int rank,string accept,string info,Action reward,Action back,
        Action? skip=null,bool nursery=false,bool boxing=false)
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
        if(info.Length>0)Say(info);
        int last=-1,shown=-100;
        double began=0;
        var stage=PixelScene(Pose(-1,0),660,231);
        ImageSource Pose(int move,int f)=>Art($"lesson/{story.Name}/{story.TrainingStage}/{story.BearStage}/{move}/{f}/{nursery}",
            240,84,a=>a.DrillFrame(story.Name,story.TrainingStage,story.BearStage,move,f,nursery));
        drillFrame=()=>{
            int frame=last<0?0:(int)((Seconds-began)*22);
            if(frame>8){last=-1;frame=0;}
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
            var button=new Button{Content=(k+1)+"   "+names[k],Margin=new Thickness(2),Padding=new Thickness(6),
                Background=Ink("#23465B"),FontSize=16,Tag=k};
            button.Click+=(_,_)=>drillPress?.Invoke(k);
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
        start=Choice("Начать по памяти",()=>{sequence.Begin(false);Refresh();});
        easy=Choice("С подсказкой",()=>{sequence.Begin(true);Refresh();});
        if(skip!=null)Choice("Без упражнения   ·   1 очко",skip);
        Choice("Назад   ·   Esc",back);
        drillPress=key=>{
            if(!sequence.Running || drill!=sequence)return;
            bool ok=sequence.Input(key);
            last=key;began=Seconds;shown=-100;
            gameAudio.PlayCue(ok?sounds[key]:"wood",gain:.75f);
            if(sequence.Complete)gameAudio.PlayCue("resonance",186,gain:.62f);
            Refresh();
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
                cells[i].Background=Ink(done?"#19443E":error?"#632C3A":"#16273C");
                cells[i].BorderBrush=Ink(done?"#6AD5AC":error?"#F37775":sequence.Running && i==sequence.Done?"#FFDB84":"#52637A");
            }
            string set=boxing?$"Раунд  {sequence.Round}/{sequence.Rounds}     ·     ":"";
            status.Text=set+(sequence.Complete?"Готово!":
                sequence.Failed?$"Нужен приём «{names[sequence.Pattern[sequence.Done]]}». Ещё раз?":
                sequence.Running?$"{sequence.Done+1}/{sequence.Pattern.Length}   ·   Нажимай 1, 2, 3":"Повтори ряд слева направо");
            controls.Visibility=sequence.Running?Visibility.Visible:Visibility.Collapsed;
            confirm.Visibility=sequence.Complete?Visibility.Visible:Visibility.Collapsed;
            start.Visibility=sequence.Complete || sequence.Running?Visibility.Collapsed:Visibility.Visible;
            easy.Visibility=sequence.Complete || sequence.Running && sequence.Revealed?Visibility.Collapsed:Visibility.Visible;
            ((TextBlock)start.Content).Text=sequence.Failed?"Повторить по памяти":"Начать по памяти";
            ((TextBlock)easy.Content).Text=sequence.Running?"Заново с подсказкой":"С подсказкой";
        }
    }
}
