using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private string MineStage => story.Has("mine.paid") ? "Сдан" : !story.Investigating ? "Архив Леты" :
        story.Has("bell.fragment") ? "Вернуть осколок в архив" : $"Пройти штольню   ·   {story.MineProgress} из 3 залов";

    private string MineGoal() => MineObjective(story);
    private static string MineObjective(Chronicle story)
    {
        if(story.Has("bell.fragment")) return "Верни Лете осколок колокола. Архив на Старой площади Велиса.";
        if(story.NeedsRest) return "Отдохни дома в Велисе или на постоялом дворе Тарвы. Пройденные залы сохранятся.";
        return $"Второй голос   ·   Кристальная штольня к северу от моста за Тарвой. Ярус {story.MineProgress+1} из 3.";
    }

    private void MineOrder()
    {
        if(story.Has("mine.paid"))
        {
            Say("Лета · В тишине осколок повторяет последнюю фразу дозора. «Здесь ещё есть живые». Оставь его у себя.");
            return;
        }
        if(story.Has("bell.fragment"))
        {
            Choice("Сверить осколок с записью Леты",()=>{
                if(!story.ReturnFragment()) return;
                Sheet("Второй голос   ·   Завершено","Лета · Эти зарубки совпадают с жетоном. Первый звон шёл снизу, второй был ответом дозора. Кто-то под площадью всё ещё подаёт сигнал.");
                Say("Лета возвращает тебе осколок. Выйди к трещине на Старой площади и прислушайся.");
                CurrencyCard("Награда",Chronicle.MinePay,"Репутация +3   ·   Опыт +80   ·   Развитие +1",true);
                gameAudio.PlayCue("gold");
                Back();
            });
            return;
        }
        Say("Второй голос   ·   "+MineStage);
        Say("Лета · На обороте листа — оттиск колокола. Его обломок отвезли в шахту к северу от моста за Тарвой. Найди осколок и принеси сюда.");
        Say($"Рекомендуется уровень 4 и личное оружие. Подъёмник расходует {Chronicle.MineCost} энергии один раз. За сдачу — {Chronicle.Money(Chronicle.MinePay)}, +3 репутации и очко развития. Срока нет.");
        if(!story.Investigating)
            Choice("Принять поручение «Второй голос»",()=>{
                if(story.TakeMineOrder()) FinishAction(MineGoal());
            });
        else Choice("К Кристальной штольне",()=>Approach("mine"));
    }

    private void Shaft()
    {
        if(story.Has("bell.restored")) LowerLift();
        Say("Кристальная штольня   ·   3 зала   ·   Рекомендуется уровень 4 и личное оружие.");
        Say("В тесных галереях слышно эхо. Берегись удара по ряду и второго звона, который расходится крестом.");
        if(!story.Investigating && !story.Has("mine.paid"))
        {
            Say(story.Has("blade.paid") ? "Чтобы запустить подъёмник, прими поручение «Второй голос» у Леты в Велисе."
                : "Подъёмник опечатан архивом. Сначала выполни заказы «Пропавший дозор» и «Клинок Леты».");
            if(story.Has("blade.paid")) Choice("К Лете в архив",()=>Approach("archive"));
        }
        else if(story.MineProgress==3)
        {
            if(!story.Has("mine.paid")) Say("Осколок у тебя. Вернись к Лете на Старую площадь Велиса.");
            else if(story.NeedsRest) Say("После спуска нужен сон. Отдохни дома или на постоялом дворе.");
            else Choice("Повторить штольню   ·   тренировка без наград и затрат",()=>StartMine(1,true));
        }
        else
        {
            int cost=story.Has("mine.pass") ? 0 : Chronicle.MineCost;
            Say($"Пройдено {story.MineProgress} из 3   •   Энергия {story.Energy}/{story.MaxEnergy}   •   Стоимость {cost}");
            if(story.NeedsRest) Say("Отдохни дома или в Тарве. Путь до открытого яруса сохранится.");
            else BattleChoice($"Пройти в штольню   ·   Зал {story.MineProgress+1} из 3   ·   {cost} энергии",()=>{
                if(!OpenPassage(Passage.Mine))FinishAction("Подойди к арке штольни.");
            });
        }
        if(story.NeedsRest && (story.Investigating || story.Has("mine.paid")))
            Choice(story.Coins>=Chronicle.InnPrice ? "К постоялому двору Тарвы" : "Домой в Велис",()=>
                Approach(story.Coins>=Chronicle.InnPrice ? "inn":"home"));
        Back();
    }

    private void StartMine(int depth,bool practice)
    {
        if(fight!=null || story.Battle!=null || depth is <1 or >3 || story.NeedsRest) return;
        if(practice ? !story.Has("mine.paid") : depth!=story.MineProgress+1 || !story.OpenMine()) return;
        fight=new CaveEncounter(story,depth);
        gameAudio.SetBiome(fight.Ambience,fight.IsKeeper);
        gameAudio.PlayCue("threshold");
        CloseSheet();
        DrawFight();
    }

    private void MineLanding(int depth,bool practice)
    {
        if(depth<3)
        {
            if(!practice && !story.NeedsRest && OpenPassage(Passage.Mine,depth==1?
                "Царапины дозора ведут к старой клети.":"За аркой ждёт Звонарь без имени."))return;
            Sheet("Площадка подъёмника",depth==1 ?
                "На стене царапины дозора. Они ведут вниз, к старой клети." :
                "Под решёткой дрожит медная пыль. За последними вратами ждёт Звонарь без имени.");
            if(!story.NeedsRest) Choice($"Дальше   ·   Ярус {depth+1} из 3   ·   Врагов {1+GuardPlan.For(null,0,depth+1).Length}",()=>StartMine(depth+1,practice));
            else ReturnForHelp("Морош ранен. Ночлег вернёт силы. Подъёмник запомнит ярус, доплаты за спуск не будет.");
            Choice("Выйти на Дорогу рун",CloseSheet);
            return;
        }
        if(practice) { Tell("Тренировка окончена. Дорога открыта.");return; }
        story.Flags.Add("bell.fragment");
        gameAudio.PlayCue("resonance");
        Sheet("Осколок колокола","На металле те же насечки, что на жетоне дозора. Теперь их можно сверить с оттиском в архиве Велиса.");
        var reward=Chronicle.ChamberReward(depth);
        CurrencyCard("За победу над Звонарём",reward.Coins,$"Опыт +{reward.Xp}   ·   Кварц +1",true);
        TrophyReceipt(Treasury.MineBundle);
        Say("Отдохни дома или в Тарве.");
        Choice("Вернуться к Лете",()=>Approach("archive"));
        Back();
    }
}
