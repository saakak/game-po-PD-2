using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients.UI;

// Three individually drawn, accessible counters. Prices and inventory use
// exactly the same integer conversion as the compact text in dialogue.
public sealed class CurrencyStrip:StackPanel
{
    private static BitmapSource Token(int value)
    {
        var stamp=new VelisArt(16,16);
        stamp.Coin(value);
        return stamp.Image();
    }
    private static readonly BitmapSource[] Issues=[Token(300),Token(30),Token(1)];
    private static readonly Brush[] Ink=[Brushes.Gold,Brushes.LightCyan,Brushes.PeachPuff];
    private static readonly string[] Titles=["Золото","Серебро","Бронза · медные монеты"];
    private readonly TextBlock[] counts=new TextBlock[3];
    private int shown=-1;
    // A compact price lives next to the action it will actually charge.
    // Wallets keep all three counters. Price labels omit zero denominations.
    public static readonly DependencyProperty PriceProperty=DependencyProperty.RegisterAttached(
        "Price",typeof(CurrencyStrip),typeof(CurrencyStrip),new PropertyMetadata(null));
    public static CurrencyStrip? GetPrice(DependencyObject target)=>(CurrencyStrip?)target.GetValue(PriceProperty);
    public static void SetPrice(DependencyObject target,CurrencyStrip? value)=>target.SetValue(PriceProperty,value);
    private readonly bool compact;
    public CurrencyStrip():this(16,13){}
    internal CurrencyStrip(int diameter,int size,bool compact=false,bool reward=false)
    {
        this.compact=compact;
        Orientation=Orientation.Horizontal;
        VerticalAlignment=VerticalAlignment.Center;
        UseLayoutRounding=true;
        SnapsToDevicePixels=true;
        if(reward)
            Children.Add(new TextBlock{Text="+",FontSize=size+2,FontWeight=FontWeights.Bold,
                VerticalAlignment=VerticalAlignment.Center,Foreground=Brushes.PaleGreen,Margin=new Thickness(0,0,3,0)});
        for(int i=0;i<3;i++)
        {
            var pair=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(i==0?0:diameter/2,0,0,0)};
            var token=new Image{Source=Issues[i],Height=diameter,Width=diameter,VerticalAlignment=VerticalAlignment.Center,
                Margin=new Thickness(0,0,3,0)};
            RenderOptions.SetBitmapScalingMode(token,BitmapScalingMode.NearestNeighbor);
            pair.Children.Add(token);
            counts[i]=new TextBlock{VerticalAlignment=VerticalAlignment.Center,Foreground=Ink[i],
                FontSize=size,FontWeight=FontWeights.SemiBold};
            pair.Children.Add(counts[i]);
            Children.Add(pair);
        }
    }

    public int Value
    {
        get=>shown;
        set
        {
            if(value==shown)return;
            shown=value;
            var (gold,silver,copper)=Chronicle.Split(shown);
            for(int i=0;i<3;i++)
            {
                int amount=i==0?gold:i==1?silver:copper;
                counts[i].Text=amount.ToString();
                var counter=(StackPanel)counts[i].Parent;
                counter.Opacity=amount==0?.62:1;
                if(compact)counter.Visibility=amount>0 || value==0 && i==2?Visibility.Visible:Visibility.Collapsed;
                counter.ToolTip=Titles[i]+"   ·   "+amount+"\nВсего в медных   "+value+"\n1 золотая = 10 серебряных = 300 медных";
                AutomationProperties.SetName(counter,Titles[i]+" "+amount);
            }
            AutomationProperties.SetName(this,Chronicle.Money(value));
        }
    }
}
