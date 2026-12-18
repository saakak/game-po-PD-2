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
    private (int Turn,GridPosition At,GridPosition Hover,bool Aim,bool Mastery,bool Looted,bool Walking) previewState;
    private Dictionary<GridPosition,int> reachable=new();
    private List<GridPosition> walkPreview=new();

    private void RefreshTacticalCards(CaveEncounter f)
    {
        // Keep both cards in the decorative margins even when the window is tall.
        double width=Math.Clamp((Viewport.ActualWidth-Cell*f.Grid.Width)/2-28,118,240);
        if(FoeBox.Width!=width)FoeBox.Width=ActionBox.Width=width;
        var cell=Aim(cursor);
        bool changed=f.Inspect(cell);
        var next=(f.State.Turn,f.Player,cell,f.Aiming,f.SpecialAim,f.State.ChestTaken,walkingToAction);
        if(!changed && ReferenceEquals(previewBattle,f) && previewState==next) return;
        if(!ReferenceEquals(previewBattle,f) || previewState.Turn!=f.State.Turn || previewState.At!=f.Player)
            reachable=f.Steps();
        // Keep the transition visible for the whole response, including aim
        // changes. Opening a save already in phase II is not a new transition.
        bool phaseTwo=f.Resonating;
        if(!ReferenceEquals(previewBattle,f)) phaseChangeTurn=-1;
        else if(phaseTwo && !previousPhaseTwo) phaseChangeTurn=f.State.Turn;
        previousPhaseTwo=phaseTwo;
        previewBattle=f;
        previewState=next;
        walkPreview=f.Won ? f.ClearedRoute(cell) : !f.Aiming && reachable.ContainsKey(cell) ? f.RouteTo(cell) : [];
        FoeBox.Visibility=f.Won ? Visibility.Collapsed:Visibility.Visible;
        if(f.Won)
        {
            if(walkingToAction)
            {
                Card(f.CanLoot?HudArt.Chest:HudArt.Steps,f.CanLoot?"К сундуку":f.CanExit?"К вратам":"Переход",
                    f.CanLoot?"F · Забрать добычу сразу.":f.CanExit?"F · Пройти сразу.":"Нажми на сундук или выход, чтобы сменить цель.");
                return;
            }
            if(f.CanLoot)
            {
                Card(HudArt.Chest,"Сундук   ·   F",f.ChestSummary);
                return;
            }
            Card(HudArt.Steps,f.CanExit?"Путь открыт":"Зал зачищен",
                f.CanExit?"Нажми F или выбери открытые врата.":$"Иди {f.GateDirection}. ЛКМ по арке — подойти. F — выйти.");
            return;
        }
        var state=f.State;
        bool windup=f.WindingUp;
        bool leader=f.Enemy==f.Leader;
        phaseTwo&=leader;
        bool transition=phaseTwo && phaseChangeTurn==state.Turn;
        FoeRole.Text=transition ? "СМЕНА ФАЗЫ  I → II" : phaseTwo ? "ФАЗА II" :
            f.IsKeeper && leader ? "ХРАНИТЕЛЬ · I" : f.Group ? $"ЦЕЛЬ  {f.FocusIndex+1}   ·   ВРАГОВ {f.Remaining}" : "ПРОТИВНИК";
        FoeRole.Foreground=Ink(transition ? "#23152B" : phaseTwo ? "#FFDB78" : "#FFAC85");
        FoeRole.Background=transition ? Ink("#FFDB78") : null;
        FoeBar.Foreground=Ink(phaseTwo ? "#80489B" : "#9C3849");
        FoeName.Text=f.Enemy.Name;
        FoeFace.Source=f.Dungeon!=null || !leader ? renderer.Portrait(f.Enemy) : f.Trip is {} excursion ?
            Art($"outing-foe/{excursion.Id}/False/{f.Resonating}",32,30,a=>a.RoadOpponent(excursion,false,f.Resonating)) :
            f.Trial!=null ?
            Art($"vault-guardian/{state.Seal}/False/{f.Resonating}",40,36,a=>a.VaultFoe(state.Seal,false,f.Resonating)) :
            f.InMine ? Art($"mine-foe/{state.MineDepth}/False/{f.Resonating}",f.IsKeeper ? 40:32,f.IsKeeper?34:28,
                a=>a.ShaftFoe(state.MineDepth,false,f.Resonating)) :
            Art("walkerFalse",30,25,a=>a.Walker(false));
        FoeBar.Maximum=Math.Max(1,f.Enemy.EffectiveMaxHp);
        FoeBar.Value=f.FocusLife;
        FoeLife.Text=$"{f.FocusLife} / {FoeBar.Maximum:0}";
        FoeThreat.Text=$"Урон {f.Enemy.EffectiveDamage:0}   ·   Дальность {f.Enemy.EffectiveAttackRange} кл.";
        if(f.Brace>0) FoeThreat.Text+=$"\nПервый удар по тебе −{f.Brace} урона";
        if(f.Group)
        {
            int danger=f.MarkCount(f.Player);
            if(f.WindupName is {} pattern)
                FoeThreat.Text+=$"\n{pattern} → {(f.Affects(f.Enemy,f.Player)?"герой":"Морош")}";
            if(danger>0)FoeThreat.Text+=$"\nУдаров по тебе — {danger}";
            if(f.Deployed && f.MarkCount(f.Bear!.Position)>0)
                FoeThreat.Text+=$"\nПод ударом Морош";
            FoeThreat.Foreground=Ink(windup?"#FFB98D":"#DCE3F4");
        }
        else if(windup)
        {
            string target=f.Marked(f.Player) ? "герой" : "Морош";
            FoeThreat.Text+=$"\n{f.WindupName} → {target}";
            if(f.TrialEcho>0)
                FoeThreat.Text+=$"\n{(f.Deployed ? "Оба вне удара" : "Уйди с красного")} — Айра −{f.TrialEcho} HP";
            FoeThreat.Foreground=Ink("#FFAB88");
        }
        else FoeThreat.Foreground=Ink("#CED8EE");

        if(state.Recovering && leader)
        {
            FoeThreat.Text+=f.Group && f.Remaining>1?"\nХранитель пропускает удар":"\nОткрыт на один ход   ·   Атакуй!";
            FoeThreat.Foreground=Ink("#8FF5D4");
        }
        else if(f.Dungeon?.Tower==true && f.IsKeeper && leader && f.Intent(f.Leader).Strike!=null)
            FoeThreat.Text+=state.QuickFollow?"\nСерия! После защиты жди замах":"\nБлок или уход откроет босса";
        if(f.Incoming>0)FoeThreat.Text+=$"\nПодмога   ·   до {f.ArrivalIn} х.";
        if(f.ShotRead)FoeThreat.Text+=$"\nПовторный выстрел · {f.AttackDamage} урона";
        if(f.CounterRead)FoeThreat.Text+="\nQ · Защита без ответа";

        string Attackers()
        {
            if(!f.Group || !f.Marked(cell))return "";
            var names=f.Foes.Where(enemy=>f.Affects(enemy,cell)).GroupBy(enemy=>enemy.Name)
                .Select(g=>g.Count()==1?g.Key:g.Key+" ×"+g.Count());
            return "\n"+string.Join("  ·  ",names);
        }
        if(f.SpecialAim)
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
        else if(cell==f.Enemy.Position)
        {
            string? why=f.AttackProblem;
            bool lethal=f.AttackDamage>=f.FocusLife;
            int replies=f.MarkCount(f.Player,lethal?f.Enemy:null);
            string forecast=lethal
                ? (f.Remaining+f.Incoming>1?"Цель падёт.":"Этого хватит для победы.")
                : "Удар по выбранной цели.";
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
            Card(HudArt.Steps,$"ЛКМ  ·  Шагов {walkPreview.Count}/{f.StepsPerTurn}",
                (!spike?"":f.AllySpikeDamage==0?"Шипы безвредны. ":$"На пути шипы −{f.AllySpikeDamage}. ")+
                (strikes>1?$"По этой клетке ударят {strikes} раза.":unsafeCell?"Удар попадёт по этой клетке.":windup?"Вне отмеченного удара.":f.Threat(cell)?"Враг сможет замахнуться.":"Вне досягаемости врага.")+Attackers(),
                spike && f.AllySpikeDamage>0 || unsafeCell);
        }
        else if(f.Group && f.Marked(cell))
        {
            int strikes=f.MarkCount(cell);
            bool shield=story.Name=="Мечник" && cell==f.Player;
            string detail=shield?$"Q · Щит снизит общий урон до {f.TotalGuardLoss}.":
                f.Deployed && f.Bear!.Position==cell?"Q · Отозвать Мороша.":"Уйди с отмеченной клетки.";
            Card(shield?HudArt.Shield:HudArt.Steps,"Под ударом   ×"+strikes,detail+Attackers(),true);
        }
        else if(windup)
        {
            if(f.Group && story.Name=="Мечник" && f.Marked(f.Player))
                Card(HudArt.Shield,"Замах!   ·   Q",$"Ударов по тебе — {f.MarkCount(f.Player)}. Щит снизит общий урон до {f.TotalGuardLoss}. Ответный удар по каждому врагу.",true);
            else if(!f.Marked(f.Player))
                Card(HudArt.Paw,"Морош в опасности","Q отзывает спутника. Повторный зов доступен через ход.",true);
            else if(story.Name=="Мечник")
                Card(HudArt.Shield,"Замах!   ·   Q",f.CounterRead ?
                    $"Щит снизит урон до {f.GuardLoss}. Для контрудара сначала шагни или атакуй." : $"Щит снизит урон до {f.GuardLoss}. Ответный удар нанесёт {f.CounterDamage}. Можно уйти с красного.",true);
            else
                Card(HudArt.Steps,"Замах!",story.Name=="Крюкарь" && f.Landing!=null ?
                    "Уйди с красного или прерви замах крюком (Q)." : "Выбери свободную клетку вне яркой красной отметки.",true);
        }
        else if(f.Group)
            Card(HudArt.Steps,"Выбери цель",$"ЛКМ по врагу — удар. Наведи на яркую клетку, чтобы увидеть, кто по ней бьёт. За ход можно пройти до {f.StepsPerTurn} кл.");
        else
            Card(HudArt.Steps,"Твой ход",$"ЛКМ по точке — до {f.StepsPerTurn} шагов. ЛКМ по врагу — атака."+
                (!state.TrapArmed?"":f.AllySpikeDamage==0?$" Шипы ранят только врага (−{CaveEncounter.SpikeDamage}).":
                    $" Шипы • тебе −{f.AllySpikeDamage}, врагу −{CaveEncounter.SpikeDamage}."));
    }

    private void Card(ImageSource icon,string title,string body,bool alert=false)
    {
        ActionName.Foreground=Ink(alert?"#FFB188":"#92F3DC");
        ActionFrame.BorderBrush=Ink(alert?"#E8875C":"#4C908A");
        ActionIcon.Source=icon;
        ActionName.Text=title;
        ActionDetail.Text=body;
    }
}
