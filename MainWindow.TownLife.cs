using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private BitmapImage? townsfolk;
    private BitmapSource PasserFrame(int row,int pose)
    {
        string key=$"town/{row}/{pose}";
        if(quarterSprites.TryGetValue(key,out var sprite))return sprite;
        townsfolk??=new BitmapImage(new Uri("pack://application:,,,/Assets/Visuals/Interface/velis-townsfolk.png"));
        var frame=new CroppedBitmap(townsfolk,new Int32Rect(32*pose,25*row,32,25));
        frame.Freeze();
        return quarterSprites[key]=frame;
    }

    private void HearNeighbour(string id)
    {
        Say(story.NeighbourLine(id));
        story.Add("talk."+id);
        if(id=="mariner")Choice("К шхуне Таль   ·   Переправа в Лиор",()=>Approach("harbour"));
        Back();
    }
}
