using System.Windows;
using System.Windows.Controls;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void College(string result="",int balanced=0,int previous=0)
    {
        Sheet("Ирден   ·   Дом мастеров");
        SheetFrame.MaxWidth=780;
        if(!story.AtCollege)
        {
            Say("Работы принимают в западном куполе Ирдена. Для входа в город нужен ранг D.");
            Back();return;
        }
        if(story.DutyLine("masters") is {} greeting && result.Length==0)Say(greeting);
        if(result.Length>0)Options.Children.Add(Description(HudArt.Forge,"Рута",result,true));
        else Say("Разлом вырвал заклёпки из петель. С них у нас и начинают.");
        if(balanced>0)ShowWeights(previous,balanced,balanced);
        if(story.FieldArtisan)
        {
            Say($"Рута · У тебя уже есть лицензия. {story.Trade} совершенствует ремесло в Тарве. Кузнец и маг-рунник учатся у меня.");
            Choice("Книга мастеров   ·   Путь к наставнику",TradeBook);
            Back();return;
        }
        if(!story.Smith && !story.Runist)
        {
            Say("Начни с урока Торна у кузницы в Велисе.");
            Choice("К Торну",()=>Approach("forge"));Back();return;
        }
        Section(story.Trade+$"   ·   Очки ремесла {story.CraftPoints}   ·   {Chronicle.Money(story.Coins)}");
        if(story.CompletedPractice)Say("Смена завершена. Завтра можно снова помочь в мастерской.");
        else Illustrated(Choice("Практика у весов   ·   +1 очко ремесла за 45 минут",()=>WeighParts()),HudArt.Clock);
        if(story.Smith && !story.Has("smith.license"))
        {
            Say("Клеймо открывает высокую сталь, клёпку и четыре рецепта у Торна. Первая профессия и обычная кузница остаются доступны бесплатно.");
            Illustrated(Choice("Клеймо кузнеца   ·   "+Chronicle.Money(Artisan.Fee),()=>{
                Sheet("Получить личное клеймо?","Рута   ·   На обухе твоего клинка в архиве я увидела знак Торна. Отныне можешь ставить свой.");
                Say($"Разовый взнос {Chronicle.Money(Artisan.Fee)}. Останется {Chronicle.Money(story.Coins-Artisan.Fee)}. Герой, профессия и вложенные очки сохранятся.");
                Choice("Получить клеймо за "+Chronicle.Money(Artisan.Fee),()=>{
                    if(!story.RegisterSmith()){College("Проверь свой кошелёк и заказ Леты.");return;}
                    gameAudio.PlayCue("forge-3");
                    College("Держи клеймо. В книге Торна теперь доступны полушубок, нагрудник и два новых сплава.");
                });
                Choice("Вернуться к Руте",()=>College());
                Back();
            },story.Has("blade.paid") && story.Coins>=Artisan.Fee),HudArt.Forge);
            if(!story.Has("blade.paid"))Say("Сначала выполни заказ «Клинок Леты».");
            if(story.Coins<Artisan.Fee)Say("Не хватает монет. За практику у весов плата не нужна.");
        }
        if(story.ArtisanLicense)
        {
            foreach(var t in Artisan.Talents.Where(t=>t.Rune==story.Runist))
            {
                int n=story.Get(t.Key);
                var icon=t.Rune?HudArt.Rune:HudArt.Forge;
                bool missing=story.Get(t.Basis)==0;
                var text=t.Effect+(missing?$" Сначала изучи «{t.Basis}» у "+(story.Smith?"Торна.":"Сены."):"");
                Options.Children.Add(Description(icon,$"{t.Key}   ·   {n}/3",text,n==3));
                if(!missing && n<3 && story.CraftPoints>0)
                    Choice($"Изучить   ·   {t.Key}   ·   1 очко ремесла",()=>{
                        if(!story.Practice(t.Key))return;
                        gameAudio.PlayCue("resonance");
                        College($"{t.Key}   ·   {story.Get(t.Key)} из 3. "+t.Effect);
                    });
            }
            if(story.CraftPoints==0)Say("За практику или первое изделие II и III ступени получишь очко ремесла.");
            if(story.StitchGrade>0)
                Illustrated(Choice(story.Smith?"Усилить подкладку брони":"Вплести руну в броню или талисман",()=>Stitching()),
                    story.Smith?HudArt.Armour:HudArt.Rune);
        }
        if(story.Smith)Choice("К Торну   ·   Основы и ковка",()=>Approach("forge"));
        Choice("К Сене   ·   Башня рунников",()=>Approach("tutor"));
        Back();
    }

    private void ShowWeights(int from,int load,int target)
    {
        int start=Math.Clamp(target-from,-6,6),end=Math.Clamp(target-load,-6,6);
        var picture=PixelScene(Art($"balance/{load}/{target}/{story.Runist}",216,52,
            a=>a.BalanceBeam(load,target,story.Runist)),648,156);
        if(start==end){if(load!=0)Flutter(picture,true);return;}
        var still=picture.Source;
        int previous=99;
        PlayMini(.43,23,t=>{
            if(t>=1){picture.Source=still;return;}
            int tilt=(int)Math.Round(Math.Clamp(end+(start-end)*Math.Cos(t*6)*Math.Pow(1-t,2),-6,6));
            if(previous==tilt)return;
            previous=tilt;
            var frame=new VelisArt(216,52);
            frame.BalanceBeam(load,target,story.Runist,tilt);
            picture.Source=frame.Image();
        });
    }

    private void WeighParts(int first=-1,string note="",int from=0)
    {
        var marks=story.WorkMarks;
        int goal=story.WorkGoal,load=first<0?0:marks[first];
        Sheet("Практика Руты   ·   Весы",$"Подбери два груза на {goal} мер.   ·   45 мин.   ·   +1 очко ремесла");
        ShowWeights(from,load,goal);
        string line=first<0?"Выбери первый груз":load>=goal?"Сними груз и выбери легче":$"Добавь ещё {goal-load}";
        var feedback=Line(note.Length>0?note:$"{load} / {goal}   ·   {line}",16,"#FFDE97",true);
        feedback.HorizontalAlignment=HorizontalAlignment.Center;
        Options.Children.Add(feedback);
        DeadlineWarning(45);
        for(int i=0;i<marks.Length;i++)
        {
            int pick=i;
            var button=Choice($"Груз {i+1}   ·   Вес {marks[i]}"+(i==first?"   ·   Снять с чаши":""),()=>{
                gameAudio.PlayCue("wood");
                if(first==pick){WeighParts(from:load);return;}
                if(first<0){WeighParts(pick);return;}
                int n=marks[first]+marks[pick];
                if(n!=goal)
                {
                    WeighParts(-1,$"{n} / {goal}   ·   "+(n>goal?"Слишком тяжело":"Слишком легко")+"   ·   Ещё раз",n);
                    return;
                }
                if(story.FinishPractice(first,pick))
                {
                    gameAudio.PlayCue(story.Smith?"forge-2":"resonance");
                    College($"Равновесие!   {marks[first]} + {marks[pick]} = {n}   ·   Ремесло +1",n,load);
                }
                else College("Следующую смену можно взять завтра.");
            });
            if(i==first){button.Background=Ink("#184645");button.BorderBrush=Ink("#72DFBC");}
        }
        Choice("Подсказка",()=>{
            int index=Enumerable.Range(0,marks.Length).First(i=>marks.Where((_,j)=>i!=j).Any(v=>v+marks[i]==story.WorkGoal));
            WeighParts(index,$"Рута   ·   Первый груз уже на чаше. Добавь ещё {goal-marks[index]}.",load);
        });
        Choice("Вернуться к Руте",()=>College());
        Back();
    }

    private void Stitching(string result="")
    {
        Sheet(story.Smith?"Подкладка у Руты":"Рунная вязь у Руты");
        if(result!="") Options.Children.Add(Description(HudArt.Armour,"Работа готова",result,true));
        if(!story.Smith)PolishOptions(()=>Stitching(),true);
        var ready=story.Bag.Where(story.StitchCandidate).ToArray();
        Say($"Расход   ·   {story.StitchSupply} ×{story.StitchUnits}. В сумке {story.Get(story.StitchSupply)}. Успех 100%. После улучшения изделие нельзя разобрать на детали.");
        Say(story.Smith?"Подкладка остаётся при смене ремесла. Её можно сочетать с вязью.":
            "Броня даёт здоровье, талисман увеличивает предел энергии. Сон заполняет новый запас.");
        if(ready.Length==0)Say(story.Smith?"Нужна исправная броня без подкладки этого уровня.":"Нужна исправная броня или талисман без вязи этого уровня.");
        foreach(var item in ready)
        {
            string label=story.Smith?"Подкладка":item.Slot==Chronicle.CoatSlot?"Вязь брони":"Вязь талисмана";
            int before=story.Smith?item.Lining:item.Rune;
            int coefficient=story.Smith || item.Slot==Chronicle.CharmSlot?3:2;
            string bonus=$"{label}   ·   +{before*coefficient} → +{story.StitchGrade*coefficient} "+
                (item.Slot==Chronicle.CoatSlot?"здоровья":"энергии");
            Illustrated(Choice(GearName(item)+(item.Worn?"   ·   Надето":"")+"\n"+bonus,()=>{
                if(!story.Stitch(item)){College("Заказ не принят. Проверь вещь и запасы.");return;}
                gameAudio.PlayCue(story.Smith?"forge-3":"resonance");
                Stitching(GearName(item)+"\n"+GearEffect(item));
            },story.Get(story.StitchSupply)>=story.StitchUnits),GearIcon(item.Slot));
        }
        if(story.Get(story.StitchSupply)<story.StitchUnits)
            Say(story.Smith?"Железо продаёт Торн в Велисе.":"Кварц продаёт Сена в башне рунников.");
        Choice("Вернуться к Руте",()=>College());
        Back();
    }
}
