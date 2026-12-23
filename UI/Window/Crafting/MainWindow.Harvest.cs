using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void HarvestGame(Action collect,Action cancel)
    {
        Sheet("Бережный сбор","Собери 3 красные ветки со звездой   ·   Бонус +1 ягода");
        int[] kinds=[0,0,0,1,1,1,2,2,2,2];
        Random.Shared.Shuffle(kinds);
        int picked=0;
        var field=new UniformGrid{Rows=2,Columns=5,Width=540,Height=208,HorizontalAlignment=HorizontalAlignment.Center};
        Options.Children.Add(field);
        var message=Line("Собрано   0 / 3",16,"#FFDC9D",true);
        message.Margin=new Thickness(0,8,0,10);
        message.HorizontalAlignment=HorizontalAlignment.Center;
        Options.Children.Add(message);
        var confirm=Illustrated(Choice("Сложить урожай в сумку",()=>{
            if(picked!=3)return;
            picked=-1;collect();
        }),HudArt.Potion);
        confirm.Visibility=Visibility.Collapsed;
        for(int i=0;i<kinds.Length;i++)
        {
            int kind=kinds[i];
            var badge=BadgeImage(Art($"berry/{kind}",36,36,a=>a.BerryBranch(kind,false)),90,true);
            badge.Margin=new Thickness(0);
            var button=new Button{Content=badge,Margin=new Thickness(3),Padding=new Thickness(0),Background=Ink("#203C39")};
            string name=kind switch{0=>"Спелые ягоды со звездой",1=>"Зелёные ягоды с полоской",_=>"Синие ягоды с точкой"};
            button.ToolTip=name;
            AutomationProperties.SetName(button,name);
            button.Click+=(_,_)=>{
                if(!button.IsEnabled || picked is <0 or >=3)return;
                if(kind!=0)
                {
                    message.Text="Дай этой ветке дозреть.   "+picked+" / 3";
                    button.BorderBrush=Ink("#F6A46C");
                    Flutter(badge,false);
                    gameAudio.PlayCue("wood");return;
                }
                picked++;
                button.IsEnabled=false;
                Flutter(badge,true);
                badge.Source=Art("berry/harvested",36,36,a=>a.BerryBranch(0,true));
                gameAudio.PlayCue(picked==3?"resonance":"equip");
                message.Text=picked==3?"3 / 3   ·   Бонус +1 ягода":$"Собрано   {picked} / 3";
                if(picked==3)confirm.Visibility=Visibility.Visible;
            };
            field.Children.Add(button);
        }
        Choice("Вернуться без сбора",cancel);
    }
}
