#nullable disable
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

internal sealed partial class FieldChecks
{
    private void Tab(string section)
    {
        var grid=Options.Children.OfType<UniformGrid>().Single();
        var tab=grid.Children.OfType<Button>().Single(b=>((TextBlock)b.Content).Text.Contains(section));
        tab.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        tick(2);
    }

    private void Progress()
    {
        foreach(string role in new[]{"Мечник","Крюкарь","Друид"})
        {
            QualifyForPost(role);
            Duty("letter"); Go("Наставница Эйра"); Pick("Передать лекарство"); TurnIn("letter");
            int points=State.Points;
            Test(State.Level>=6 && points>0,"earned level "+State.Level+" on the road "+role);
            KeyPress(Key.K);
            Tab("Тактика");Pick("Улучшить   ·   "+State.Mastery);
            Test(State.MasterRank==1 && State.Points==points-1 && !Option("Улучшить   ·   "+State.Mastery),"rank 1 and next level gate");
            if(role=="Мечник"){Shot("mastery-tree");w.Width=1120;w.Height=720;tick(4);Shot("mastery-tree-small");}
            Tab("Путешествия");Pick("Улучшить   ·   Следопыт");Tab("Основы");Pick("Улучшить   ·   Стойкость");
            Back();Reload();
            Test(State.Get("Стойкость")==1 && State.Get("Следопыт")==1 && State.MasterRank==1 &&
                State.Points==points-3,"all three tabs save");
            Go("Тайная почта · Северный");Pick("Войти в затерянную");
            Test(Combat?.Trip?.Id==EncounterId.Postern && Combat.Remaining==2 && ((Button)w.FindName("BattleMastery")).IsVisible,"E is a real action");
            var f=Combat;
            int attempts=0;
            while(attempts++<5)
            {
                KeyPress(Key.E);
                if(f.Preview!=null)break;
                int turn=f.State.Turn;
                Tile(f.Enemy.Position);
                Test(f.State.Turn==turn && f.SpecialAim,"invalid E keeps turn");
                KeyPress(Key.E);
                Test(!f.Aiming && turn==f.State.Turn,"E cancelled");
                var path=f.Grid.FindPath(f.Player.X,f.Player.Y,f.Enemy.GridX,f.Enemy.GridY,Array.Empty<UnitBase>());
                Tile(path[Math.Min(2,path.Count-2)]);
                if(f.State.Turn==turn)throw new Exception("Stalled during approach "+f.Feedback);
            }
            if(f.Preview is not {} prediction)throw new Exception("Unable to use "+role+" "+f.Feedback);
            int before=f.State.Turn;
            Tile(f.Player);
            Test(f.State.Turn==before && f.SpecialAim,"off-target E free");
            KeyPress(Key.E);KeyPress(Key.E);
            Shot("mastery-"+role);
            if(role=="Мечник"){w.Width=1500;w.Height=920;tick(3);Shot("mastery-large");}
            int life=f.State.EnemyHp,damage=State.MasterDamage,hp=State.BearHp;
            var id=State.BearId;
            var mix=(LabyrinthOfAncients.UI.GameAudio)get("gameAudio");
            string cue=role switch { "Мечник"=>"bash", "Друид"=>"rush",_=>"spring-bolt" };
            int plays=mix.Heard(cue),hits=mix.Heard(f.Enemy.HitCue);
            Tile(f.Enemy.Position);
            var motion=(LabyrinthOfAncients.UI.TurnMotion)get("turnMotion");
            Test(motion.LifeAt(0).Enemy==life && motion.LifeAt(motion.Duration).Enemy==f.State.EnemyHp &&
                motion.LifeAt(motion.Duration).Hero==f.State.Hp && motion.LifeAt(motion.Duration).Bear==Math.Max(0,(int)(f.Bear?.CurrentHp??0)),
                "E motion matches solver "+role);
            var frame=new System.Windows.Threading.DispatcherFrame();
            var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(370)};
            timer.Tick+=(_,_)=>{timer.Stop();frame.Continue=false;};
            timer.Start();System.Windows.Threading.Dispatcher.PushFrame(frame);
            Test(f.Sound==cue && mix.Heard(cue)==plays+1 && mix.Heard(f.Enemy.HitCue)>hits,"rendered E + contact "+cue);
            var landed=role=="Друид" ? f.Bear.Position:role=="Крюкарь"?f.Player:f.Enemy.Position;
            Test(f.State.Turn==before+1 && f.TurnsLeft==3 && !f.Aiming && landed==prediction.Landing &&
                life-f.State.EnemyHp>=damage && f.Executed!=null,$"{role} {State.Mastery} landing {landed} hit {life-f.State.EnemyHp}");
            if(role=="Друид")Test(f.Bear.Id==id && f.BearStruck && State.BearHp<=hp && life-f.State.EnemyHp==damage,"one charge, same bear");
            Shot("mastery-result-"+role);
            Reload();f=Combat;KeyPress(Key.E);
            Test(f.TurnsLeft==3 && !f.Aiming && f.State.Turn==before+1 && !((Button)w.FindName("BattleMastery")).IsEnabled,"E cooldown persists");
            int n=0;
            while(!f.Won && n++<45)
            {
                int turn=f.State.Turn;
                FightTurn(f);
                if(Combat==null || f.State.Turn==turn)throw new Exception($"Stalled after E {role}, turn {turn}, HP {f.State.Hp}, targets {f.Remaining}, {f.Feedback}");
            }
            Test(f.Won && !State.Has("postern.open") && !((Button)w.FindName("BattleMastery")).IsVisible,"still inside after win");
            for(int t=0;t<20 && !f.CanExit;t++)
            {
                var exit=f.Grid.Room.Exit;
                var path=f.Grid.FindPath(f.Player.X,f.Player.Y,exit.X,exit.Y,Array.Empty<UnitBase>());
                Tile(path[Math.Min(2,path.Count-1)]);
            }
            int coins=State.Coins;
            KeyPress(Key.F);Back();Reload();
            Test(State.Has("postern.open") && State.Coins==coins+Excursion.ById(EncounterId.Postern).Purse,
                "passage and one reward after E "+role);
            Exit();
        }
    }
}
