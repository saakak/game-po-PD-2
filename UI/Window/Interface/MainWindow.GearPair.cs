using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    // One small card in the selected item's column. Open its partner for
    // comparison, but never equip, repair or buy it on the player's behalf.
    private void PairCard(Panel details,Gear item)
    {
        if(item.Slot is not (Chronicle.CoatSlot or Chronicle.CharmSlot))return;
        var current=story.Pair;
        var after=story.PairWith(item);
        if(!item.Worn && current!=null && current!=after && item.Durability>0 && fight==null)
            details.Children.Add(Line("Пропадёт пара «"+current.Name+"»",14,"#FFAF8A",true));
        if(GearPair.For(item.Blueprint) is not {} pair)return;
        var other=pair.Partner(item.Blueprint!);
        var partner=story.Bag.Where(g=>g.Blueprint==other.Id && g.Slot==other.Slot)
            .OrderByDescending(g=>g.Durability>0).ThenByDescending(g=>g.Worn).ThenByDescending(g=>g.Durability).FirstOrDefault();
        bool active=item.Worn && current==pair;
        bool ready=!active && item.Durability>0 && partner is {Durability:>0} && fight==null;
        string state=active?"✓  ":ready && after==pair?"Надень   ·   ":"Пара   ·   ";
        string tint=active?"#7CF1C6":ready?"#FFDB81":"#F9D0A8";
        var title=Line(state+pair.Name,15,tint,true);
        title.Margin=new Thickness(0,5,0,0);
        title.Tag=active?"pair.active":after==pair?"pair.ready":"pair.preview";
        details.Children.Add(title);
        if(partner==null)
        {
            string source=!story.DesignKnown(other) && other.Requires.Length>0 && !story.Has(other.Requires)?
                Outfitting.Condition(other.Requires):other.Price>0?"Лавка Лиана в Тарве":other.Rune?"Книга рунника":"Книга кузнеца";
            var need=Line("Нужен предмет «"+other.Title+"»",14,"#FFE7BC");
            need.ToolTip=source;
            details.Children.Add(need);
        }
        else
        {
            string name=partner.Durability==0?"Сломано   ·   ":partner.Worn?"✓  ":"";
            var go=BagCommand(name+other.Title,()=>Rucksack(Pocket.Вещи,partner.Id.ToString()));
            var row=new DockPanel();
            row.Children.Add(BadgeImage(DesignArt(other),23,true));
            var caption=(TextBlock)go.Content;
            go.Content=null;
            row.Children.Add(caption);
            go.Content=row;
            go.Tag="pair.partner";
            go.ToolTip="Показать в рюкзаке";
            AutomationProperties.SetName(go,"Открыть в рюкзаке   ·   "+other.Title);
            details.Children.Add(go);
        }
        details.Children.Add(Line(pair.Effect,14,active?"#AAF4D0":"#EFD0B8"));
    }
}
