using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void SpanPuzzle()
    {
        bool sky=story.Region==SealMap.Sky;
        if(SealMap.Extended(story))
        {
            Say(sky?"Ветер держит мост на западе.":"Цепи держат настил на востоке.");
            var id=sky?"skyBack":"fireBack";
            Choice(sky?"По мосту к лестнице":"По настилу к подъёмнику",()=>Approach(id));
            return;
        }
        if(story.OperateSpan() is not {} trial){Say(SealMap.Obstacle(story));return;}
        string objective=sky?"Сыграй четыре знака слева направо.":"Подними цепь до голубой риски на 7.";
        Sheet(sky?"Облачная арфа   ·   Мост к лестнице":"Лебёдка   ·   Настил к подъёмнику",objective);
        string[] labels=sky?["Ромб","Солнце","Звезда"]:["Поднять +3","Спустить −2"];
        var picture=PixelScene(Frame(-1,1,trial.Value),648,228);
        var status=Line("",16,"#FFE49D",true);
        status.HorizontalAlignment=HorizontalAlignment.Center;
        status.Margin=new Thickness(0,0,0,5);
        Options.Children.Add(status);
        var row=new UniformGrid{Tag="mechanism",Columns=labels.Length,Margin=new Thickness(0,0,7,3)};
        bool hints=false;
        var keys=new Button[labels.Length];
        for(int i=0;i<keys.Length;i++)
        {
            int index=i;
            var caption=$"{i+1}   ·   {labels[i]}";
            var b=keys[i]=new Button{Content=new TextBlock{Text=caption},FontSize=16,Margin=new Thickness(3),
                Padding=new Thickness(4,9,4,9),HorizontalContentAlignment=HorizontalAlignment.Center};
            System.Windows.Automation.AutomationProperties.SetName(b,caption);
            System.Windows.Automation.AutomationProperties.SetAcceleratorKey(b,(i+1).ToString());
            b.Click+=(_,_)=>Touch(index);
            row.Children.Add(b);
        }
        Options.Children.Add(row);
        Choice("Подсказка   ·   Выделить следующий ход",()=>{hints=true;Refresh();});
        Choice("Начать заново",()=>{
            trial.Reset();story.SetSpan(trial);miniFrame=null;picture.Source=Frame(-1,1,0);Refresh();SaveJourney();
        });
        Choice((sky?"Позвать Иль":"Позвать Смотрителя")+"   ·   открыть без опыта",()=>{
            if(story.SetSpan(trial,true))Finish(true);
        });
        picture.Cursor=Cursors.Hand;
        picture.MouseLeftButtonDown+=(_,e)=>{
            e.Handled=true;
            var p=e.GetPosition(picture);
            if(p.Y<93)return;
            for(int i=0;i<labels.Length;i++)
                if(Math.Abs(p.X/3-VelisArt.BridgeButton(sky,i))<=(sky?24:31)){Touch(i);return;}
        };
        choosePiece=Touch;
        Refresh();

        BitmapSource Frame(int index,double t,int previous)
        {
            var art=new VelisArt(216,76);
            art.BridgePanel(trial,index,t,previous);
            return art.Image();
        }
        void Refresh(bool valid=true)
        {
            for(int i=0;i<keys.Length;i++)
            {
                bool lit=hints && trial.Hint==i;
                keys[i].Background=Ink(lit?"#995414":sky?"#51456E":"#6E3729");
                keys[i].BorderBrush=Ink(lit?"#FFDF77":"#C79766");
                keys[i].BorderThickness=new Thickness(lit?3:1);
            }
            string progress=sky?$"Мелодия   {trial.Value} / {BridgeTrial.Melody.Length}":$"Цепь   {trial.Value} / {BridgeTrial.Target}";
            string guide=hints?$"Нажми {trial.Hint+1}":$"+{BridgeTrial.Experience} опыта";
            status.Text=(valid?progress:sky?"Начни мелодию снова":trial.Value<2?"Сначала подними цепь":"Натяжение велико. Спусти цепь")+"     ·     "+guide;
        }
        void Touch(int index)
        {
            if(index<0 || index>=labels.Length || !Shade.IsVisible || trial.Solved || SealMap.Extended(story))return;
            int previous=trial.Value;
            bool valid=trial.TryMove(index);
            gameAudio.PlayCue(valid?sky?"harp-"+index:"valve":"wood",gain:.78f);
            if(story.SetSpan(trial)){ Finish(false);return; }
            Refresh(valid);
            PlayMini(.28,9,t=>picture.Source=Frame(index,t,previous));
            SaveJourney();
        }
        void Finish(bool help)
        {
            gameAudio.PlayCue("gate",delayMs:140,gain:.78f);
            FinishAction((sky?"Мост к лестнице открыт. Иди на запад.":"Настил к подъёмнику выдвинут. Иди на восток.")+
                (help?"":$"   +{BridgeTrial.Experience} опыта"));
        }
    }
}
