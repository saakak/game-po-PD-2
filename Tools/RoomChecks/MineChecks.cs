using System.Text.Json;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

internal static class MineChecks
{
    private static void Check(bool ok,string name)
    {
        if(!ok) throw new InvalidOperationException("Mine: "+name);
    }

    private static Chronicle Reload(Chronicle state) =>
        JsonSerializer.Deserialize<Chronicle>(JsonSerializer.Serialize(state))!;

    internal static void Run()
    {
        foreach(string name in new[]{"Мечник","Друид","Крюкарь"})
        {
            var h=new Chronicle{Name=name};
            h.Flags.Add("cub.fed");
            Check(!h.Study(h.HeroDiscipline) && h.LearnFirst() && h.Study(h.HeroDiscipline),"level 2");
            Check(!h.Study(h.HeroDiscipline) && h.Points==0,"no point");
            h.Points=12;
            Check(!h.Study(h.HeroDiscipline) && !h.Study("Техника"),"locked & craft");
            h.Gain(5*80);
            foreach(string id in new[]{h.HeroDiscipline,"Стойкость","Выносливость"})
            {
                while(h.Get(id)<4) Check(h.Study(id),"study "+id);
                int spare=h.Points;
                Check(!h.Study(id) && h.Points==spare,"cap");
            }
            Check(h.Energy==140 && h.BattleHealth==111 && h.CraftPoints==2,"passives");
            Check(!h.TakeMineOrder() && !h.OpenMine(),"blade required");
            h.Flags.Add("blade.paid");
            h.Energy=39;
            Check(h.TakeMineOrder() && !h.TakeMineOrder() && !h.OpenMine() && h.Energy==39,"minimum energy");
            h.Energy=40;
            Check(h.OpenMine() && h.Energy==0 && !h.NeedsRest && !h.ClearShaft(1),"ticket only");
            var untouched=(h.Coins,h.Experience,h.Reputation);
            for(int i=1;i<=3;i++)
            {
                h=Reload(h);
                Check(h.OpenMine() && h.Energy==0 && !h.ClearShaft(i),"single ticket");
                var f=new CaveEncounter(h,i);
                Check(!h.ClearShaft(i) && !h.OpenMine() && !h.ReturnFragment(),"no premature rewards");
                Check(f.AttackRange==(name=="Мечник"?1:name=="Друид"?4:5),"skill effect");
                Check(f.Grid.Tiles[f.Player.X,f.Player.Y].IsWalkable && f.Grid.Tiles[f.Enemy.GridX,f.Enemy.GridY].IsWalkable &&
                    f.Grid.FindPath(f.Player.X,f.Player.Y,f.Grid.Room.Exit.X,f.Grid.Room.Exit.Y,Array.Empty<UnitBase>()).Count>0,"spawn & path");
                f.State.EnemyHp=0;
                Check(f.Group && !h.ClearShaft(i),"defeated leader is not a cleared shaft");
                foreach(var unit in f.State.Guards!)unit.Hp=0;
                f.State.Hp=0;
                Check(!h.ClearShaft(i),"defeat");
                f.State.Hp=1;
                f.State.Practice=true;
                Check(!h.ClearShaft(i),"no practice reward");
                f.State.Practice=false;
                Check(!h.ClearShaft(i+1) && h.ClearShaft(i) && !h.ClearShaft(i),"single floor reward");
                h.Battle=null;
            }
            Check(h.NeedsRest && !h.OpenMine() && !h.ReturnFragment(),"manual exit before fragment");
            h.Flags.Add("bell.fragment");
            Check(h.ReturnFragment() && !h.ReturnFragment() && !Reload(h).ReturnFragment(),"single turn-in after reload");
            Check((h.Coins,h.Experience,h.Reputation)==(untouched.Coins+235,untouched.Experience+295,untouched.Reputation+3),"sums");
            h.Rest();
            Check(!h.NeedsRest && h.Energy==140,"sleep restores expedition");
            var repeat=new CaveEncounter(h,1);
            Check(repeat.State.Practice,"return as practice");
        }
        // While the player answers the initial warning with an attack, the
        // keeper crosses half HP. Only the NEXT warning may be a cross.
        var hero=new Chronicle();
        hero.LearnFirst();
        hero.Battle=new CaveState{MineDepth=3,Player=new(6,5),Enemy=new(6,6),Hp=80,MaxHealth=80,
            EnemyHp=120,Strike=new(6,4),StrikePattern=1,TrapArmed=false};
        var keeper=new CaveEncounter(hero);
        Check(!keeper.Resonating && !keeper.Marked(keeper.Player),"outside first row");
        Check(keeper.Select(keeper.Enemy.Position) && keeper.Result==StrikeResult.Miss &&
            keeper.State.Hp==80 && keeper.Resonating && keeper.State.StrikePattern==3,"no surprise damage");
        var revived=new CaveEncounter(Reload(hero));
        Check(revived.Marked(new(6,4)) && revived.Marked(new(7,5)) && !revived.Marked(new(7,4)) &&
            !revived.Marked(revived.Enemy.Position),"restored cross");
        Check(revived.Ability() && revived.Result==StrikeResult.Block,"second phase shield");
        Console.WriteLine("Mine: disciplines, caps, ticket, restart, guardian phase, gates, training, rewards and sleep OK.");
    }
}
