#nullable disable
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using LabyrinthOfAncients;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;

internal sealed partial class FieldChecks
{
    // Only the starting positions and unlocked levels are arranged here.
    // Send commands through the same WPF handlers as the live hotbar.
    private void SkillActions()
    {
        w.Width=1280;w.Height=800;w.UpdateLayout();
        void Assign(string field,object value)=>typeof(MainWindow).GetField(field,
            BindingFlags.NonPublic|BindingFlags.Instance).SetValue(w,value);
        void Press(string method)=>call(method,null,new RoutedEventArgs());
        void Pump(int ms)
        {
            var frame=new DispatcherFrame();
            var timer=new DispatcherTimer(DispatcherPriority.Normal){Interval=TimeSpan.FromMilliseconds(ms)};
            timer.Tick+=(_,_)=>{timer.Stop();frame.Continue=false;};
            timer.Start();Dispatcher.PushFrame(frame);
        }
        var events=(List<ActiveVisualEffect>)get("activeEffects");
        var run=new RunManager(new Random(117));
        Assign("runManager",run);
        void Begin(string heroName)
        {
            Press("OpenSetupRun_Click");
            ((RadioButton)w.FindName("Hero"+heroName+"Radio")).IsChecked=true;
            ((RadioButton)w.FindName("ModeFastRadio")).IsChecked=true;
            Press("StartRunButton_Click");Press("DismissTutorial_Click");
            var player=run.Hero;
            foreach(string k in player.SkillLevels.Keys.ToArray())player.SkillLevels[k]=3;
            var combat=run.Combat;
            var enemy=combat.Units.OfType<EnemyBase>().First();
            // Keep the figures a few tiles apart for captures. Put the caster
            // and target on the same axis whenever the layout permits a beam.
            var options=from x in Enumerable.Range(1,combat.Grid.Width-2)
                        from y in Enumerable.Range(1,combat.Grid.Height-2)
                        let dx=x-player.GridX let dy=y-player.GridY
                        let d=Math.Abs(dx)+Math.Abs(dy)
                        where d is >=2 and <=4 && (dx==0||dy==0) &&
                              combat.Grid.CanStandOn(x,y,combat.Units) &&
                              combat.Grid.GetLineCells(player.GridX,player.GridY,dx,dy,d).Count==d
                        orderby Math.Abs(d-3),dx-dy descending
                        select new GridPosition(x,y);
            GridPosition pos=options.Cast<GridPosition?>().FirstOrDefault()??
                combat.Grid.FindNearestFreeCell(player.GridX,player.GridY,3,combat.Units)
                ??throw new Exception("No test target");
            enemy.GridX=pos.X;enemy.GridY=pos.Y;
            Assign("targetedEnemy",enemy);
            Assign("targetedCell",enemy.Position);
            call("RenderBattle");w.UpdateLayout();
        }
        ActiveVisualEffect Trigger(string key,HeroAct act)
        {
            int before=events.Count;
            call("ExecuteSkillKey",key);
            var fx=events.Skip(before).SingleOrDefault(e=>e.Action==act);
            Test(fx!=null && fx.Event.SourceId==run.Hero.Id && fx.Contact>0 && fx.DurationMs>fx.Contact,
                $"{run.Hero.ClassType} {key} triggered {act} from the live actor");
            return fx;
        }
        foreach(var (heroName,key,pose) in new (string,string,HeroAct)[]{
            ("Swordsman","W",HeroAct.Guard),("Swordsman","E",HeroAct.Dragon),
            ("Druid","Q",HeroAct.Call),("Druid","W",HeroAct.Roar),
            ("Druid","E",HeroAct.Rise),("Druid","R",HeroAct.Rush),
            ("Oracle","Q",HeroAct.Frost),("Oracle","W",HeroAct.Volt),("Oracle","E",HeroAct.Fire)})
        {
            Begin(heroName);
            var bear=(run.Hero as DruidHero)?.Bear;
            if(pose==HeroAct.Rise)
            {
                call("ExecuteSkillKey",key);
                Test(events.All(e=>e.Action!=pose),"living bear cannot trigger resurrection VFX");
                bear.CurrentHp=0;
            }
            var fx=Trigger(key,pose);
            if(pose is HeroAct.Call or HeroAct.Rise or HeroAct.Rush)
                Test(fx.Event.TargetId==bear.Id && bear.IsAlive && ReferenceEquals(bear,((DruidHero)run.Hero).Bear),
                    "companion identity attached to animation");
            if(pose==HeroAct.Guard)
            {
                call("ExecuteSkillKey",key);
                Test(events.Count(e=>e.Action==pose)==1,"no second shield on cooldown");
            }
            Pump(171);
            Test(fx.FrameAge>0,"WPF updated "+pose);
            if(pose is HeroAct.Guard or HeroAct.Dragon or HeroAct.Roar or HeroAct.Rise)
                capture("act-"+pose);
        }
        foreach(var spell in Enum.GetValues<OracleSpell>())
        {
            Begin("Oracle");
            var oracle=(AbyssOracleHero)run.Hero;
            string code=spell.ToString()[..3];
            foreach(char sphere in code)oracle.AddSphere(sphere switch
                {'Q'=>ElementSphere.Q_Frost,'W'=>ElementSphere.W_Lightning,_=>ElementSphere.E_Fire});
            var fx=Trigger("CAST",HeroAct.Spell);
            Test(fx.Spell==spell && fx.Event.Sound==spell.ToString(),"spell and cue "+spell);
            Pump(fx.Contact+30);
            Test(fx.FrameAge>0,"cast rendered "+code);
            capture("act-"+code);
        }
        Pump(1150);
        Test(events.All(e=>e.Spell==null),"cast expires");
    }
}
