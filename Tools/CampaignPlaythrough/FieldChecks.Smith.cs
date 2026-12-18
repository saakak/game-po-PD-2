#nullable disable
using System.Windows;
using System.Windows.Input;
using System.Reflection;
using LabyrinthOfAncients.Engine;

internal sealed partial class FieldChecks
{
    // Move the isolated frame clock to a specific beat. The regular campaign
    // scenario also plays the apprentice job at real speed, including a miss.
    private void HitBeat(int pass,double fraction=.5)
    {
        var beat=(ForgeBeat)get("rhythm");
        var start=typeof(LabyrinthOfAncients.MainWindow).GetField("rhythmStart",BindingFlags.Instance|BindingFlags.NonPublic);
        start.SetValue(w,System.Diagnostics.Stopwatch.GetTimestamp()/(double)System.Diagnostics.Stopwatch.Frequency-(pass+fraction)*beat.Period);
        call("UpdateBeat");
        KeyPress(Key.Space);
    }

    private void ForgeAndWear()
    {
        Apprentice();
        Go("Тарва · Лавка");Pick("Сырьё и еда");Pick("Янтарь");Pick("Купить ×1");Back();
        Go("Кузница Торна");Pick("Открыть кузницу");
        int cash=State.Coins;
        Pick("Ковать вручную");Shot("forge-hot");HitBeat(0);Shot("forge-bar");
        Pick("Медленный темп");
        Test(((ForgeBeat)get("rhythm")).Hits==1,"tempo preserves work");
        HitBeat(1,.04);Pick("Повторить ритм");KeyPress(Key.Escape);
        Test(State.Coins==cash && State.Get("Железо")==3 && !State.Bag.Any(),"miss / retry / Esc without charge");
        Pick("Ковать вручную");HitBeat(0);HitBeat(1);Shot("forge-edge");HitBeat(2);Shot("forge-finished");
        Test(State.Bag.Single().Name==State.PersonalWeapon && State.Get("Уголь")==3 && State.Get("Железо")==2 &&
            State.Coins==cash-State.ForgeFee,"handmade sword, one material charge");
        Pick("Книга кузнеца");Pick("Оружие");Shot("forge-plans");Pick("Воронёный сплав");Shot("forge-ore");
        Pick("Ковать вручную");HitBeat(0);HitBeat(1);HitBeat(2);Shot("forge-result");
        Test(State.Bag.Count==2 && State.Get("Уголь")==2 && State.Get("Железо")==0 && State.Get("Янтарь")==0 &&
            State.Coins==cash-2*State.ForgeFee && State.Bag.Last().Blueprint=="ore","handmade second design");
        Back();Reload();KeyPress(Key.I);Pick("Надеть   ·   Воронёный");Shot("forge-inventory");Back();
        Test(State.Bag.Single(g=>g.Worn).Blueprint=="ore","actual weapon equipped after save");
        Go("Кузница Торна");Pick("Открыть кузницу");Pick("Купить железо");Pick("Закалить вручную");HitBeat(0);HitBeat(1);HitBeat(2);
        Test(State.Get("Уголь")==3 && State.Bag.Count==2 && State.Bag.Single(g=>g.Worn).Power is 8 or 10,"hand temper and no duplicate");
        Back();Exit();
        foreach(var name in new[]{"Друид","Крюкарь"})
        {
            New(name);
            if(name=="Друид"){Go("Угол героя");Pick("Покормить");}
            Go("Выйти на улицу");Teach();
            Go("Кузница Торна");Pick("Стать учеником");Pick("Разогреть");Pick("Придать форму");Pick("Закалить");
            Pick("Ковать вручную");HitBeat(0);HitBeat(1);HitBeat(2);Shot(State.Name=="Друид"?"forge-sickle":"forge-hook");
            Test(State.Bag.Single().Name==State.PersonalWeapon && State.Get("Уголь")==3,"personal design "+State.Name);
            Back();Exit();
        }
    }
}
