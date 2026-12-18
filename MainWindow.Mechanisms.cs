using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void PassagePuzzle(GateTrial gate)
    {
        bool sky=gate.IsSky;
        Sheet(gate.Title,sky?"Повтори верхний ряд. Нажимай на нижние руны.":"Погаси огни. Клапан переключает и соседние огни.");
        var picture=PixelScene(Frame(-1,1,-1),648,222);
        var status=Line("",16,"#FFDA93",true);
        status.HorizontalAlignment=HorizontalAlignment.Center;
        status.Margin=new Thickness(0,0,0,6);
        Options.Children.Add(status);
        var wheels=new Button[gate.Count];
        bool assisted=false;
        int suggested=-1;
        string part=sky?"Руна":"Клапан";
        var row=new UniformGrid{Columns=gate.Count,Margin=new Thickness(0,0,7,3),Tag="mechanism"};
        Options.Children.Add(row);
        for(int i=0;i<gate.Count;i++)
        {
            int k=i;
            var button=wheels[i]=new Button{Content=new TextBlock(),Padding=new Thickness(3,8,3,8),
                Margin=new Thickness(2),FontSize=14,HorizontalContentAlignment=HorizontalAlignment.Center};
            button.Click+=(_,_)=>Turn(k);
            row.Children.Add(button);
        }
        Choice("Подсказка   ·   Следующий ход",()=>{assisted=true;Refresh();});
        Choice("Сбросить механизм",()=>{gate.Reset();story.RememberTrial(gate);assisted=false;Refresh();});
        Choice((sky?"Позвать Певчую":"Позвать Смотрителя")+"   ·   открыть без награды",()=>Open(true));
        choosePiece=Turn;
        picture.Cursor=System.Windows.Input.Cursors.Hand;
        picture.ToolTip=sky?"Нажми на круг или клавишу 1–3":"Нажми на вентиль или клавишу 1–4";
        picture.MouseLeftButtonDown+=(_,e)=>{
            e.Handled=true;
            var p=e.GetPosition(picture);
            int i=(int)Math.Round((p.X/3-VelisArt.DialX(sky,0))/(sky?60:48));
            if(i<0 || i>=gate.Count || Math.Abs(p.X/3-VelisArt.DialX(sky,i))>22 || Math.Abs(p.Y/3-50)>22)return;
            Turn(i);
        };
        Refresh();

        BitmapSource Frame(int moving,double progress,int hint)
        {
            var art=new VelisArt(216,74);
            art.Mechanism(gate,moving,progress,hint);
            return art.Image();
        }
        void Turn(int i)
        {
            if(i<0 || i>=gate.Count || gate.Solved || !Shade.IsVisible)return;
            gate.Turn(i);
            gameAudio.PlayCue(sky?"resonance":"valve",gain:.78f);
            if(gate.Solved){Open(false);return;}
            story.RememberTrial(gate);
            Refresh();
            PlayMini(.27,9,t=>picture.Source=Frame(i,t,suggested));
            SaveJourney();
        }
        void Refresh()
        {
            miniFrame=null;
            suggested=assisted?gate.NextTurn():-1;
            picture.Source=Frame(-1,1,suggested);
            int ready=0;
            for(int i=0;i<gate.Count;i++)
            {
                bool on=gate.Matched(i);
                if(on)ready++;
                var b=wheels[i];
                ((TextBlock)b.Content).Text=$"{part} {i+1}   ·   {gate.Label(i)}"+(suggested==i?"   ←":"");
                System.Windows.Automation.AutomationProperties.SetName(b,((TextBlock)b.Content).Text);
                System.Windows.Automation.AutomationProperties.SetAcceleratorKey(b,(i+1).ToString());
                b.Background=Ink(suggested==i?"#85521F":on?"#185043":sky?"#273351":"#602E30");
                b.BorderBrush=Ink(suggested==i?"#FFE68F":on?"#62D3BC":"#576789");
            }
            status.Text=(suggested>=0?$"Нажми {suggested+1}":$"{(sky?"Совпало":"Погашено")}   {ready} / {gate.Count}")+
                $"      ·      За решение +{GateTrial.Reward} м.";
        }
        void Open(bool help)
        {
            if(!story.Unlatch(gate,help))return;
            gameAudio.PlayCue("gate");
            FinishAction((sky?"Сад призм открыт.":"Путь к Жерлу остыл.")+(help?"":$" В тайнике {GateTrial.Reward} медных."));
            SaveJourney();
        }
    }
}
