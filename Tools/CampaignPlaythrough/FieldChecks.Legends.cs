#nullable disable
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;

internal sealed partial class FieldChecks
{
    private void Hover(GridPosition p)
    {
        w.GetType().GetField("cursor",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
            .SetValue(w,call("Arena",p));
        tick(2);
    }

    // Fixed positions, real campaign window, input, HUD and save slots in the
    // isolated test build. Only stop the presentation clock for action poses.
    private void Legends()
    {
        w.Width=w.MinWidth;w.Height=w.MinHeight;w.UpdateLayout();
        New("Мечник");
        Chronicle Start(string id,string name="Мечник",SealRoom room=SealRoom.Ancient)
        {
            var h=new Chronicle{Name=name,Region="Долина",Rank=3};
            h.Flags.UnionWith(["awake","door","cub.fed","help.off","pass."+room]);
            h.Add(h.Mastery);
            var p=Outfitting.Find(id);
            h.Bag.Add(new Gear{Name=p.NameFor(h),Blueprint=id,Power=p.Power,Slot=p.Slot,Quality=GearQuality.Legendary,Worn=true});
            var s=room==SealRoom.None?new CaveEncounter(h,3).State:new CaveEncounter(h,seal:room).State;
            s.Player=new(4,6);s.Enemy=new(5,6);
            s.TrapArmed=false;
            return h;
        }
        string Text(string name)=>((TextBlock)w.FindName(name)).Text;
        TurnMotion Motion()=>(TurnMotion)get("turnMotion");
        void Pose(TurnMotion m,int ms,string shot)
        {
            m.Started=Stopwatch.GetTimestamp()-(long)(Stopwatch.Frequency*(ms/1000d));
            call("PaintFightFrame",m.Owner);
            capture(shot);
        }
        void Begin(Chronicle state)
        {
            call("Begin",state);tick(3);
            Hover(Combat.Leader.Position);
            var id=state.VisibleWeapon;
            Test(Text("RelicStatus")==Combat.RelicStatus && Text("RelicName")==Outfitting.Find(id).Title &&
                ((Image)w.FindName("RelicIcon")).Source!=null,"real weapon banner · "+id);
        }
        void Fit()
        {
            w.UpdateLayout();
            var view=(FrameworkElement)w.FindName("WorldFrame");
            foreach(string id in new[]{"FoeBox","RelicBanner","ActionBox"})
            {
                var card=(FrameworkElement)w.FindName(id);
                var rect=card.TransformToAncestor(view).TransformBounds(new Rect(card.RenderSize));
                Test(card.IsVisible && new Rect(view.RenderSize).Contains(rect),"bounds "+id+" · "+w.Width);
            }
        }
        foreach(var (room,role) in new[]{(SealRoom.Stone,"Мечник"),(SealRoom.Prism,"Друид"),
            (SealRoom.Ember,"Крюкарь"),(SealRoom.Ancient,"Мечник")})
        {
            var h=Start(room==SealRoom.Prism?"abysmal":"brand",role,room);
            h.Flags.Remove("help.off");
            h.Battle.EnemyHp/=2;h.Battle.Hp-=16;h.Battle.Cub=null;
            Begin(h);
            Tile(Combat.Leader.Position);
            ReadyShot("legend-windup-"+room);
            var before=Combat;
            int pattern=before.Signature;
            Test(pattern!=0 && Text("FoeThreat").Contains(CaveEncounter.PatternName(pattern)),"named signature "+room);
            Fit();
            var warned=before.Grid.Tiles.Cast<GridTile>().Select(x=>new GridPosition(x.X,x.Y)).Where(before.SignatureAt).ToArray();
            Reload();
            var f=Combat;
            Test(f.State.Seal==room && f.Signature==pattern && warned.All(f.Marked),"threat after save "+room);
            var step=f.SafeStep(f.Steps()).Value;
            Test((GridPosition)get("signatureStep")==step && !f.Marked(step),"marked safe step after reload");
            int life=f.State.Hp;
            Tile(step);
            var m=Motion();
            Test(m.From.Footprint.SequenceEqual(warned) && m.SignatureReply==0 && f.Result==StrikeResult.Miss &&
                life==f.State.Hp && f.ChimeReady,"exact impact and dodge "+role);
            Pose(m,m.ReplyAt(0)+68,"legend-impact-"+room);
            ReadyShot("legend-caught-"+room);
            var caught=State.Snapshot();
            Reload();f=Combat;
            Test(f.State.Seal==room && State.Snapshot()==caught && f.ChimeReady && f.State.ChimePattern==pattern,
                "same guardian, turn and captured attack after reload "+room);
            KeyPress(Key.R);Hover(f.Leader.Position);
            var cast=f.ChimePreview;
            Test(cast?.Pattern==pattern && cast.Targets.Contains(f.Leader),"aim after reload "+room);
            if(room==SealRoom.Prism)Test(Text("ActionDetail").Contains("Лечение +6"),"healing forecast");
            Shot("legend-aim-"+room);
            int old=f.State.EnemyHp;
            Tile(cast.Centre);
            m=Motion();
            Test(m.LifeOf(f.Leader,m.Contact-1)==old && m.LifeOf(f.Leader,m.Contact)==Math.Max(0,old-cast.Power),
                "contact at animation frame · "+room);
            if(room==SealRoom.Prism)Test(m.LifeAt(m.Contact).Hero-m.LifeAt(m.Contact-1).Hero==Legend.Life,"wave and healing together");
            Pose(m,m.Contact+65,"legend-chime-"+room);
            Reload();Test(Combat.State.ChimeSpent && !Combat.ChimeReady,"no repeat after save · "+room);
            if(room==SealRoom.Ember){w.Width=1520;w.Height=892;w.UpdateLayout();}
        }
        w.Width=w.MinWidth;w.Height=w.MinHeight;w.UpdateLayout();
        foreach(var site in new[]{RoadDungeon.All[0],RoadDungeon.HighTower})
        {
            var h=new Chronicle{Name="Мечник",Region=site.Door.Region,X=site.Door.X,Y=site.Door.Y+1,Rank=3};
            h.Flags.UnionWith(["awake","door","help.off"]);
            if(site.Tower)h.Values["floor."+site.Id]=9;
            call("Begin",h);tick(3);
            call("AtDungeon",site);tick(3);
            int energy=h.Energy,coins=h.Coins;
            OnScreen("Пройти в коридор");
            Shot("legend-entrance-"+site.Id);
            var expected=Treasury.NextLegend(h,site,h.DepthOf(site)).Value;
            var panel=Options.Children.OfType<Border>().Select(b=>b.Child).OfType<DockPanel>()
                .SelectMany(d=>d.Children.OfType<StackPanel>()).SelectMany(p=>p.Children.OfType<TextBlock>()).Select(t=>t.Text);
            Test(panel.Any(t=>t.Contains(Outfitting.Find(expected.Id).Title) &&
                t.Contains(site.Tower?"Этаж 10":"шанс 1 из 5")),"clear guaranteed or possible reward · "+site.Name);
            Pick("О пути и наградах");
            Test(panel.Contains(Legend.Rule(expected.Id)) && h.Coins==coins && h.Energy==energy && h.Bag.Count==0,
                "free reward preview");
            Shot("legend-loot-"+site.Id);
            Pick("К арке");Pick("Пройти в коридор");KeyPress(Key.M);
            OnScreen("Войти в зал");
            if(site.Tower)
            {
                Test(panel.Contains(Legend.Rule(expected.Id)),"next floor prize");
                Shot("legend-hall");
            }
            Back();
        }
        var bag=Start("brand",room:SealRoom.None);
        var s=bag.Battle;
        s.Guards[0].At=new(6,6);s.Guards[1].At=new(8,6);
        Begin(bag);
        Tile(Combat.Leader.Position);Tile(Combat.Leader.Position);
        ReadyShot("legend-charged");
        Reload();Hover(Combat.Leader.Position);
        Fit();
        var secondary=Combat.Splash().ToArray();
        Test(secondary.Length>0 && Text("ActionDetail").Contains("Ещё "+secondary.Length) && Combat.Memory==2,"charged forecast");
        Shot("legend-splash");
        Tile(Combat.Leader.Position);
        var strike=Motion();
        Test(strike.Pulses.Length==1+secondary.Length && secondary.All(p=>
            strike.LifeOf(p.Foe,strike.Contact-1)-strike.LifeOf(p.Foe,strike.Contact)==p.Amount),"exact splash at contact");
        Pose(strike,strike.Contact+88,"legend-flare");
        Reload();Test(Combat.Memory==0,"brand consumed");
        var tank=Start("vigil");
        s=tank.Battle;s.Hp=1;s.Strike=s.Player;
        Begin(tank);Tile(s.Enemy);
        var vow=Motion();
        Test(vow.Pulses.Single().Reply==0 && s.Hp==1,"vow at 1 HP");
        Pose(vow,vow.ReplyAt(0)+95,"legend-vow");
        Reload();Test(Combat.Memory==1 && Combat.State.Hp==1,"vow remains consumed");
        var ember=Start("watchfire","Крюкарь");
        s=ember.Battle;s.Strike=s.Player;
        Begin(ember);Tile(new(3,6));
        var back=Motion();
        int at=back.PulseAt(back.Pulses.Single());
        Test(at>back.ReplyAt(0) && back.LifeOf(Combat.Leader,at-1)-back.LifeOf(Combat.Leader,at)==Legend.Revenge,"counter after miss");
        Pose(back,at+23,"legend-return");
        var moon=Start("moonbow");
        moon.Battle.Player=new(1,6);Begin(moon);
        Tile(new(3,6));Reload();
        Test(Combat.AttackRange==2 && Combat.MoonReady,"lunar reach");
        Tile(Combat.Leader.Position);
        var cut=Motion();
        Test(cut.Pulses.Single().Amount==Legend.Moon && !Combat.MoonReady,"lunar charge spent");
        Pose(cut,cut.Contact-32,"legend-moon");
        var sky=Start("redsky","Друид");
        sky.Battle.EnemyHp=95;Begin(sky);
        Tile(Combat.Leader.Position);
        var sweep=Motion();
        Test(sweep.Pulses.Single().Amount==Legend.Finish,"finisher from low health");
        Pose(sweep,sweep.Contact+49,"legend-finish");
        var star=Start("zenith",room:SealRoom.None);
        star.Battle.Guards[0].At=new(7,6);
        Begin(star);KeyPress(Key.Q);Reload();Hover(Combat.Leader.Position);
        Test(Combat.Memory==1 && Combat.Splash().Any(),"charged by shield");
        Shot("legend-zenith");
        Tile(Combat.Leader.Position);
        var stars=Motion();
        Test(stars.Pulses.Length>1 && Combat.Memory==0,"multiple stars");
        Pose(stars,stars.Contact-29,"legend-stars");
        var interrupt=Start("zenith","Крюкарь",SealRoom.Stone);
        s=interrupt.Battle;s.Player=new(3,6);s.EnemyHp=90;
        s.Strike=s.Player;s.StrikePattern=CaveEncounter.Horns;
        Begin(interrupt);KeyPress(Key.Q);Tile(s.Enemy);
        Test(Motion().SignatureReply<0 && Combat.Replies.Count==0 && !Combat.ChimeReady,"interrupted attack has no hit or catch");
        Exit();
    }
}
