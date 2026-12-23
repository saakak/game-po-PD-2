using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private Border CodexCard(string symbol,string title,string details,string accent,
        ImageSource? image,bool pixelated,Button? action,Func<int,BitmapSource>? poses=null)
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
            if(poses!=null && action!=null && image is BitmapSource frame)
            {
                // Use a whole number of pixels for every enemy. Keep the text
                // aligned and the portrait's box stable during the attack.
                int zoom=frame.PixelWidth>32?2:3;
                badge.Width=frame.PixelWidth*zoom;
                badge.Height=frame.PixelHeight*zoom;
                badge.Margin=new Thickness(0);
                row.Children.Add(new Border{Width=104,Margin=new Thickness(0,0,10,0),Child=badge});
                action.Click+=(_,_)=>ShowCodexAttack(badge,poses);
            }
            else row.Children.Add(badge);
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

    private static void ShowCodexAttack(Image portrait,Func<int,BitmapSource> pose)
    {
        // The base value remains the idle sprite. Replaying replaces the
        // old clock, so a second click cannot leave a permanent windup.
        var sequence=new ObjectAnimationUsingKeyFrames
        {
            Duration=TimeSpan.FromMilliseconds(690),FillBehavior=FillBehavior.Stop
        };
        sequence.KeyFrames.Add(new DiscreteObjectKeyFrame(pose(3),TimeSpan.Zero));
        sequence.KeyFrames.Add(new DiscreteObjectKeyFrame(pose(4),TimeSpan.FromMilliseconds(405)));
        sequence.Freeze();
        portrait.BeginAnimation(Image.SourceProperty,sequence,HandoffBehavior.SnapshotAndReplace);
    }

    private void AddEncyclopediaCard(string symbol,string title,string details,string accent,
        ImageSource? image=null,bool sprite=false,string? cue=null,Func<int,BitmapSource>? poses=null)
    {
        Button? action=null;
        if(cue!=null)
        {
            string verb=poses==null?"Послушать":"Показать атаку со звуком";
            action=new Button{Content=poses==null?"♪   Звук":"▶   Атака",Tag=cue,ToolTip=verb+"   ·   "+title};
            AutomationProperties.SetName(action,verb+" — "+title);
            action.Click+=(_,_)=>gameAudio.PlayCue(cue);
        }
        EncyclopediaContentPanel.Children.Add(CodexCard(symbol,title,details,accent,image,sprite,action,poses));
    }

    private void AddEnemiesToCodex()
    {
        void Entry(string name,string hint,string color,string cue,Func<int,BitmapSource> frame,MobAttack? move=null)
        {
            if(move is {} art)
            {
                hint+="\n◆ "+art.Name+" · "+art.Tip;
            }
            AddEncyclopediaCard("",name,hint,color,frame(0),true,cue,frame);
        }

        for(int i=0;i<=3;i++)
        {
            int depth=i;
            var enemy=CaveEncounter.ChamberEnemy(depth);
            string hint=depth switch
            {
                0=>"Поднял когти — шагни в сторону. Заведи его на шипы.",
                1=>"Сферы бьют на три клетки. Спрячься за опорой.",
                2=>"Поднял кирку — выйди из красного ряда.",
                _=>"На половине здоровья звон расходится крестом. Выйди из обеих полос."
            };
            Entry(enemy.Name+"   ·   "+(depth==0?"Пещера звона":"Штольня, ярус "+depth),
                hint,"#B09AEC",depth==3?"Belfry":enemy.AudioCue("attack"),
                pose=>depth==0?RosterFrame(enemy,pose):MineFrame(depth,pose),depth is 1 or 2?MobAttack.For(enemy.Kind):null);
        }
        foreach(var site in RoadDungeon.All)
        foreach(var floor in site.Rooms)
        {
            var foe=floor.Opponent();
            Entry(foe.Name+"   ·   "+site.Name+" / "+floor.Name,floor.Hint,
                foe.IsBoss?"#FC946A":"#FFD68F",foe.AudioCue("attack"),pose=>RosterFrame(foe,pose),foe.IsBoss?null:MobAttack.For(foe.Kind));
        }
        foreach(var outing in Excursion.Events)
            Entry(outing.Foe+"   ·   "+outing.Name,outing.Advice,"#84CFBB",
                outing.Kind+"-attack",pose=>OutingFrame(outing,pose),outing.Boss?null:MobAttack.For(outing));
        foreach(var kind in Enum.GetValues<SealRoom>().Where(room=>room!=SealRoom.None))
        {
            var seal=SealArena.For(kind);
            Entry(seal.Guardian+"   ·   "+seal.Title,seal.Hint,"#F48685",
                CaveEncounter.SealVoice(kind,0),pose=>VaultFrame(kind,pose));
        }
    }
}
