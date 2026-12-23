using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private Button Illustrated(Button button,ImageSource art)
    {
        button.Template=(ControlTemplate)FindResource("IllustratedChoice");
        button.Tag=art;
        return button;
    }

    private TextBlock Line(string value,double size=14,string tint="#FBE8CA",bool bold=false) => new()
    {
        Text=value,TextWrapping=TextWrapping.Wrap,FontSize=size,Foreground=Ink(tint),
        FontWeight=bold ? FontWeights.SemiBold:FontWeights.Normal,
        LineHeight=Math.Ceiling(size*1.36),VerticalAlignment=VerticalAlignment.Center
    };

    private static Image BadgeImage(ImageSource source,int size,bool sprite=false)
    {
        var image=new Image{Source=source,Width=size,Height=size,Stretch=Stretch.Uniform,
            Margin=new Thickness(0,0,10,0),VerticalAlignment=VerticalAlignment.Center};
        RenderOptions.SetBitmapScalingMode(image,sprite?BitmapScalingMode.NearestNeighbor:BitmapScalingMode.HighQuality);
        return image;
    }

    private Border Framed(UIElement inside,string fill="#111E33",string edge="#3B5068",double padding=11) => new()
    {
        Background=Ink(fill),BorderBrush=Ink(edge),BorderThickness=new Thickness(1),
        CornerRadius=new CornerRadius(6),Padding=new Thickness(padding),Child=inside,
        Margin=new Thickness(0,3,7,3)
    };

    private Border Description(ImageSource icon,string title,string body="",bool strong=false,int size=35)
    {
        var grid=new DockPanel();
        grid.Children.Add(BadgeImage(icon,size));
        var lines=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        lines.Children.Add(Line(title,15,strong?"#A1F0DE":"#FFDD9C",true));
        if(body.Length>0)lines.Children.Add(Line(body));
        grid.Children.Add(lines);
        return Framed(grid,strong?"#214A39":"#543430",strong?"#7AB06E":"#A8714F",9);
    }

    private Button PriceTag(Button action,int amount,ImageSource icon,bool reward=false)
    {
        var price=new CurrencyStrip(21,15,true,reward){Value=amount,Margin=new Thickness(7,0,1,0)};
        CurrencyStrip.SetPrice(action,price);
        if(action.Content is TextBlock title)
            System.Windows.Automation.AutomationProperties.SetName(action,title.Text+(reward?"   ·   Получишь ":"   ·   Цена ")+Chronicle.Money(amount));
        return Illustrated(action,icon);
    }

    private void CurrencyCard(string title,int amount,string detail="",bool reward=false)
    {
        var row=new DockPanel();
        var icons=new CurrencyStrip(24,16,compact:reward,reward:reward){Value=amount,Margin=new Thickness(10,0,0,0)};
        DockPanel.SetDock(icons,Dock.Right);
        row.Children.Add(icons);
        var label=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        label.Children.Add(Line(title,15,reward?"#ABF2D8":"#F9DB92",true));
        if(detail.Length!=0)label.Children.Add(Line(detail,14));
        row.Children.Add(label);
        Options.Children.Add(Framed(row,reward?"#214A39":"#543430",reward?"#7AB06E":"#A8714F",9));
    }

    private void Section(string title)
    {
        var strip=new DockPanel {Margin=new Thickness(1,10,8,2)};
        strip.Children.Add(Line(title,15,"#F5D095",true));
        strip.Children.Add(new Border {Background=Ink("#726045"),Height=1,Margin=new Thickness(12,2,0,0)});
        Options.Children.Add(strip);
    }

    private Grid ValueMeter(double actual,double maximum,string label,string color)
    {
        var grid=new Grid {Margin=new Thickness(0,4,0,0)};
        grid.Children.Add(new ProgressBar
        {
            Style=(Style)FindResource("HudMeter"),Foreground=Ink(color),Height=20,
            Maximum=Math.Max(1,maximum),Value=Math.Clamp(actual,0,Math.Max(1,maximum))
        });
        var caption=Line(label,13,"#FFFFFF",true);
        caption.TextAlignment=TextAlignment.Center;
        grid.Children.Add(caption);
        return grid;
    }

    private ImageSource SnackIcon(string food) => food is NorthBank.FishPie or NorthBank.Bun
        ? Art("pastry/"+(food==NorthBank.FishPie),42,30,a=>a.LakePie(food==NorthBank.FishPie))
        : HudArt.Potion;

}
