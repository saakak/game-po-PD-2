#nullable disable
using System.Windows;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

internal sealed partial class FieldChecks
{
    private void Tile(GridPosition at){call("SelectCell",call("Arena",at));tick(2);}
    private void ClearExcursion(EncounterId kind,string site,string action,bool retreat=false)
    {
        var spec=Excursion.ById(kind);
        Go(site);
        int start=State.Energy,coins=State.Coins,price=State.EntryPrice(spec);
        Pick(action);
        Test(Combat?.Trip?.Id==kind && State.Energy==start-price,"entered "+kind);
        if(State.Name=="Мечник")Shot("roads-"+kind);
        if(retreat)
        {
            call("ActionButton_Click",null,new RoutedEventArgs());tick(2);
            Reload();Test(Combat==null && State.Coins==coins && !State.Closed(spec),"retreat");
            Go(site);Pick(action);
            Test(Combat?.Trip?.Id==kind && State.Energy==start-price,"same ticket after retreat");
        }
        bool restored=false,sawPhase=false;
        for(int i=0;i<80 && Combat!=null && !Combat.Won;i++)
        {
            var f=Combat;
            if(f.State.Strike.HasValue && !restored)
            {
                var cell=f.State.Strike.Value;
                var shape=f.State.StrikePattern;
                var dodge=f.TrialDodge();
                if(State.Name=="Мечник")Shot("roads-threat-"+kind);
                Reload();f=Combat;restored=true;
                Test(f.State.Trip==kind && f.State.Strike==cell && f.State.StrikePattern==shape && f.Marked(cell),"restored threat "+kind);
                if(kind==EncounterId.Challenge && State.Name=="Мечник")
                {
                    Test(dodge.HasValue && dodge==f.TrialDodge() && !f.Marked(dodge.Value),"safe rune tile after load");
                    int before=f.State.EnemyHp,echo=f.TrialEcho;
                    Tile(dodge.Value);
                    Test(f.Result==StrikeResult.Miss && before-f.State.EnemyHp==echo && echo>0 && f.Feedback.Contains("Эхо рун"),"rune dodge reflected the stored strike");
                    Shot("trial-echo");continue;
                }
            }
            int turn=f.State.Turn;
            var target=f.Enemy.Position;
            // Use the advertised sidestep instead of holding a readied shield
            // outside sword range. A close sword strike also clears the read.
            // The post office has an escort. Use the same warnings, safe
            // cells and target selection as the other squad encounters.
            if(kind==EncounterId.Postern)FightTurn(f);
            else if(f.HealAmount>0 && f.State.Hp*2<f.State.MaxHealth && f.HealAmount>f.Enemy.EffectiveDamage)
                KeyPress(Key.T);
            else if((f.ShotRead || f.CounterRead && (f.AttackProblem!=null || f.State.Hp<=f.Enemy.EffectiveDamage)) &&
                f.TrialDodge() is {} step) Tile(step);
            else if(State.Name=="Крюкарь" && f.Landing.HasValue && (f.Player.X==target.X || Math.Abs(target.X-f.Player.X)>2))
                { KeyPress(Key.Q);Tile(target); }
            else if(State.Name=="Мечник" && f.CounterDamage>0 && f.Marked(f.Player) && f.State.Strike==f.Player &&
                    (f.AttackProblem!=null || turn%2==0 || f.State.Hp<=f.Enemy.EffectiveDamage)) KeyPress(Key.Q);
            else if(f.AttackProblem==null)Tile(target);
            else
            {
                var path=f.Grid.FindPath(f.Player.X,f.Player.Y,target.X,target.Y,Array.Empty<UnitBase>());
                Tile(path[Math.Min(2,path.Count-2)]);
            }
            if(f.State.Turn==turn && f.Deployed)KeyPress(Key.Q);
            if(f.Resonating && !sawPhase && kind==EncounterId.Challenge)
            {
                sawPhase=true;
                var roleLabel=(System.Windows.Controls.TextBlock)w.FindName("FoeRole");
                Test(roleLabel.Text.Contains("СМЕНА ФАЗЫ"),"new phase announced for "+State.Name);
                if(State.Name=="Мечник")Shot("trial-shift");
                var pattern=f.WindupName;
                Reload();f=Combat;
                Test(roleLabel.Text=="ФАЗА II" && f.WindupName==pattern,"phase persisted without repeated warning");
                if(State.Name=="Мечник")Shot("trial-phase");
            }
            if(Combat==null || f.State.Turn==turn)throw new Exception($"Stalled in {kind} as {State.Name} • {f.Feedback}, {f.State.Hp} hp / {f.State.EnemyHp}");
        }
        if(kind==EncounterId.Challenge)Test(sawPhase,"phase observed");
        Test(Combat.Won && State.Coins==coins && !State.Closed(spec),"manual exit "+kind);
        Reload();Test(Combat.Won && Combat.State.Trip==kind && State.Coins==coins,"cleared reload "+kind);
        for(int t=0;t<20 && !Combat.CanExit;t++)
        {
            var f=Combat;var exit=f.Grid.Room.Exit;
            var path=f.Grid.FindPath(f.Player.X,f.Player.Y,exit.X,exit.Y,Array.Empty<UnitBase>());
            Tile(path[Math.Min(2,path.Count-1)]);
        }
        KeyPress(Key.F);
        Test(Combat==null && State.Closed(spec) && State.Coins==coins+spec.Purse,"single reward "+kind);
        Back();Reload();
        Test(State.Coins==coins+spec.Purse && State.Get("wins."+kind)==1 &&
             State.BeginExcursion(spec)==null,"no second ticket after "+kind);
    }
    private void QualifyForPost(string role)
    {
        New(role);
        if(role=="Друид"){Go("Угол героя");Pick("Покормить Мороша");}
        Go("Выйти на улицу");Teach();
        ClearExcursion(EncounterId.Festival,"Турнир на Старой","Выйти на учебный");
        Test(State.Reputation==1 && State.Energy==100,"free festival");
        Duty("hunt");Go("Засов заставы");Pick("Поднять засов");
        Go("Южный привал");if(role=="Мечник")Shot("roads-avoid");
        Pick("Обойти");int time=500;
        while(((Queue<Point>)get("route")).Count>0 && time-->0)tick(1);
        Test(Combat==null && State.Energy==100 && State.Y==25 && State.StepOf("hunt")==0,"safe bypass");
        ClearExcursion(EncounterId.Hound,"Южный привал","Вступить в бой",true);
        Test(!State.Has("cave") && State.StepOf("hunt")==1,"hound victory counts separately");
        TurnIn("hunt");
        Duty("kindness");Go("Куст у заставы");Pick("Собрать ягоды");TurnIn("kindness");
        Go("Личный дом");Go("Постель");Pick("Спать до");Go("Выйти на улицу");
        Duty("search");Go("Сломанный указатель");Pick("Осмотреть следы");Go("Почтальон Тесса");Pick("Взять записку");
        TurnIn("search");Test(State.ExcursionVisible("mailNorth") && !State.ExcursionVisible("mailSouth"),"secret entrance");
    }

    private void Roads()
    {
        foreach(string role in new[]{"Мечник","Крюкарь","Друид"})
        {
            QualifyForPost(role);
            ClearExcursion(EncounterId.Postern,"Тайная почта · Северный","Войти в затерянную");
            Go("Тайная почта · Северный");Pick("К южному ходу");Reload();
            Test(State.Y==35 && State.Has("postern.open"),"secret south exit");
            Go("Тайная почта · Южный");Pick("К северному лазу");Test(State.Y==15,"secret return");

            // The late qualifications use a prepared mine result, then real guild actions.
            State.Rank=2;State.Flags.UnionWith(["mine.paid","watch.paid","blade.paid"]);
            Go("Гильдия");Pick("Подтвердить заслуги");Back();Reload();
            Test(State.Rank==3 && !State.Promote(2),"rank C through guild");
            Go("Тарва · Постоялый двор");Pick("Спать до");
            Duty("passage");
            ClearExcursion(EncounterId.Lookout,"Дозорная гряда","Вступить в бой");
            TurnIn("passage");
            // Wounds carry over from the lookout for every hero.
            Go("Тарва · Постоялый двор");Pick("Спать до");
            Test(State.JourneyHealth==State.BattleHealth && !State.DressingSpent,"recovered before trial "+role);
            ClearExcursion(EncounterId.Challenge,"Ирден · Зал испытаний","Начать испытание Айры");
            Test(State.CraftPoints==3 && !State.Has("cave") && State.Seals==0,"separate trial reward "+role);
            Exit();
        }
    }
}
