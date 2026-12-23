using System.Windows;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private CaveEncounter? previewBattle;
    private bool previousPhaseTwo;
    private int phaseChangeTurn=-1;
    private (int Turn,GridPosition At,GridPosition Hover,bool Aim,bool Mastery,bool Chime,ChimeVoice Voice,bool Looted,bool Walking,bool Releasing) previewState;
    private Dictionary<GridPosition,int> reachable=new();
    private List<GridPosition> walkPreview=new();
    private GridPosition? signatureStep;

    private void RefreshTacticalCards(CaveEncounter f)
    {
        // Keep both cards in the decorative margins even when the window is tall.
        double width=Math.Floor(Math.Clamp((Viewport.ActualWidth-Cell*f.Grid.Width)/2-22,118,214));
        if(FoeBox.Width!=width)
        {
            // Wrap the text instead of scaling 14px type down to 8px at 150% zoom.
            FoeBox.Width=ActionBox.Width=width;
            FoeFace.Visibility=ActionIcon.Visibility=RelicIcon.Visibility=width<175?Visibility.Collapsed:Visibility.Visible;
        }
        var cell=Aim(cursor);
        bool changed=f.Inspect(cell);
        // The engine has already planned the next turn. Keep the name of
        // the released attack visible until the response is over.
        EnemyReply? released=turnMotion is {TechniqueReply:>=0} m && m.Owner==f && m.Age<m.ReadyAt
            ? m.Replies[m.TechniqueReply]:null;
        var next=(f.State.Turn,f.Player,cell,f.Aiming,f.SpecialAim,f.ChimeAim,story.Voice,f.State.ChestTaken,walkingToAction,released.HasValue);
        if(!changed && ReferenceEquals(previewBattle,f) && previewState==next) return;
        bool newTurn=!ReferenceEquals(previewBattle,f) || previewState.Turn!=f.State.Turn || previewState.At!=f.Player;
        if(!ReferenceEquals(previewBattle,f))patrolErrorUntil=0;
        if(newTurn)
        {
            reachable=f.Steps();
            signatureStep=f.SafeStep(reachable);
        }
        // Hover redraws text and paths, never the first-turn recommendation.
        if(newTurn || previewState.Aim!=f.Aiming || previewState.Mastery!=f.SpecialAim || previewState.Chime!=f.ChimeAim)
            patrolHint=f.PatrolAdvice(reachable);
        // Keep the transition visible for the whole response, including aim
        // changes. Opening a save already in phase II is not a new transition.
        bool phaseTwo=f.Resonating;
        if(!ReferenceEquals(previewBattle,f)) phaseChangeTurn=-1;
        else if(phaseTwo && !previousPhaseTwo) phaseChangeTurn=f.State.Turn;
        previousPhaseTwo=phaseTwo;
        previewBattle=f;
        previewState=next;
        f.PreviewChime(cell);
        walkPreview=f.Won ? f.ClearedRoute(cell) : !f.Aiming && reachable.ContainsKey(cell) ? f.RouteTo(cell) : [];
        FoeBox.Visibility=f.Won ? Visibility.Collapsed:Visibility.Visible;
        if(f.Won)
        {
            if(walkingToAction)
            {
                Card(f.CanLoot?HudArt.Chest:HudArt.Steps,f.CanLoot?"К сундуку":f.CanExit?"К вратам":"Переход",
                    f.CanLoot?"F   ·   Забрать сейчас":f.CanExit?"F   ·   Пройти сейчас":"Щелчок меняет цель.");
                return;
            }
            if(f.CanLoot)
            {
                Card(HudArt.Chest,"Сундук   ·   F",f.ChestSummary);
                return;
            }
            Card(HudArt.Steps,f.CanExit?"Выход   ·   F":"К выходу",
                f.CanExit?"Или нажми на арку.":"Нажми на арку или на метку «Выход».");
            return;
        }
        RelicBanner.Visibility=f.Relic!=null?Visibility.Visible:Visibility.Collapsed;
        if(f.Relic is {} relic)
        {
            if(newTurn)
            {
                RelicIcon.Source=ToolArt(relic);
                RelicName.Text=Outfitting.Find(relic)!.Title;
            }
            RelicStatus.Text=f.RelicStatus;
            RelicStatus.Foreground=Ink(f.LegendBonus>0 || f.Relic=="abysmal" && f.ChimeReady?"#94F6D0":"#FFE9C3");
        }
        var state=f.State;
        bool windup=f.WindingUp;
        bool leader=f.Enemy==f.Leader;
        phaseTwo&=leader;
        bool transition=phaseTwo && phaseChangeTurn==state.Turn;
        FoeRole.Text=transition ? "СМЕНА ФАЗЫ  I → II" : phaseTwo ? "ФАЗА II" :
            f.IsKeeper && leader ? "ХРАНИТЕЛЬ · I" : f.Group ? $"ЦЕЛЬ  {f.FocusIndex+1}" : "ПРОТИВНИК";
        FoeRole.Foreground=Ink(transition ? "#23152B" : phaseTwo ? "#FFDB78" : "#FFAC85");
        FoeRole.Background=transition ? Ink("#FFDB78") : null;
        FoeBar.Foreground=Ink(phaseTwo ? "#80489B" : "#9C3849");
        FoeName.Text=f.Enemy.Name;
        var technique=released is {} pending ? (pending.Source==f.Enemy?pending.Technique:null):f.Technique(f.Enemy);
        if(technique is {} moveName)FoeRole.Text="◆ "+moveName.Name;
        FoeFace.Source=OpponentFrame(f,f.Enemy,technique.HasValue?3:0);
        FoeBar.Maximum=Math.Max(1,f.Enemy.EffectiveMaxHp);
        FoeBar.Value=f.FocusLife;
        FoeLife.Text=$"{f.FocusLife} / {FoeBar.Maximum:0}";
        if(released is {Technique:{} active} firing)
        {
            FoeThreat.Text=firing.Source==f.Enemy?active.Tip:"Атакует "+firing.Source.Name;
            FoeThreat.Foreground=Ink("#FFB98D");
            Card(HudArt.Steps,"◆ "+active.Name,firing.Source.Name,true);
            return;
        }
        var locked=f.VictimOf(f.Enemy);
        int raw=f.IncomingDamage(f.Enemy,locked??f.Player);
        FoeThreat.Text=$"Урон {raw}  ·  Дальность {f.Enemy.EffectiveAttackRange}";
        if(f.Brace>0) FoeThreat.Text+=story.Pair==GearPair.Watch?$"\nДозор   ·   по тебе −{f.Brace}":$"\nПервый удар по тебе −{f.Brace} урона";
        if(f.ScoutStride) FoeThreat.Text+="\nСледопыт   ·   твой шаг +1";
        if(f.Group)
        {
            int danger=f.MarkCount(f.Player);
            if(f.WindupName is {} pattern && locked!=null)
                FoeThreat.Text+=$"\n{pattern} → {(locked==f.Player?"герой":"Морош")}";
            if(danger>1 || danger>0 && locked!=f.Player)FoeThreat.Text+=$"\nУдаров по тебе — {danger}";
            if(f.Deployed && locked!=f.Bear!.Position && f.Foes.Any(e=>f.VictimOf(e)==f.Bear.Position))
                FoeThreat.Text+=$"\nПод ударом Морош";
            FoeThreat.Foreground=Ink(windup?"#FFB98D":"#FFECC1");
        }
        else if(windup)
        {
            string target=f.Marked(f.Player) ? "герой" : "Морош";
            FoeThreat.Text+=$"\n{(state.BellCave && technique==null?"Замах":f.WindupName)} → {target}";
            if(f.EchoActive)FoeThreat.Text+="\n◇ Эхо прошлого удара";
            if(f.TrialEcho>0)
                FoeThreat.Text+=$"\n{(f.Deployed ? "Оба вне удара" : "Уйди с красного")} — Айра −{f.TrialEcho} HP";
            FoeThreat.Foreground=Ink("#FFAB88");
        }
        else FoeThreat.Foreground=Ink("#FFECC1");

        if(f.Signature!=0 && !leader && f.Leader.IsAlive)
            FoeThreat.Text+="\n"+CaveEncounter.PatternName(f.Signature)+" · хранитель";
        if(signatureStep!=null && !story.Has("help.off") && !f.Aiming)
            FoeThreat.Text+="\nСледы · безопасный шаг";
        if(state.Recovering && leader)
        {
            FoeThreat.Text+=f.Group && f.Remaining>1?"\nХранитель пропускает удар":"\nОткрыт на один ход   ·   Атакуй!";
            FoeThreat.Foreground=Ink("#8FF5D4");
        }
        else if(f.Dungeon?.Tower==true && f.IsKeeper && leader && f.Intent(f.Leader).Strike!=null)
            FoeThreat.Text+=state.QuickFollow?"\nСерия! После защиты жди замах":"\nБлок или уход откроет босса";
        if(f.Incoming>0)FoeThreat.Text+=$"\nПодмога   ·   до {f.ArrivalIn} х.";
        if(f.ShotRead)FoeThreat.Text+=$"\nПовторный выстрел · {f.AttackDamage} урона";
        if(state.OpenAfterGuard)FoeThreat.Text+=$"\nОткрыт   ·   +{CaveEncounter.OpeningBonus} к удару";
        if(state.GuardSpent)FoeThreat.Text+="\nЩит устал · смени действие";
        else if(f.CounterRead || state.OpenAfterGuard)FoeThreat.Text+="\nQ · Защита без ответа";

        string Attackers()
        {
            if(!f.Group || !f.Marked(cell))return "";
            var names=f.Foes.Where(enemy=>f.Affects(enemy,cell)).GroupBy(enemy=>enemy.Name)
                .Select(g=>g.Count()==1?g.Key:g.Key+" ×"+g.Count());
            return "\n"+string.Join("  ·  ",names);
        }
        if(f.ChimeAim)ChimeCard(f);
        else if(f.SpecialAim)
        {
            if(f.Preview is not {} move)Card(HudArt.Rune,"Нет пути",f.Feedback+" E отменяет приём.",true);
            else Card(HudArt.Rune,"ЛКМ   ·   "+story.Mastery,$"Урон {story.MasterDamage}. "+move.Description,move.Warning);
        }
        else if(f.Aiming)
        {
            if(f.Landing is not GridPosition to)
                Card(HudArt.Hook,"Нет зацепа",$"Встань на одной линии в 2–{story.HookReach} клетках от цели. Путь должен быть свободен.",true);
            else
            {
                bool spike=state.TrapArmed && to==CaveEncounter.Trap;
                int others=f.MarkCount(f.Player,f.Enemy);
                string caution=others>0?$" Остальные ударят по тебе ×{others}.":"";
                Card(HudArt.Hook,spike?"На шипы!":"Зацеп готов",
                    $"Урон {f.HookDamage}"+(spike?$" + {CaveEncounter.SpikeDamage} от шипов":"")+
                    ". Замах цели прервётся."+caution,others>0);
            }
        }
        else if(f.JointFinish && (cell==f.Enemy.Position || walkPreview.Count==0))
            Card(HudArt.Paw,"Вместе!",$"Ты ударишь на {f.AttackDamage}, Морош на {f.Bear!.EffectiveDamage:0}. Враг не успеет ответить.");
        else if(cell==f.Enemy.Position)
        {
            string? why=f.AttackProblem;
            bool lethal=f.AttackDamage>=f.FocusLife;
            int replies=f.MarkCount(f.Player,lethal?f.Enemy:null);
            int kills=lethal?1:0,extra=0,power=0;
            foreach(var hit in f.Splash())
            {
                extra++;
                power=hit.Amount;
                if(hit.Amount<hit.Foe.CurrentHp)continue;
                kills++;
                if(f.Affects(hit.Foe,f.Player))replies--;
            }
            string forecast=extra>0?$"Ещё {extra} × {power}. ":"";
            forecast+=kills==f.Remaining+f.Incoming?"Этого хватит для победы.":
                lethal?"Цель падёт.":extra==0?"Удар по выбранной цели.":"";
            if(replies>0)forecast+=$" Замахов по тебе — {replies}.";
            Card(story.Name=="Друид"?HudArt.Paw:story.Name=="Мечник"?HudArt.Sword:HudArt.Hook,
                why!=null?"Вне досягаемости":f.ShotRead?"Айра ждёт выстрел":"ЛКМ  ·  Атака",why ??
                (f.ShotRead ? $"Урон {f.AttackDamage} вместо {story.BasicDamage}. Шагни или смени приём для полного урона." :
                $"Урон {f.AttackDamage}. "+forecast),why!=null || f.ShotRead || replies>0);
        }
        else if(walkPreview.Count>0)
        {
            bool spike=state.TrapArmed && walkPreview.Contains(CaveEncounter.Trap);
            int strikes=f.MarkCount(cell);
            bool unsafeCell=strikes>0;
            string risk=strikes>1?$"Ударов по клетке — {strikes}.":
                unsafeCell?"Удар попадёт по этой клетке.":windup?"Вне отмеченного удара.":f.Threat(cell)?"Враг сможет замахнуться.":"Вне досягаемости врага.";
            if(unsafeCell && f.SpecialAttacker is {} attacker && f.Affects(attacker,cell))
            {
                int incoming=f.Foes.Where(e=>f.Affects(e,cell)).Sum(e=>f.IncomingDamage(e,cell));
                risk=$"Урон до защиты — {incoming}.";
            }
            Card(HudArt.Steps,$"ЛКМ  ·  Шагов {walkPreview.Count}/{f.StepsPerTurn}",
                (!spike?"":f.AllySpikeDamage==0?"Шипы безвредны. ":$"На пути шипы −{f.AllySpikeDamage}. ")+
                risk+Attackers(),
                spike && f.AllySpikeDamage>0 || unsafeCell);
        }
        else if(f.Group && f.Marked(cell))
        {
            int strikes=f.MarkCount(cell);
            bool shield=story.Name=="Мечник" && cell==f.Player;
            string detail=shield?$"Q · Получишь {f.TotalGuardLoss}. "+(state.GuardSpent?"Щит устал.":"Ответ только вблизи."):
                f.Deployed && f.Bear!.Position==cell?"Q · Отозвать Мороша.":"Уйди с отмеченной клетки.";
            Card(shield?HudArt.Shield:HudArt.Steps,"Под ударом   ×"+strikes,detail+Attackers(),true);
        }
        else if(windup)
        {
            if(f.EchoActive)
            {
                string safety=story.Name=="Мечник"?$"Щит Q снизит урон до {f.TotalGuardLoss}.":
                    f.Marked(f.Player)?"Выйди из обеих зон.":"Отзови Мороша на Q.";
                Card(HudArt.Steps,"Замах и эхо","Красные клетки и ромбы опасны. "+safety,true);
            }
            else if(f.SpecialAttacker is {} source && f.Technique(source) is {} attack)
            {
                bool cub=f.Deployed && f.Affects(source,f.Bear!.Position);
                string response=cub && f.Affects(source,f.Player)?"Уйдёшь — удар примет Морош." :
                    cub?f.Marked(f.Player)?"Q спасёт Мороша. Тебе тоже грозит удар.":"Q · отозвать Мороша." :
                    story.Name=="Мечник"?$"Q · щит, урон {f.TotalGuardLoss}." :
                    story.Name=="Крюкарь" && f.Enemy==source && f.Landing!=null?"Q · сорви замах.":"Уйди с красного.";
                Card(HudArt.Steps,"◆ "+attack.Name,attack.Tip+" "+response,true);
            }
            else if(f.Group && story.Name=="Мечник" && f.Marked(f.Player))
                Card(HudArt.Shield,"Замах!   ·   Q",$"Получишь {f.TotalGuardLoss}. "+(state.GuardSpent?"Щит устал. Смени действие.":"Ответ только вблизи."),true);
            else if(!f.Marked(f.Player))
            {
                if(state.BellCave && patrolHint?.Move==PatrolMove.Walk && !story.Has("help.off"))
                    Card(HudArt.Paw,"Морош впереди",$"Он примет удар на {f.Enemy.EffectiveDamage:0}. Можно отозвать на Q.",true);
                else Card(HudArt.Paw,"Морош в опасности","Q — отозвать. Зов через ход.",true);
            }
            else if(state.OpenAfterGuard)
                Card(HudArt.Sword,"Ударь в ответ",f.AttackDamage>=f.FocusLife ?
                    "Нажми на врага. Удар завершит бой.":$"ЛКМ по врагу   ·   Урон {f.AttackDamage}. В ответ он ударит по тебе.",true);
            else if(story.Name=="Мечник")
                Card(HudArt.Shield,"Замах!   ·   Q",state.GuardSpent || f.CounterRead ?
                    $"Щит снизит урон до {f.GuardLoss}. Для контрудара сначала шагни или атакуй." : f.CounterDamage==0 ?
                    $"Со щитом −{f.GuardLoss}. Для ответа подойди вплотную.":$"Со щитом получишь {f.GuardLoss} урона, ответишь на {f.CounterDamage}.",true);
            else
                Card(HudArt.Steps,"Замах!",story.Name=="Крюкарь" && f.Landing!=null ?
                    "Уйди с красного или прерви замах крюком (Q)." : "Уйди с красной клетки.",true);
        }
        else if(f.Group)
            Card(HudArt.Steps,"Выбери цель",$"ЛКМ — удар или шаг до {f.StepsPerTurn} кл.");
        else
            Card(HudArt.Steps,"Твой ход",$"ЛКМ — удар или шаг до {f.StepsPerTurn} кл."+
                (!state.TrapArmed?"":f.AllySpikeDamage==0?$"\nШипы   −{CaveEncounter.SpikeDamage} врагу":
                    f.AllySpikeDamage==CaveEncounter.SpikeDamage?$"\nШипы   −{f.AllySpikeDamage} любому":
                    $"\nШипы   −{f.AllySpikeDamage} тебе   −{CaveEncounter.SpikeDamage} врагу"));
    }

    private void Card(ImageSource icon,string title,string body,bool alert=false)
    {
        ActionName.Foreground=Ink(alert?"#922D28":"#18533B");
        ActionFrame.BorderBrush=Ink(alert?"#B4312B":"#583631");
        ActionIcon.Source=icon;
        ActionName.Text=title;
        ActionDetail.Text=body;
    }
}
