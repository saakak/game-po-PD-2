using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private sealed record SkillSlot(string Key,Button Use,TextBlock Title,TextBlock State,Button? Improve,Border Clock);
    private readonly List<SkillSlot> hotbar=new();
    private HeroBase? hotbarOwner;

    private void BuildSkillSlot(HeroBase hero,string key)
    {
        bool spell=key=="CAST";
        var kind=GetHeroClass(hero);
        string binding=spell ? "R":key;
        var title=new TextBlock { Foreground=Ink("#FFEBBC"),FontSize=14,FontWeight=FontWeights.Bold };
        var state=new TextBlock { FontSize=12,FontWeight=FontWeights.SemiBold };
        var clock=new Border { Background=Ink("#68C7CB"),Height=2,HorizontalAlignment=HorizontalAlignment.Left };
        var body=new StackPanel { Width=133 };
        body.Children.Add(new Viewbox { Child=title,StretchDirection=StretchDirection.DownOnly,HorizontalAlignment=HorizontalAlignment.Left,Height=19 });
        body.Children.Add(state);
        body.Children.Add(clock);
        var use=new Button
        {
            Style=(Style)FindResource("HudCommand"), Tag=SkillIcon(kind,key), Content=body,
            Margin=new Thickness(0), Padding=new Thickness(6,4,6,4),
            ToolTip=GetSkillPreviewDescription(kind,key)
        };
        ToolTipService.SetShowOnDisabled(use,true);
        void Preview() => OpenSkillPreview(kind,key,title.Text,GetSkillPreviewDescription(kind,key));
        if(!spell && hero.Skills[key].IsPassive) use.Click+=(_,_)=>Preview();
        else use.Click+=(_,_)=>ExecuteSkillKey(key);
        Button Side(string icon,string action,string bg,string edge)
        {
            var button=new Button
            {
                Content=icon, ToolTip=action, Width=32, FontWeight=FontWeights.Bold,
                FontSize=icon=="+"?19:13, Margin=new Thickness(3,0,0,0), Padding=new Thickness(0),
                Background=Ink(bg), BorderBrush=Ink(edge), Foreground=Ink("#FFF1CF")
            };
            AutomationProperties.SetName(button,action+" "+binding);
            return button;
        }
        var preview=Side("▶","Пример действия","#21324B","#506582");
        preview.Click+=(_,_)=>Preview();
        var row=new StackPanel { Orientation=Orientation.Horizontal, Margin=new Thickness(7,0,7,0) };
        row.Children.Add(use);
        row.Children.Add(preview);
        Button? upgrade=null;
        if(!spell)
        {
            upgrade=Side("+","Улучшить навык","#155348","#54BC96");
            upgrade.Click+=(_,_)=>OpenUpgradePanel(key);
            row.Children.Add(upgrade);
        }
        SkillsStackPanel.Children.Add(row);
        hotbar.Add(new(key,use,title,state,upgrade,clock));
    }

    private void UpdateSkillsPanel(HeroBase hero)
    {
        // Keep the exact button underneath the pointer during cooldown ticks.
        if(hotbarOwner!=hero)
        {
            hotbarOwner=hero;
            hotbar.Clear();
            SkillsStackPanel.Children.Clear();
            foreach(string key in hero.Skills.Keys) BuildSkillSlot(hero,key);
            if(hero is AbyssOracleHero) BuildSkillSlot(hero,"CAST");
        }
        foreach(var slot in hotbar)
        {
            string key=slot.Key;
            bool spell=key=="CAST";
            var skill=spell ? null:hero.Skills[key];
            int level=spell ? 1:hero.GetSkillLevel(key);
            bool passive=skill?.IsPassive==true;
            double seconds=runManager.Combat.GetRealtimeSkillCooldown(key);
            string label=spell ? GetOracleSpellName(((AbyssOracleHero)hero).GetCurrentSpell()) :
                GetSkillDisplayName(GetHeroClass(hero),key,skill!.Name);
            string binding=spell ? "R":key;
            if(slot.Title.Text!=label)
            {
                slot.Title.Text=label;
                AutomationProperties.SetName(slot.Use,$"{binding} · {label}");
            }
            slot.Use.IsEnabled=passive || level>0 && seconds<=0 &&
                (!runManager.Combat.IsRoomCleared || hero is AbyssOracleHero && !spell);
            string detail=passive ? "Пассивный" : seconds>0 ? $"{seconds:0.0} с" :
                level==0 ? "Не изучен" : slot.Use.IsEnabled ? "Готово":"Вне боя";
            if(slot.Use.IsEnabled && !passive && !hero.Statuses.CanCast)
            {
                slot.Use.IsEnabled=false;
                detail="Под контролем";
            }
            if(slot.Use.IsEnabled && hero is DruidHero druid)
            {
                if(key=="E" && (druid.Bear.IsAlive || druid.Bear.RemainingLives<=0))
                {
                    slot.Use.IsEnabled=false;
                    detail=druid.Bear.IsAlive ? "Зверь жив":"Нет жизней";
                }
                else if(key is "R" or "Q" && !druid.Bear.IsAlive)
                {
                    slot.Use.IsEnabled=false;
                    detail="Зверь пал";
                }
                else if(key=="R") detail=druid.Bear.IsAssaultMode ? "В атаке":"Охрана";
            }
            slot.State.Text=(spell ? "R   ·   " : $"{binding}  ·  {level}/3  ·  ")+detail;
            slot.State.Foreground=Ink(!slot.Use.IsEnabled ? "#FFD39D" : passive ? "#CAC2F5":"#87E1CB");
            slot.Clock.Width=seconds>0 ? 130*Math.Clamp(seconds/Math.Max(1,runManager.Combat.SkillDuration(key)),0,1):0;
            if(slot.Improve!=null)
                slot.Improve.Visibility=hero.SkillPoints>0 && level<3 ? Visibility.Visible:Visibility.Collapsed;
        }
    }
}
