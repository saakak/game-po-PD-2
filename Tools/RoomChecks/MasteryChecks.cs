using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using System.IO;
using System.Text.Json;

internal static class MasteryChecks
{
    private static void Check(bool yes,string what)
    {
        if(!yes)throw new InvalidOperationException("Tactics · "+what);
    }
    private static Chronicle Hero(string name,int level=6)
    {
        var h=new Chronicle {Name=name};
        h.Flags.Add("cub.fed");
        h.LearnFirst();
        h.Gain(80*(level-2));
        return h;
    }

    private static CaveEncounter Arena(string name,GridPosition player,GridPosition foe,int rank=1,GridPosition? cub=null)
    {
        var h=Hero(name,30);
        for(int i=0;i<rank;i++)Check(h.Study(h.Mastery),"learn mastery "+i);
        h.Battle=new CaveState{Player=player,Enemy=foe,EnemyHp=460,MaxHealth=300,Hp=300,Cub=cub};
        var f=new CaveEncounter(h);
        foreach(var tile in f.Grid.Tiles)tile.Type=TileType.Floor;
        return f;
    }

    internal static void Run()
    {
        var moves=new[]{"Таран щитом","Натиск Мороша","Отскок"};
        foreach(string role in new[]{"Мечник","Друид","Крюкарь"})
        {
            var h=Hero(role,5);
            Check(!h.Study(h.Mastery) && h.Points==4,"no E until level six");
            h.Gain(80);
            Check(h.Study(h.Mastery) && h.Points==4 && !h.Study(h.Mastery),"level six");
            Check(moves.Where(id=>id!=h.Mastery).All(id=>!h.Study(id)),"class exclusive");
            foreach(int cap in new[]{30,40,50})
            {
                var trained=Hero(role,cap);trained.Cap=cap;
                if(cap==50)trained.Gain(80);
                foreach(var id in new[]{trained.Mastery,"Чутьё","Первый шаг","Закалка","Привал"})
                {
                    for(int i=0;i<5;i++)Check(trained.Study(id),$"rank {i+1} {id} cap {cap}");
                    Check(!trained.Study(id),"five ranks");
                }
                Check(trained.Level==cap && trained.MasterWait==1 && trained.ExpeditionCost(0)==0 &&
                    trained.EntryPrice(Excursion.ById(EncounterId.Hound))==2 &&
                    trained.JourneyPrice(SealRoom.Ancient)==35,"benefits and free tickets");
                trained.CraftPoints=9;trained.Retrain("Кузнец");
                Check(trained.MasterRank==5 && trained.CraftPoints==4,"job independent");
            }
        }
        var ram=Arena("Мечник",new(3,6),new(4,6));
        ram.State.Strike=ram.Player;
        ram.Grid.Tiles[5,6].Type=TileType.Obstacle;
        ram.AimMastery();
        Check(ram.Preview==null && !ram.Select(ram.Enemy.Position) && ram.State.Turn==0 && ram.TurnsLeft==0,"no ram into wall");
        ram.AimMastery();ram.Grid.Tiles[5,6].Type=TileType.Floor;
        ram.AimMastery();
        var next=ram.Preview;
        var life=ram.State.EnemyHp;
        Check(next?.Landing==CaveEncounter.Trap && ram.Select(ram.Enemy.Position) && ram.Enemy.Position==next.Landing &&
            ram.State.Hp==300 && ram.Result==StrikeResult.None && ram.TurnsLeft==3 && !ram.State.TrapArmed &&
            life-ram.State.EnemyHp==24+30*2+4+18,"ram into trap and interruption");

        var leap=Arena("Крюкарь",new(4,6),new(7,6));
        foreach(int x in new[]{2,3,5,6})
        {
            leap.Grid.Tiles[x,6].Type=TileType.Obstacle;
            leap.AimMastery();
            Check(leap.Preview==null && !leap.Select(leap.Enemy.Position) && leap.Skill=="Боевой крюк" && leap.State.Turn==0,"leap path");
            leap.AimMastery();
            leap.Grid.Tiles[x,6].Type=TileType.Floor;
        }
        leap.State.Strike=leap.Player;
        leap.Ability();
        Check(leap.Aiming && !leap.SpecialAim,"ordinary hook");
        leap.AimMastery();
        Check(leap.SpecialAim && leap.Preview?.Landing==new GridPosition(2,6) && leap.Skill=="Боевой крюк","E supersedes Q");
        Check(leap.Select(leap.Enemy.Position) && leap.Player==new GridPosition(2,6) && leap.Result==StrikeResult.Miss,"evade announced strike");
        var edge=Arena("Крюкарь",new(1,6),new(4,6));edge.AimMastery();
        Check(edge.Preview==null,"no off-grid landing");

        var cub=Arena("Друид",new(2,6),new(6,6),3,new(1,6));
        cub.AimMastery();
        Check(cub.Preview==null,"hero blocks shortest cub path");
        var line=Arena("Друид",new(1,6),new(6,6),3,new(2,6));
        line.Grid.Tiles[4,6].Type=TileType.Obstacle;
        line.AimMastery();
        Check(line.Preview==null,"cub cannot pass wall");
        line.AimMastery();line.Grid.Tiles[4,6].Type=TileType.Floor;line.State.Strike=line.Player;
        line.AimMastery();life=line.State.EnemyHp;
        Check(line.Preview?.Warning==true && line.Select(line.Enemy.Position) && line.Bear!.Position==CaveEncounter.Trap &&
            line.Bear.CurrentHp==18 && line.State.Hp==300 && line.BearStruck && line.TurnsLeft==2 &&
            life-line.State.EnemyHp==32,"charge moves along trap path, one attack and interrupt");
        var hurt=Arena("Друид",new(1,6),new(6,6),1,new(2,6));
        hurt.Bear!.CurrentHp=10;
        hurt.State.Cub=null;
        hurt.AimMastery();Check(hurt.Preview==null && !hurt.Aiming,"absent bear");
        hurt.Bear.CurrentHp=0;
        hurt.AimMastery();
        Check(hurt.BearDown && !hurt.Aiming && hurt.Skill.Contains("ранен") && !hurt.Ability() &&
            hurt.State.Turn==0,"wounded pet cannot be called");

        var veteran=Hero("Мечник",30);
        foreach(string id in new[]{"Первый шаг","Закалка","Чутьё","Таран щитом"})
            for(int i=0;i<3;i++)Check(veteran.Study(id),"study "+id);
        var room=new CaveEncounter(veteran);
        Check(room.StepsPerTurn==4 && room.AllySpikeDamage==9 && room.Brace==6,"passive benefits");
        Check(room.Select(new(5,6)) && room.State.Hp==veteran.BattleHealth-9 && room.State.Strike!=null,"walk onto spike");
        room.State.EnemyHp=500;room.Enemy.CurrentHp=500;
        room.Ability();Check(!room.State.BraceUsed,"block does not spend brace");
        int hp=room.State.Hp;
        Check(room.Select(room.Enemy.Position) && room.State.Hp==hp-(int)room.Enemy.EffectiveDamage+6 &&
            room.Brace==0 && room.State.BraceUsed && room.StepsPerTurn==3,"first unguarded hit");
        room.AimMastery();Check(room.Select(room.Enemy.Position)&&room.TurnsLeft==2,"mastery cooldown");
        var path=Path.Combine(Path.GetTempPath(),"velis-skill-"+Guid.NewGuid().ToString("N")+".json");
        try
        {
            veteran.Save(path);veteran=Chronicle.Load(path);room=new CaveEncounter(veteran);
            Check(room.TurnsLeft==2 && room.Brace==0 && !room.Aiming && !veteran.Study("Стойкость"),"reload masteries and brace");
            for(int i=2;i>=1;i--)
            {
                room.AimMastery();Check(!room.Aiming && room.TurnsLeft==i,"lock cooldown");
                room.Ability();
            }
            room.AimMastery();
            Check(room.SpecialAim && room.TurnsLeft==0,"recharge by turns");
        }
        finally { if(File.Exists(path))File.Delete(path); }
        Console.WriteLine("Mastery: 3 classes, 30/40/50 caps, 5 ranks, walls, spikes, preview, cooldown, reload and first-hit defence passed.");
    }
}
