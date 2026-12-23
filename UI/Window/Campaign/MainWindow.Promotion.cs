using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private int shownLevel;
    private double levelAt=double.NegativeInfinity;
    private Border? levelFlag;
    private object? promotionBattle;
    private string? promotionRegion;
    private readonly List<Polygon> fireflies=new();

    private void ResetPromotion()
    {
        shownLevel=story.Level;
        levelAt=double.NegativeInfinity;
        ClearPromotion();
    }
    private void ClearPromotion()
    {
        Promotion.Children.Clear();
        promotionBattle=null;promotionRegion=null;
        levelFlag=null;fireflies.Clear();
    }
    private void UpdatePromotion()
    {
        bool reading=Shade.IsVisible && !Speech.IsVisible;
        if(story.Level>shownLevel && !reading && WorldFrame.ActualWidth>0)
        {
            int earned=story.Level-shownLevel;
            ResetPromotion();
            levelAt=Seconds;
            promotionBattle=fight;promotionRegion=story.Region;
            levelFlag=Framed(Line($"Уровень {story.Level}    +{earned} {(earned==1?"очко":earned<5?"очка":"очков")}",17,"#FFF1AB",true),
                "#F51B3440","#FFCA60",7);
            Promotion.Children.Add(levelFlag);
            levelFlag.Measure(new Size(400,60));
            for(int i=0;i<16;i++)
            {
                double d=i%3==0?3:2;
                var star=new Polygon{Fill=Ink(i%3==0?"#FFB53E":i%3==1?"#FFFADA":"#7BFED0"),
                    Points=new PointCollection([new(-d,-3*d),new(d,-3*d),new(d,-d),new(3*d,-d),new(3*d,d),
                        new(d,d),new(d,3*d),new(-d,3*d),new(-d,d),new(-3*d,d),new(-3*d,-d),new(-d,-d)])};
                Promotion.Children.Add(star);fireflies.Add(star);
            }
            gameAudio.PlayCue("resonance",gain:.84f);
        }
        if(levelFlag==null)return;
        double age=Seconds-levelAt;
        if(age>2.35 || reading || promotionBattle!=fight || promotionRegion!=story.Region){ClearPromotion();return;}
        Point centre=fight==null?ToFrame(Screen(story.X,story.Y)):Arena(fight.Player);
        double h=WorldFrame.ActualHeight,w=WorldFrame.ActualWidth;
        centre.X=Math.Clamp(centre.X,0,w);
        centre.Y=Math.Clamp(centre.Y,0,h);
        double rise=1-Math.Pow(1-Math.Min(1,age*2.7),3);
        double alpha=Math.Clamp((2.35-age)*3,0,1);
        Promotion.Opacity=alpha;
        double y=Math.Max(4,centre.Y-110-29*rise);
        double x=centre.X-levelFlag.DesiredSize.Width*.5;
        if(PlacePrompt.IsVisible && Math.Abs(Canvas.GetTop(PlacePrompt)-y)<46)
            y=Math.Max(4,Canvas.GetTop(PlacePrompt)-52);
        Canvas.SetTop(levelFlag,Math.Round(y));
        Canvas.SetLeft(levelFlag,Math.Clamp(Math.Round(x),0,Math.Max(0,w-levelFlag.DesiredSize.Width)));
        for(int i=0;i<fireflies.Count;i++)
        {
            var spark=fireflies[i];
            double t=Math.Clamp((age-i%4*.09)/(1.13+i%3*.19),0,1);
            double angle=i*Math.PI/8;
            double radius=20+42*(1-Math.Pow(1-t,4));
            spark.Opacity=Math.Sin(t*Math.PI);
            Canvas.SetLeft(spark,Math.Round(centre.X+radius*Math.Cos(angle)));
            Canvas.SetTop(spark,Math.Round(centre.Y+radius*.32*Math.Sin(angle)-t*(60+i%5*11)));
        }
    }
}
