using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private static GearQuality StockGrade(Commodity g)=>
        g.BuyBack>=20?GearQuality.Epic:g.BuyBack>=7?GearQuality.Rare:GearQuality.Common;

    private StackPanel TrophyFace(Commodity good,int count,int value)
    {
        var face=new StackPanel{VerticalAlignment=VerticalAlignment.Center,ToolTip=good.Use};
        var art=BadgeImage(StockIcon(good.Name),48,true);
        art.Margin=new Thickness(0);
        face.Children.Add(art);
        var name=Line(good.Name+(count==1?"":" ×"+count),14,ShadeOf(StockGrade(good)),true);
        name.TextAlignment=TextAlignment.Center;
        face.Children.Add(name);
        face.Children.Add(new CurrencyStrip(18,14,true){Value=value,HorizontalAlignment=HorizontalAlignment.Center,
            Margin=new Thickness(0,3,0,0)});
        AutomationProperties.SetName(face,good.Name+" ×"+count+"   ·   Выкуп "+Chronicle.Money(value));
        return face;
    }

    // Only the stack won here is shown. The rest of the pack and its resale
    // value are separate from the money already awarded at the gate.
    private void TrophyReceipt(string[] names)
    {
        if(names.Length==0)return;
        Section("Трофеи в рюкзаке   ·   Цена у купца");
        var tray=new UniformGrid{Rows=1,Tag="spoils"};
        foreach(string name in names)
        {
            var good=Chronicle.Goods.Single(g=>g.Name==name);
            var card=Framed(TrophyFace(good,1,story.Sale(good)),"#122137","#3A506A",5);
            card.Tag=name;
            tray.Children.Add(card);
        }
        Options.Children.Add(tray);
    }

    private void SelectTrophies(bool roadside,bool thorn=false)
    {
        void Return(string message="")
        {
            if(roadside)WaysideShop(message);
            else BrowseGoods(true,message,thorn);
        }
        var stock=story.TrophyStock().OrderByDescending(s=>s.Amount).ToArray();
        if(stock.Length==0){Return();return;}
        Sheet((roadside?"Сайра":thorn?"Торн":"Мира")+"   ·   Выкуп трофеев");
        SheetFrame.MaxWidth=866;
        var active=stock.ToHashSet();
        var grid=new UniformGrid{Columns=5,Tag="trade-lots",VerticalAlignment=VerticalAlignment.Top};
        var heading=new DockPanel{Margin=new Thickness(1,0,6,0)};
        var all=new Button{Content=Line("Снять все",14,"#E1EDFF",true),Style=(Style)FindResource("SheetChoice"),
            Padding=new Thickness(8,5,8,5),MinWidth=130,HorizontalContentAlignment=HorizontalAlignment.Center,Tag="mark-lots"};
        DockPanel.SetDock(all,Dock.Right);
        heading.Children.Add(all);
        heading.Children.Add(Line("Продашь только отмеченные трофеи. Сырьё останется."));
        Options.Children.Add(heading);
        Options.Children.Add(new ScrollViewer{Content=grid,MaxHeight=279,Margin=new Thickness(0,6,6,4),
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
        var sell=PriceTag(Choice("Продать выбранное",()=>{
            var lot=active.ToArray();
            if(!(roadside?story.SellOnRoute(lot):thorn?story.SellToThorn(lot):story.SellToMira(lot)))
            {
                Return("Не удалось продать. Проверь трофеи и сумму.");
                return;
            }
            gameAudio.PlayCue("gold");
            Return("Трофеи проданы   ·   +"+Chronicle.Money((int)lot.Sum(s=>s.Amount)));
        }),0,HudArt.Coins,true);
        void Total()
        {
            ((TextBlock)all.Content).Text=active.Count==stock.Length?"Снять все":"Выбрать все";
            long sum=active.Sum(s=>s.Amount);
            sell.IsEnabled=sum>0 && sum+story.Coins<=int.MaxValue;
            int price=(int)Math.Min(int.MaxValue,sum);
            CurrencyStrip.GetPrice(sell)!.Value=price;
            var text=(TextBlock)sell.Content;
            text.Text=active.Count==0?"Выбери трофеи":sum+story.Coins>int.MaxValue?"Уменьши партию":
                "Продать выбранное   ·   "+active.Count+" / "+stock.Length;
            AutomationProperties.SetName(sell,text.Text+"   ·   "+Chronicle.Money(price));
        }
        void ShowSelection(Button tile,bool take)
        {
            var layer=(Grid)tile.Content;
            layer.Children.OfType<TextBlock>().Single().Visibility=take?Visibility.Visible:Visibility.Hidden;
            tile.Background=Ink(take?"#143B3A":"#111B2E");
            tile.BorderBrush=Ink(take?"#6ECFAE":"#465577");
            AutomationProperties.SetItemStatus(tile,take?"На продажу":"Оставить");
        }
        foreach(var stack in stock)
        {
            var layer=new Grid();
            layer.Children.Add(TrophyFace(stack.Good,stack.Count,(int)Math.Min(int.MaxValue,stack.Amount)));
            var mark=Line("✓",19,"#9BFFCE",true);
            mark.VerticalAlignment=VerticalAlignment.Top;
            mark.HorizontalAlignment=HorizontalAlignment.Left;
            layer.Children.Add(mark);
            var tile=new Button{Tag=stack.Good.Name,Content=layer,Style=(Style)FindResource("SheetChoice"),
                HorizontalContentAlignment=HorizontalAlignment.Stretch,Padding=new Thickness(8,5,8,7),Margin=new Thickness(3)};
            AutomationProperties.SetName(tile,stack.Good.Name);
            tile.Click+=(_,_)=>{
                if(!active.Remove(stack))active.Add(stack);
                ShowSelection(tile,active.Contains(stack));
                Total();
            };
            ShowSelection(tile,true);
            grid.Children.Add(tile);
        }
        all.Click+=(_,_)=>{
            bool take=active.Count<stock.Length;
            active.Clear();
            if(take)active.UnionWith(stock);
            foreach(Button button in grid.Children)ShowSelection(button,take);
            Total();
        };
        Total();
        Choice(roadside?"К товарам Сайры":"Назад к списку",()=>Return());
        Back();
    }
}
