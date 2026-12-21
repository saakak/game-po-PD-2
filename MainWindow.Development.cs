using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private sealed record SkillRow(string Heading,string Benefit,ImageSource Icon,Brush[] Ticks,string Action);

    private void TrainHero_Click(object sender,RoutedEventArgs e) => TrainingPanel();

    private void TrainingPanel()=>TrainingTab(0);

    private void TrainingTab(int page,double offset=0,bool manual=false,string result="")
    {
        if(fight!=null) return;
        Sheet($"Развитие   ·   {story.Name}   ·   Уровень {story.Level}");
        SheetFrame.MaxWidth=782;
        bool capped=story.Level>=story.Cap;
        var summary=new DockPanel {Margin=new Thickness(4,0,9,7)};
        summary.Children.Add(new Image {Source=HudArt.Rune,Width=25,Height=25,Margin=new Thickness(0,0,8,0)});
        summary.Children.Add(new TextBlock
        {
            Text=$"Свободные очки   {story.Points}", FontWeight=FontWeights.SemiBold,
            Foreground=Ink("#FFDC85"),FontSize=16,VerticalAlignment=VerticalAlignment.Center
        });
        var xp=new TextBlock {Text=capped?"Максимальный уровень":$"Опыт   {story.Experience%80} / 80",
            Foreground=Ink("#FFF1CF"),FontSize=14,VerticalAlignment=VerticalAlignment.Center};
        DockPanel.SetDock(xp,Dock.Right);
        summary.Children.Add(xp);
        summary.Children.Add(new ProgressBar { Style=(Style)FindResource("HudMeter"), Maximum=80,
            Value=capped?80:story.Experience%80, Foreground=Ink("#53BD93"), Height=9,
            Margin=new Thickness(16,0,11,0),VerticalAlignment=VerticalAlignment.Center });
        Options.Children.Add(summary);
        var tabs=new System.Windows.Controls.Primitives.UniformGrid { Rows=1,Columns=3,Margin=new Thickness(0,0,2,6) };
        string[] labels=["Основы","Тактика   ·   E","Путешествия"];
        for(int i=0;i<labels.Length;i++)
        {
            int target=i;
            var tab=Choice(labels[i],()=>TrainingTab(target,0,manual));
            tab.HorizontalContentAlignment=HorizontalAlignment.Center;
            if(target==page)
            {
                tab.Background=Ink("#245E44");tab.BorderBrush=Ink("#8DCA8A");tab.Foreground=Ink("#FFF9DA");
            }
            Options.Children.Remove(tab);
            tabs.Children.Add(tab);
        }
        Options.Children.Add(tabs);
        if(result.Length>0)Options.Children.Add(new TextBlock { Text=result,Foreground=Ink("#A3EDB5"),
            FontSize=14,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(4,0,8,4) });
        if(story.Has("awake") && (story.Points>0 || manual))
        {
            var method=Choice(manual?"Способ   ·   С упражнением   ›   Вернуть обычный":
                "Освоить через упражнение   ·   До +5 энергии",()=>TrainingTab(page,0,!manual));
            method.HorizontalContentAlignment=HorizontalAlignment.Center;
            method.Padding=new Thickness(10,5,10,5);
            method.BorderBrush=Ink(manual?"#F2C674":"#AD7951");
        }
        else if(!story.Has("awake"))Say("Сначала пройди урок Эйры у колодца.");
        else Say("За следующий уровень ты получишь очко развития.");

        void Branch(string id,string benefit,ImageSource icon,string? extra=null)
        {
            int rank=story.Get(id),max=Chronicle.MaxRank(id);
            int need=story.StudyLevel(id,rank);
            string verb=manual?"Упражнение":rank==0 && id==story.Mastery?"Изучить":"Улучшить";
            string cost=rank>=max?"Освоено":!story.Has("awake")?"Урок Эйры":
                story.Level<need?$"С уровня {need}":story.Points==0?"Нет очков":"1 очко";
            bool enabled=story.CanStudy(id);
            var button=Choice((manual?"Упражнение":"Улучшить")+$"   ·   {id}   ·   "+cost,()=>{
                if(manual){SkillDrill(id,page,SheetScroll.VerticalOffset);return;}
                if(!story.Study(id))return;
                gameAudio.PlayCue("resonance");
                TrainingTab(page,SheetScroll.VerticalOffset);
            },enabled);
            string heading=$"{id}   {rank}/{max}";
            var ticks=Enumerable.Range(0,max).Select(i=>Ink(i<rank?"#72D69D":"#94705A")).ToArray();
            button.Tag=new SkillRow(heading,benefit,icon,ticks,enabled?verb+"\n"+cost:cost);
            button.Template=(ControlTemplate)FindResource("DisciplineRow");
            button.Cursor=enabled?System.Windows.Input.Cursors.Hand:System.Windows.Input.Cursors.Arrow;
            System.Windows.Automation.AutomationProperties.SetName(button,$"{heading}. {benefit} "+(enabled?verb+" · ":"")+cost);
            if(extra!=null)
            {
                button.ToolTip=new TextBlock { Text=extra,MaxWidth=350,TextWrapping=TextWrapping.Wrap };
                ToolTipService.SetShowOnDisabled(button,true);
            }
        }
        static string Next(int value,int step,bool complete)=>complete?value.ToString():$"{value} → {value+step}";
        if(page==0)
        {
            int rank=story.TechniqueRank;
            bool full=rank>=Chronicle.MaxRank(story.HeroDiscipline);
            string skill=story.Name switch
            {
                "Мечник"=>$"Ответ щитом   {Next(12+4*rank,4,full)} урона. С III ступени блок поглощает ещё 1 урон.",
                "Друид"=>$"Удар Мороша   {Next(story.BearStrike,2,full)}. С III ступени Друид бьёт на 4 клетки.",
                _=>$"Урон крюка   {Next(16+4*rank,4,full)}. С III ступени выстрел достаёт на 5 клеток."
            };
            Branch(story.HeroDiscipline,skill,story.Name switch {"Мечник"=>HudArt.Shield,"Друид"=>HudArt.Paw,_=>HudArt.Hook});
            Branch("Стойкость","Здоровье в начале боя   "+Next(story.BattleHealth,5,story.Get("Стойкость")>=Chronicle.MaxRank("Стойкость")),HudArt.Heart);
            bool trained=story.Get("Выносливость")>=Chronicle.MaxRank("Выносливость");
            Branch("Выносливость","Максимум энергии   "+Next(story.MaxEnergy,10,trained)+(trained?"":". Сразу получишь 10 энергии."),HudArt.Energy);
        }
        else if(page==1)
        {
            int rank=story.MasterRank;
            string damage=rank==0?$"{story.MasterDamage+4}":Next(story.MasterDamage,4,rank>=Chronicle.MaxRank(story.Mastery));
            string effect=story.Name switch
            {
                "Мечник"=>"Толкает на клетку и прерывает замах.",
                "Друид"=>"Морош атакует с разбега. С III ступени сбивает замах.",
                _=>"Выстрел с отходом на две клетки."
            };
            Branch(story.Mastery,$"E   ·   Урон {damage}. {effect}",HudArt.Rune,
                story.MasterRule+$" Перезарядка в ходах — {story.MasterWait}. На III и V ступенях короче. Повторное E отменяет прицеливание.");
            Branch("Первый шаг","В начале боя можно пройти 4 клетки вместо 3. Одна ступень даёт один такой ход.",HudArt.Steps);
            Branch("Закалка","За каждую ступень на 2 меньше урона от первого удара без блока.",HudArt.Armour,"Минимальный урон — 1.");
            Branch("Чутьё",$"Шипы отнимают {story.TrapCost} здоровья. Каждая ступень снижает урон тебе и Морошу на 3.",HudArt.Skull,
                "Урон можно снизить до нуля. На врагов защита не действует.");
        }
        else
        {
            string gather=story.Get("Сбор") switch {0=>"Гарантия спелой ягоды.",1 or 3=>"Ещё одна ягода.",2=>"Звездолист с каждого куста.",4=>"Вторая спелая ягода.",_=>"Две спелые ягоды и звездолист."};
            Branch("Сбор",$"Ягод с куста   {story.GatheringYield}. {gather}",HudArt.Potion,
                "I — спелая ягода, II и IV — дополнительные ягоды, III — звездолист, V — вторая спелая ягода.");
            Branch("Торг",$"Скидка у Миры {story.Discount}%. С III ступени она доплачивает за трофеи.",HudArt.Coins,
                "За ступень скидка растёт на 2 процентных пункта. Предел с учётом репутации и талисмана — 25%.");
            Branch("Следопыт","За ступень +0,25 клетки в секунду пешком или верхом под открытым небом.",HudArt.Steps);
            Branch("Привал","На 2 энергии меньше за ступень в дальних вылазках. После тяжёлых боёв нужен сон.",HudArt.Energy,
                "Работает на охоте, дозорной гряде, в затерянной почте, в зале испытаний и походах за печатями.");
        }
        Back();
        if(offset>0){SheetScroll.UpdateLayout();SheetScroll.ScrollToVerticalOffset(offset);}
    }
}
