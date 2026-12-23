using System.Windows;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private readonly record struct ThreatInfo(EnemyBase Foe, double Hp, double MaxHp, string Move,
        bool HeroInDanger, bool BearInDanger, bool Targeted);
    private ThreatInfo? lastThreat;

    // Warnings about an imminent hit take priority over a player-selected target.
    private void UpdateThreatCard(CombatEngine combat)
    {
        if (!combat.IsRealtime || TutorialBannerBorder.Visibility == Visibility.Visible ||
            combat.Grid.Room.IsCleared || !combat.Hero.IsAlive)
        {
            ThreatCard.Visibility = Visibility.Collapsed;
            return;
        }

        int priority = 0;
        ThreatInfo? threat = null;
        var bear = (combat.Hero as DruidHero)?.Bear;
        foreach (var actor in combat.Units)
        {
            if (actor is not EnemyBase { IsAlive: true } foe) continue;
            bool target = foe == combat.RealtimeAttackTarget;
            if (!(foe.HasPendingTelegraph || foe.IsBoss || target) || !combat.IsPositionVisible(foe.Position)) continue;
            bool heroRisk = foe.PendingTelegraphCells.Contains(combat.Hero.Position);
            bool bearRisk = bear is { IsAlive: true } && foe.PendingTelegraphCells.Contains(bear.Position);
            int rank = heroRisk ? 5 : bearRisk ? 4 : foe.HasPendingTelegraph ? 3 : target ? 2 : 1;
            if (rank <= priority) continue;
            priority = rank;
            threat = new(foe, foe.CurrentHp, foe.EffectiveMaxHp, foe.HasPendingTelegraph ? foe.PendingTelegraphLabel : "",
                heroRisk, bearRisk, target);
        }

        if (threat is not { } info || !PlaceThreatCard(combat))
        {
            ThreatCard.Visibility = Visibility.Collapsed;
            return;
        }
        if (info != lastThreat)
        {
            ThreatName.Text = info.Foe.Name;
            ThreatPortrait.Source = renderer.Portrait(info.Foe);
            ThreatHealth.Maximum = info.MaxHp;
            ThreatHealth.Value = info.Hp;
            ThreatValues.Text = $"{info.Hp:0.#} / {info.MaxHp:0.#}";
            bool warning = info.Move.Length > 0;
            bool danger = info.HeroInDanger || info.BearInDanger;
            ThreatCard.BorderBrush = Ink(danger ? "#FF785B" : "#CA9958");
            ThreatWindup.Visibility = warning ? Visibility.Visible : Visibility.Hidden;
            ThreatAction.Foreground = Ink(danger ? "#FFA781" : warning ? "#FFD480" : "#B9D2E9");
            ThreatAction.Text = warning
                ? $"{info.Move}  ·  " + (info.HeroInDanger && info.BearInDanger ? "Оба под ударом"
                    : info.HeroInDanger ? "Выйди из зоны" : info.BearInDanger ? "Медведь в зоне" : "Идёт замах")
                : info.Targeted ? "Цель атаки" : "Босс зала";
            lastThreat = info;
        }
        if (info.Move.Length > 0) ThreatWindup.Value = combat.EnemyActionProgress;
        ThreatCard.Visibility = Visibility.Visible;
    }

    // Test the projected scene, not world coordinates. Keep the current side while it's clear.
    private bool PlaceThreatCard(CombatEngine combat)
    {
        var grid = combat.Grid;
        double width = BattleCanvas.ActualWidth, right = width - ThreatCard.Width - ThreatCard.Margin.Right;
        if (right < 0) return false;
        bool leftFree = true, rightFree = true;
        void Exclude(Point feet, double top)
        {
            if (feet.Y + grid.TileHeight < 0 || feet.Y - top > ThreatCard.Height + ThreatCard.Margin.Top) return;
            if (feet.X + grid.TileWidth >= 0 && feet.X - grid.TileWidth <= width - right) leftFree = false;
            if (feet.X - grid.TileWidth <= width && feet.X + grid.TileWidth >= right) rightFree = false;
        }
        var room = grid.Room;
        Exclude(grid.GridToScreen(room.Exit.X, room.Exit.Y), grid.TileHeight * 3);
        Exclude(grid.GridToScreen(room.Entrance.X, room.Entrance.Y), grid.TileHeight * 3);
        foreach (var unit in combat.Units)
        {
            if (!unit.IsAlive || (!unit.IsPlayerTeam && !combat.IsPositionVisible(unit.Position))) continue;
            Exclude(grid.GridToScreen(unit.WorldX, unit.WorldY), grid.TileHeight * (unit.IsBoss ? 3.4 : 2.5));
            if (unit is EnemyBase { HasPendingTelegraph: true } source)
                foreach (var cell in source.PendingTelegraphCells)
                    Exclude(grid.GridToScreen(cell.X, cell.Y), grid.TileHeight);
        }
        if (!leftFree && !rightFree) return false;
        if (!leftFree) ThreatCard.HorizontalAlignment = HorizontalAlignment.Right;
        else if (!rightFree || ThreatCard.Visibility != Visibility.Visible) ThreatCard.HorizontalAlignment = HorizontalAlignment.Left;
        return true;
    }

    private bool SetBattleHover(Point? mouse)
    {
        var combat = runManager.Combat;
        GridPosition? cell = null;
        UnitBase? unit = null;
        if (mouse is Point pos)
        {
            var world = combat.Grid.ScreenToWorld(pos.X, pos.Y);
            cell = combat.Grid.WorldToGrid(world.X, world.Y);
            if (cell.HasValue) unit = combat.FindUnitAtWorld(world);
        }
        if (cell == hoveredCell && unit == hoveredUnit) return false;
        hoveredCell = cell;
        hoveredUnit = unit;
        UpdateHoverInspector();
        return true;
    }

    private void BattleCanvas_MouseLeave(object sender, MouseEventArgs e)
    {
        if (SetBattleHover(null) && currentScreen == GameScreenState.Battle) RenderCanvasOnly();
    }
}
