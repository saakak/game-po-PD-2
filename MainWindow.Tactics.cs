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
                    if(story.CollectBadge()) FinishAction("Жетон найден. Вернись в гильдию.");
                });
            if(story.Name=="Друид" && story.BearHp<=0) Say("Перед тренировкой дай Морошу отдохнуть дома.");
            else Choice("Повторить бой • без наград и затрат энергии",StartFight);
            Back();return;
        }
        Say("Уровень 2 · Восставший бьёт вблизи. Возьми оружие. Расход после победы — 25 энергии. Шипы ранят первого, кто на них ступит.");
        if(!story.Has("awake")) Say("Сначала пройди испытание Эйры.");
        else if(story.Energy<25 || story.Name=="Друид" && story.BearHp<=0) Say("Перед вылазкой отдохни в своей постели.");
        else Choice("Войти в пещеру",StartFight);
        Back();
    }
    private void StartFight()
    {
        fight=new CaveEncounter(story);
        gameAudio.SetBiome(BiomeType.ForgottenCatacombs);
        CloseSheet();
        DrawFight();
    }

    private void BattleSkill_Click(object sender,RoutedEventArgs e)
    {
        if(fight is not {} f)return;
        var origin=TurnOrigin.Capture(f);
        ResolveAction(f.Ability(),origin);
    }
    private void BattleMastery_Click(object sender,RoutedEventArgs e)
    {
        if(fight is not {Won:false} f || story.MasterRank==0)return;
        f.AimMastery();
        DrawFight();
    }
    private void SelectCell(Point point)
    {
        if(fight is not {State.Hp:>0} f)return;
        var cell=Aim(point);
        if(AimClearedRoom(cell))return;
        f.Inspect(cell);
        var origin=TurnOrigin.Capture(f);
        ResolveAction(f.Select(cell),origin);
    }
    private void ResolveAction(bool spent,TurnOrigin origin)
    {
        var f=fight!;
        if(spent)
        {
            var motion=turnMotion=new TurnMotion(f,origin,turnMotion);
            // Sequence simultaneous actions on the audio sample clock. A returning
            // strike must never replace a cast, the companion or a sprung trap.
            float Pan(int x)=>Math.Clamp((x-f.Player.X)*.085f,-.35f,.35f);
            float side=Pan(motion.Focus.GridX);
            gameAudio.PlayCue(f.Sound,0,-side);
            if(f.Executed!=null)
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
                if(reply.Counter>0)gameAudio.PlayCue("counter",delay+219,from,gain*.85f);
            }
            if(f.State.Hp<=0)
            {
                // Commit the return to the entrance before playing the last hit.
                // Closing the window during that beat must not save a dead hero.
                story.Battle=null;
                gameAudio.PlayCue("death",motion.LastHeroHit+62);
            }
            else if(f.ClearedThisTurn) { gameAudio.Calm();gameAudio.PlayCue("gate",motion.KillAt+175); }
            else if(f.WindingUp && f.Result==StrikeResult.None) gameAudio.PlayCue("intent",193);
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
            else Tell(story.CollectBadge() ? "Жетон дозора получен. Вернись в гильдию." : "Пещера зачищена.");
        }
        else Tell(lost ? "Поражение. Попробуй снова у входа." :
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
        UseButton.IsEnabled=!f.Won || f.CanExit || f.CanLoot;
        string payout=f.State.Practice ? "Тренировка завершена." : "Победа · 120 опыта, 65 м., бляха и лом.";
        if(f.Trip is {} trip)payout=$"Врата открыты   ·   +{trip.Xp} опыта и {trip.Purse} м. у выхода.";
        if(f.Trial is {} arena) payout=$"Врата открыты • {arena.Xp} опыта и {arena.Coins} медных у выхода.";
        if(f.InMine && !f.State.Practice)
        {
            var pay=Chronicle.ChamberReward(f.State.MineDepth);
            payout=$"Победа · {pay.Xp} опыта, {pay.Coins} м., кварц и шелуха.";
        }
        StatusLine.Text=f.Won ? payout+(f.CanExit ? " Нажми F у врат." : $" Подойди {f.GateDirection}.") : f.Feedback;
        if(f.Dungeon!=null && f.Won)
        {
            var loot=f.State.ChestTaken?f.ChestSummary:f.CanLoot?"F · Открыть сундук.":"Сундук можно забрать до выхода.";
            StatusLine.Text=f.CanLoot && f.CanExit?"F · Сундук. Для выхода нажми на арку.":
                loot+(f.CanExit?"   F · Пройти через врата.":$"   Иди {f.GateDirection}.");
        }
        if(walkingToAction)
        {
            StatusLine.Text=f.CanLoot?"Идём к сундуку.":f.CanExit?$"Идём {f.GateDirection}.":"Идём по залу.";
            if(f.CanExit || f.CanLoot)
            {
                UseButton.Content=f.CanLoot?"F · Забрать":"F · Пройти";
                StatusLine.Text+="   F · Завершить подход и "+(f.CanLoot?"забрать добычу.":"пройти.");
            }
        }
        if(f.State.Hp<=0)
        {
            BattleSkill.Visibility=BattleMastery.Visibility=UseButton.Visibility=Visibility.Collapsed;
            TacticalCards.Visibility=Visibility.Collapsed;
            StatusLine.Text="Последний удар…";
        }
        if(pendingSave) StatusLine.Text="Файл сохранения занят. Повторяем запись…";
        saveNoticeShown=pendingSave;
        PaintFightFrame(f);
    }
    private void PaintFightFrame(CaveEncounter f)
    {
        if(walkingToAction && !InClearedWalk(f))
        {
            DrawFight();
            return;
        }
        RefreshTacticalCards(f);
        if(f.State.Hp<=0)
        {
            FirstSteps.Visibility=Visibility.Collapsed;
            if(turnMotion is {} fall && fall.Age>=fall.LastHeroHit)StatusLine.Text="Поражение   ·   Возвращение ко входу";
        }
        else RefreshTip();
        using var dc=StartFrame();
        PaintCrypt(dc,f);
        dc.Pop();
    }
}
