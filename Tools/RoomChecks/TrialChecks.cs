using System.IO;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

internal static class TrialChecks
{
    private static readonly Excursion Arena=Excursion.ById(EncounterId.Challenge);
    private static void Check(bool ok,string detail)
    {
        if(!ok)throw new InvalidOperationException("Айра · "+detail);
    }

    private static Chronicle Hero(string name)
    {
        var h=new Chronicle{Name=name,Region="Долина",X=177,Y=26,Rank=3,Experience=880};
        h.Flags.Add("awake");
        h.Add(h.Mastery,3);
        return h;
    }

    private static Chronicle Reload(Chronicle h)
    {
        string path=Path.GetTempFileName();
        try { h.Save(path);return Chronicle.Load(path); }
        finally { File.Delete(path); }
    }

    private static CaveEncounter Windup(Chronicle h,int pattern,int life=205)
    {
        var s=h.BeginExcursion(Arena)!.State;
        s.Player=new(4,6);
        s.Enemy=new(5,6);
        s.TrapArmed=false;
        s.Strike=s.Player;
        s.StrikePattern=pattern;
        s.EnemyHp=life;
        return new CaveEncounter(h);
    }

    private static void WindupLabels()
    {
        string[] labels=["Точка","Ряд","Столбец","Крест","Диагонали","Квадрат",
            "Длинный ряд","Длинный столбец","Большой крест"];
        for(int i=0;i<labels.Length;i++)
        {
            var h=Hero("Мечник");
            var f=Windup(h,i,100);
            string before=h.Snapshot();
            Check(f.Resonating && f.WindupName==labels[i] && before==h.Snapshot() &&
                new CaveEncounter(Reload(h)).WindupName==labels[i],"сохранённый узор "+i);
            f.State.Strike=null;
            Check(f.WindupName==null,"нет замаха");
        }

        void Cross(CaveEncounter f,int first,int second,bool keeper)
        {
            var s=f.State;
            s.Player=new(4,6);
            s.Enemy=new(5,6);
            s.TrapArmed=false;
            s.Strike=s.Player;
            s.StrikePattern=first;
            int half=(int)f.Enemy.EffectiveMaxHp/2;
            s.EnemyHp=half+f.AttackDamage;
            var h=Hero("Мечник");
            h.Battle=s;
            f=new CaveEncounter(h);
            Check(!f.Resonating && f.WindupName==labels[first],f.RoomName+" до удара");
            Check(f.Select(f.Enemy.Position) && f.Result==StrikeResult.Hit && s.EnemyHp==half &&
                f.Resonating==keeper,f.RoomName+" на половине");
            if(CaveEncounter.Shoots(f.Leader))
                Check(f.WindupName==null && f.Ability() && s.EnemyHp==half,f.RoomName+" перезарядка");
            Check(f.WindupName==labels[second],f.RoomName+" следующий замах");
        }
        Cross(new CaveEncounter(Hero("Мечник"),3),2,3,true);
        Cross(new CaveEncounter(Hero("Мечник"),trip:EncounterId.Postern),3,5,true);
        Cross(new CaveEncounter(Hero("Мечник"),trip:EncounterId.Challenge),6,5,true);
        foreach(var (room,first,second,keeper) in new[]{
            (SealRoom.Stone,2,3,true),(SealRoom.Prism,4,5,true),(SealRoom.Ember,3,5,true),
            (SealRoom.Ancient,1,8,true),(SealRoom.Choir,6,6,false),(SealRoom.Foundry,1,1,false)})
            Cross(new CaveEncounter(Hero("Мечник"),seal:room),first,second,keeper);
    }

    internal static void Run()
    {
        WindupLabels();
        var wounded=Hero("Друид");
        wounded.BearHp=0;
        Check(wounded.BeginExcursion(Arena)==null,"ранен до нуля");
        wounded.BearHp=1;
        var entry=wounded.BeginExcursion(Arena);
        Check(entry is {Deployed:true} && entry.Ability() && !entry.Deployed && wounded.BearHp==1,"отзыв при 1 HP");

        var ranged=Hero("Крюкарь");
        ranged.BeginExcursion(Arena)!.State.EnemyHp=161;
        var rhythm=new CaveEncounter(ranged);
        Check(rhythm.Select(new(4,6)) && rhythm.State.StrikePattern==7 &&
            rhythm.Marked(new(4,5)) && !rhythm.Marked(new(3,6)),"поперёк");
        var foe=rhythm.Enemy.Position;
        Check(rhythm.Select(foe) && rhythm.State.StrikePattern==6 &&
            !rhythm.Marked(new(4,5)) && rhythm.Marked(new(3,6)),"вдоль");
        int baseShot=ranged.BasicDamage;
        Check(rhythm.ShotRead && rhythm.AttackDamage==baseShot/5 &&
            new CaveEncounter(Reload(ranged)).ShotRead,"чтение повтора и загрузка");
        rhythm.AimMastery();
        Check(rhythm.Preview!=null && rhythm.ShotRead,"прицел доступен");
        rhythm.AimMastery();
        Check(rhythm.ShotRead && !rhythm.Select(rhythm.Player) && rhythm.ShotRead,"отмена не меняет чтение");
        Check(rhythm.Select(foe) && rhythm.Select(foe) && rhythm.State.StrikePattern==8 &&
            rhythm.TrialEcho==18 && rhythm.Select(foe) && rhythm.State.StrikePattern==5,"вторая фаза");

        foreach(int pattern in new[]{3,4,5,6,7,8})
        {
            var h=Hero("Мечник");
            int echo=pattern is 5 or 8 ? 18:12;
            var f=Windup(h,pattern,echo==18?100:205);
            var copy=Reload(h);
            var g=new CaveEncounter(copy);
            var dodge=f.TrialDodge()!.Value;
            Check(f.TrialEcho==echo && f.Marked(f.Player) && !f.Marked(dodge) &&
                g.TrialDodge()==dodge && f.Grid.Tiles.Cast<GridTile>().All(t=>
                    f.Marked(new(t.X,t.Y))==g.Marked(new(t.X,t.Y))),"разметка "+pattern);
            int life=f.State.EnemyHp,hp=f.State.Hp;
            Check(!f.Select(f.Player) && f.State.Turn==0 && f.TrialEcho==echo,"отмена");
            Check(f.Select(dodge) && g.Select(dodge) && f.Result==StrikeResult.Miss &&
                f.State.EnemyHp==life-echo && f.State.Hp==hp && h.Snapshot()==copy.Snapshot(),"повтор "+pattern);
        }

        var blocker=Hero("Мечник");
        var block=Windup(blocker,6);
        int before=block.State.Hp;
        int response=block.CounterDamage;
        Check(block.Ability() && block.Result==StrikeResult.Block && block.State.Hp==before-block.GuardLoss &&
            block.State.EnemyHp==205-response && block.CounterDealt==response,"щит без эха");
        block=new CaveEncounter(Reload(blocker));
        Check(block.CounterRead && block.CounterDamage==0 && block.Ability() && block.Result==StrikeResult.Block &&
            block.CounterDealt==0 && block.State.Hp==before-2*block.GuardLoss && block.State.EnemyHp==205-response,"второй щит");
        Check(block.Select(block.Enemy.Position) && !block.CounterRead && block.CounterDamage==response &&
            block.Ability() && block.CounterDealt==response,"смена действия");
        var archer=Hero("Крюкарь");
        var rangedDuel=Windup(archer,7);
        rangedDuel.State.Enemy=new(6,6);
        rangedDuel=new CaveEncounter(archer);
        Check(rangedDuel.Select(rangedDuel.Enemy.Position) && rangedDuel.ShotRead &&
            rangedDuel.Select(rangedDuel.TrialDodge()!.Value) && !rangedDuel.ShotRead && rangedDuel.AttackDamage==archer.BasicDamage,"шаг снимает чтение");
        var alt=Hero("Крюкарь");
        alt.Add(alt.HeroDiscipline,3);
        var outside=new CaveEncounter(alt,trip:EncounterId.Hound);
        Check(outside.Select(outside.Enemy.Position) && !outside.ShotRead && outside.AttackDamage==archer.BasicDamage,"за пределами зала");

        var rope=Hero("Крюкарь");
        var hook=Windup(rope,7);
        hook.State.Enemy=new(6,6);
        hook.State.TrapArmed=true;
        hook=new CaveEncounter(rope);
        var safe=hook.TrialDodge();
        Check(safe.HasValue && !hook.RouteTo(safe.Value).Contains(CaveEncounter.Trap),"обход шипов");
        hook.Ability();
        Check(hook.TrialDodge()==null && hook.Aiming,"Q скрывает подсказку");
        hook.AimMastery();
        Check(hook.SpecialAim && hook.TrialDodge()==null,"Q → E");
        hook.AimMastery();
        Check(!hook.Aiming && hook.TrialDodge()==safe && hook.State.Turn==0,"отмена E");
        hook.Ability();
        Check(hook.Landing==CaveEncounter.Trap && hook.Select(hook.Enemy.Position) && hook.TrapFired &&
            hook.Result==StrikeResult.None && hook.State.EnemyHp==205-hook.HookDamage-CaveEncounter.SpikeDamage,"крюк");

        foreach(string name in new[]{"Мечник","Крюкарь","Друид"})
        {
            var h=Hero(name);
            var f=Windup(h,7,120);
            f.AimMastery();
            bool leap=name=="Крюкарь";
            Check(f.Preview is {Warning:false} move && move.Interrupt!=leap && f.Select(f.Enemy.Position) &&
                f.Result==(leap?StrikeResult.Miss:StrikeResult.None) &&
                f.State.EnemyHp==120-h.MasterDamage-(leap?12:0) && f.TurnsLeft>0,"E "+name);
            Victory(name);
        }

        var druid=Hero("Друид");
        var marked=Windup(druid,6);
        marked.State.Cub=new(5,5);
        marked.State.Strike=marked.State.Cub;
        marked=new CaveEncounter(druid);
        int bear=druid.BearHp;
        Check(marked.Select(marked.Enemy.Position) && marked.Result==StrikeResult.Hit &&
            druid.BearHp==bear-(int)marked.Enemy.EffectiveDamage &&
            marked.State.EnemyHp==205-marked.AttackDamage-druid.BearStrike,"Морош принял удар");

        var last=Windup(Hero("Мечник"),5,18);
        Check(last.Select(last.TrialDodge()!.Value) && last.Won && last.ClearedThisTurn &&
            last.State.Strike==null && last.TrialEcho==0,"победа от эха");
        var other=new CaveEncounter(Hero("Мечник"),trip:EncounterId.Postern);
        other.State.StrikePattern=5;
        Check(other.TrialEcho==0,"другая вылазка");
    }

    private static void Victory(string name)
    {
        var h=Hero(name);
        var f=h.BeginExcursion(Arena)!;
        int coins=h.Coins;
        if(name=="Крюкарь")
        {
            f.Ability();
            Check(f.Select(f.Enemy.Position) && f.TrapFired,"старт крюком");
        }
        else if(name=="Друид")
        {
            Check(f.Ability() && f.Select(new(3,5)) && f.Ability(),"отзыв и зов");
            f.AimMastery();
            Check(f.Select(f.Enemy.Position),"команда Морошу");
        }
        else Check(f.Select(new(4,6)) && f.Select(new(5,6)),"выход вплотную");
        for(int i=0;i<20 && !f.Won && f.State.Hp>0;i++)
        {
            bool guard=name=="Мечник" && i%2==0 && f.Marked(f.Player);
            if(f.ShotRead && f.TrialDodge() is {} step)
            {
                Check(f.Select(step),"смена позиции "+name);
                continue;
            }
            if(f.ShotRead && name=="Крюкарь" && f.Landing!=null)f.Ability();
            Check(guard ? f.Ability():f.Select(f.Enemy.Position),"бой "+name);
        }
        Check(f.Won && f.State.Hp>0 && !f.CanExit && !h.FinishExcursion(f) && h.Coins==coins,"до выхода "+name);
        h=Reload(h);
        f=new CaveEncounter(h);
        for(int i=0;i<12 && !f.CanExit;i++)
        {
            var path=f.RouteTo(f.Grid.Room.Exit);
            Check(f.Select(path[Math.Min(path.Count,f.StepsPerTurn)-1]),"шаг к выходу");
        }
        Check(f.CanExit && h.FinishExcursion(f) && !h.FinishExcursion(f) && h.Coins==coins+Arena.Purse &&
            h.Get("wins.Challenge")==1,"ручной выход "+name);
    }
}
