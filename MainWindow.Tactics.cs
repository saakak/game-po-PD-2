using System.Windows;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private CaveEncounter? fight;
    private TurnMotion? turnMotion;
    private double Cell=>Math.Max(2,2*Math.Floor(Math.Min(Math.Min(Viewport.ActualWidth/17,
        (Viewport.ActualHeight-32)/12)*(1+.1*battleZoom),(Viewport.ActualWidth-296)/12)/2));
    private Point CaveCentre => new(Math.Round(Viewport.ActualWidth/2),Math.Round(Viewport.ActualHeight/2)+14+Math.Round(battlePan));
    private Point Arena(GridPosition p) => CaveCentre+new Vector((p.X-5.5)*Cell,(p.Y-5.5)*Cell);
    private Rect GatePanel(CaveEncounter f)
    {
        var room=f.Grid.Room;
        var centre=Arena(room.ExitWall);
        double width=room.ExitNormal.X==0?3*Cell:Cell;
        double height=room.ExitNormal.X==0?Cell:3*Cell;
        return new Rect(centre.X-width/2,centre.Y-height/2,width,height);
    }
    private Rect ArchBounds(CaveEncounter f)
    {
        var panel=GatePanel(f);
        // Only the opening and its stone jambs accept clicks. The two
        // outside sconces and every square of playable floor stay separate.
        if(f.Grid.Room.ExitNormal.X==0)panel.Inflate(-Cell/2,0);
        else panel.Inflate(0,-Cell/2);
        return panel;
    }
    private GridPosition Aim(Point p)
    {
        if(fight is { Won:true } f && (ArchBounds(f).Contains(p) ||
            ReferenceEquals(guideRoom,f) && gateSign.Contains(p)))return f.Grid.Room.Exit;
        return new((int)Math.Floor((p.X-CaveCentre.X)/Cell+6),(int)Math.Floor((p.Y-CaveCentre.Y)/Cell+6));
    }
    private void Dungeon()
    {
        if(story.Has("cave"))
        {
            if(story.Has("bell.restored"))
            {
                Say("За вторыми вратами ждёт первый дозорный. У Этта печать камня и ключ от нижней клети.");
                SealFight(SealRoom.Stone);
            }
            Say("Восставший повержен. У колокола лежат вещи дозора.");
            if(story.Has("watch.taken") && !story.Has("watch.paid") && !story.Has("watch.badge"))
                Choice("Осмотреть вещи и забрать жетон",()=>{
                    if(story.CollectBadge()) FinishAction("Жетон дозора получен");
                });
            if(story.Name=="Друид" && story.BearHp<=0) Say("Перед тренировкой дай Морошу отдохнуть дома.");
            else Choice("Повторить бой • без наград и затрат энергии",StartFight);
            Back();return;
        }
        string? blocked=!story.Has("awake")?"Пройди урок Эйры у колодца.":
            story.Name=="Друид" && story.BearHp<=0?"Морош ранен. Отдохните дома.":
            story.Energy<25?"Нужно 25 энергии. Отдохни дома.":null;
        if(blocked!=null)Say(blocked);
        if(blocked==null)
        {
            Say(story.Name switch
            {
                "Друид"=>"Морош уже рядом. Шагни в сторону, чтобы бить мимо него.",
                "Крюкарь"=>"Восставший стоит за шипами. Стяни его крюком, как у Эйры.",
                _=>"Подойди к Восставшему. На замахе подними щит и ударь в ответ."
            });
            Say("Ур. 2   ·   Стартового оружия хватит. После победы выйди через арку.");
        }
        if(blocked==null)BattleChoice("Войти в пещеру   ·   −25 энергии за победу",StartFight);
        Back();
    }
    private void StartFight()
    {
        fight=new CaveEncounter(story);
        gameAudio.SetBiome(BiomeType.ForgottenCatacombs);
        CloseSheet();
        DrawFight();
    }

    private bool Resolving(CaveEncounter room)=>turnMotion is {} motion && motion.Owner==room &&
        !room.Won && motion.Age<motion.ReadyAt;

    // The entrance sheet covers the travel HUD. Use the same single dressing
    // without entering the room, advancing time or consuming an entry ticket.
    private void BattleChoice(string label,Action enter,ImageSource? icon=null)
    {
        var entry=Choice(label,enter);
        if(icon!=null)Illustrated(entry,icon);
        int health=story.JourneyHealth,maximum=story.BattleHealth;
        if(health>=maximum || fight!=null)return;
        int amount=story.TravelHeal;
        if(amount<=0)
        {
            Say($"Здоровье {health}/{maximum}   ·   Бинт потрачен. Сон восстановит силы.");
            return;
        }
        System.Windows.Controls.Button? aid=null;
        aid=Choice($"Перевязка   ·   {health} → {health+amount} из {maximum}   ·   1 бинт",Use);
        Illustrated(aid,HudArt.Heart);
        void Use()
        {
            if(aid==null)return;
            int index=Options.Children.IndexOf(aid);
            if(index<0 || !story.DressOnRoad())return;
            RemoveReply(aid);
            Options.Children.Insert(index,Line($"Здоровье {story.JourneyHealth}/{maximum}   ·   Бинт использован",15,"#A6E5B4",true));
            RefreshWorldReadout();
            gameAudio.PlayCue("heal");
        }
    }

    private void ShowDressing(CaveEncounter? f)
    {
        int amount=f?.HealAmount??story.TravelHeal;
        int hp=f?.State.Hp??story.JourneyHealth;
        int max=f?.State.MaxHealth??story.BattleHealth;
        bool shown=f?.State.Practice!=true && hp>0 && hp<max;
        DressingButton.Visibility=shown?Visibility.Visible:Visibility.Collapsed;
        FoeBox.Margin=new Thickness(0,shown?39:0,0,0);
        if(!shown)return;
        // The travelling map spans the header row. The battle surface starts
        // below it already, so only offset the travel control.
        DressingButton.Margin=new Thickness(12,3+(f==null?Journey.RowDefinitions[0].Height.Value:0),0,0);
        DressingButton.IsEnabled=amount>0;
        bool danger=f is {Won:false};
        string life=danger?"":$"{hp}/{max}   ·   ";
        DressingButton.Content=life+(amount>0?$"T   +{amount}"+(danger?"  ·  ход":""):"Бинт ×0");
        DressingButton.ToolTip=amount>0?
            (f?.DewActive==true?"Живая роса   ·   ":"")+$"Перевязка  +{amount} здоровья. "+(danger?"Займёт ход. ":"")+"Новый бинт после победы или сна.":
            "Бинт использован. Победи в бою или выспись.";
    }

    private void Dressing_Click(object sender,RoutedEventArgs e)
    {
        if(Shade.IsVisible || !DressingButton.IsEnabled || fight==null && !DressingButton.IsVisible)return;
        if(fight is {} f)
        {
            if(Resolving(f) || f.Won && turnMotion is {} last && last.Age<last.ReadyAt)return;
            bool inCombat=!f.Won;
            var origin=TurnOrigin.Capture(f);
            if(!f.DressWound())return;
            if(inCombat)
            {
                ResolveAction(true,origin);
                return;
            }
            turnMotion=null;
            DrawFight();
        }
        else
        {
            int amount=story.TravelHeal;
            if(!story.DressOnRoad())return;
            RefreshWorldReadout();
            Tell($"Перевязка   ·   +{amount} здоровья");
        }
        gameAudio.PlayCue("heal");
        SaveJourney();
    }

    private void BattleSkill_Click(object sender,RoutedEventArgs e)
    {
        if(fight is not {} f || Resolving(f))return;
        var origin=TurnOrigin.Capture(f);
        bool aiming=f.Aiming;
        bool spent=f.Ability();
        ResolveAction(spent,origin,aiming!=f.Aiming);
    }
    private void BattleMastery_Click(object sender,RoutedEventArgs e)
    {
        if(fight is not {Won:false} f || story.MasterRank==0 || Resolving(f))return;
        f.AimMastery();
        DrawFight();
    }
    private void SelectCell(Point point)
    {
        if(fight is not {State.Hp:>0} f || Resolving(f))return;
        var cell=Aim(point);
        if(AimClearedRoom(cell))return;
        f.Inspect(cell);
        var origin=TurnOrigin.Capture(f);
        ResolveAction(f.Select(cell),origin);
    }
    private void ResolveAction(bool spent,TurnOrigin origin,bool changedAim=false)
    {
        var f=fight!;
        if(f.State.BellCave)patrolErrorUntil=spent || changedAim?0:Environment.TickCount64+2200;
        if(spent)
        {
            var motion=turnMotion=new TurnMotion(f,origin,turnMotion);
            // Sequence simultaneous actions on the audio sample clock. A returning
            // strike must never replace a cast, the companion or a sprung trap.
            float Pan(int x)=>Math.Clamp((x-f.Player.X)*.085f,-.35f,.35f);
            float side=Pan(motion.Focus.GridX);
            if(motion.Chime is {} chime)SoundChime(chime,Pan(chime.Centre.X),motion.Contact);
            else gameAudio.PlayCue(f.Sound,0,-side);
            if(motion.Pulses.Length>0)
            {
                var pulse=motion.Pulses[0];
                SoundLegend(f.Relic!,motion.PulseAt(pulse),Pan(pulse.At.X));
            }
            if(motion.Caught>=0)gameAudio.PlayCue("bell-catch",motion.ReplyAt(motion.Caught)+38,0,.83f);
            if(f.Executed!=null || f.Sound=="hook")
            {
                // Each E clip carries the weapon or movement. Add just the
                // material impact at contact, including the bear's charge.
                gameAudio.PlayCue(motion.Focus.HitCue,motion.Contact,side,.82f);
            }
            else if(f.Sound is "sword" or "thorn" or "bolt")
                gameAudio.PlayCue(origin.Repeat?"shield":motion.Focus.HitCue,motion.Contact,side,.88f);
            if(f.BearStruck && f.Sound!="rush") gameAudio.PlayCue(story.BearStage>=3?"maul":"claw",motion.BearHit,Pan(motion.CompanionTarget?.GridX??motion.Focus.GridX));
            if(f.ArrivedThisTurn!=null)gameAudio.PlayCue("threshold",115,Pan(f.Grid.Room.Exit.X),.67f);
            if(f.TrapFired) gameAudio.PlayCue("trap",motion.TrapAt,Pan(CaveEncounter.Trap.X));
            for(int i=0;i<motion.Replies.Length;i++)
            {
                var reply=motion.Replies[i];
                int delay=motion.ReplyAt(i)-88;
                float from=Pan(reply.Source.GridX);
                float gain=i==0?1f:.78f;
                gameAudio.PlayCue(reply.Cue,delay,from,gain*(reply.Result==StrikeResult.Hit?.74f:.39f));
                gameAudio.PlayCue(reply.ImpactCue,delay+88,Pan(reply.At.X),gain);
                if(reply.Technique is {} move)
                {
                    string accent=move.Trait switch
                    {
                        StrikeTrait.Heavy=>"maul",StrikeTrait.Volley=>"bolt",
                        StrikeTrait.Siphon=>"bell-catch",StrikeTrait.Finisher=>"claw",
                        StrikeTrait.Pierce=>"counter",_=>"burn"
                    };
                    gameAudio.PlayCue(accent,move.Trait==StrikeTrait.Volley?Math.Max(0,delay-54):delay+43,from,gain*.45f);
                }
                if(reply.Counter>0)gameAudio.PlayCue("counter",motion.CounterAt(i),from,gain*.85f);
            }
            if(f.State.Hp<=0)
            {
                // Commit the return to the entrance before playing the last hit.
                // Closing the window during that beat must not save a dead hero.
                story.Battle=null;
                gameAudio.PlayCue("death",motion.LastHeroHit+62);
            }
            else if(f.ClearedThisTurn) { gameAudio.Calm();gameAudio.PlayCue("gate",motion.KillAt+175); }
            else if(f.Signature!=0)
            {
                int delay=Math.Max(motion.ReadyAt,motion.ThreatAt);
                gameAudio.PlayCue(f.Signature switch
                {
                    CaveEncounter.Horns=>"QWE_TitanEye",CaveEncounter.Crown=>"EEE_AbyssGaze",
                    CaveEncounter.Fangs=>"QEE_LavaSeal",_=>"WWW_VoidSphere"
                },delay,Pan(f.Leader.GridX),.42f);
            }
            else if(f.WindingUp && f.Result==StrikeResult.None) gameAudio.PlayCue("intent",motion.ThreatAt);
            SaveJourney();
        }
        DrawFight();
    }
    private void LeaveFight(bool lost=false)
    {
        if(fight==null || !lost && fight.Won && !fight.CanExit) return;
        bool cleared=fight.Won && !lost;
        var previous=fight;
        if(cleared && previous.Dungeon!=null && !story.LeaveDungeon(previous))
        {
            Tell("Не удалось пройти через врата. Зал сохранён.");return;
        }
        if(cleared && previous.Trial!=null && !story.LeaveWithSeal(previous))
        {
            Tell("Не удалось забрать печать. Состояние зала сохранено.");
            return;
        }
        if(cleared && previous.Trip!=null && !story.FinishExcursion(previous))
        {
            Tell("Не удалось получить награду за вылазку. Состояние боя сохранено.");
            return;
        }
        fight=null;
        WorldAmbience();
        story.Battle=null;
        ResetFightHud();
        if(cleared)
        {
            gameAudio.PlayCue("transition");
            if(previous.Dungeon!=null)DungeonLanding(previous);
            else if(previous.Trip is {} trip) ExcursionPayout(trip);
            else if(previous.Trial!=null) SealLanding(previous.State.Seal);
            else if(previous.InMine) MineLanding(previous.State.MineDepth,previous.State.Practice);
            else Tell(story.CollectBadge() ? "Жетон дозора получен   ·   Теперь к Вельту" : "Пещера зачищена.");
        }
        else Tell(previous.State.BellCave && !previous.State.Practice && story.Name=="Друид" && story.BearHp<=0 ?
            (lost?"Поражение. ":"")+"Морош ранен. Выспись дома, чтобы вернуться в бой." :
            lost ? "Поражение. Попробуй снова у входа." :
            previous.Dungeon!=null ? "Ты у входа. Пройденные залы сохранены, новая плата не нужна." :
            previous.Trip!=null ? "Ты вышел из боя. До конца дня за повторный вход доплаты нет." :
            previous.Trial!=null ? "Ты у входа. За повторный бой энергия не спишется." :
            previous.InMine ? "Вы вернулись к подъёмнику." : "Вы отступили к пещере.");
        SaveJourney();
    }
    private void ResetFightHud()
    {
        turnMotion=null;
        arenaBase=null; baseRoom=null;
        TacticalCards.Visibility=Visibility.Collapsed;
        previewBattle=null;
        BattleSkill.Visibility=BattleMastery.Visibility=Visibility.Collapsed;
        JourneyMap.Visibility=JourneyJournal.Visibility=Visibility.Visible;
    }
    private bool saveNoticeShown;
    private bool walkingToAction;
    private bool InClearedWalk(CaveEncounter room)=>room.Won && turnMotion is {Cue:"stone"} m &&
        m.Owner==room && m.Age<m.Hero.End;

    private void DrawFight()
    {
        ApplyZoom();
        var f=fight!;
        QuarterHud(false);
        JourneyMap.Visibility=JourneyJournal.Visibility=Visibility.Collapsed;
        BattleSkill.Visibility=f.Won ? Visibility.Collapsed : Visibility.Visible;
        BattleSkill.Content="Q   ·   "+f.Skill;
        UpdateJourneyHud(f);
        walkingToAction=InClearedWalk(f);
        UseButton.Visibility=f.Won && !f.CanExit && !f.CanLoot ? Visibility.Collapsed : Visibility.Visible;
        UseButton.Content=f.CanLoot?"F · Сундук":f.Won ? f.InMine && !f.IsKeeper || f.Dungeon is {} room && f.State.Floor<story.RoomCount(room) ? "F · В проход":"F · Выйти" : "Отступить";
        UseButton.Tag=f.CanLoot?HudArt.Chest:f.Won?HudArt.Steps:null;
        UseButton.IsEnabled=!f.Won || f.CanExit || f.CanLoot;
        string payout=f.State.Practice ? "Тренировка завершена." : "Победа · 120 опыта, 65 м., бляха и лом.";
        if(f.Trip is {} trip)payout=$"Врата открыты   ·   +{trip.Xp} опыта и {trip.Purse} м. у выхода.";
        if(f.Trial is {} arena) payout=$"Врата открыты • {arena.Xp} опыта и {arena.Coins} медных у выхода.";
        if(f.InMine && !f.State.Practice)
        {
            var pay=Chronicle.ChamberReward(f.State.MineDepth);
            payout=$"Победа · {pay.Xp} опыта, {pay.Coins} м., кварц и шелуха.";
        }
        StatusLine.Text=f.Won ? payout : f.Feedback;
        if(f.Dungeon!=null && f.Won)
        {
            StatusLine.Text=f.State.ChestTaken?f.ChestSummary:
                f.CanLoot && f.CanExit?"F откроет сундук. Щелчок по арке выведет из зала.":
                f.CanLoot?"Можно уйти без добычи.":"Нажми на сундук, чтобы забрать добычу до выхода.";
        }
        if(walkingToAction)
        {
            StatusLine.Text=f.CanLoot?"Идём к сундуку.":f.CanExit?$"Идём {f.GateDirection}.":"Идём по залу.";
            if(f.CanExit || f.CanLoot)
            {
                UseButton.Content=f.CanLoot?"F · Забрать":"F · Пройти";
            }
        }
        if(f.State.Hp<=0)
        {
            BattleSkill.Visibility=BattleMastery.Visibility=UseButton.Visibility=Visibility.Collapsed;
            TacticalCards.Visibility=Visibility.Collapsed;
            StatusLine.Text="Последний удар…";
        }
        if(pendingSave) StatusLine.Text=SaveNotice;
        saveNoticeShown=pendingSave;
        PaintFightFrame(f);
    }
    private void PaintFightFrame(CaveEncounter f)
    {
        // A hidden or not-yet-arranged viewport can report zero size.
        // Wait for layout before drawing the 12-pixel insets of a tell.
        if(Cell<14 || composingScene)return;
        if(walkingToAction && !InClearedWalk(f))
        {
            DrawFight();
            return;
        }
        RefreshTacticalCards(f);
        ShowChime(f);
        ShowPatrolAction(f);
        if(f.State.Hp<=0)
        {
            FirstSteps.Visibility=Visibility.Collapsed;
            if(turnMotion is {} fall && fall.Age>=fall.LastHeroHit)StatusLine.Text="Поражение   ·   Возвращение ко входу";
        }
        else RefreshTip();
        PaintScene(false,f);
    }
}
