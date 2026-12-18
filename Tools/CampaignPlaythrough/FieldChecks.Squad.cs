#nullable disable
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

internal sealed partial class FieldChecks
{
    // Fixed positions make simultaneous strikes reproducible. Everything
    // after Begin, including saving, reloading and input, runs in MainWindow.
    private void Squads()
    {
        Chronicle Start(string role="Мечник",int level=2)
        {
            var site=RoadDungeon.All[0];
            var h=new Chronicle{Name=role,Region=site.Door.Region,X=site.Door.X,Y=site.Door.Y+1,Experience=400};
            h.Flags.UnionWith(["awake","door","cub.fed","help.off"]);
            h.Values["floor."+site.Id]=level-1;
            h.Values[h.Mastery]=3;
            Test(h.Descend(site)!=null,"enter "+role+" hall "+level);
            return h;
        }
        void Incoming(int hp=0)
        {
            var h=Start();
            var room=h.Battle;
            room.Player=new(3,6);
            room.Guards[0].At=new(4,6);
            room.Guards[1].At=new(3,5);
            room.Strike=room.Player;room.StrikePattern=2;
            foreach(var guard in room.Guards)guard.Strike=room.Player;
            if(hp>0)room.Hp=hp;
            call("Begin",h);tick(3);
        }
        void At(TurnMotion m,double ms)
        {
            m.Started=Stopwatch.GetTimestamp()-(long)(Stopwatch.Frequency*(ms/1000));
            tick(1);
        }
        string Text(string name)=>((TextBlock)w.FindName(name)).Text;
        void Edges()
        {
            var frame=(FrameworkElement)w.FindName("WorldFrame");
            var viewport=(FrameworkElement)w.FindName("Viewport");
            var rect=new Rect(frame.RenderSize);
            var arch=viewport.TransformToAncestor(frame).TransformBounds((Rect)call("ArchBounds",Combat));
            foreach(string id in new[]{"FoeBox","ActionBox"})
            {
                var card=(FrameworkElement)w.FindName(id);
                var actual=card.TransformToAncestor(frame).TransformBounds(new Rect(card.RenderSize));
                Test(card.IsVisible && rect.Contains(actual) && !actual.IntersectsWith(arch),
                    $"{id} in bounds, clear of the arch at {w.Width}×{w.Height}");
            }
        }
        w.Width=w.MinWidth;w.Height=w.MinHeight;w.UpdateLayout();
        New("Мечник");
        Incoming();Reload();
        Test(Combat.MarkCount(Combat.Player)==3 && Text("FoeThreat").Contains("Ударов по тебе — 3"),"three threats after load");
        Edges();Shot("squad-threat");
        void Hover(Point point)
        {
            w.GetType().GetField("cursor",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
                .SetValue(w,point);
            tick(2);
        }
        Hover((Point)call("Arena",Combat.Player));
        Test(Text("ActionName").Contains("×3") && Combat.Foes.All(enemy=>Text("ActionDetail").Contains(enemy.Name)),
            "hovering the victim identifies all attackers");
        Shot("squad-sources");
        Hover((Point)call("Arena",Combat.Leader.Position));
        Test(Combat.Enemy==Combat.Leader && Text("FoeThreat").Contains("Столбец") && Combat.State.Turn==0,
            "hovering the archer previews his own pattern for free");
        Shot("squad-pattern");Hover(new Point(-32,-32));
        int health=Combat.State.Hp,loss=Combat.TotalGuardLoss;
        KeyPress(Key.Q);
        var guard=(TurnMotion)get("turnMotion");
        Test(guard.Replies.Length==3 && Combat.State.Hp==health-loss && Text("StatusLine").Contains("Блок ×3"),
            "Q resolves all three");
        for(int i=0;i<guard.Replies.Length;i++)
        {
            int ms=guard.ReplyAt(i);
            var hit=guard.Replies[i];
            Test(hit.Result==StrikeResult.Block && hit.Counter>0 &&
                guard.ResponseAt(Combat.Player,ms)==i &&
                guard.LifeAt(ms-1).Hero-guard.LifeAt(ms).Hero==hit.Lost &&
                guard.LifeOf(hit.Source,ms+130)-guard.LifeOf(hit.Source,ms+131)==hit.Counter,
                $"impact {i+1} and riposte on their own frames");
        }
        At(guard,guard.ReplyAt(2)+25);capture("squad-block");
        var hp=Combat.Foes.Select(e=>e.CurrentHp).ToArray();
        Reload();
        Test(Combat.State.Hp==health-loss && hp.SequenceEqual(Combat.Foes.Select(e=>e.CurrentHp)),"no repeated counters on resume");
        w.Width=1680;w.Height=920;w.UpdateLayout();
        Incoming();Edges();Tile(new(2,7));
        Test(Combat.Replies.Count==3 && Combat.Replies.All(h=>h.Result==StrikeResult.Miss) &&
            Combat.State.Hp==health && Text("StatusLine").Contains("Промахи ×3"),"dodge all three with one move");
        var miss=(TurnMotion)get("turnMotion");
        At(miss,miss.ReplyAt(2)+24);capture("squad-dodge");
        var one=Start(level:1);
        var team=one.Battle;
        team.Player=new(3,6);team.Enemy=new(4,6);team.EnemyHp=1;team.Guards[0].At=new(7,6);
        call("Begin",one);tick(3);Tile(team.Enemy);
        Test(Combat.Remaining==1 && !Combat.CanExit && !Combat.CanLoot,"leader fell before guard");
        Exit();
        Test(Text("MenuQuote").Contains("Врата ещё закрыты") && Text("MenuQuote").Contains("Врагов 1"),
            "continue card counts the surviving guard");
        capture("squad-resume");
        call("QuickContinue_Click",null,new RoutedEventArgs());tick(3);
        Test(!Combat.Won && Combat.Enemy!=Combat.Leader && Combat.Enemy.IsAlive,"continue targets survivor");
        w.Width=1326;w.Height=800;w.UpdateLayout();
        var hook=Start("Крюкарь");
        team=hook.Battle;
        team.Player=new(2,6);team.Enemy=new(7,6);
        team.Guards[0].At=new(6,6);team.Guards[1].At=new(2,5);
        team.Guards[1].Strike=team.Player;
        call("Begin",hook);tick(3);
        KeyPress(Key.Q);Tile(team.Enemy);
        Test(Combat.Aiming && team.Turn==0,"Q blocked by front rank without spending the turn");
        Tile(team.Guards[0].At);
        Test(Combat.TrapFired && !Combat.Foes[1].IsAlive && Combat.Remaining==2 &&
             Combat.Replies.Single().Source==Combat.Foes[2],"pull only front foe, receive independent attack");
        Reload();
        Test(!Combat.State.TrapArmed && Combat.Remaining==2 && !Combat.CanLoot,"no revived guard or trap");
        var pet=Start("Друид");
        var id=pet.BearId;
        team=pet.Battle;
        team.Guards[0].At=new(4,6);team.Guards[1].At=new(8,6);
        call("Begin",pet);tick(3);KeyPress(Key.E);Tile(team.Guards[0].At);
        Test(Combat.BearStruck && Combat.BearTarget==Combat.Foes[1],"E sends Morosh to selected guard");
        Reload();Test(Combat.Bear.Id==id && Combat.State.Cub==new LabyrinthOfAncients.Models.GridPosition(3,6),"same companion at his new tile");
        Incoming(1);
        int wallet=State.Coins;
        KeyPress(Key.Q);
        var fatal=(TurnMotion)get("turnMotion");
        Test(Combat.State.Hp==0 && fatal.Replies.Length==1 && State.Battle==null &&
             Chronicle.Load((string)get("savePath")).Battle==null,"fatal hit saved at the entrance before visuals finish");
        int turn=Combat.State.Turn;
        Tile(new(2,7));KeyPress(Key.Q);KeyPress(Key.E);
        Test(Combat.State.Turn==turn && !Combat.SpecialAim && Combat.State.Hp==0,"no posthumous actions");
        At(fatal,fatal.LastHeroHit+90);capture("squad-defeat");
        At(fatal,fatal.Duration+1);tick(2);
        Test(Combat==null && State.Coins==wallet && Text("StatusLine").Contains("Поражение"),"return after the fatal hit only");
        Reload();
        Test(Combat==null && State.Coins==wallet && Trail.Nearby(State,RoadDungeon.All[0].Door),
            "reload at the same entrance, no loot");
        Console.WriteLine("Group inputs, HUD, synchronized hits, title, defeat and restart passed.");
    }
}
