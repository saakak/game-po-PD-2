using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private Button BagCommand(string label,Action onClick,bool accent=false)
    {
        var b=new Button{Content=Line(label,14,accent?"#CFFFF1":"#FFEAC6",true),Style=(Style)FindResource("SheetChoice"),
            Padding=new Thickness(5,6,5,6),Margin=new Thickness(2),MinHeight=36};
        if(accent){b.Background=Ink("#235842");b.BorderBrush=Ink("#8AD68A");}
        AutomationProperties.SetName(b,label);
        b.Click+=(_,_)=>{onClick();SaveJourney();};
        return b;
    }

    private UniformGrid EquipmentRow(List<PackEntry> entries)
    {
        var row=new UniformGrid{Rows=1,Columns=3,Margin=new Thickness(0,6,0,1)};
        foreach(string slot in new[]{Chronicle.WeaponSlot,Chronicle.CoatSlot,Chronicle.CharmSlot})
        {
            var owned=entries.FirstOrDefault(e=>e.Piece is {Worn:true} g && g.Slot==slot);
            if(owned==null && slot==Chronicle.WeaponSlot)owned=entries.First(e=>e.Key=="base");
            var target=owned??entries.FirstOrDefault(e=>e.Piece?.Slot==slot);
            bool broken=owned?.Piece?.Durability==0;
            var layer=new Grid();
            var badge=BadgeImage(owned?.Icon??GearIcon(slot),38,owned!=null);
            badge.Margin=new Thickness(0,0,0,4);badge.Opacity=owned==null ? .32 : broken ? .65 : 1;
            layer.Children.Add(badge);
            if(owned?.Piece is {Slot:not Chronicle.CharmSlot} item)
            {
                var wear=new UniformGrid{Rows=1,Columns=12,Height=4,VerticalAlignment=VerticalAlignment.Bottom};
                string filled=item.Durability<=3?"#FF8066":item.Durability<=6?"#FFD378":"#52D9B3";
                for(int i=0;i<12;i++)
                    wear.Children.Add(new Border{Background=Ink(i<item.Durability?filled:"#415065"),Margin=new Thickness(0,0,1,0)});
                layer.Children.Add(wear);
                if(broken)
                {
                    var mark=Line("!",18,"#FF8973",true);
                    mark.HorizontalAlignment=HorizontalAlignment.Right;layer.Children.Add(mark);
                }
            }
            string hint=slot+"   ·   "+(owned?.Name??"Нет")+
                (owned!=null?"\n"+owned.Hint:target!=null?"\nВыбрать в рюкзаке":"");
            if(target==null)
            {
                row.Children.Add(new Border{Child=layer,Margin=new Thickness(2),CornerRadius=new CornerRadius(5),
                    BorderBrush=Ink("#8E6046"),BorderThickness=new Thickness(1),ToolTip=hint});
                continue;
            }
            var b=new Button{Style=(Style)FindResource("SheetChoice"),Content=layer,Margin=new Thickness(2),Height=50,
                VerticalContentAlignment=VerticalAlignment.Stretch,HorizontalContentAlignment=HorizontalAlignment.Stretch,
                Padding=new Thickness(3),BorderBrush=Ink(broken?"#FF7259":owned==null?"#916447":ShadeOf(owned.Grade)),
                ToolTip=hint,Tag="equipped"};
            AutomationProperties.SetName(b,"Ячейка   ·   "+slot);
            b.Click+=(_,_)=>{gameAudio.PlayCue("page",gain:.55f);Rucksack(Pocket.Вещи,target.Key);};
            row.Children.Add(b);
        }
        return row;
    }

    private StackPanel TravellerCard(List<PackEntry> entries)
    {
        var card=new StackPanel();
        var summary=new DockPanel();
        summary.Children.Add(BadgeImage(EquippedPortrait(),62,true));
        var level=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        level.Children.Add(Line(story.Name,18,"#FFE3A0",true));
        level.Children.Add(Line($"Ур. {story.Level}     Ранг {story.Badge}",15));
        level.Children.Add(Line(story.Trade=="Нет"?"Без ремесла":story.Trade,14,"#7DDBC9"));
        summary.Children.Add(level);card.Children.Add(summary);
        int hp=fight?.State.Hp??story.JourneyHealth,maximum=fight?.State.MaxHealth??story.BattleHealth;
        card.Children.Add(ValueMeter(hp,maximum,$"Здоровье  {hp}/{maximum}","#AA364D"));
        card.Children.Add(ValueMeter(story.Energy,story.MaxEnergy,$"Энергия  {story.Energy}/{story.MaxEnergy}","#126C67"));
        bool maxed=story.Level>=story.Cap;
        card.Children.Add(ValueMeter(maxed?80:story.Experience%80,80,maxed?"Предел уровня":$"Опыт  {story.Experience%80}/80","#8C6431"));
        card.Children.Add(EquipmentRow(entries));
        if(story.Pair is {} pair)
        {
            var label=Line("◆  "+pair.Name,14,"#7CF1C6",true);
            label.HorizontalAlignment=HorizontalAlignment.Center;
            label.ToolTip=pair.Effect;
            label.Tag="pair.worn";
            card.Children.Add(label);
        }
        void Row(ImageSource icon,string text,string tint="#E7EAF7")
        {
            var row=new DockPanel{Margin=new Thickness(2,4,0,0)};
            row.Children.Add(BadgeImage(icon,23));row.Children.Add(Line(text,15,tint,true));card.Children.Add(row);
        }
        Row(HudArt.Sword,$"Урон   {story.BasicDamage}");
        Row(HudArt.Crown,$"Репутация   {story.Reputation:+#;-#;0}");
        card.Children.Add(new CurrencyStrip(24,16){Value=story.Coins,Margin=new Thickness(3,7,0,2)});
        if(story.Name=="Друид")
        {
            var (width,height)=VelisArt.BearSize(story.BearStage);
            Row(Art($"morosh/{story.BearStage}/0",width,height,a=>a.Morosh(story.BearStage,0)),
                $"Морош   {story.BearHp}/{story.BearMax}","#F5BC82");
            card.Children[^1].SetValue(ToolTipProperty,$"{story.BearTitle}   ·   Стадия {story.BearStage+1} из 4");
        }
        if(fight==null)
        {
            card.Children.Add(new Border{Height=5});
            if(LocalBuyer() is {} buyer)
            {
                var sell=BagCommand(buyer=="forge"?"Продать   ·   Торн в Велисе":"Продать   ·   Мира в Тарве",()=>FindBuyer(buyer),true);
                sell.ToolTip="Подойти к покупателю. Вещи останутся у тебя до подтверждения.";
                card.Children.Add(sell);
            }
            else if(story.InPassage && story.Hall?.Shop(story)==true)
                card.Children.Add(BagCommand("К торговке Сайре",()=>Approach("hall.shop"),true));
            card.Children.Add(BagCommand($"Развитие героя   +{story.Points}",TrainingPanel,story.Points>0));
            card.Children.Add(BagCommand("Заслуги гильдии",()=>GuildLedger(true)));
            card.Children.Add(BagCommand("Книга мастеров   +"+story.CraftPoints,TradeBook));
        }
        else card.Children.Add(Line("Сменить вещи можно после боя.",14,"#E1C392"));
        return card;
    }

    private void GearNumbers(Panel details,GearStats change,bool comparing)
    {
        if(change==default)return;
        if(comparing)details.Children.Add(Line("При замене",13,"#B9C9DA"));
        var line=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,1,0,4),
            Tag=comparing?"comparison":"bonuses"};
        void Add(string label,ImageSource icon,int amount)
        {
            if(amount==0)return;
            var chip=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,9,0)};
            var badge=BadgeImage(icon,19);
            badge.Margin=new Thickness(0,0,3,0);
            string delta=amount.ToString("+#;-#;0");
            chip.Children.Add(badge);
            chip.Children.Add(Line(delta,15,comparing?amount>0?"#84E5B9":"#FFAA88":"#FFE9B3",true));
            string text=label+" "+delta+(comparing?" при замене":" от предмета");
            chip.ToolTip=text;
            AutomationProperties.SetName(chip,text);
            line.Children.Add(chip);
        }
        Add("Урон",HudArt.Sword,change.Attack);
        Add("Здоровье",HudArt.Heart,change.Health);
        Add("Максимум энергии",HudArt.Energy,change.Energy);
        details.Children.Add(line);
    }

    private void OpenPack()=>Rucksack(Pocket.Все,story.WornForRepair?.Id.ToString());
    private void Rucksack(Pocket filter,string? selected)
    {
        Sheet("Инвентарь");
        SheetFrame.MaxWidth=1044;
        var things=PackEntries().ToList();
        var root=new Grid{Tag="rucksack",MinHeight=404};
        root.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(252)});
        root.ColumnDefinitions.Add(new ColumnDefinition());
        root.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(262)});
        Options.Children.Add(root);
        root.Children.Add(Framed(TravellerCard(things),"#4B2D2A","#BC8757",12));
        var centre=new DockPanel{Margin=new Thickness(4,4,10,5)};
        Grid.SetColumn(centre,1);root.Children.Add(centre);
        var tabs=new UniformGrid{Rows=1,Margin=new Thickness(0,0,0,8)};
        DockPanel.SetDock(tabs,Dock.Top);centre.Children.Add(tabs);
        var details=new StackPanel();
        var side=Framed(details,"#4B2C2B","#B47B4B",13);
        Grid.SetColumn(side,2);root.Children.Add(side);
        var cells=new UniformGrid{Columns=5,VerticalAlignment=VerticalAlignment.Top};
        var pane=new ScrollViewer{Content=cells,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxHeight=364};
        var summary=Line("",14,"#F2CA9D");
        summary.Margin=new Thickness(3,8,2,2);
        var footer=new StackPanel{Orientation=Orientation.Horizontal};
        footer.Children.Add(summary);
        DockPanel.SetDock(footer,Dock.Bottom);centre.Children.Add(footer);
        centre.Children.Add(pane);
        Back();
        var tileButtons=new Dictionary<PackEntry,Button>();
        void Mark(PackEntry? entry)
        {
            foreach(var (data,tile) in tileButtons)
            {
                bool on=entry==data;
                tile.BorderThickness=new Thickness(on?3:1);
                tile.BorderBrush=Ink(on?"#FFECA6":ShadeOf(data.Grade));
                tile.Background=Ink(on?"#764733":data.Worn?"#214937":data.Grade switch {
                    GearQuality.Epic=>"#312B4E",GearQuality.Legendary=>"#4E3327",GearQuality.Rare=>"#173A53",_=>"#553432"});
            }
            details.Children.Clear();
            if(entry==null)
            {
                details.Children.Add(Line("Здесь пока пусто",17,"#FAD590",true));return;
            }
            var item=entry.Piece;
            string tint=ShadeOf(entry.Grade);
            side.BorderBrush=Ink(tint);
            int iconSize=item==null?108:GearPair.For(item.Blueprint)==null?88:64;
            var icon=BadgeImage(entry.Icon,iconSize,entry.Icon.Width<120);icon.Margin=new Thickness(0,0,0,6);
            details.Children.Add(icon);
            var title=Line(entry.Name,18,"#FFE3A3",true);title.TextAlignment=TextAlignment.Center;
            details.Children.Add(title);
            string kind=entry.Group==Pocket.Задачи?"По заданию":QualityName(entry.Grade);
            string type=item?.Slot??(entry.Key=="base"?Chronicle.WeaponSlot:entry.Count>1?"×"+entry.Count:"");
            var tag=Line(kind+(type!=""?"   ·   "+type:""),14,tint,true);tag.TextAlignment=TextAlignment.Center;
            tag.Margin=new Thickness(0,3,0,8);details.Children.Add(tag);
            if(item is {Durability:>0})
            {
                GearNumbers(details,GearStats.Of(item),false);
                if(Outfitting.Profile(item)?.Extra is {Length:>0} passive)details.Children.Add(Line(passive,14));
                if(item.Slot!=Chronicle.CharmSlot)
                {
                    var durability=ValueMeter(item.Durability,12,$"Прочность  {item.Durability}/12",
                        item.Durability<=3?"#AA4442":item.Durability<=6?"#986334":"#216761");
                    durability.ToolTip=entry.Hint;
                    details.Children.Add(durability);
                }
                var traits=new List<string>();
                if(item.Slot==Chronicle.WeaponSlot && item.AllowsHeat)traits.Add(item.Power>=story.HeatLimit(item)?"Закалено":"Закалка");
                if(item.Slot==Chronicle.CoatSlot && item.AllowsHeat)traits.Add("Подкладка"+(item.Lining>0?" "+item.Lining:""));
                if(item.AllowsRune)traits.Add(item.Rune>0?"Руна "+item.Rune:"Место для руны");
                var tip=Line(traits.Count>0?string.Join("   ·   ",traits):"Без улучшений",14,tint);
                tip.Margin=new Thickness(0,6,0,3);tip.ToolTip=entry.Hint;details.Children.Add(tip);
                if(!item.Worn)GearNumbers(details,story.CompareWithWorn(item),true);
            }
            else details.Children.Add(Line(entry.Hint,15));
            if(item is {Durability:0})details.Children.Add(Line("Сломано",14,"#FF8973",true));
            else if(entry.Worn)details.Children.Add(Line(entry.Piece==null && entry.Key!="base"?"Активно":"Надето",14,"#6DDCC3",true));
            if(item!=null)PairCard(details,item);
            if(fight==null && item is {Durability:>0} && story.WouldLoseLastHp(item))
                details.Children.Add(Line(story.VitalGearHelp,14,"#FFBC8F",true));
            if(entry.Use!=null)
            {
                var apply=BagCommand(entry.Action,()=>{
                    if(!entry.Use())return;
                    gameAudio.PlayCue(entry.Sound);
                    Rucksack(filter,entry.Key);
                },true);
                apply.Tag="use";
                AutomationProperties.SetName(apply,entry.Action+"   ·   "+entry.Name);
                apply.Margin=new Thickness(0,12,0,0);
                details.Children.Add(apply);
            }
            if(fight==null && item is {Durability:<12,Slot:Chronicle.WeaponSlot or Chronicle.CoatSlot} && story.Get(Chronicle.RepairKit)>0)
                details.Children.Add(BagCommand($"Ремкомплект   ·   {item.Durability} → {Math.Min(12,item.Durability+6)} / 12",()=>{
                    if(!story.MendOnRoad(item))return;
                    gameAudio.PlayCue("forge-2");Rucksack(filter,entry.Key);
                }));
            if(fight==null && entry.Group==Pocket.Задачи)
                details.Children.Add(BagCommand("Журнал заданий",OpenJournal));

            // Use the same price as the counter. Saira trades in trophies only.
            var stock=entry.Group is Pocket.Сырьё or Pocket.Трофеи or Pocket.Запас
                ? Chronicle.Goods.FirstOrDefault(g=>g.Name==entry.Key) : null;
            int price=item!=null?story.GearBid(item):stock!=null?story.Sale(stock):0;
            if(price>0)
            {
                bool whole=entry.Group==Pocket.Трофеи && entry.Count>1;
                int value=whole?(int)Math.Min(int.MaxValue,(long)price*entry.Count):price;
                var quote=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,7,0,1)};
                quote.Children.Add(Line(whole?"За всё   ×"+entry.Count:entry.Count>1?"За 1 шт.":"Выкуп",14,"#EFDBA8",true));
                quote.Children.Add(new CurrencyStrip(21,15,true){Tag="sale.bid",Value=value,Margin=new Thickness(9,0,0,0)});
                details.Children.Add(quote);
                string buyer=fight!=null?"Продажа после боя":
                    entry.Group==Pocket.Трофеи && story.Hall?.Shop(story)==true?"Покупатель   ·   Сайра":
                    "Торн в Велисе, Мира в Тарве";
                details.Children.Add(Line(buyer,14));
            }
        }
        foreach(var tab in Enum.GetValues<Pocket>())
        {
            var b=BagCommand(tab.ToString(),()=>Rucksack(tab,null),tab==filter);
            b.ToolTip=tab==Pocket.Все?"Все предметы":tab+"   ·   "+things.Count(t=>t.Group==tab);
            tabs.Children.Add(b);
        }
        foreach(var entry in things.Where(t=>filter==Pocket.Все || filter==t.Group))
        {
            var layer=new Grid();
            var icon=BadgeImage(entry.Icon,52,entry.Icon.Width<120);icon.Margin=new Thickness(0);
            layer.Children.Add(icon);
            void Stamp(string value,HorizontalAlignment align,string color)
            {
                var t=Line(value,13,color,true);t.TextWrapping=TextWrapping.NoWrap;
                layer.Children.Add(new Border{Child=t,Background=Ink("#EA422331"),Padding=new Thickness(4,0,4,0),
                    CornerRadius=new CornerRadius(3),VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=align});
            }
            if(entry.Worn && entry.Piece?.Durability!=0)Stamp("✓",HorizontalAlignment.Left,"#6BF8C7");
            if(entry.Count>1)Stamp("×"+entry.Count,HorizontalAlignment.Right,"#FFEABB");
            if(entry.Piece?.Durability==0)Stamp("!",HorizontalAlignment.Right,"#FF8A71");
            else if(entry.Piece is {Durability:<=3,Slot:not Chronicle.CharmSlot} worn)
                Stamp(worn.Durability+"/12",HorizontalAlignment.Right,"#FFB36A");
            var b=new Button{Content=layer,Style=(Style)FindResource("SheetChoice"),Tag="pocket",
                ToolTip=entry.Name+"   ·   "+entry.Hint,Padding=new Thickness(2),Height=76,Margin=new Thickness(3),
                HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Stretch};
            string name=entry.Action.Length==0?entry.Name:entry.Action+"   ·   "+entry.Name;
            AutomationProperties.SetName(b,name);
            b.Click+=(_,_)=>{Mark(entry);gameAudio.PlayCue("page",gain:.55f);};
            tileButtons.Add(entry,b);
            cells.Children.Add(b);
        }
        summary.Text=$"{filter}    ·    {tileButtons.Count}"+(story.Has("spent")?"     ·     Нужен сон":"");
        if(filter==Pocket.Трофеи && tileButtons.Count>0)
        {
            var resale=new CurrencyStrip(18,14,true){Value=story.TrophyPurse(),Margin=new Thickness(7,6,0,0)};
            summary.Text="За все трофеи";
            footer.Children.Add(resale);
        }
        var current=tileButtons.Keys.FirstOrDefault(e=>e.Key==selected)??tileButtons.Keys.FirstOrDefault();
        Mark(current);
        if(current!=null && selected!=null)
        {
            var focus=tileButtons[current];
            focus.Loaded+=(_,_)=>focus.BringIntoView();
        }
    }
}
