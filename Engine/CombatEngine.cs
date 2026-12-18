using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine
{
    public enum VisualEventKind
    {
        FloatingText,
        Projectile,
        Slash,
        Burst
    }

    public readonly record struct BattleVisualEvent(
        VisualEventKind Kind,
        GridPosition From,
        GridPosition To,
        string Text,
        string ColorHex,
        string? Sound = null
    )
    {
        // Render identity survives movement across a tile during follow-through.
        public Guid? SourceId { get; init; }
        public Guid? TargetId { get; init; }
        public double Damage { get; init; }
        public GridPosition? Departure { get; init; }
        public bool IsContact => Sound is "miss" or "shield" || Sound?.StartsWith("impact", StringComparison.Ordinal) == true;
    }

    public class CombatEngine
    {
        public GridManager Grid { get; }
        public HeroBase Hero { get; private set; }
        public List<UnitBase> Units { get; } = new();
        public List<string> CombatLog { get; } = new();
        public Queue<BattleVisualEvent> PendingVisualEvents { get; } = new();

        public UnitBase? SelectedUnit { get; private set; }
        public UnitBase? ActiveActingUnit { get; private set; }

        public bool IsPlayerTurn { get; private set; } = true;
        public bool IsRealtime { get; private set; } = true;
        public int HeroMovePointsLeft { get; private set; }
        public int BearMovePointsLeft { get; private set; }
        public bool HasHeroActed { get; private set; }
        public bool HasBearActed { get; private set; }
        public int TurnNumber { get; private set; } = 1;
        public double GoldMultiplier { get; private set; } = 1.0;

        public int EnemiesKilledCount { get; private set; }
        public int TotalGoldEarned { get; private set; }

        internal void AwardGold(int amount)
        {
            Hero.Gold += amount;
            TotalGoldEarned += amount;
        }

        public int SellAllSouls()
        {
            int amount = Hero.SellAllSouls();
            TotalGoldEarned += amount;
            return amount;
        }

        internal GridPosition[] ExploredCells() => exploredPositions.ToArray();

        internal void ResumeClearedRoom(int kills, int earned, int turns, double multiplier,
            IEnumerable<GridPosition> explored, IEnumerable<string> log)
        {
            EnemiesKilledCount = kills;
            TotalGoldEarned = earned;
            TurnNumber = turns;
            GoldMultiplier = multiplier;
            SelectedUnit = Hero;
            Units.Add(Hero);
            if (Hero is DruidHero { Bear.IsAlive: true } druid) Units.Add(druid.Bear);
            exploredPositions.UnionWith(explored);
            RevealNearbyPositions();
            Grid.Room.IsCleared = true;
            for (int i = 0; i < 10; i++) Grid.Room.AdvanceAnimation(.1);
            CombatLog.AddRange(log);
            RefreshHighlights();
        }

        private readonly HashSet<Guid> processedDeaths = new();
        private readonly Dictionary<Guid, List<GridPosition>> realtimePaths = new();
        private readonly Dictionary<Guid, Point> realtimeFinalTargets = new();
        private readonly Dictionary<Guid, double> realtimeAttackTimers = new();
        private readonly Dictionary<Guid, double> realtimeSpecialTimers = new();
        private readonly Dictionary<string, double> realtimeSkillCooldowns = new();
        private readonly HashSet<GridPosition> exploredPositions = new();
        private readonly HashSet<GridPosition> revealedCenters = new();
        private const double EnemyActionPeriod = .72;
        private double enemyThinkAccumulator;
        internal double EnemyActionProgress => Math.Clamp(enemyThinkAccumulator / EnemyActionPeriod, 0, 1);
        internal UnitBase? RealtimeAttackTarget => realtimeAttackTarget;
        private double passiveAccumulator;
        private UnitBase? realtimeAttackTarget;

        public string RealtimeStatus => IsRealtime ? "РЕАЛЬНОЕ ВРЕМЯ • ПКМ: движение и атака • Колесо: масштаб" : string.Empty;

        private string Binding(string key) => Hero is AbyssOracleHero && key == "R" ? "CAST" : key;

        public double GetRealtimeSkillCooldown(string key) =>
            realtimeSkillCooldowns.TryGetValue(Binding(key), out double value) ? Math.Max(0, value) : 0;
        public double SkillDuration(string key) =>
            SkillCatalog.RealtimeSeconds(Hero.ClassType,key,Hero.GetSkillLevel(key));

        public CombatEngine(HeroBase hero, int gridWidth = 12, int gridHeight = 12)
        {
            Hero = hero;
            Grid = new GridManager(gridWidth, gridHeight);
        }

        public void InitializeRoom(
            BiomeType biome,
            List<EnemyBase> enemies,
            HeroBase hero,
            double goldMultiplier,
            Random rng)
        {
            Hero = hero;
            GoldMultiplier = goldMultiplier;
            Units.Clear();
            CombatLog.Clear();
            PendingVisualEvents.Clear();
            processedDeaths.Clear();
            ActiveActingUnit = null;
            IsRealtime = true;
            realtimePaths.Clear();
            realtimeFinalTargets.Clear();
            realtimeAttackTimers.Clear();
            realtimeSpecialTimers.Clear();
            realtimeSkillCooldowns.Clear();
            exploredPositions.Clear();
            revealedCenters.Clear();
            enemyThinkAccumulator = 0;
            passiveAccumulator = 0;
            realtimeAttackTarget = null;

            TurnNumber = 1;
            IsPlayerTurn = true;
            ResetPlayerActionFlags();

            Grid.GenerateRoomLayout(biome, rng);

            var heroSpawn = Grid.Room.Entrance;
            Hero.GridX = heroSpawn.X;
            Hero.GridY = heroSpawn.Y;
            Hero.Facing = FacingDirection.East;
            Units.Add(Hero);

            if (Hero is DruidHero druid && druid.Bear.IsAlive)
            {
                var bearSpawn = Grid.FindNearestFreeCell(Hero.GridX, Hero.GridY, 2, Units)
                                ?? FindSpawnCell(1, 3, 1, Grid.Height - 2, rng);
                druid.Bear.GridX = bearSpawn.X;
                druid.Bear.GridY = bearSpawn.Y;
                druid.Bear.Facing = FacingDirection.East;
                Units.Add(druid.Bear);
            }

            foreach (var enemy in enemies)
            {
                var spawn = biome == BiomeType.Training
                    ? FindSpawnCell(5, 7, 3, 7, rng)
                    : FindSpawnCell(Grid.Width - 4, Grid.Width - 2, 1, Grid.Height - 2, rng);
                enemy.GridX = spawn.X;
                enemy.GridY = spawn.Y;
                enemy.Facing = FacingDirection.West;
                Units.Add(enemy);
            }

            SelectedUnit = Hero;
            AddLog($"Начался бой. Врагов в зале: {enemies.Count}.");
            RefreshHighlights();
        }

        private GridPosition FindSpawnCell(int minX, int maxX, int minY, int maxY, Random rng)
        {
            for (int attempt = 0; attempt < 150; attempt++)
            {
                int x = rng.Next(minX, maxX + 1);
                int y = rng.Next(minY, maxY + 1);
                if (new GridPosition(x, y) != Grid.Room.Exit && Grid.CanStandOn(x, y, Units))
                    return new GridPosition(x, y);
            }

            for (int x = 0; x < Grid.Width; x++)
            {
                for (int y = 0; y < Grid.Height; y++)
                {
                    if (new GridPosition(x, y) != Grid.Room.Exit && Grid.CanStandOn(x, y, Units))
                        return new GridPosition(x, y);
                }
            }

            throw new InvalidOperationException("Нет свободного места для участника боя.");
        }

        private void ResetPlayerActionFlags()
        {
            HeroMovePointsLeft = Hero.EffectiveMoveRange;
            BearMovePointsLeft = Hero is DruidHero d && d.Bear.IsAlive ? d.Bear.EffectiveMoveRange : 0;
            HasHeroActed = false;
            HasBearActed = false;
        }

        public bool IsRoomCleared => !Units.Any(u => u.IsAlive && !u.IsPlayerTeam);
        public bool IsHeroDefeated => !Hero.IsAlive;

        public int GetMovePointsLeft(UnitBase unit) => unit.IsHero ? HeroMovePointsLeft : BearMovePointsLeft;

        public double GetRealtimeMovementSpeed(UnitBase unit)
        {
            double baseSpeed = unit switch
            {
                EnemyBase { IsBoss: false } enemy => EnemyRoster.Get(enemy.Kind).Speed,
                BearUnit => 3.35,
                DruidHero => 3.50,
                AbyssOracleHero => 3.60,
                SwordsmanHero => 3.30,
                _ => 2.55
            };
            baseSpeed += unit.Inventory.Sum(item => item.MoveRangeBonus) * 0.35;
            double slow = Math.Clamp(unit.Statuses.SlowPercent + unit.Statuses.ShadowShroudSlowPercent, 0, 0.8);
            return Math.Max(0.65, baseSpeed * (1 - slow));
        }

        private void ConsumeMovePoints(UnitBase unit, int cost)
        {
            if (unit.IsHero) HeroMovePointsLeft = Math.Max(0, HeroMovePointsLeft - cost);
            else BearMovePointsLeft = Math.Max(0, BearMovePointsLeft - cost);
        }

        public void SelectUnit(UnitBase unit)
        {
            if (unit.IsAlive && unit.IsPlayerTeam && (unit.IsHero || unit.IsBearCompanion))
            {
                SelectedUnit = unit;
                RefreshHighlights();
            }
        }

        public void CommandMoveTo(int x, int y)
        {
            if (!IsRealtime || SelectedUnit == null || !SelectedUnit.IsAlive || !Grid.IsInBounds(x, y)) return;
            var clicked = Units.FirstOrDefault(u => u.IsAlive && u.GridX == x && u.GridY == y && (u.IsPlayerTeam || IsPositionVisible(u.Position)));
            if (clicked != null && clicked.IsPlayerTeam && (clicked.IsHero || clicked.IsBearCompanion))
            {
                SelectUnit(clicked);
                realtimeAttackTarget = null;
                realtimeFinalTargets.Remove(clicked.Id);
                return;
            }

            if (clicked != null && !clicked.IsPlayerTeam)
            {
                realtimeAttackTarget = clicked;
                QueueApproachTo(clicked);
                return;
            }

            realtimeAttackTarget = null;
            realtimeFinalTargets.Remove(SelectedUnit.Id);
            var movePath = BuildContinuousPath(SelectedUnit, x, y);
            realtimePaths[SelectedUnit.Id] = movePath;
            if (movePath.Count == 0 && (SelectedUnit.GridX != x || SelectedUnit.GridY != y)) return;
            realtimeFinalTargets[SelectedUnit.Id] = new Point(x, y);
        }

        public void CommandMoveToWorld(int x, int y, Point worldPoint)
        {
            CommandMoveToWorld(worldPoint);
        }

        public UnitBase? FindUnitAtWorld(Point worldPoint)
        {
            // Picking also runs under a stationary cursor when actors or the camera move.
            UnitBase? best = null;
            double nearest = double.PositiveInfinity;
            foreach (var unit in Units)
            {
                if (!unit.IsAlive) continue;
                double x = unit.WorldX - worldPoint.X, y = unit.WorldY - worldPoint.Y;
                double squared = x * x + y * y;
                double radius = unit.IsBoss ? .84 : .72;
                if (squared >= nearest || squared > radius * radius) continue;
                if (!unit.IsPlayerTeam && !IsPositionVisible(unit.Position)) continue;
                best = unit;
                nearest = squared;
            }
            return best;
        }

        public void CommandMoveToWorld(Point worldPoint)
        {
            if (!IsRealtime || SelectedUnit == null || !SelectedUnit.IsAlive) return;

            var clicked = FindUnitAtWorld(worldPoint);
            if (clicked?.IsPlayerTeam == true && (clicked.IsHero || clicked.IsBearCompanion))
            {
                SelectUnit(clicked);
                realtimeAttackTarget = null;
                realtimeFinalTargets.Remove(clicked.Id);
                realtimePaths[clicked.Id] = new List<GridPosition>();
                return;
            }
            if (clicked != null && !clicked.IsPlayerTeam)
            {
                realtimeAttackTarget = clicked;
                QueueApproachTo(clicked);
                return;
            }

            CommandWalkToWorld(worldPoint);
        }

        public void CommandWalkToWorld(Point worldPoint)
        {
            if (!IsRealtime || SelectedUnit is not { IsAlive: true } unit) return;
            var cell = Grid.WorldToGrid(worldPoint.X, worldPoint.Y);
            if (cell == null || !Grid.Tiles[cell.Value.X, cell.Value.Y].IsWalkable) return;

            var direct = CanTraverseWorldSegment(unit, worldPoint.X, worldPoint.Y);
            var route = direct ? new List<GridPosition>() : BuildContinuousPath(unit, cell.Value.X, cell.Value.Y);
            if (!direct && route.Count == 0) return;
            realtimeAttackTarget = null;
            realtimePaths[unit.Id] = route;
            realtimeFinalTargets[unit.Id] = worldPoint;
        }

        public void CommandMoveBy(int dx, int dy)
        {
            if (SelectedUnit == null || (dx == 0 && dy == 0)) return;
            const double step = 0.72;
            CommandWalkToWorld(new Point(
                SelectedUnit.WorldX + Math.Clamp(dx, -1, 1) * step,
                SelectedUnit.WorldY + Math.Clamp(dy, -1, 1) * step));
        }

        private void QueueApproachTo(UnitBase target)
        {
            if (SelectedUnit == null) return;
            QueueApproachTo(SelectedUnit, target);
        }

        private void QueueApproachTo(UnitBase mover, UnitBase target)
        {
            if (!mover.IsAlive || !target.IsAlive) return;
            realtimeFinalTargets.Remove(mover.Id);
            realtimePaths[mover.Id] = new List<GridPosition>();
            if (CanStrike(mover, target)) return;

            double reach = mover.EffectiveAttackRange;
            // Try the attack line facing the mover first, then nearer rings if a
            // long-range ally is boxed in. Occupancy and walls apply to all routes.
            double angle = Math.Atan2(mover.WorldY - target.WorldY, mover.WorldX - target.WorldX);
            for (double radius = reach; radius >= 0.9; radius -= 1)
            for (int i = 0; i < 12; i++)
            {
                double theta = angle + ((i % 2 == 0) ? 1 : -1) * ((i + 1) / 2) * Math.PI / 6;
                var point = new Point(target.WorldX + radius * Math.Cos(theta), target.WorldY + radius * Math.Sin(theta));
                var cell = Grid.WorldToGrid(point.X, point.Y);
                if (!cell.HasValue || !Grid.CanStandOn(cell.Value.X, cell.Value.Y, Units, mover)) continue;
                if (!HasClearTerrain(point.X, point.Y, target.WorldX, target.WorldY)) continue;
                if (CanTraverseWorldSegment(mover, point.X, point.Y))
                {
                    realtimeFinalTargets[mover.Id] = point;
                    return;
                }
                var route = BuildContinuousPath(mover, cell.Value.X, cell.Value.Y);
                if (route.Count == 0 || !CanTraverseWorldSegment(mover, cell.Value.X, cell.Value.Y, point.X, point.Y)) continue;
                realtimePaths[mover.Id] = route;
                realtimeFinalTargets[mover.Id] = point;
                return;
            }
        }

        private bool HasClearTerrain(double x, double y, double endX, double endY)
            => Grid.ClearSegment(x, y, endX, endY);

        private bool CanStrike(UnitBase mover, UnitBase target)
        {
            if (!IsRealtime)
                return Grid.GetManhattanDistance(mover.GridX, mover.GridY, target.GridX, target.GridY) <= mover.EffectiveAttackRange;
            double reach = mover.EffectiveAttackRange + 0.12;
            double dx = target.WorldX - mover.WorldX, dy = target.WorldY - mover.WorldY;
            return dx * dx + dy * dy <= reach * reach && HasClearTerrain(mover.WorldX, mover.WorldY, target.WorldX, target.WorldY);
        }

        // A stopped companion may be halfway between two cell centres. Check
        // each link during path finding, not only after picking a shortest path.
        internal List<GridPosition> WalkingPath(UnitBase unit,int x,int y)
        {
            bool Clear(GridPosition from,GridPosition to)
            {
                bool start=from==unit.Position;
                return CanTraverseWorldSegment(unit,start?unit.WorldX:from.X,start?unit.WorldY:from.Y,to.X,to.Y);
            }
            return Grid.FindPath(unit.GridX,unit.GridY,x,y,Units,unit,canStep:Clear);
        }

        private List<GridPosition> BuildContinuousPath(UnitBase unit, int targetX, int targetY, bool allowOccupiedTarget = false)
        {
            var path = IsRoomCleared && !allowOccupiedTarget ? WalkingPath(unit,targetX,targetY) :
                Grid.FindPath(unit.GridX, unit.GridY, targetX, targetY, Units, unit, allowOccupiedTarget);
            if (path.Count <= 1) return path;

            var smoothed = new List<GridPosition>();
            double startX = unit.WorldX;
            double startY = unit.WorldY;
            int nextIndex = 0;
            while (nextIndex < path.Count)
            {
                int furthestVisible = -1;
                for (int candidate = path.Count - 1; candidate >= nextIndex; candidate--)
                {
                    var point = path[candidate];
                    if (!CanTraverseWorldSegment(unit, startX, startY, point.X, point.Y)) continue;
                    furthestVisible = candidate;
                    break;
                }

                if (furthestVisible < 0) return new List<GridPosition>();
                GridPosition waypoint = path[furthestVisible];
                smoothed.Add(waypoint);
                startX = waypoint.X;
                startY = waypoint.Y;
                nextIndex = furthestVisible + 1;
            }

            return smoothed;
        }

        private bool CanTraverseWorldSegment(UnitBase unit, double targetX, double targetY)
        {
            return CanTraverseWorldSegment(unit, unit.WorldX, unit.WorldY, targetX, targetY);
        }

        private bool CanTraverseWorldSegment(UnitBase unit, double startX, double startY, double targetX, double targetY)
        {
            if (!Grid.ClearSegment(startX, startY, targetX, targetY)) return false;
            double dx = targetX - startX, dy = targetY - startY;
            double lengthSquared = dx * dx + dy * dy;
            foreach (var other in Units)
            {
                if (!other.IsAlive || other == unit) continue;
                double ox = other.WorldX - startX, oy = other.WorldY - startY;
                double t = lengthSquared == 0 ? 0 : Math.Clamp((ox * dx + oy * dy) / lengthSquared, 0, 1);
                double clearance = (unit.IsBoss ? .45 : .28) + (other.IsBoss ? .45 : .28);
                ox -= t * dx;
                oy -= t * dy;
                if (ox * ox + oy * oy < clearance * clearance) return false;
            }
            return true;
        }

        internal bool HasMovementOrder(UnitBase unit) =>
            realtimeFinalTargets.ContainsKey(unit.Id) ||
            realtimePaths.TryGetValue(unit.Id, out var path) && path.Count > 0;

        public void AdvanceRealtime(TimeSpan elapsed, Random rng)
        {
            if (!IsRealtime || !Hero.IsAlive) return;
            double dt = Math.Clamp(elapsed.TotalSeconds, 0, 0.1);

            foreach (string key in realtimeSkillCooldowns.Keys.ToList())
                realtimeSkillCooldowns[key] = Math.Max(0, realtimeSkillCooldowns[key] - dt);
            if (IsRoomCleared)
            {
                AdvanceContinuousMovement(dt, rng);
                RevealNearbyPositions();
                return;
            }
            foreach (Guid id in realtimeAttackTimers.Keys.ToList())
                realtimeAttackTimers[id] = Math.Max(0, realtimeAttackTimers[id] - dt);
            foreach (Guid id in realtimeSpecialTimers.Keys.ToList())
                realtimeSpecialTimers[id] = Math.Max(0, realtimeSpecialTimers[id] - dt);

            if (realtimeAttackTarget is { IsAlive: true } target && SelectedUnit != null &&
                !HasMovementOrder(SelectedUnit) &&
                !CanStrike(SelectedUnit, target))
                QueueApproachTo(target);
            AdvanceContinuousMovement(dt, rng);

            if (realtimeAttackTarget is { IsAlive: true } attackTarget && SelectedUnit is { IsAlive: true } attacker && attacker.Statuses.CanAttack)
            {
                double cooldown = realtimeAttackTimers.TryGetValue(attacker.Id, out double left) ? left : 0;
                if (CanStrike(attacker, attackTarget) && cooldown <= 0)
                {
                    if (attacker.IsHero) HasHeroActed = false; else HasBearActed = false;
                    TryPlayerAttack(attacker, attackTarget, rng);
                    realtimeAttackTimers[attacker.Id] = attacker switch { SwordsmanHero { IsDragonForm: true } => 0.9, DruidHero => 0.90, AbyssOracleHero => 0.82, _ => 0.72 };
                    ProcessDeaths(rng);
                }
            }

            enemyThinkAccumulator += dt;
            if (enemyThinkAccumulator >= EnemyActionPeriod)
            {
                enemyThinkAccumulator = 0;
                foreach (var enemy in Units.OfType<EnemyBase>().Where(e => e.IsAlive).ToList())
                {
                    ExecuteSingleEnemyTurn(enemy, rng);
                    ActiveActingUnit = null;
                    if (!Hero.IsAlive) break;
                }
                RunDruidBearBrain(rng);
            }

            passiveAccumulator += dt;
            if (passiveAccumulator >= 1.0)
            {
                passiveAccumulator = 0;
                TurnNumber++;
                Hero.OnTurnStart(CombatLog, rng);
                Hero.OnTurnEnd();
                if (Hero is DruidHero druid && druid.Bear.IsAlive)
                {
                    druid.Bear.OnTurnStart(CombatLog, rng);
                    druid.Bear.OnTurnEnd();
                }
                Grid.TickHazards();
                ProcessDeaths(rng);
            }
            RevealNearbyPositions();
            RefreshHighlights();
        }

        private void AdvanceContinuousMovement(double dt, Random rng)
        {
            foreach (var pair in realtimePaths.ToList())
            {
                var unit = Units.FirstOrDefault(u => u.Id == pair.Key && u.IsAlive);
                if (unit == null) continue;

                if (!unit.Statuses.CanMove && !IsRoomCleared) continue;
                var path = pair.Value;
                double remaining = GetRealtimeMovementSpeed(unit) * dt;
                while (remaining > 0.0001)
                {
                    double goalX, goalY;
                    bool movingToPathCell = path.Count > 0;
                    if (movingToPathCell)
                    {
                        goalX = path[0].X;
                        goalY = path[0].Y;
                    }
                    else if (realtimeFinalTargets.TryGetValue(unit.Id, out Point finalTarget))
                    {
                        goalX = finalTarget.X;
                        goalY = finalTarget.Y;
                    }
                    else break;

                    double dx = goalX - unit.WorldX;
                    double dy = goalY - unit.WorldY;
                    double distance = Math.Sqrt(dx * dx + dy * dy);
                    if (distance <= 0.012)
                    {
                        unit.SetWorldPosition(goalX, goalY);
                        if (movingToPathCell)
                        {
                            path.RemoveAt(0);
                            ApplyTileHazardOnStep(unit, rng);
                            ProcessDeaths(rng);
                            if (!unit.IsAlive) break;
                        }
                        else
                        {
                            realtimeFinalTargets.Remove(unit.Id);
                            break;
                        }
                        continue;
                    }

                    double travel = Math.Min(distance, remaining);
                    double nextX = unit.WorldX + dx / distance * travel;
                    double nextY = unit.WorldY + dy / distance * travel;
                    if (!CanTraverseWorldSegment(unit, nextX, nextY))
                    {
                        path.Clear();
                        if (realtimeFinalTargets.Remove(unit.Id, out Point lastGoal))
                        {
                            var cell = Grid.WorldToGrid(lastGoal.X, lastGoal.Y);
                            if (cell is { } dest)
                            {
                                var detour = BuildContinuousPath(unit, dest.X, dest.Y);
                                if (detour.Count > 0)
                                {
                                    path.AddRange(detour);
                                    realtimeFinalTargets[unit.Id] = lastGoal;
                                }
                            }
                        }
                        break;
                    }
                    unit.UpdateFacingTowards((int)Math.Round(goalX), (int)Math.Round(goalY));
                    unit.SetWorldPosition(nextX, nextY);
                    remaining -= travel;
                    if (travel >= distance - 0.012)
                    {
                        unit.SetWorldPosition(goalX, goalY);
                        if (movingToPathCell)
                        {
                            path.RemoveAt(0);
                            ApplyTileHazardOnStep(unit, rng);
                            ProcessDeaths(rng);
                            if (!unit.IsAlive) break;
                        }
                        else
                        {
                            realtimeFinalTargets.Remove(unit.Id);
                            break;
                        }
                    }
                }
            }
        }

        private void RunDruidBearBrain(Random rng)
        {
            if (Hero is not DruidHero druid || !druid.Bear.IsAlive || SelectedUnit == druid.Bear) return;
            var target = Units.Where(u => u.IsAlive && !u.IsPlayerTeam)
                .OrderBy(u => Grid.GetManhattanDistance(druid.Bear.GridX, druid.Bear.GridY, u.GridX, u.GridY))
                .FirstOrDefault();
            if (target == null) return;
            bool inRange = CanStrike(druid.Bear, target);
            if (inRange && druid.Bear.Statuses.CanAttack &&
                (!realtimeAttackTimers.TryGetValue(druid.Bear.Id, out double cooldown) || cooldown <= 0))
            {
                HasBearActed = false;
                TryPlayerAttack(druid.Bear, target, rng);
                realtimeAttackTimers[druid.Bear.Id] = 1.0;
            }
            else if (!inRange && druid.Bear.Statuses.CanMove)
            {
                MoveUnitTowards(druid.Bear, target.GridX, target.GridY, 1);
                ApplyTileHazardOnStep(druid.Bear, rng);
            }
        }

        public bool IsPositionVisible(GridPosition position)
        {
            foreach (var unit in Units)
                if (unit.IsPlayerTeam && unit.IsAlive &&
                    Grid.GetChebyshevDistance(unit.GridX, unit.GridY, position.X, position.Y) <= 6)
                    return true;
            return false;
        }

        public bool IsPositionExplored(GridPosition position) => exploredPositions.Contains(position);

        private void RevealNearbyPositions()
        {
            foreach (var ally in Units)
            {
                if (!ally.IsPlayerTeam || !ally.IsAlive || !revealedCenters.Add(ally.Position)) continue;
                for (int dx = -6; dx <= 6; dx++)
                for (int dy = -6; dy <= 6; dy++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) > 6) continue;
                    int x = ally.GridX + dx;
                    int y = ally.GridY + dy;
                    if (Grid.IsInBounds(x, y)) exploredPositions.Add(new GridPosition(x, y));
                }
            }
        }

        public void RefreshHighlights()
        {
            Grid.ClearMoveAndAttackHighlights();
            Grid.ClearDangerHighlights();

            foreach (var enemy in Units.OfType<EnemyBase>().Where(e => e.IsAlive && e.HasPendingTelegraph && IsPositionVisible(e.Position)))
            {
                Grid.HighlightDangerZone(enemy.PendingTelegraphCells, enemy.PendingTelegraphLabel);
            }

            if (IsRealtime || !IsPlayerTurn || SelectedUnit == null || !SelectedUnit.IsAlive)
                return;

            int moveLeft = GetMovePointsLeft(SelectedUnit);
            bool hasActed = SelectedUnit.IsHero ? HasHeroActed : HasBearActed;

            if (moveLeft > 0 && SelectedUnit.Statuses.CanMove)
            {
                var reachable = Grid.GetReachableCells(
                    SelectedUnit.GridX,
                    SelectedUnit.GridY,
                    moveLeft,
                    Units,
                    SelectedUnit);
                Grid.HighlightMoveZone(reachable.Keys);
            }

            if (!hasActed && SelectedUnit.Statuses.CanAttack)
            {
                var targets = new List<GridPosition>();
                foreach (var enemy in Units.Where(u => u.IsAlive && !u.IsPlayerTeam))
                {
                    int dist = Grid.GetManhattanDistance(SelectedUnit.GridX, SelectedUnit.GridY, enemy.GridX, enemy.GridY);
                    if (dist <= SelectedUnit.EffectiveAttackRange || FindAttackApproachCell(SelectedUnit, enemy, moveLeft, out _))
                        targets.Add(enemy.Position);
                }
                Grid.HighlightAttackZone(targets);
            }
        }

        private bool FindAttackApproachCell(UnitBase attacker, UnitBase target, int movePoints, out (GridPosition cell, int cost) bestApproach)
        {
            bestApproach = default;
            if (movePoints <= 0 || !attacker.Statuses.CanMove) return false;

            var reachable = Grid.GetReachableCells(attacker.GridX, attacker.GridY, movePoints, Units, attacker);
            var valid = reachable
                .Where(kv => Grid.GetManhattanDistance(kv.Key.X, kv.Key.Y, target.GridX, target.GridY) <= attacker.EffectiveAttackRange)
                .OrderBy(kv => kv.Value)
                .ThenBy(kv => Grid.GetManhattanDistance(kv.Key.X, kv.Key.Y, target.GridX, target.GridY))
                .ToList();

            if (valid.Count == 0) return false;
            bestApproach = (valid[0].Key, valid[0].Value);
            return true;
        }

        public bool TryHandleCellClick(
            int gx,
            int gy,
            Random rng,
            out bool roomCleared,
            out bool heroDefeated,
            out bool didMove,
            out bool didAttack)
        {
            roomCleared = false;
            heroDefeated = false;
            didMove = false;
            didAttack = false;

            if (!IsPlayerTurn || !Grid.IsInBounds(gx, gy))
                return false;

            var clickedUnit = Units.FirstOrDefault(u => u.IsAlive && u.GridX == gx && u.GridY == gy);

            if (clickedUnit != null && clickedUnit.IsPlayerTeam && (clickedUnit.IsHero || clickedUnit.IsBearCompanion))
            {
                SelectUnit(clickedUnit);
                AddLog($"Выбран юнит: {clickedUnit.Name}.");
                return true;
            }

            if (SelectedUnit == null || !SelectedUnit.IsAlive)
                SelectedUnit = Hero;

            if (clickedUnit != null && !clickedUnit.IsPlayerTeam)
            {
                int dist = Grid.GetManhattanDistance(SelectedUnit.GridX, SelectedUnit.GridY, clickedUnit.GridX, clickedUnit.GridY);
                if (dist > SelectedUnit.EffectiveAttackRange)
                {
                    int moveLeft = GetMovePointsLeft(SelectedUnit);
                    bool hasActed = SelectedUnit.IsHero ? HasHeroActed : HasBearActed;
                    if (!hasActed && FindAttackApproachCell(SelectedUnit, clickedUnit, moveLeft, out var approach))
                    {
                        SelectedUnit.UpdateFacingTowards(approach.cell.X, approach.cell.Y);
                        SelectedUnit.GridX = approach.cell.X;
                        SelectedUnit.GridY = approach.cell.Y;
                        ConsumeMovePoints(SelectedUnit, approach.cost);
                        didMove = true;
                        AddLog($"{SelectedUnit.Name} подбегает к {clickedUnit.Name} ({approach.cost} шаг.).");
                        ApplyTileHazardOnStep(SelectedUnit, rng);
                        if (!SelectedUnit.IsAlive)
                        {
                            ProcessDeaths(rng);
                            heroDefeated = IsHeroDefeated;
                            RefreshHighlights();
                            return true;
                        }
                    }
                }

                didAttack = TryPlayerAttack(SelectedUnit, clickedUnit, rng);
                if (didAttack || didMove)
                {
                    ProcessDeaths(rng);
                    roomCleared = IsRoomCleared;
                    heroDefeated = IsHeroDefeated;
                    RefreshHighlights();
                    return true;
                }
                return false;
            }

            int remainingMove = GetMovePointsLeft(SelectedUnit);
            if (remainingMove > 0 && Grid.Tiles[gx, gy].IsMoveHighlighted && SelectedUnit.Statuses.CanMove)
            {
                var reachable = Grid.GetReachableCells(SelectedUnit.GridX, SelectedUnit.GridY, remainingMove, Units, SelectedUnit);
                var dest = new GridPosition(gx, gy);
                if (!reachable.TryGetValue(dest, out int cost))
                    return false;

                SelectedUnit.UpdateFacingTowards(gx, gy);
                SelectedUnit.GridX = gx;
                SelectedUnit.GridY = gy;
                ConsumeMovePoints(SelectedUnit, cost);
                didMove = true;

                AddLog($"{SelectedUnit.Name} проходит {cost} кл. (осталось шагов: {GetMovePointsLeft(SelectedUnit)}).");
                ApplyTileHazardOnStep(SelectedUnit, rng);
                ProcessDeaths(rng);

                roomCleared = IsRoomCleared;
                heroDefeated = IsHeroDefeated;
                RefreshHighlights();
                return true;
            }

            return false;
        }

        private bool TryPlayerAttack(UnitBase attacker, UnitBase target, Random rng)
        {
            bool hasActed = attacker.IsHero ? HasHeroActed : HasBearActed;
            if (hasActed && !IsRealtime)
            {
                AddLog($"{attacker.Name} уже атаковал в этом ходу. Нажмите Space для конца хода.");
                return false;
            }

            if (!attacker.Statuses.CanAttack)
            {
                AddLog($"{attacker.Name} не может атаковать под контролем.");
                return false;
            }

            if (!CanStrike(attacker, target))
            {
                AddLog($"Не хватает шагов, чтобы достать {target.Name} в этом ходу.");
                return false;
            }

            attacker.UpdateFacingTowards(target.GridX, target.GridY);

            if (attacker is SwordsmanHero swordsman)
            {
                int strikes = swordsman.AttacksPerTurn;
                for (int s = 0; s < strikes; s++)
                {
                    if (!target.IsAlive && !swordsman.IsDragonForm) break;

                    double dmg = swordsman.CalculateAttackDamage(rng, out bool isCrit);
                    if (swordsman.IsDragonForm)
                    {
                        EmitEffect(VisualEventKind.Projectile, swordsman.Position, target.Position, "", "#FF8F00", "dragon-breath");
                        EmitEffect(VisualEventKind.Burst, target.Position, target.Position, "", "#FF5722", target:target);
                        int radius = swordsman.GetDragonAoeRadius();
                        var aoeCells = Grid.GetCellsInRadius(target.GridX, target.GridY, radius);
                        var victims = Units.Where(u => u.IsAlive && !u.IsPlayerTeam && aoeCells.Contains(u.Position)).ToList();
                        foreach (var v in victims)
                        {
                            var res = v.TakeDamage(dmg, DamageType.Magical, swordsman.GridX, swordsman.GridY, rng);
                            EmitDamageResult(v, res, isCrit);
                            double ls = swordsman.ApplyLifesteal(res.FinalDamage);
                            if (ls > 0) EmitEffect(VisualEventKind.FloatingText, swordsman.Position, swordsman.Position, $"+{ls:0.#}", "#66BB6A", "heal");
                            AddLog($"Дракон бьет {v.Name} на {res.FinalDamage}{(isCrit ? " КРИТ!" : "")}.");
                        }
                    }
                    else
                    {
                        EmitEffect(VisualEventKind.Slash, swordsman.Position, target.Position, "", isCrit ? "#FFD54F" : "#ECEFF1", isCrit ? "critical":"sword");
                        var res = target.TakeDamage(dmg, DamageType.Physical, swordsman.GridX, swordsman.GridY, rng);
                        EmitDamageResult(target, res, isCrit);
                        if (res.Dodged)
                        {
                            AddLog($"{target.Name} уклоняется от удара Мечника.");
                        }
                        else
                        {
                            double ls = swordsman.ApplyLifesteal(res.FinalDamage);
                            if (ls > 0) EmitEffect(VisualEventKind.FloatingText, swordsman.Position, swordsman.Position, $"+{ls:0.#}", "#66BB6A", "heal");
                            string frontTag = res.FrontalReduced ? " (щит -25%)" : string.Empty;
                            AddLog($"Мечник наносит {target.Name} {res.FinalDamage}{(isCrit ? " КРИТ!" : "")}{frontTag}.");
                        }
                    }
                }
                HasHeroActed = true;
                return true;
            }

            if (attacker is BearUnit bear && Hero is DruidHero druid)
            {
                EmitEffect(VisualEventKind.Slash, bear.Position, target.Position, "", "#FFCC80", bear.VisualStage>=3?"maul":"claw");
                int stunBefore = target.Statuses.StunTurns;
                var res = bear.PerformAutoAttack(target, druid.GetBearAssaultBonusMultiplier(), rng, CombatLog);
                EmitDamageResult(target, res, false);
                if (target.Statuses.StunTurns > stunBefore)
                    EmitEffect(VisualEventKind.FloatingText, target.Position, target.Position, "ОЦЕПЕНЕНИЕ!", "#FFD54F");
                HasBearActed = true;
                return true;
            }

            bool isRanged = attacker.EffectiveAttackRange > 1;
            if (isRanged)
                EmitEffect(VisualEventKind.Projectile, attacker.Position, target.Position, "", attacker is AbyssOracleHero ? "#CE93D8" : "#A5D6A7", attacker is AbyssOracleHero ? "orb-shot":"thorn");
            else
                EmitEffect(VisualEventKind.Slash, attacker.Position, target.Position, "", "#FFFFFF", attacker is AbyssOracleHero ? "orb-shot" : "thorn");

            var dmgType = attacker is AbyssOracleHero ? DamageType.Magical : DamageType.Physical;
            var hit = target.TakeDamage(attacker.EffectiveDamage, dmgType, attacker.GridX, attacker.GridY, rng);
            EmitDamageResult(target, hit, false);
            if (hit.Dodged)
            {
                AddLog($"{target.Name} уклоняется от атаки {attacker.Name}.");
            }
            else
            {
                double healed = attacker.ApplyLifesteal(hit.FinalDamage);
                if (healed > 0) EmitEffect(VisualEventKind.FloatingText, attacker.Position, attacker.Position, $"+{healed:0.#}", "#66BB6A", "heal");
                AddLog($"{attacker.Name} атакует {target.Name} на {hit.FinalDamage} урона.");

                if (attacker is AbyssOracleHero oracle)
                {
                    int freezeBefore = target.Statuses.FreezeTurns;
                    oracle.ApplyFrostTouchOnAutoAttack(target, CombatLog);
                    if (target.Statuses.FreezeTurns > freezeBefore)
                        EmitEffect(VisualEventKind.FloatingText, target.Position, target.Position, "ЛЕД!", "#4FC3F7");
                }
            }

            if (attacker.IsHero) HasHeroActed = true;
            else HasBearActed = true;
            return true;
        }

        public string UseHeroSkill(
            string key,
            UnitBase? targetUnit,
            GridPosition? targetCell,
            Random rng,
            out bool roomCleared,
            out bool heroDefeated,
            out bool skillSucceeded)
        {
            roomCleared = false;
            heroDefeated = false;
            skillSucceeded = false;

            key = Binding(key);
            bool selectingSphere = Hero is AbyssOracleHero && key is "Q" or "W" or "E";
            if (IsRealtime && IsRoomCleared && !selectingSphere) return "Зал зачищен.";
            if ((!IsPlayerTurn && !IsRealtime) || !Hero.IsAlive)
                return "Сейчас не ход игрока.";

            if (IsRealtime)
            {
                double remaining = GetRealtimeSkillCooldown(key);
                if (remaining > 0) return $"Навык перезаряжается: {remaining:0.0} с.";
                if (!Hero.Statuses.CanCast) return "Применение навыков сейчас заблокировано.";
                if (Hero.SkillCooldowns.ContainsKey(key)) Hero.SkillCooldowns[key] = 0;
            }

            var hpSnapshot = Units.ToDictionary(u => u.Id, u => u.CurrentHp);
            string message = string.Empty;

            if (Hero is SwordsmanHero swordsman)
            {
                if (HasHeroActed && !IsRealtime) return "Мечник уже действовал в этом ходу.";

                if (key == "W")
                {
                    message = swordsman.CastShieldW(out skillSucceeded);
                    if (skillSucceeded)
                    {
                        HasHeroActed = true;
                        EmitEffect(VisualEventKind.Burst, swordsman.Position, swordsman.Position, "", "#FFD54F", "guard");
                        EmitEffect(VisualEventKind.FloatingText, swordsman.Position, swordsman.Position, $"ЩИТ x{swordsman.ShieldBlockCharges}", "#FFD54F");
                    }
                }
                else if (key == "E")
                {
                    message = swordsman.CastDragonE(out skillSucceeded);
                    if (skillSucceeded)
                    {
                        HasHeroActed = true;
                        EmitEffect(VisualEventKind.Burst, swordsman.Position, swordsman.Position, "", "#FF6F00", "dragon");
                        EmitEffect(VisualEventKind.FloatingText, swordsman.Position, swordsman.Position, "ДРАКОН!", "#FF9800");
                    }
                }
                else
                {
                    message = "Навык Q у Мечника работает пассивно.";
                }
            }
            else if (Hero is DruidHero druid)
            {
                if (key == "R")
                {
                    bool assaultBefore=druid.Bear.IsAssaultMode;
                    message = druid.ToggleBearAssaultR();
                    if (druid.Bear.IsAssaultMode!=assaultBefore)
                    {
                        skillSucceeded = true;
                        EmitEffect(VisualEventKind.Burst, druid.Position, druid.Bear.Position, "", "#FFB74D", "bear-command");
                        EmitEffect(VisualEventKind.FloatingText, druid.Bear.Position, druid.Bear.Position, druid.Bear.IsAssaultMode ? "В АТАКУ!" : "ОХРАНА", "#FFCC80");
                    }
                }
                else
                {
                    if (HasHeroActed && !IsRealtime) return "Друид уже использовал действие в этом ходу.";

                    if (key == "Q")
                    {
                        var departure=druid.Bear.Position;
                        message = druid.CastTeleportBearQ(Grid, Units, out skillSucceeded);
                        if (skillSucceeded)
                        {
                            HasHeroActed = true;
                            EmitEffect(VisualEventKind.Burst, druid.Position, druid.Bear.Position, "", "#66BB6A", "teleport", departure);
                            EmitEffect(VisualEventKind.FloatingText, druid.Bear.Position, druid.Bear.Position, "ТЕЛЕПОРТ!", "#A5D6A7");
                        }
                    }
                    else if (key == "W")
                    {
                        message = druid.CastMutualRoarW(Grid, Units.Where(u => !u.IsPlayerTeam), out skillSucceeded);
                        if (skillSucceeded)
                        {
                            HasHeroActed = true;
                            EmitEffect(VisualEventKind.Burst, druid.Position, druid.Position, "", "#AED581", "roar");
                            if (druid.Bear.IsAlive)
                                EmitEffect(VisualEventKind.Burst, druid.Bear.Position, druid.Bear.Position, "", "#FFB74D", "");
                            EmitEffect(VisualEventKind.FloatingText, druid.Position, druid.Position, "РЫК!", "#FFF59D");
                        }
                    }
                    else if (key == "E")
                    {
                        bool wasDead = !druid.Bear.IsAlive;
                        message = druid.CastResurrectBearE(Grid, Units);
                        if (wasDead && druid.Bear.IsAlive)
                        {
                            if (!Units.Contains(druid.Bear)) Units.Add(druid.Bear);
                            BearMovePointsLeft = druid.Bear.EffectiveMoveRange;
                            HasHeroActed = true;
                            skillSucceeded = true;
                            EmitEffect(VisualEventKind.Burst, druid.Position, druid.Bear.Position, "", "#66BB6A", "bear-return");
                            EmitEffect(VisualEventKind.FloatingText, druid.Bear.Position, druid.Bear.Position, "ВОСКРЕС!", "#81C784");
                        }
                    }
                }
            }
            else if (Hero is AbyssOracleHero oracle)
            {
                skillSucceeded = selectingSphere;
                if (key == "Q")
                {
                    oracle.AddSphere(ElementSphere.Q_Frost);
                    message = $"Сфера Q ({oracle.GetSpheresCode()} -> {SkillCatalog.GetOracleSpellTitle(oracle.GetCurrentSpell())}).";
                    EmitEffect(VisualEventKind.Burst, oracle.Position, oracle.Position, "", "#29B6F6", "frost");
                }
                else if (key == "W")
                {
                    oracle.AddSphere(ElementSphere.W_Lightning);
                    message = $"Сфера W ({oracle.GetSpheresCode()} -> {SkillCatalog.GetOracleSpellTitle(oracle.GetCurrentSpell())}).";
                    EmitEffect(VisualEventKind.Burst, oracle.Position, oracle.Position, "", "#E040FB", "lightning");
                }
                else if (key == "E")
                {
                    oracle.AddSphere(ElementSphere.E_Fire);
                    message = $"Сфера E ({oracle.GetSpheresCode()} -> {SkillCatalog.GetOracleSpellTitle(oracle.GetCurrentSpell())}).";
                    EmitEffect(VisualEventKind.Burst, oracle.Position, oracle.Position, "", "#FF7043", "fire");
                }
                else if (key == "CAST" || key == "R")
                {
                    bool isFreeGaze = oracle.GetCurrentSpell() == OracleSpell.EEE_AbyssGaze && !oracle.AbyssGazeUsedThisTurn;
                    if (HasHeroActed && !isFreeGaze && !IsRealtime)
                        return "Оракул уже применил заклинание в этом ходу.";

                    var spellTarget = targetUnit ?? Units.Where(u => u.IsAlive && !u.IsPlayerTeam).OrderBy(u => Grid.GetManhattanDistance(oracle.GridX, oracle.GridY, u.GridX, u.GridY)).FirstOrDefault();
                    message = oracle.CastCurrentSpell(Grid, Units, spellTarget, targetCell ?? spellTarget?.Position, rng, CombatLog,
                        out bool consumesTurn, out skillSucceeded);
                    if (consumesTurn) HasHeroActed = true;
                    if (skillSucceeded)
                    {
                        var spell = oracle.GetCurrentSpell();
                        var fxPos = spell switch
                        {
                            OracleSpell.QQQ_FrostTouch or OracleSpell.QQW_ShadowShroud or OracleSpell.QQE_MoltenArmor => oracle.Position,
                            OracleSpell.QWW_PhantomDouble => Units.OfType<PhantomUnit>().Last().Position,
                            OracleSpell.WEE_HeavenlyWrath => spellTarget?.Position ?? oracle.Position,
                            OracleSpell.EEE_AbyssGaze => spellTarget?.Position ?? targetCell ?? new GridPosition(oracle.GridX+1,oracle.GridY),
                            OracleSpell.WWE_StormSurge => oracle.Position,
                            _ => targetCell ?? spellTarget?.Position ?? oracle.Position
                        };
                        EmitEffect(VisualEventKind.Burst, oracle.Position, fxPos, "", "#CE93D8", spell.ToString());
                    }
                }
            }

            EmitHpDiffEffects(hpSnapshot);

            if (IsRealtime && skillSucceeded)
            {
                double seconds = SkillDuration(key);
                if (seconds > 0) realtimeSkillCooldowns[key] = seconds;
            }

            if (!string.IsNullOrEmpty(message))
                AddLog(message);

            ProcessDeaths(rng);
            roomCleared = IsRoomCleared;
            heroDefeated = IsHeroDefeated;
            RefreshHighlights();
            return message;
        }

        public List<EnemyBase> BeginEndPlayerTurn(Random rng, out bool roomCleared)
        {
            roomCleared = false;
            if (!IsPlayerTurn) return new List<EnemyBase>();

            IsPlayerTurn = false;
            ActiveActingUnit = null;
            Grid.ClearMoveAndAttackHighlights();

            ExecuteAlliesAutoPhase(rng);
            ProcessDeaths(rng);

            if (IsRoomCleared)
            {
                roomCleared = true;
                IsPlayerTurn = true;
                RefreshHighlights();
                return new List<EnemyBase>();
            }

            Hero.OnTurnEnd();
            if (Hero is DruidHero druid && druid.Bear.IsAlive)
                druid.Bear.OnTurnEnd();

            foreach (var phantom in Units.OfType<PhantomUnit>().Where(p => p.IsAlive).ToList())
                phantom.OnTurnEnd();

            Units.RemoveAll(u => u is PhantomUnit && !u.IsAlive);

            return Units.OfType<EnemyBase>().Where(e => e.IsAlive).ToList();
        }

        public void ExecuteSingleEnemyTurn(EnemyBase enemy, Random rng)
        {
            if (!enemy.IsAlive || !Hero.IsAlive) return;

            ActiveActingUnit = enemy;
            var hpSnapshot = Units.ToDictionary(u => u.Id, u => u.CurrentHp);

            enemy.TurnCounter++;
            enemy.OnTurnStart(CombatLog, rng);
            ApplyTileHazardOnStep(enemy, rng);

            if (!enemy.IsAlive)
            {
                EmitHpDiffEffects(hpSnapshot);
                ProcessDeaths(rng);
                RefreshHighlights();
                return;
            }

            if (enemy.Statuses.IsHardControlled)
            {
                if (enemy.HasPendingTelegraph)
                {
                    enemy.ClearTelegraph();
                    AddLog($"Контроль сорвал атаку {enemy.Name}!");
                }
                else
                {
                    AddLog($"{enemy.Name} пропускает ход под контролем.");
                }
                EmitEffect(VisualEventKind.FloatingText, enemy.Position, enemy.Position, "ОГЛУШЕН", "#4FC3F7");
                enemy.OnTurnEnd();
                RefreshHighlights();
                return;
            }

            if (enemy.Statuses.FearTurns > 0)
            {
                MoveUnitAwayFrom(enemy, Hero.GridX, Hero.GridY, enemy.EffectiveMoveRange);
                AddLog($"{enemy.Name} убегает в панике.");
                EmitEffect(VisualEventKind.FloatingText, enemy.Position, enemy.Position, "СТРАХ!", "#FFF59D");
                enemy.OnTurnEnd();
                RefreshHighlights();
                return;
            }

            var target = ChooseEnemyTarget(enemy);
            if (target == null)
            {
                enemy.OnTurnEnd();
                RefreshHighlights();
                return;
            }

            bool specialReady = !realtimeSpecialTimers.TryGetValue(enemy.Id, out double specialCooldown) || specialCooldown <= 0 || enemy.HasPendingTelegraph;
            bool didSpecial = false;
            if (specialReady && !enemy.IsBoss && !enemy.LowHealthAbilityUsed && enemy.CurrentHp <= enemy.EffectiveMaxHp * 0.5 && enemy.Statuses.CanCast)
            {
                enemy.LowHealthAbilityUsed = true;
                didSpecial = TryLowHealthAbility(enemy, target, rng);
            }
            bool resolving = enemy.HasPendingTelegraph;
            enemy.SpecialSoundAction = "skill";
            if (!didSpecial && specialReady && (enemy.IsBoss || enemy.HasPendingTelegraph || HasClearTerrain(enemy.WorldX, enemy.WorldY, target.WorldX, target.WorldY)))
                didSpecial = enemy.TryExecuteSpecialAction(Grid, Units, target, rng, CombatLog);
            if (didSpecial)
            {
                realtimeSpecialTimers[enemy.Id] = enemy.IsBoss ? 4.5 : enemy.Kind == EnemyType.TartarusPriest ? 3.2 : 2.8;
                EmitEffect(VisualEventKind.Burst, enemy.Position, enemy.Position, "", "#EF5350",
                    enemy.AudioCue(resolving ? "release" : enemy.SpecialSoundAction));
                EmitHpDiffEffects(hpSnapshot);
            }
            else
            {
                int dist = Grid.GetManhattanDistance(enemy.GridX, enemy.GridY, target.GridX, target.GridY);

                if (enemy.KeepsDistance && dist <= 2 && enemy.Statuses.CanMove)
                {
                    MoveUnitAwayFrom(enemy, target.GridX, target.GridY, IsRealtime ? 1 : Math.Min(2, enemy.EffectiveMoveRange));
                    ApplyTileHazardOnStep(enemy, rng);
                }
                else if (!CanStrike(enemy, target) && enemy.Statuses.CanMove)
                {
                    MoveUnitTowards(enemy, target.GridX, target.GridY, IsRealtime ? 1 : enemy.EffectiveMoveRange);
                    ApplyTileHazardOnStep(enemy, rng);
                }

                if (enemy.IsAlive && target.IsAlive && enemy.Statuses.CanAttack)
                {
                    bool attackReady = !realtimeAttackTimers.TryGetValue(enemy.Id, out double enemyCooldown) || enemyCooldown <= 0;
                    if (attackReady && CanStrike(enemy, target))
                    {
                        PerformEnemyBasicAttack(enemy, target, rng);
                        realtimeAttackTimers[enemy.Id] = enemy.IsBoss ? 1.85 : EnemyRoster.Get(enemy.Kind).AttackSeconds;
                    }
                }
            }

            enemy.OnTurnEnd();
            ProcessDeaths(rng);
            RefreshHighlights();
        }

        private bool TryLowHealthAbility(EnemyBase enemy, UnitBase target, Random rng)
        {
            switch (enemy.Kind)
            {
                case EnemyType.BoneHoplite:
                    enemy.Heal(10);
                    enemy.BaseStats.DamageReduction = Math.Min(0.45, enemy.BaseStats.DamageReduction + 0.15);
                    CombatLog.Add($"{enemy.Name} поднимает щит и восстанавливает строй! (HP +10)");
                    EmitEffect(VisualEventKind.FloatingText, enemy.Position, enemy.Position, "СТРОЙ! +10", "#90CAF9");
                    return true;
                case EnemyType.ChthonicArcher:
                    if (!CanStrike(enemy, target)) return false;
                    for (int i = 0; i < 3 && target.IsAlive; i++)
                    {
                        EmitEffect(VisualEventKind.Projectile, enemy.Position, target.Position, "", "#FFB74D", "");
                        var hit = target.TakeDamage(enemy.EffectiveDamage * 0.55, DamageType.Physical, enemy.GridX, enemy.GridY, rng);
                        EmitDamageResult(target, hit, false);
                    }
                    CombatLog.Add($"{enemy.Name} выпускает в цель залп из трёх стрел!");
                    return true;
                case EnemyType.TartarusPriest:
                    int healed = 0;
                    foreach (var ally in Units.Where(u => u.IsAlive && !u.IsPlayerTeam))
                        if (ally.Heal(35) > 0) healed++;
                    CombatLog.Add($"{enemy.Name} совершает кровавый обряд: исцелено союзников {healed}.");
                    EmitEffect(VisualEventKind.FloatingText, enemy.Position, enemy.Position, "ОБРЯД!", "#69F0AE");
                    return true;
                case EnemyType.ShadowHound:
                    if (Grid.GetManhattanDistance(enemy.GridX, enemy.GridY, target.GridX, target.GridY) > 1)
                    {
                        MoveUnitTowards(enemy, target.GridX, target.GridY, 2);
                        ApplyTileHazardOnStep(enemy, rng);
                    }
                    if (Grid.GetManhattanDistance(enemy.GridX, enemy.GridY, target.GridX, target.GridY) <= 1)
                    {
                        var pounce = target.TakeDamage(enemy.EffectiveDamage * 1.65, DamageType.Physical, enemy.GridX, enemy.GridY, rng);
                        target.Statuses.ApplyStun(1);
                        EmitEffect(VisualEventKind.Slash, enemy.Position, target.Position, "", "#B388FF", "");
                        EmitDamageResult(target, pounce, false);
                    }
                    CombatLog.Add($"{enemy.Name} использует теневой прыжок и оглушает цель!");
                    return true;
                case EnemyType.StoneColossus:
                    var cells = Grid.GetCellsInRadius(target.GridX, target.GridY, 2);
                    enemy.PendingTelegraphCells.Clear();
                    enemy.PendingTelegraphCells.AddRange(cells.Where(c => Grid.Tiles[c.X, c.Y].IsWalkable));
                    enemy.PendingTelegraphLabel = "РАЗЛОМ";
                    CombatLog.Add($"{enemy.Name} раскалывает землю вокруг цели! Покиньте красную зону!");
                    return true;
                case EnemyType.BusinessCreep:
                    MoveUnitAwayFrom(enemy, target.GridX, target.GridY, 2);
                    CombatLog.Add($"{enemy.Name} бросает дымовую шашку и отступает!");
                    EmitEffect(VisualEventKind.FloatingText, enemy.Position, enemy.Position, "ДЫМ!", "#B0BEC5");
                    return true;
                case EnemyType.GorgonSnake:
                    var venom = target.TakeDamage(enemy.EffectiveDamage * 0.8, DamageType.Magical, enemy.GridX, enemy.GridY, rng);
                    target.Statuses.ApplyBurn(3, enemy.EffectiveDamage * 0.18);
                    EmitEffect(VisualEventKind.Projectile, enemy.Position, target.Position, "", "#69F0AE", "");
                    EmitDamageResult(target, venom, false);
                    CombatLog.Add($"{enemy.Name} впрыскивает яд: цель отравлена!");
                    return true;
                default:
                    return false;
            }
        }

        public void FinishEnemyTurnPhase(Random rng, out bool roomCleared, out bool heroDefeated)
        {
            ActiveActingUnit = null;
            roomCleared = false;
            heroDefeated = false;

            Grid.TickHazards();

            if (IsHeroDefeated)
            {
                heroDefeated = true;
                RefreshHighlights();
                return;
            }

            if (IsRoomCleared)
            {
                roomCleared = true;
                RefreshHighlights();
                return;
            }

            TurnNumber++;
            IsPlayerTurn = true;
            ResetPlayerActionFlags();

            var hpSnapshot = Units.ToDictionary(u => u.Id, u => u.CurrentHp);

            Hero.OnTurnStart(CombatLog, rng);
            ApplyTileHazardOnStep(Hero, rng);

            if (Hero is DruidHero d && d.Bear.IsAlive)
            {
                d.Bear.OnTurnStart(CombatLog, rng);
                ApplyTileHazardOnStep(d.Bear, rng);
            }

            EmitHpDiffEffects(hpSnapshot);
            ProcessDeaths(rng);
            roomCleared = IsRoomCleared;
            heroDefeated = IsHeroDefeated;

            if (SelectedUnit == null || !SelectedUnit.IsAlive)
                SelectedUnit = Hero;

            RefreshHighlights();
        }

        private void ExecuteAlliesAutoPhase(Random rng)
        {
            if (Hero is DruidHero druid && druid.Bear.IsAlive)
            {
                var bear = druid.Bear;
                var enemies = Units.Where(u => u.IsAlive && !u.IsPlayerTeam).ToList();
                if (enemies.Count > 0)
                {
                    var nearest = enemies.OrderBy(e => Grid.GetManhattanDistance(bear.GridX, bear.GridY, e.GridX, e.GridY)).First();

                    if (bear.IsAssaultMode && BearMovePointsLeft > 0 && bear.Statuses.CanMove)
                    {
                        MoveUnitTowards(bear, nearest.GridX, nearest.GridY, BearMovePointsLeft);
                        BearMovePointsLeft = 0;
                        ApplyTileHazardOnStep(bear, rng);
                    }

                    if (!HasBearActed && bear.IsAlive && bear.Statuses.CanAttack)
                    {
                        var adj = Units
                            .Where(u => u.IsAlive && !u.IsPlayerTeam && Grid.GetManhattanDistance(bear.GridX, bear.GridY, u.GridX, u.GridY) <= bear.EffectiveAttackRange)
                            .OrderBy(u => u.CurrentHp)
                            .FirstOrDefault();

                        if (adj != null)
                        {
                            EmitEffect(VisualEventKind.Slash, bear.Position, adj.Position, "", "#FFCC80", bear.VisualStage>=3?"maul":"claw");
                            var res = bear.PerformAutoAttack(adj, druid.GetBearAssaultBonusMultiplier(), rng, CombatLog);
                            EmitDamageResult(adj, res, false);
                            HasBearActed = true;
                        }
                    }
                }
            }

            foreach (var phantom in Units.OfType<PhantomUnit>().Where(p => p.IsAlive).ToList())
            {
                var nearestEnemy = Units
                    .Where(u => u.IsAlive && !u.IsPlayerTeam)
                    .OrderBy(e => Grid.GetManhattanDistance(phantom.GridX, phantom.GridY, e.GridX, e.GridY))
                    .FirstOrDefault();

                if (nearestEnemy != null && phantom.Statuses.CanMove)
                {
                    MoveUnitTowards(phantom, nearestEnemy.GridX, nearestEnemy.GridY, phantom.EffectiveMoveRange);
                    if (Grid.GetManhattanDistance(phantom.GridX, phantom.GridY, nearestEnemy.GridX, nearestEnemy.GridY) <= 1 && phantom.Statuses.CanAttack)
                    {
                        EmitEffect(VisualEventKind.Slash, phantom.Position, nearestEnemy.Position, "", "#80DEEA", "phantom-strike");
                        var res = nearestEnemy.TakeDamage(phantom.EffectiveDamage, DamageType.Magical, phantom.GridX, phantom.GridY, rng);
                        EmitDamageResult(nearestEnemy, res, false);
                        if (res.FinalDamage > 0)
                            AddLog($"Призрачный Двойник бьет {nearestEnemy.Name} (-{res.FinalDamage} HP).");
                    }
                }
            }
        }

        private UnitBase? ChooseEnemyTarget(EnemyBase enemy)
        {
            var allies = Units.Where(u => u.IsAlive && u.IsPlayerTeam &&
                Grid.GetChebyshevDistance(enemy.GridX, enemy.GridY, u.GridX, u.GridY) <= 7).ToList();
            if (allies.Count == 0) return null;

            var phantom = allies.OfType<PhantomUnit>()
                .OrderBy(p => Grid.GetManhattanDistance(enemy.GridX, enemy.GridY, p.GridX, p.GridY))
                .FirstOrDefault();

            if (phantom != null && !enemy.PrefersHeroOverBear)
                return phantom;

            if (enemy.PrefersHeroOverBear && Hero.IsAlive)
                return Hero;

            if (enemy.EffectiveAttackRange > 1)
            {
                var visibleTargets = allies.Where(a => !a.Statuses.IsUntargetableByDirectSpells).ToList();
                if (visibleTargets.Count > 0)
                    allies = visibleTargets;
            }

            return allies.OrderBy(a => Grid.GetManhattanDistance(enemy.GridX, enemy.GridY, a.GridX, a.GridY)).First();
        }

        private void PerformEnemyBasicAttack(EnemyBase enemy, UnitBase target, Random rng)
        {
            enemy.UpdateFacingTowards(target.GridX, target.GridY);

            string attackColor = enemy.Kind switch
            {
                EnemyType.BoneHoplite => "#CFD8DC",
                EnemyType.ChthonicArcher => "#FFB74D",
                EnemyType.TartarusPriest => "#69F0AE",
                EnemyType.ShadowHound => "#B388FF",
                EnemyType.StoneColossus => "#90A4AE",
                EnemyType.BusinessCreep => "#FFD54F",
                EnemyType.GorgonSnake => "#66BB6A",
                _ => enemy.ColorHex
            };

            if (enemy.EffectiveAttackRange > 1)
                EmitEffect(VisualEventKind.Projectile, enemy.Position, target.Position, "", attackColor, enemy.AudioCue("attack"));
            else
                EmitEffect(VisualEventKind.Slash, enemy.Position, target.Position, "", attackColor, enemy.AudioCue("attack"));

            if (target is AbyssOracleHero oracle && oracle.MoltenArmorCharges > 0)
            {
                double reflected = oracle.TryConsumeMoltenArmorReflect(enemy.EffectiveDamage);
                EmitEffect(VisualEventKind.FloatingText, oracle.Position, oracle.Position, "ОТРАЖЕНО!", "#FF9800", "shield");
                AddLog($"Раскаленный Доспех блокирует удар {enemy.Name} и возвращает {reflected} урона!");
                if (reflected > 0)
                {
                    var refRes = enemy.TakeDamage(reflected, DamageType.Magical, oracle.GridX, oracle.GridY, rng, canDodge: false);
                    EmitDamageResult(enemy, refRes, false);
                }
                return;
            }

            var dmgType = enemy.Kind is EnemyType.EchoWraith or EnemyType.TartarusPriest or EnemyType.CinderMage or EnemyType.OssuaryCaller or EnemyType.DuskSeraph or EnemyType.EmberImp || enemy is GorgonEuryaleBoss || enemy is ChronosBoss
                ? DamageType.Magical
                : DamageType.Physical;

            var res = target.TakeDamage(enemy.EffectiveDamage, dmgType, enemy.GridX, enemy.GridY, rng);
            EmitDamageResult(target, res, false);

            if (res.Blocked)
            {
                AddLog($"{target.Name} полностью блокирует удар {enemy.Name}!");
            }
            else if (res.Dodged)
            {
                AddLog($"{target.Name} уклоняется от атаки {enemy.Name}.");
            }
            else
            {
                AddLog($"{enemy.Name} наносит {target.Name} {res.FinalDamage} урона.");

                if (!enemy.IsBoss && res.FinalDamage > 0)
                {
                    if (enemy.Kind == EnemyType.GraveWalker) enemy.Heal(res.FinalDamage * 0.45);
                    if (enemy.Kind == EnemyType.EmberImp) target.Statuses.ApplyBurn(2, 2);
                    if (enemy.Kind == EnemyType.FallenSentinel) target.Statuses.ApplySlow(1, 0.2);
                }

                var enemyTileHazard = Grid.Tiles[enemy.GridX, enemy.GridY].Hazard;
                if (enemyTileHazard != null && enemyTileHazard.Type == HazardType.TitanRune && Hero is AbyssOracleHero titanOracle && titanOracle.IsAlive)
                {
                    double healed = titanOracle.Heal(Math.Round(res.FinalDamage * 0.45, 1));
                    if (healed > 0)
                    {
                        EmitEffect(VisualEventKind.FloatingText, titanOracle.Position, titanOracle.Position, $"+{healed:0.#}", "#66BB6A", "heal");
                        AddLog($"Око Титана исцеляет Оракула на +{healed} HP.");
                    }
                }
            }
        }

        private void ApplyTileHazardOnStep(UnitBase unit, Random rng)
        {
            if (!unit.IsAlive || !Grid.IsInBounds(unit.GridX, unit.GridY)) return;
            var hazard = Grid.Tiles[unit.GridX, unit.GridY].Hazard;
            if (hazard == null) return;

            if (hazard.Type == HazardType.CerberusLava && unit.IsPlayerTeam)
            {
                var res = unit.TakeDamage(hazard.DamagePerTurn, DamageType.Magical, unit.GridX, unit.GridY, rng, canDodge: false);
                if (res.FinalDamage > 0)
                {
                    EmitEffect(VisualEventKind.FloatingText, unit.Position, unit.Position, $"-{res.FinalDamage:0.#} ЛАВА", "#FF5722", "burn");
                    AddLog($"{unit.Name} обжигается в лаве Цербера (-{res.FinalDamage} HP).");
                }
            }
            else if (hazard.Type == HazardType.LavaSeal && !unit.IsPlayerTeam)
            {
                unit.Statuses.ApplySlow(1, hazard.SlowPercent);
                var res = unit.TakeDamage(hazard.DamagePerTurn, DamageType.Magical, unit.GridX, unit.GridY, rng, canDodge: false);
                if (res.FinalDamage > 0)
                {
                    EmitEffect(VisualEventKind.FloatingText, unit.Position, unit.Position, $"-{res.FinalDamage:0.#} ОГОНЬ", "#FF7043", "burn");
                    AddLog($"Лавовая Печать обжигает {unit.Name} (-{res.FinalDamage} HP).");
                }
            }
            else if (hazard.Type == HazardType.TitanRune && !unit.IsPlayerTeam)
            {
                unit.Statuses.ApplySlow(1, hazard.SlowPercent);
            }
        }

        private void MoveUnitTowards(UnitBase unit, int targetX, int targetY, int steps)
        {
            if (steps <= 0) return;

            if (IsRealtime)
            {
                if (HasMovementOrder(unit)) return;

                var target = Units.FirstOrDefault(other => other.IsAlive && other != unit && other.GridX == targetX && other.GridY == targetY);
                if (target != null)
                {
                    QueueApproachTo(unit, target);
                    return;
                }

                var pathToPoint = BuildContinuousPath(unit, targetX, targetY, allowOccupiedTarget: true);
                Point destination = new(targetX, targetY);
                if (CanTraverseWorldSegment(unit, destination.X, destination.Y))
                    pathToPoint.Clear();
                else if (pathToPoint.Count == 0)
                    return;

                realtimePaths[unit.Id] = pathToPoint;
                realtimeFinalTargets[unit.Id] = destination;
                return;
            }

            var path = BuildContinuousPath(unit, targetX, targetY, allowOccupiedTarget: true);
            if (path.Count == 0) return;

            int moved = 0;
            foreach (var cell in path)
            {
                if (moved >= steps) break;
                if (!Grid.CanStandOn(cell.X, cell.Y, Units, unit)) break;

                unit.UpdateFacingTowards(cell.X, cell.Y);
                unit.GridX = cell.X;
                unit.GridY = cell.Y;
                moved++;
            }
        }

        private void MoveUnitAwayFrom(UnitBase unit, int threatX, int threatY, int steps)
        {
            var reachable = Grid.GetReachableCells(unit.GridX, unit.GridY, steps, Units, unit);
            if (reachable.Count == 0) return;

            var best = reachable.Keys
                .OrderByDescending(c => Grid.GetManhattanDistance(c.X, c.Y, threatX, threatY))
                .First();

            if (IsRealtime)
            {
                if (HasMovementOrder(unit)) return;
                double dx = unit.WorldX - threatX;
                double dy = unit.WorldY - threatY;
                double length = Math.Sqrt(dx * dx + dy * dy);
                if (length > 0.001)
                {
                    double retreatDistance = Math.Max(0.82, Math.Min(steps, 1.15));
                    Point freePoint = new(unit.WorldX + dx / length * retreatDistance, unit.WorldY + dy / length * retreatDistance);
                    var freeCell = Grid.WorldToGrid(freePoint.X, freePoint.Y);
                    if (freeCell.HasValue && Grid.Tiles[freeCell.Value.X, freeCell.Value.Y].IsWalkable && CanTraverseWorldSegment(unit, freePoint.X, freePoint.Y))
                    {
                        realtimePaths[unit.Id] = new List<GridPosition>();
                        realtimeFinalTargets[unit.Id] = freePoint;
                        return;
                    }
                }

                var path = BuildContinuousPath(unit, best.X, best.Y);
                if (CanTraverseWorldSegment(unit, best.X, best.Y))
                    path.Clear();
                realtimePaths[unit.Id] = path;
                realtimeFinalTargets[unit.Id] = new Point(best.X, best.Y);
                return;
            }

            unit.UpdateFacingTowards(best.X, best.Y);
            unit.GridX = best.X;
            unit.GridY = best.Y;
        }

        private void ProcessDeaths(Random rng)
        {
            foreach (var enemy in Units.OfType<EnemyBase>().Where(e => !e.IsAlive))
            {
                if (!processedDeaths.Add(enemy.Id)) continue;

                enemy.ClearTelegraph();
                EnemiesKilledCount++;

                int rawGold = enemy.RollGoldReward(rng);
                int gold = (int)Math.Round(rawGold * GoldMultiplier);
                if (gold > 0)
                {
                    AwardGold(gold);
                    EmitEffect(VisualEventKind.FloatingText, enemy.Position, enemy.Position, $"+{gold} зол.", "#FFD54F", "gold");
                }

                string soulText = string.Empty;
                if (enemy.RollSoulDrop(rng))
                {
                    Hero.SoulsCount++;
                    soulText = $" + Душа ({HeroBase.SoulPrice} зол.)";
                }

                AddLog($"{enemy.Name} повержен! Награда: +{gold} зол.{soulText}.");
            }
        }

        private void EmitDamageResult(UnitBase target, DamageResult res, bool isCrit)
        {
            if (res.Blocked)
                EmitEffect(VisualEventKind.FloatingText, target.Position, target.Position, "БЛОК!", "#4FC3F7", "shield", target:target);
            else if (res.Dodged)
                EmitEffect(VisualEventKind.FloatingText, target.Position, target.Position, "ПРОМАХ", "#CFD8DC", "miss", target:target);
            else if (res.FinalDamage > 0)
            {
                string txt = isCrit ? $"-{res.FinalDamage:0.#} КРИТ!" : $"-{res.FinalDamage:0.#}";
                string color = isCrit ? "#FFD54F" : (target.IsPlayerTeam ? "#FF5252" : "#FFAB40");
                EmitEffect(VisualEventKind.FloatingText, target.Position, target.Position, txt, color, target is EnemyBase foe ? foe.HitCue : "impact", target:target, damage:res.FinalDamage);
            }
        }

        private void EmitHpDiffEffects(Dictionary<Guid, double> before)
        {
            foreach (var u in Units)
            {
                if (!before.TryGetValue(u.Id, out double oldHp)) continue;
                double diff = Math.Round(u.CurrentHp - oldHp, 1);
                if (diff < -0.1)
                    EmitEffect(VisualEventKind.FloatingText, u.Position, u.Position, $"{diff:0.#}", u.IsPlayerTeam ? "#FF5252" : "#FFAB40", u is EnemyBase foe ? foe.HitCue : "impact", target:u, damage:-diff);
                else if (diff > 0.1)
                    EmitEffect(VisualEventKind.FloatingText, u.Position, u.Position, $"+{diff:0.#} HP", "#66BB6A", "heal");
            }
        }

        private void EmitEffect(VisualEventKind kind, GridPosition from, GridPosition to, string text, string colorHex, string? sound = null, GridPosition? departure=null,
            UnitBase? target=null,double damage=0)
        {
            // Keep ground-targeted spells on their cells. Actor-bound flashes travel
            // with their recipient, even if a different unit enters the original tile.
            var evt=new BattleVisualEvent(kind,from,to,text,colorHex,sound)
                { Departure=departure, TargetId=target?.Id, Damage=damage };
            bool follow=kind is VisualEventKind.Projectile or VisualEventKind.Slash || evt.IsContact ||
                sound is "bear-command" or "teleport" or "bear-return" or nameof(OracleSpell.WEE_HeavenlyWrath);
            if(kind!=VisualEventKind.FloatingText || follow)
            {
                foreach(var unit in Units)
                {
                    if(!unit.IsAlive)continue;
                    if(unit.Position==from && kind!=VisualEventKind.FloatingText)
                        evt=evt with {SourceId=unit.Id};
                    if(follow && evt.TargetId==null && unit.Position==to)
                        evt=evt with {TargetId=unit.Id};
                }
            }
            PendingVisualEvents.Enqueue(evt);
        }

        public GridPosition? GetTutorialSuggestedMoveCell()
        {
            var enemy = GetTutorialSuggestedEnemy();
            if (enemy == null) return null;

            var reachable = Grid.GetReachableCells(Hero.GridX, Hero.GridY, HeroMovePointsLeft, Units, Hero);
            if (reachable.Count == 0) return null;

            return reachable.Keys
                .OrderBy(c => Grid.GetManhattanDistance(c.X, c.Y, enemy.GridX, enemy.GridY))
                .FirstOrDefault();
        }

        public EnemyBase? GetTutorialSuggestedEnemy()
        {
            return Units.OfType<EnemyBase>()
                .Where(e => e.IsAlive && IsPositionVisible(e.Position))
                .OrderBy(e => Grid.GetManhattanDistance(Hero.GridX, Hero.GridY, e.GridX, e.GridY))
                .FirstOrDefault();
        }

        public string GetUnitTooltipInfo(UnitBase unit)
        {
            string trait = unit switch
            {
                SwordsmanHero => "При тяжёлых ранах восстанавливает силы и сильнее бьёт. W — щит, E — облик дракона.",
                DruidHero => "Управляет Духом Медведя (Tab). Обмен предметами между героем и зверем.",
                BearUnit b => $"Компаньон: 3 жизни на забег ({b.RemainingLives}/3), Оцепенение каждый 5-й удар.",
                AbyssOracleHero => "Соберите три сферы клавишами Q, W и E. Нажмите R, чтобы сотворить заклинание.",
                AbyssMinotaurBoss => "БОСС: раз в 2 хода таранит по красной линии через весь зал.",
                GorgonEuryaleBoss => "БОСС: призывает змей и раз в 3 хода окаменяет по конусу.",
                CerberusBoss => "БОСС: заливает клетки лавой, кусает вблизи и накладывает Страх.",
                ChronosBoss => "СЕКРЕТНЫЙ БОСС: каждые 4 хода отматывает потерянное HP (сбивается контролем!).",
                EnemyBase e => EnemyRoster.Get(e.Kind).Description,
                _ => string.Empty
            };

            return $"{unit.Name}\nЗдоровье  {unit.CurrentHp:0.#} / {unit.EffectiveMaxHp:0.#}   ·   Урон  {unit.EffectiveDamage:0.#}\nДальность атаки  {unit.EffectiveAttackRange} кл.\n{trait}";
        }

        private void AddLog(string message)
        {
            CombatLog.Add(message);
            if (CombatLog.Count > 60)
                CombatLog.RemoveAt(0);
        }
    }
}
