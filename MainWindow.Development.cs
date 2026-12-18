using System.Windows;
using System.Windows.Controls;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void TrainHero_Click(object sender,RoutedEventArgs e) => TrainingPanel();

    private void TrainingPanel()=>TrainingTab(0);

    private void TrainingTab(int page,double offset=0,bool manual=false,string result="")
    {
        if(fight!=null) return;
        Sheet($"Развитие   ·   {story.Name}   ·   Уровень {story.Level}");
        var summary=new HudPlate {Height=53,Margin=new Thickness(0,0,8,7)};
        summary.Children.Add(new TextBlock
        {
            Text=$"Свободные очки   {story.Points}     •     "+
                (story.Level>=story.Cap ? "Достигнут предел" : $"Опыт   {story.Experience%80} / 80"),
            Foreground=Ink("#FFE2A3"),FontSize=17,FontWeight=FontWeights.Bold,
            HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center
        });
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
                tab.Background=Ink("#184645");tab.BorderBrush=Ink("#72DFBC");tab.Foreground=Ink("#CFFFF3");
            }
            Options.Children.Remove(tab);
            tabs.Children.Add(tab);
        }
        Options.Children.Add(tabs);
        if(result.Length>0)Say(result);
        if(story.Has("awake") && (story.Points>0 || manual))
        {
            var method=Choice(manual?"Способ   ·   С упражнением   ›   Переключить на обычное изучение":
                "Освоить через упражнение   ·   До +5 энергии за серию",()=>TrainingTab(page,0,!manual));
            method.HorizontalContentAlignment=HorizontalAlignment.Center;
            method.BorderBrush=Ink(manual?"#F2C674":"#79A8AA");
        }
        if(!story.Has("awake")) Say("Сначала пройди испытание Эйры. За каждый уровень ты получаешь одно очко.");
        else if(page==0) Say("Ступени открываются на уровнях 2, 3, 5 и 7. С уровня 6 можно изучить второй приём во вкладке «Тактика». Ремесленные очки учитываются отдельно.");
        else if(page==1) Say("Нажми E для прицеливания и выбери врага. Повторное E отменяет приём без потери хода.");
        else Say("Сбор, торг и скорость открываются на уровнях 3, 5, 8, 12 и 16. Привал экономит энергию на дальних вылазках.");

        void Branch(string id,string name,string detail,System.Windows.Media.ImageSource icon)
        {
            int rank=story.Get(id),max=Chronicle.MaxRank(id);
            var heading=new DockPanel { Margin=new Thickness(2,7,10,2) };
            heading.Children.Add(new Image {Source=icon,Width=39,Height=39,Margin=new Thickness(0,0,12,0)});
            var ticks=new StackPanel { Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center };
            DockPanel.SetDock(ticks,Dock.Right);
            for(int i=0;i<max;i++) ticks.Children.Add(new Border
            {
                Width=25,Height=11,Margin=new Thickness(4,0,0,0),CornerRadius=new CornerRadius(2),
                Background=Ink(i<rank ? "#65E1C1":"#2A3845"),BorderBrush=Ink(i<rank?"#BDFFE5":"#536178"),BorderThickness=new Thickness(1)
            });
            heading.Children.Add(ticks);
            heading.Children.Add(new TextBlock {Text=$"{name}   ·   {id}   {rank}/{max}", TextWrapping=TextWrapping.Wrap,
                FontSize=16,VerticalAlignment=VerticalAlignment.Center,Foreground=Ink("#FCE0A9"),FontWeight=FontWeights.Bold});
            Options.Children.Add(heading);
            Say(detail);
            if(rank==max) return;
            int need=story.StudyLevel(id,rank);
            var button=Choice((manual?"Упражнение":"Улучшить")+$"   ·   {id}   ·   "+
                (story.Level<need ? $"Доступно с уровня {need}" : story.Points==0 ? "Нужно очко" : "1 очко"),()=>{
                    if(manual){SkillDrill(id,page,SheetScroll.VerticalOffset);return;}
                    if(!story.Study(id)) return;
                    gameAudio.PlayCue("resonance");
                    TrainingTab(page,SheetScroll.VerticalOffset);
                },story.CanStudy(id));
            if(button.IsEnabled){button.Background=Ink("#184645");button.BorderBrush=Ink("#5D9C85");}
        }
        if(page==0)
        {
            int rank=story.TechniqueRank;
            string skill=story.Name switch
            {
                "Мечник"=>$"Щит отвечает на {12+4*rank} урона. Каждая ступень даёт +4. С третьей ступени блок снижает входящий урон ещё на 1.",
                "Друид"=>$"Морош бьёт на {story.BearStrike} урона. Каждая ступень даёт +2. С третьей ступени атака Друида достаёт на 4 клетки.",
                _=>$"Крюк наносит {16+4*rank} урона. Каждая ступень даёт +4. С третьей ступени обычная атака достаёт на 5 клеток."
            };
            Branch(story.HeroDiscipline,"Бой",skill,story.Name switch {"Мечник"=>HudArt.Shield,"Друид"=>HudArt.Paw,_=>HudArt.Hook});
            Branch("Стойкость","Здоровье",$"На старте боя {story.BattleHealth} здоровья. Каждая ступень даёт ещё 5.",HudArt.Heart);
            Branch("Выносливость","Путь",$"Запас энергии {story.Energy}/{story.MaxEnergy}. Каждая ступень сразу даёт 10 энергии и поднимает предел на 10.",HudArt.Energy);
        }
        else if(page==1)
        {
            int rank=story.MasterRank;
            string damage=rank==0 ? $"Первый удар после изучения — {story.MasterDamage+4}." : $"Сейчас урон {story.MasterDamage}.";
            Branch(story.Mastery,"Приём E",story.MasterRule+$" {damage} Каждая ступень даёт +4. Между приёмами нужно сделать {story.MasterWait} "+
                (story.MasterWait==1?"ход.":"хода.")+" На III и V ступенях пауза сокращается.",HudArt.Rune);
            Branch("Первый шаг","Манёвр","Каждая ступень даёт по одному ходу в начале боя, когда можно пройти четыре клетки вместо трёх.",HudArt.Steps);
            Branch("Закалка","Защита","Каждая ступень поглощает 2 урона от первого неблокированного удара по герою. Противник всегда наносит хотя бы 1 урон.",HudArt.Armour);
            Branch("Чутьё","Ловушки",$"Шипы наносят тебе и Морошу {story.TrapCost} урона. Каждая ступень снижает его на 3, вплоть до нуля. Для врага урон сохранится.",HudArt.Skull);
        }
        else
        {
            Branch("Сбор","Травничество",$"Ягод с куста {story.GatheringYield}. I — всегда спелая ягода, II и IV — ещё по ягоде. III — гарантированный звездолист, V — вторая спелая ягода.",HudArt.Potion);
            Branch("Торг","Лавки",$"У Миры скидка {story.Discount}%. Ступень даёт ещё 2 п. п., до 25% с учётом репутации и талисмана. С III ступени Мира доплачивает за трофеи.",HudArt.Coins);
            Branch("Следопыт","Путь","Каждая ступень добавляет 0,25 клетки в секунду пешком или верхом под открытым небом.",HudArt.Steps);
            Branch("Привал","Подготовка","Каждая ступень экономит 2 энергии на охоте, дозорной гряде, в затерянной почте, в зале испытаний и походах за печатями. После тяжёлых боёв всё равно нужен сон.",HudArt.Energy);
        }
        Back();
        if(offset>0){SheetScroll.UpdateLayout();SheetScroll.ScrollToVerticalOffset(offset);}
    }
}
