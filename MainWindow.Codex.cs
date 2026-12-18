using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private Border CodexCard(string symbol,string title,string details,string accent,
        ImageSource? image,bool pixelated,Button? action)
    {
        var row=new DockPanel();
        if(action!=null)
        {
            action.VerticalAlignment=VerticalAlignment.Center;
            action.Margin=new Thickness(13,0,0,0);
            DockPanel.SetDock(action,Dock.Right);
            row.Children.Add(action);
        }
        if(image!=null)
        {
            var badge=BadgeImage(image,pixelated?60:47,pixelated);
            row.Children.Add(badge);
        }
        else
        {
            var label=Line(symbol,symbol.Length>3 ? 15:20,accent,true);
            label.Width=54;
            label.TextAlignment=TextAlignment.Center;
            label.Margin=new Thickness(0,0,10,0);
            row.Children.Add(label);
        }
        var copy=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        copy.Children.Add(Line(title,16,"#FFDE9C",true));
        var body=Line(details,15);
        body.Margin=new Thickness(0,3,0,0);
        copy.Children.Add(body);
        row.Children.Add(copy);
        var card=Framed(row,"#162339","#38516C",11);
        card.BorderThickness=new Thickness(3,0,0,0);
        card.BorderBrush=Ink(accent);
        return card;
    }

    private void AddEncyclopediaCard(string symbol,string title,string details,string accent,
        ImageSource? image=null,bool sprite=false,string? cue=null)
    {
        Button? action=null;
        if(cue!=null)
        {
            action=new Button{Content="♪   Звук",Tag=cue,ToolTip="Послушать   ·   "+title};
            AutomationProperties.SetName(action,"Послушать — "+title);
            action.Click+=(_,_)=>gameAudio.PlayCue(cue);
        }
        EncyclopediaContentPanel.Children.Add(CodexCard(symbol,title,details,accent,image,sprite,action));
    }

    private void AddEnemiesToCodex()
    {
        for(int depth=0;depth<=3;depth++)
        {
            var enemy=CaveEncounter.ChamberEnemy(depth);
            var icon=depth==0 ? Art("walkerFalse",30,25,a=>a.Walker(false)):
                Art($"mine-foe/{depth}/False/False",depth==3?40:32,depth==3?34:28,a=>a.ShaftFoe(depth,false,false));
            AddEncyclopediaCard("",enemy.Name+"   ·   "+(depth==0?"Пещера звона":"Штольня, ярус "+depth),
                depth==3?"Следи за сменой фазы. Отходи от креста перед вторым ударом.":"Дождись замаха и покинь отмеченную клетку. Используй колонны и шипы.",
                "#B09AEC",icon,true,depth==3?"Belfry":enemy.AudioCue("attack"));
        }
        foreach(var site in RoadDungeon.All)
        foreach(var floor in site.Rooms)
        {
            var foe=floor.Opponent();
            AddEncyclopediaCard("",foe.Name+"   ·   "+site.Name+" / "+floor.Name,floor.Hint,
                foe.IsBoss?"#FC946A":"#FFD68F",renderer.Portrait(foe),true,foe.AudioCue("attack"));
        }
        foreach(var outing in Excursion.Events)
            AddEncyclopediaCard("",outing.Foe+"   ·   "+outing.Name,outing.Advice,"#84CFBB",
                Art($"outing-foe/{outing.Id}/False/False",32,30,a=>a.RoadOpponent(outing,false,false)),true,outing.Kind+"-attack");
        foreach(var kind in Enum.GetValues<SealRoom>().Where(room=>room!=SealRoom.None))
        {
            var seal=SealArena.For(kind);
            AddEncyclopediaCard("",seal.Guardian+"   ·   "+seal.Title,seal.Hint,"#F48685",
                Art($"vault-guardian/{kind}/False/False",40,36,a=>a.VaultFoe(kind,false,false)),true,CaveEncounter.SealVoice(kind,0));
        }
    }
}
