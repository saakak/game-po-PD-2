using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private Action<int>? choosePiece;

    private BitmapSource EquipmentPattern(Blueprint plan)=>Art("pattern/"+plan.Id,48,48,
        a=>a.PatternCard(plan.Id,plan.Slot==Chronicle.CoatSlot));

    private void AssemblePattern(Blueprint plan,Action complete,Action back)
    {
        Sheet("Сборка   ·   "+plan.Title,"Повтори образец справа. Выбирай по две детали   ·   Мышь или 1–9");
        bool first=!story.Has("hand."+plan.Id);
        var original=EquipmentPattern(plan);
        var panel=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,
            Margin=new Thickness(0,7,0,9)};
        var grid=new UniformGrid{Columns=3,Rows=3,Height=288,Width=288};
        panel.Children.Add(grid);
        var refColumn=new StackPanel{Margin=new Thickness(30,0,0,0),VerticalAlignment=VerticalAlignment.Center,Width=204};
        refColumn.Children.Add(BadgeImage(original,192,true));
        var status=Line("",16,"#ABEFD4",true);
        status.TextAlignment=TextAlignment.Center;
        status.Margin=new Thickness(0,10,8,2);
        refColumn.Children.Add(status);panel.Children.Add(refColumn);
        Options.Children.Add(panel);
        var tiles=new Button[9];
        var parts=new BitmapSource[9];
        var pictures=new Image[9];
        var numbers=new Border[9];
        int[] order=Enumerable.Range(0,9).ToArray();
        // One cycle ensures that all parts start out of place.
        for(int i=8;i>0;i--)
        {
            int target=Random.Shared.Next(i);
            (order[i],order[target])=(order[target],order[i]);
        }
        int selected=-1,matched=0,moves=0;
        var accept=Choice("Подтвердить сборку"+(first?"   ·   +10 опыта за ручную работу":""),()=>{
            if(matched!=9)return;
            matched=-1;
            complete();
        });
        Button hint=null!;
        hint=Choice("Подсказка   ·   выделить подходящую пару",()=>Draw(true));
        Choice("Вернуться к материалам без затрат",back);
        for(int i=0;i<9;i++)
        {
            int at=i;
            var part=parts[i]=new CroppedBitmap(original,new Int32Rect(i%3*16,i/3*16,16,16));
            part.Freeze();
            var img=pictures[i]=new Image{Width=88,Height=88};
            RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.NearestNeighbor);
            var face=new Grid();
            face.Children.Add(img);
            var marker=numbers[i]=new Border{CornerRadius=new CornerRadius(0,0,5,0),Width=21,Height=21,
                VerticalAlignment=VerticalAlignment.Top,HorizontalAlignment=HorizontalAlignment.Left,
                Child=new TextBlock{Text=(i+1).ToString(),FontSize=14,FontWeight=FontWeights.Bold,
                    Foreground=Brushes.White,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center}};
            face.Children.Add(marker);
            var button=tiles[i]=new Button{Content=face,Margin=new Thickness(1),Padding=new Thickness(0),
                BorderThickness=new Thickness(2),IsTabStop=true};
            button.Click+=(_,_)=>PickPiece(at);
            grid.Children.Add(button);
        }
        choosePiece=PickPiece;
        Draw();
        void PickPiece(int at)
        {
            if(order[at]==at || matched==9 || matched<0)return;
            if(selected==-1)selected=at;
            else
            {
                if(at!=selected)
                {
                    (order[at],order[selected])=(order[selected],order[at]);moves++;
                    SwapPieces(pictures[at],pictures[selected],at,selected);
                    gameAudio.PlayCue(plan.Rune?"resonance":"equip",gain:.55f);
                }
                selected=-1;
            }
            Draw();
        }
        void Draw(bool assist=false)
        {
            matched=Enumerable.Range(0,9).Count(i=>order[i]==i);
            int next=assist && matched<9?Enumerable.Range(0,9).First(i=>order[i]!=i):-1;
            int other=next>=0?Array.IndexOf(order,next):-1;
            if(assist)selected=next;
            for(int i=0;i<9;i++)
            {
                var cell=tiles[i];
                pictures[i].Source=parts[order[i]];
                bool done=order[i]==i;
                numbers[i].Visibility=done?Visibility.Collapsed:Visibility.Visible;
                numbers[i].Background=Ink(i==selected?"#93551E":i==other?"#7936A4":"#142239");
                cell.BorderBrush=Ink(i==selected?"#FFDB85":i==other?"#D3A8FF":done?"#60B98B":"#53647A");
                cell.Background=cell.BorderBrush;
                cell.IsHitTestVisible=cell.IsTabStop=!done;
                AutomationProperties.SetName(cell,$"Часть {i+1}"+(done?" на месте":i==selected?" выбрана":""));
            }
            status.Text=matched==9?$"Готово за {moves} ходов":assist?$"Нажми на часть {other+1}":
                selected>=0?$"Выбрана {selected+1}. Выбери вторую часть.":$"На месте   {matched} / 9";
            accept.Visibility=matched==9?Visibility.Visible:Visibility.Collapsed;
            hint.Visibility=matched==9?Visibility.Collapsed:Visibility.Visible;
            if(matched==9)gameAudio.PlayCue("resonance");
        }
    }
}
