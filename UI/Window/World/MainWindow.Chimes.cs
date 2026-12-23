using System.Windows;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;
using static LabyrinthOfAncients.UI.TurnMotion;
using static LabyrinthOfAncients.UI.MotionInk;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private ImageSource BellIcon(int note,bool lit=true,int swing=0)=>
        Art($"road-bell/{note}/{lit}/{swing}",19,19,a=>a.Bell(note,lit,swing));

    private void Chime_Click(object sender,RoutedEventArgs e)
    {
        if(fight is not {Won:false} f || Resolving(f) || Shade.IsVisible)return;
        if(!f.ChimeReady)
        {
            f.ExplainChime();
            patrolErrorUntil=Environment.TickCount64+1800;
            DrawFight();
            return;
        }
        f.AimChime();
        if(f.ChimeAim)gameAudio.PlayCue("bell-"+(int)story.Voice,0,0,.62f);
        DrawFight();
    }

    private void ChimeSwitch_Click(object sender,RoutedEventArgs e)
    {
        if(fight is not {ChimeAim:true} f || !story.HasVoices || Resolving(f) || Shade.IsVisible)return;
        f.NextVoice();
        gameAudio.PlayCue("bell-"+(int)story.Voice,0,0,.76f);
        DrawFight();
    }

    private (CaveEncounter? Room,int Turn,ChimeVoice Voice,bool Ready,bool Aim,bool Hint,bool Small) lastChime;
    private void ShowChime(CaveEncounter f)
    {
        bool ready=f.ChimeReady && !Resolving(f);
        bool hint=!f.Won && !f.Aiming && !f.State.ChimeSpent && !f.ChimeReady && !Resolving(f) &&
            !story.Has("help.off") && !story.Has("chime.used") && story.Has("awake") && f.Marked(f.Player);
        bool small=ActionBox.Width<161;
        var key=(f,f.State.Turn,story.Voice,ready,f.ChimeAim,hint,small);
        if(lastChime==key)return;
        lastChime=key;
        ChimeButton.Visibility=ready?Visibility.Visible:Visibility.Collapsed;
        ChimeSwitch.Visibility=ready && f.ChimeAim && story.HasVoices?Visibility.Visible:Visibility.Collapsed;
        ChimeHint.Visibility=hint?Visibility.Visible:Visibility.Collapsed;
        if(hint)
        {
            WaitingBell.Source=BellIcon(0,false);
            bool useful=reachable.Keys.Any(p=>p!=f.Player && !f.Marked(p) &&
                (!f.State.TrapArmed || !f.RouteTo(p).Contains(CaveEncounter.Trap)));
            if(!useful)ChimeHint.Visibility=Visibility.Collapsed;
            ChimeTip.Text=story.Name=="Мечник" || story.Name=="Крюкарь" && f.Landing!=null?
                "Или уйди с красного — сможешь вернуть удар.":"Уклонись — и сможешь вернуть удар.";
        }
        if(!ready)return;
        int voice=(int)story.Voice,pattern=f.State.ChimePattern!.Value;
        bool stars=ChimeStudy.Mastered(story);
        CaughtBell.Source=Art($"bell-badge/{voice}/{stars}",27,25,a=>a.BellBadge(voice,stars));
        CaughtPattern.Source=Art($"bell-shape/{pattern}/{voice}",24,24,a=>a.ChimeGlyph(pattern,voice));
        ChimeTitle.Text=f.ChimeAim?"R · Отмена":small?"R · Звон":"R · Перезвон";
        ChimeShape.Text=f.ChimeAim?$"Урон {f.ChimePower}":small?f.ShortPattern:f.CapturedName+"  ·  "+f.ChimePower;
        ChimeButton.ToolTip=$"Пойман узор «{f.CapturedName}». Раз за бой.\n{story.Voice.Title()} · {story.Voice.Rule()}"+
            (story.Pair==GearPair.Tide?$"\nПрибой   ·   +{GearPair.Ring} урона каждой цели":"");
        ChimeSwitch.ToolTip="Сменить напев без траты хода";
    }

    private void ChimeCard(CaveEncounter f)
    {
        var cast=f.ChimePreview;
        int exposed=0;
        foreach(var foe in f.Foes)
            if(f.Affects(foe,f.Player) && (cast==null || !cast.Silenced.Contains(foe) &&
                !(cast.Targets.Contains(foe) && foe.CurrentHp<=cast.Power)))exposed++;
        string preview=cast==null ? f.ChimeProblem??f.Feedback:
            $"ЛКМ · {cast.Targets.Length} × {cast.Power} урона"+(cast.Silenced.Length>0?$"\nСрыв замаха ×{cast.Silenced.Length}":"");
        if(cast!=null && f.ReturningLife(cast.Targets.Length) is >0 and var life)preview+=$"\nЛечение +{life} ОЗ";
        if(exposed>0 && cast!=null)preview+="\nТы под ударом!";
        if(f.Deployed && cast!=null && f.Foes.Any(foe=>f.Affects(foe,f.Bear!.Position) &&
            !cast.Silenced.Contains(foe) && !(cast.Targets.Contains(foe) && foe.CurrentHp<=cast.Power)))
            preview+="\nМорош под ударом!";
        Card(BellIcon((int)story.Voice),story.Voice.Title(),cast!=null?preview:
            story.Voice.Rule()+"\n"+preview,cast!=null && exposed>0);
    }

    private void PaintChimeAim(DrawingContext dc,CaveEncounter f,double size,double pulse)
    {
        string tint=story.Voice switch {ChimeVoice.Roll=>"#80FFBB",ChimeVoice.Hush=>"#B6C5FF",_=>"#FFDE7E"};
        var cast=f.ChimePreview;
        if(cast!=null)
        {
            foreach(var p in cast.Cells)
            {
                var centre=Arena(p);
                var rect=new Rect(centre.X-size/2+2,centre.Y-size/2+2,size-4,size-4);
                dc.PushOpacity(.18+pulse*.11);
                dc.DrawRectangle(Ink(tint),null,rect);
                dc.Pop();
                dc.DrawRectangle(null,new Pen(Ink(tint),p==cast.Centre?3:1.6),rect);
                if(f.OpponentAt(p)!=null)AimCorners(dc,centre,size,.46,"#FFF9D1");
            }
        }
        foreach(var p in f.ChimeCentres)
        {
            bool target=f.OpponentAt(p)!=null;
            var at=Arena(p);
            if(target && cast==null)AimCorners(dc,at,size,.43,tint);
            if(target || cast!=null)continue;
            double radius=Math.Round(size*.075);
            dc.DrawEllipse(Ink("#452936"),new Pen(Ink(tint),2),at,radius,radius);
        }
    }

    // Draw the prediction above the actors. A tall sprite can entirely
    // cover the outline on its floor tile, especially in a packed group.
    private void PaintChimeTargets(DrawingContext dc,CaveEncounter f)
    {
        if(f.ChimePreview is not {} preview)return;
        foreach(var foe in preview.Targets)
        {
            var centre=Arena(foe.Position);
            bool hush=preview.Silenced.Contains(foe);
            string tint=hush?"#BFCFFF":"#98FFD4";
            double d=Cell*.39;
            double n=Math.Max(2,Math.Round(Cell/20));
            foreach(int side in new[]{-1,1})
            {
                var point=centre+new Vector(d*side,Cell*.15);
                for(int j=0;j<4;j++)
                    dc.DrawRectangle(Ink(tint),null,new Rect(Math.Round(point.X+j*n*side),Math.Round(point.Y-j*n),n*1.6,(1+j*2)*n));
            }
            if(hush)
            {
                var at=centre-new Vector(0,Cell*.56);
                var ink=new MotionInk(dc,Math.Max(1,Cell/23));
                ink.Disc(at,Cell*.14,0x423045);
                ink.Line(at+new Vector(-d*.2,-d*.2),at+new Vector(d*.2,d*.2),Frost,1.3);
                ink.Line(at+new Vector(d*.2,-d*.2),at+new Vector(-d*.2,d*.2),Frost,1.3);
            }
        }
    }

    private void PaintChime(DrawingContext dc,TurnMotion motion,double ms,Point player,double px)
    {
        var ink=new MotionInk(dc,px);
        var hand=player-new Vector(0,px*8);
        if(motion.Caught>=0)
        {
            double u=(ms-motion.ReplyAt(motion.Caught))/391;
            if(u is >=0 and <1)
            {
                var origin=Arena(motion.Replies[motion.Caught].At);
                var to=hand-new Vector(0,px*8);
                var point=origin+(to-origin)*Smooth(u*1.6)-new Vector(0,px*Arc(u*1.6)*9);
                ink.Ring(origin,px*(3+8*u),.58,Gold);
                ink.Glint(point,Gold,.8+Arc(u));
                if(u>.41)
                {
                    dc.PushOpacity(Arc((u-.41)/.59));
                    dc.DrawImage(BellIcon(0),new Rect(to.X-6*px,to.Y-7*px,12*px,12*px));
                    dc.Pop();
                }
            }
        }
        if(motion.Chime is not {} cast)return;
        int tint=cast.Voice switch {ChimeVoice.Roll=>Mint,ChimeVoice.Hush=>Frost,_=>Gold};
        var centre=Arena(cast.Centre);
        double t=ms/motion.Contact;
        if(t<1.01)
        {
            var ray=centre-hand;
            var tip=hand+ray*Smooth(t)-new Vector(0,px*10*Arc(t));
            if(t<.83)ink.Ring(hand,(1+5*Arc(t))*px,1,tint);
            ink.Glint(tip,tint,1.3);
            for(int i=1;i<=5;i++)
            {
                double delay=Math.Max(0,t-i*.063);
                ink.Dot(hand+ray*Smooth(delay)-new Vector(0,px*10*Arc(delay)),i==1?Snow:tint,1.7-i*.2);
            }
        }
        double wave=(ms-motion.Contact)/272;
        if(wave is >=0 and <1.65)
        {
            dc.PushOpacity(Math.Min(1,Math.Max(0,(1.65-wave)*2)));
            foreach(var foe in cast.Targets)
            {
                int lost=motion.LifeOf(foe,motion.Contact-1)-motion.LifeOf(foe,motion.Contact);
                if(lost<=0)continue;
                var point=ProjectStep(motion.PathOf(foe).At(ms));
                var label=point-new Vector(0,Cell*(.84+.4*wave));
                if(label.Y<4)label=point+new Vector(0,Cell*.48);
                Caption(dc,"−"+lost,label,cast.Silenced.Contains(foe)?"#C9DCFF":"#A2FFDB");
            }
            dc.Pop();
        }
        if(wave is <0 or >1)return;
        dc.PushOpacity(1-wave*wave);
        foreach(var cell in cast.Cells)
        {
            var at=Arena(cell);
            ink.Ring(at,px*(2+wave*7),.67,tint,1.1);
            if(cell!=motion.From.Hero && cell!=motion.From.Bear)
                ink.Spark(at-new Vector(0,px*wave*6),wave,tint,cell==cast.Centre?10:4,7);
            AimCorners(dc,at,Cell,.32+.1*wave,cast.Voice==ChimeVoice.Hush?"#B5DBFF":"#FFF1B2");
        }
        dc.Pop();
    }

    private void SoundChime(ChimeCast cast,float pan,int delay)
    {
        var notes=cast.Voice.Notes();
        for(int i=0;i<notes.Length;i++)
            gameAudio.PlayCue("bell-"+notes[i],delay*i/(notes.Length-1),pan,i==notes.Length-1?.89f:.49f);
        gameAudio.PlayCue("bell-strike",delay,pan,.9f);
    }
}
