using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void RunicLesson(RuneBoard board,Gear? weapon=null)
    {
        Sheet(weapon==null?"Урок Сены   ·   Путь искры":"Начертание   ·   "+weapon.Name,
            "Соедини стрелки через 9 плит. Нажатие поворачивает плиту.");
        if(weapon!=null)
        {
            ShowPiece(weapon.Blueprint??"basic");
            Say($"Новая руна +{story.RuneGrade}. Кварц ×{story.ShardCost}. До подтверждения вещь и осколки остаются у тебя.");
        }
        var puzzle=new Grid{Width=336,Height=246,Margin=new Thickness(0,6,0,6)};
        var tiles=new UniformGrid{Rows=3,Columns=3,Width=246,Height=246};
        puzzle.Children.Add(tiles);
        foreach(bool source in new[]{true,false})
            puzzle.Children.Add(new TextBlock{ Text="➜",Foreground=Ink(source?"#83F6E2":"#FFCB77"),FontSize=29,
                HorizontalAlignment=source?HorizontalAlignment.Left:HorizontalAlignment.Right,
                VerticalAlignment=source?VerticalAlignment.Top:VerticalAlignment.Bottom,Margin=new Thickness(4,20,4,20)});
        Options.Children.Add(puzzle);
        var status=new TextBlock{TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,FontSize=16,
            Foreground=Ink("#FFDB91"),Margin=new Thickness(0,4,0,8)};
        Options.Children.Add(status);
        var tileset=new Button[RuneBoard.Count];
        var assistance=new List<Button>();
        var finish=Choice(weapon==null?"Завершить урок   ·   Узнать условия лицензии":"Закрепить узор на оружии",()=>{
            if(!board.Solved)return;
            if(weapon!=null)ApplyInscription(weapon,true);
            else if(story.LearnTracing() || story.Has("rune.lesson"))ConfirmProfession(Chronicle.Runecrafter);
        });
        for(int i=0;i<tileset.Length;i++)
        {
            int cell=i;
            var graphic=new Image{Width=75,Height=75};
            RenderOptions.SetBitmapScalingMode(graphic,BitmapScalingMode.NearestNeighbor);
            var button=new Button{Content=graphic,Margin=new Thickness(1),Padding=new Thickness(1)};
            tileset[i]=button;
            button.Click+=(_,_)=>{
                if(board.Solved)return;
                board.Turn(cell);
                SpinTile(graphic);
                gameAudio.PlayCue(board.Solved ? "resonance":"page");
                Draw();
            };
            tiles.Children.Add(button);
        }
        assistance.Add(Choice("Подсказка   ·   Подсветить следующую плиту",()=>Draw(true)));
        assistance.Add(Choice("Попросить Сену показать решение",()=>{
            board.ShowSolution();
            Draw();
            gameAudio.PlayCue("resonance");
        }));
        Choice("Сбросить узор",()=>{board.Reset();Draw();});
        if(weapon!=null)Choice("К рунам без затрат",()=>RuneWorkshop());
        Back();

        void Draw(bool showHint=false)
        {
            int next=showHint ? board.Hint : -1;
            for(int i=0;i<tileset.Length;i++)
            {
                var button=tileset[i];
                int ports=board.Mask(i);
                bool lit=board.Lit(i);
                ((Image)button.Content).Source=Art($"conduit/{ports}/{lit}",25,25,a=>a.RuneTile(ports,lit));
                button.BorderBrush=Ink(i==next ? "#FFBA4C":lit ? "#69CABA":"#53647A");
                button.Background=button.BorderBrush;
                string description=$"Ряд {1+i/3}, плита {1+i%3}   ·   "+(lit?"светится":"погашена");
                AutomationProperties.SetName(button,description);
                button.ToolTip=description;
            }
            status.Text=board.Solved ? "9 / 9   ·   Путь замкнулся!" :
                next>=0 ? $"Поверни плиту {next%3+1} в ряду {next/3+1}." :
                $"Свет проходит через {board.Progress} из 9 плит";
            finish.Visibility=board.Solved?Visibility.Visible:Visibility.Collapsed;
            foreach(var help in assistance) help.Visibility=board.Solved?Visibility.Collapsed:Visibility.Visible;
        }
        Draw();
    }
}
