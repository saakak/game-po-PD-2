#nullable disable
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

internal sealed partial class FieldChecks
{
    private void MobTechniques()
    {
        New("Мечник");
        w.Width=w.MinWidth;w.Height=w.MinHeight;w.UpdateLayout();
        void Open(int depth,string role="Мечник",int siteIndex=0,int floor=2,EncounterId trip=EncounterId.None)
        {
            var site=RoadDungeon.All[siteIndex];
            var h=new Chronicle{Name=role,Region=site.Door.Region,X=site.Door.X,Y=site.Door.Y+1,Experience=400};
            h.Flags.UnionWith(["awake","door","help.off"]);
            h.Values["floor."+site.Id]=floor-1;
            if(trip!=EncounterId.None)h.Values["ticket."+trip]=h.Day;
            var state=depth==0 && trip==EncounterId.None?h.Descend(site).State:new CaveEncounter(h,depth,trip:trip).State;
            // Keep the attacker, terrain and all turn rules. Isolate one
            // enemy for each screenshot so the recorded cells are unambiguous.
            foreach(var slot in state.Guards)slot.Hp=0;
            if(depth!=0 || floor==1 || trip!=EncounterId.None){state.Player=new(5,6);state.TrapArmed=false;}
            if(role=="Друид"){state.Player=new(3,6);state.Cub=new(5,6);}
            if(trip!=EncounterId.None)state.Hp=state.MaxHealth/2;
            call("Begin",h);tick(3);
        }
        void Frame(string name,int lag)
        {
            var m=(TurnMotion)get("turnMotion");
            m.Started=Stopwatch.GetTimestamp()-(long)(Stopwatch.Frequency*((m.ReplyAt(0)+lag)/1000d));
            tick(1);capture(name);
        }
        void Confirm(string name,StrikeTrait expected)
        {
            ReadyShot(name);
            var mob=Combat.SpecialAttacker;
            Test(mob!=null && Combat.Technique(mob)?.Trait==expected,"armed "+expected);
            var text=(TextBlock)w.FindName("FoeRole");
            Test(text.Text.Contains(Combat.Technique(mob).Value.Name),"HUD "+text.Text);
            var cells=Combat.Steps().Keys.Where(Combat.Marked).ToArray();
            Reload();
            Test(Combat.Technique(Combat.Leader)?.Trait==expected &&
                cells.SequenceEqual(Combat.Steps().Keys.Where(Combat.Marked)),"saved threat "+expected);
        }
        Open(0);
        Tile(new(2,6));KeyPress(Key.Q);KeyPress(Key.T);
        Confirm("volley-aim",StrikeTrait.Volley);
        int hp=Combat.State.Hp,loss=Combat.TotalGuardLoss;
        KeyPress(Key.Q);
        var volley=Combat.Replies.Single();
        Test(volley.Cells.Length>1 && volley.Result==StrikeResult.Block &&
            hp-Combat.State.Hp==loss && Combat.State.Strike==null,"multiple arrows, single loss");
        Frame("volley-flight",-67);
        Test(((TextBlock)w.FindName("ActionName")).Text.Contains(volley.Technique.Value.Name),"volley name through release");
        ReadyShot("volley-draw");
        Test(!((TextBlock)w.FindName("ActionName")).Text.Contains(volley.Technique.Value.Name),"card clears after impact");
        Open(2);KeyPress(Key.Q);KeyPress(Key.Q);
        Confirm("split-aim",StrikeTrait.Heavy);
        var safe=Combat.Steps().Keys.First(c=>c!=Combat.Player && !Combat.Marked(c));
        hp=Combat.State.Hp;
        Tile(safe);
        Test(Combat.State.Hp==hp && Combat.Replies.Single().Result==StrikeResult.Miss &&
            !Combat.WindingUp,"dodge and recovery");
        Frame("split-impact",55);
        w.Width=1340;w.Height=840;w.UpdateLayout();
        Open(1);KeyPress(Key.Q);KeyPress(Key.Q);
        Confirm("drain-aim",StrikeTrait.Siphon);
        Tile(Combat.Leader.Position);
        var reply=Combat.Replies.Single();
        int after=Combat.State.EnemyHp;
        var motion=(TurnMotion)get("turnMotion");
        Test(reply.Restored>0 && motion.LifeAt(motion.ReplyAt(0)+45).Enemy==after-reply.Restored &&
            motion.LifeAt(motion.ReplyAt(0)+120).Enemy==after,"drain timed with actual contact");
        Frame("drain-impact",147);
        Reload();
        Test(Combat.State.EnemyHp==after && Combat.Technique(Combat.Leader)==null,"no replay on reload");

        Open(0,"Крюкарь");
        Tile(new(2,6));Tile(Combat.Leader.Position);KeyPress(Key.T);
        Confirm("hook-aim",StrikeTrait.Volley);
        hp=Combat.State.Hp;
        KeyPress(Key.Q);Tile(Combat.Leader.Position);
        Test(Combat.State.Hp==hp && Combat.Replies.Count==0 && Combat.Leader.GridX<6,"hook stops the volley");
        ReadyShot("hook-stop");
        Reload();
        Test(Combat.Leader.IsAlive && !Combat.State.Primed && Combat.SpecialAttacker==null,
            "a broken volley stays broken after reload");

        Open(1,"Друид");
        Tile(new(4,6));Tile(new(3,6));
        Confirm("cub-aim",StrikeTrait.Siphon);
        int bear=State.BearHp;
        var id=State.BearId;
        Test(Combat.Deployed && Combat.State.Strike==Combat.Bear.Position &&
             !Combat.Marked(Combat.Player),"only the cub is targeted after reload");
        Test(((TextBlock)w.FindName("ActionDetail")).Text.Contains("отозвать Мороша"),"druid recall hint");
        KeyPress(Key.Q);
        Test(Combat.Replies.Single().Result==StrikeResult.Miss && !Combat.Deployed &&
             Combat.Replies.Single().Restored==0,"recall denies drain");
        Tile(new(4,6));KeyPress(Key.Q);Reload();
        Test(Combat.Deployed && State.BearId==id && State.BearHp==bear,"same cub after special");

        Open(0,floor:1);KeyPress(Key.Q);KeyPress(Key.Q);
        Confirm("spear-aim",StrikeTrait.Pierce);
        hp=Combat.State.Hp;loss=Combat.TotalGuardLoss;
        KeyPress(Key.Q);
        Test(Combat.Replies.Single().Result==StrikeResult.Block && hp-Combat.State.Hp==loss,"block spear");
        Frame("spear-impact",15);
        Open(0,siteIndex:1,floor:1);KeyPress(Key.Q);KeyPress(Key.Q);
        Confirm("ember-aim",StrikeTrait.Centre);
        var side=Combat.Steps().Keys.First(c=>c!=Combat.Player && Combat.Marked(c));
        loss=Combat.IncomingDamage(Combat.Leader,side);
        Hover(side);
        Test(((TextBlock)w.FindName("ActionDetail")).Text.Contains("до защиты — "+loss),"damage at hovered cell");
        Tile(side);
        Test(Combat.Replies.Single().Lost==loss && loss<Combat.Leader.EffectiveDamage,"step to cooler edge");
        Frame("ember-impact",40);
        Open(0,trip:EncounterId.CopperThieves);KeyPress(Key.Q);KeyPress(Key.Q);
        Confirm("robber-aim",StrikeTrait.Finisher);
        loss=Combat.IncomingDamage(Combat.Leader,Combat.Player);
        Tile(Combat.Leader.Position);
        Test(Combat.Replies.Single().Lost==loss && loss>Combat.Leader.EffectiveDamage,"wounded finisher");
        Frame("robber-impact",50);
    }
}
