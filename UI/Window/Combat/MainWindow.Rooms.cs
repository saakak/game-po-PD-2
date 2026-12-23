using System.Windows;
using System.Windows.Controls;
using LabyrinthOfAncients.UI;
using System.Windows.Media.Animation;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private RoomObject? pendingRoomObject;
    private RoomScene? pendingRoom;
    private double pendingDistance;
    private DateTime pendingMovedAt;

    private RoomScene? failedRoom;
    private DateTime failureUntil;

    private string failureMessage = "";

    private void ApproachFailed()
    {
        pendingRoomObject = null;
        RoomNotice("Не удаётся подойти");
    }

    private void RoomNotice(string text)
    {
        failedRoom = runManager.Combat.Grid.Room;
        failureUntil = DateTime.UtcNow.AddSeconds(2);
        failureMessage = text;
        RoomHintText.Text = text;
    }

    private void TrackTraveller(double distanceMoved)
    {
        var grid = runManager.Combat.Grid;
        var room = grid.Room;
        var hero = runManager.Hero;
        Point feet = grid.GridToScreen(hero.WorldX,hero.WorldY);
        double width = BattleCanvas.ActualWidth, height = BattleCanvas.ActualHeight;
        if (width <= 0 || height <= 0) return;
        double padX = Math.Min(width * .29, grid.TileWidth * 1.65);
        double padY = Math.Min(height * .32, grid.TileHeight * 3);
        double dx = Math.Clamp(feet.X, padX, width-padX) - feet.X;
        double dy = Math.Clamp(feet.Y, padY, height-padY) - feet.Y;
        if (room.IsCleared && grid.GetManhattanDistance(hero.GridX,hero.GridY,room.Exit.X,room.Exit.Y) <= 3)
        {
            var bounds = Rect.Transform(new Rect(0, 0, 1, 1),
                IsometricRenderer.GateTransform(grid, room.Exit, room.GateOpenProgress));
            dx = Math.Max(dx, 10 - bounds.Left);
            dx = Math.Min(dx, width - 10 - bounds.Right);
            dy = Math.Max(dy, 30 - bounds.Top);
            dy = Math.Min(dy, height - 52 - bounds.Bottom);
        }
        double maxShift = Math.Min(distanceMoved, .2) * grid.TileWidth;
        renderer.PanBy(Math.Clamp(dx, -maxShift, maxShift), Math.Clamp(dy, -maxShift, maxShift));
    }

    private void UpdateExitGuide()
    {
        var combat = runManager.Combat;
        var grid = combat.Grid;
        var room = grid.Room;
        ExitGuide.Visibility = Visibility.Collapsed;
        if (!room.IsCleared || room.ExitConsumed || room.GateOpenProgress < 1) return;

        var gate = IsometricRenderer.GateTransform(grid, room.Exit, room.GateOpenProgress);
        var bounds = Rect.Transform(new Rect(0, 0, 1, 1), gate);
        var viewport = new Rect(BattleCanvas.RenderSize);
        double x, y;
        if (combat.IsPositionVisible(room.Exit) && viewport.Contains(bounds))
        {
            ExitGuide.Text = "Выход";
            x = bounds.Left + bounds.Width / 2;
            y = bounds.Top - 31;
        }
        else
        {
            var hero = runManager.Hero;
            var landing = FindApproach(room.Exit);
            if (landing.Path == null && !runManager.CanInteractWith(RoomObject.Exit)) return;
            var next = landing.Path is { Count: > 0 } ? landing.Path[0] : room.Exit;
            var origin = grid.GridToScreen(hero.WorldX, hero.WorldY);
            var direction = grid.GridToScreen(next.X, next.Y) - origin;
            string[] arrows = { "→", "↘", "↓", "↙", "←", "↖", "↑", "↗" };
            int index = ((int)Math.Round(Math.Atan2(direction.Y, direction.X) * 4 / Math.PI) + 8) % 8;
            ExitGuide.Text = arrows[index] + " Выход";
            x = viewport.Width / 2;
            y = viewport.Height - 79;
        }
        ExitGuide.Visibility = Visibility.Visible;
        ExitGuide.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var size = ExitGuide.DesiredSize;
        var label = new Rect(
            Math.Clamp(x-size.Width/2, 0, Math.Max(0, viewport.Width-size.Width)),
            Math.Clamp(y, 0, Math.Max(0, viewport.Height-size.Height)), size.Width, size.Height);
        if (room.Chest is GridPosition chest && combat.IsPositionVisible(chest))
        {
            var feet = grid.GridToScreen(chest.X, chest.Y);
            var chestBounds = new Rect(feet.X-grid.TileWidth*.32, feet.Y-grid.TileHeight*.8,
                grid.TileWidth*.64, grid.TileHeight);
            if (label.IntersectsWith(chestBounds))
                label.Y = chestBounds.Top > size.Height ? chestBounds.Top-size.Height : chestBounds.Bottom;
        }
        Canvas.SetLeft(ExitGuide, label.X);
        Canvas.SetTop(ExitGuide, label.Y);
    }

    private (GridPosition Cell, List<GridPosition>? Path) FindApproach(GridPosition target)
    {
        var combat = runManager.Combat;
        var grid = combat.Grid;
        var hero = runManager.Hero;
        return grid.GetCellsInRadius(target.X, target.Y, 1)
            .Where(c => grid.CanStandOn(c.X, c.Y, combat.Units, hero))
            .Select(c => (Cell: c, Path: combat.WalkingPath(hero,c.X,c.Y)))
            .Where(c => c.Path.Count > 0 || c.Cell == hero.Position)
            .OrderBy(c => c.Path.Count).FirstOrDefault();
    }

    private void PlayRoomCue(string cue) => gameAudio.PlayCue(cue);

    private string GetRoomStatusText()
    {
        var room = runManager.Combat.Grid.Room;
        if (room == failedRoom && DateTime.UtcNow < failureUntil) return failureMessage;
        if (!room.IsCleared) return string.Empty;
        if (runManager.CanInteractWith(RoomObject.Merchant)) return "F · Поговорить с торговцем";
        if (runManager.CanInteractWith(RoomObject.Chest)) return "F · Открыть сундук";
        if (runManager.CanInteractWith(RoomObject.Exit)) return "F · Пройти через врата";
        if (room.GateOpenProgress < 1) return "Зал очищен · Врата открываются";
        string reward = room.Merchant.HasValue ? " · Торговец в зале" : string.Empty;
        if (room.Chest.HasValue && !room.ChestOpened) reward += " · Сундук в зале";
        return "Нажмите на открытые врата, чтобы продолжить" + reward;
    }

    private bool TryClickRoomObject(Point click)
    {
        failedRoom = null;
        pendingRoomObject = null;
        var grid = runManager.Combat.Grid;
        var room = grid.Room;
        if (!room.IsCleared) return false;
        foreach (RoomObject kind in NearbyObjectsByDepth(room))
        {
            GridPosition p = room.PositionOf(kind)!.Value;
            if (!runManager.Combat.IsPositionVisible(p)) continue;
            if (kind == RoomObject.Exit)
            {
                var inverse = IsometricRenderer.GateTransform(grid, p, room.GateOpenProgress);
                inverse.Invert();
                if (!new Rect(0, 0, 1, 1).Contains(inverse.Transform(click))) continue;
            }
            else
            {
                Point foot = grid.GridToScreen(p.X, p.Y);
                double width = grid.TileWidth * .63;
                double height = grid.TileHeight * (kind == RoomObject.Chest ? .79 : 1.45);
                if (!new Rect(foot.X-width/2, foot.Y-height, width, height+grid.TileHeight*.25).Contains(click)) continue;
            }
            return ApproachObject(kind);
        }
        return false;
    }

    private bool ApproachObject(RoomObject kind)
    {
        var room = runManager.Combat.Grid.Room;
        if (!room.IsCleared || room.PositionOf(kind) is not { } target) return false;
        pendingRoomObject = null;
        failedRoom = null;
        if (runManager.CanInteractWith(kind)) return UseRoomObject(kind);
        if (kind == RoomObject.Chest && room.ChestOpened) return true;
        runManager.Combat.SelectUnit(runManager.Hero);
        var landing = FindApproach(target);
        if (landing.Path == null)
        {
            ApproachFailed();
            return true;
        }
        runManager.Combat.CommandWalkToWorld(new Point(landing.Cell.X, landing.Cell.Y));
        pendingRoom = room;
        pendingRoomObject = kind;
        pendingMovedAt = DateTime.UtcNow;
        pendingDistance = double.PositiveInfinity;
        return true;
    }

    private static IEnumerable<RoomObject> NearbyObjectsByDepth(RoomScene room)
        => new[] { RoomObject.Chest, RoomObject.Merchant, RoomObject.Exit }
            .Where(k => room.PositionOf(k).HasValue)
            .OrderByDescending(k => { var p = room.PositionOf(k)!.Value; return p.X + p.Y; });

    private void InteractNearby()
    {
        foreach (var kind in new[] { RoomObject.Merchant, RoomObject.Chest, RoomObject.Exit })
        {
            if (runManager.CanInteractWith(kind)) { UseRoomObject(kind); break; }
        }
    }

    private bool CompletePendingInteraction()
    {
        if (pendingRoomObject is not RoomObject kind) return false;
        if (pendingRoom != runManager.Combat.Grid.Room || !runManager.Hero.IsAlive)
        {
            pendingRoomObject = null;
            return false;
        }
        if (runManager.CanInteractWith(kind)) return UseRoomObject(kind);
        var p = pendingRoom.PositionOf(kind)!.Value;
        double dx = runManager.Hero.WorldX - p.X, dy = runManager.Hero.WorldY - p.Y;
        double distance = dx*dx + dy*dy;
        if (Math.Abs(distance - pendingDistance) > 0.001)
        {
            pendingDistance = distance;
            pendingMovedAt = DateTime.UtcNow;
        }
        else if ((DateTime.UtcNow - pendingMovedAt).TotalSeconds > 2)
            ApproachFailed();
        return false;
    }

    private bool UseRoomObject(RoomObject kind)
    {
        pendingRoomObject = null;
        if (!runManager.CanInteractWith(kind)) return false;
        switch (kind)
        {
            case RoomObject.Mechanism:
                ShowGateTrial();
                return true;
            case RoomObject.Chest:
                if (!runManager.TryOpenChest(out _)) return false;
                PlayRoomCue("chest");
                RenderBattle();
                return true;
            case RoomObject.Merchant:
                PlayRoomCue("trade");
                OpenMerchantView();
                return true;
            case RoomObject.Exit:
                if (!runManager.TryLeaveRoom(out bool victory)) return false;
                PlayRoomCue("transition");
                activeEffects.Clear();
                hoveredCell = null;
                hoveredUnit = null;
                targetedCell = null;
                targetedEnemy = null;
                if (victory)
                {
                    RecordRunResult(isVictory: true);
                    ShowRunResults(VictoryResults, true);
                    EndlessModeButton.Visibility = runManager.Mode == GameMode.Long ? Visibility.Visible : Visibility.Collapsed;
                    SwitchScreen(GameScreenState.Victory);
                }
                else
                {
                    gameAudio.SetBiome(runManager.CurrentBiome,runManager.IsCurrentRoomBoss);
                    renderer.ResetPan();
                    BattleCanvas.BeginAnimation(OpacityProperty, new DoubleAnimation(0.15, 1.0, TimeSpan.FromSeconds(0.38)) { FillBehavior = FillBehavior.Stop });
                    RenderBattle();
                }
                return true;
            default: return false;
        }
    }
}
