using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine
{
    public class TileHazard
    {
        public HazardType Type { get; set; } = HazardType.None;
        public int RemainingTurns { get; set; }
        public double DamagePerTurn { get; set; }
        public double SlowPercent { get; set; }
        public Guid? OwnerUnitId { get; set; }
    }

    public class GridTile
    {
        public int X { get; }
        public int Y { get; }
        public TileType Type { get; set; } = TileType.Floor;
        public TileHazard? Hazard { get; set; }

        public bool IsMoveHighlighted { get; set; }
        public bool IsDangerHighlighted { get; set; }
        public bool IsAttackHighlighted { get; set; }
        public string DangerLabel { get; set; } = string.Empty;

        internal bool Furnished { get; set; }
        public bool IsWalkable => Type == TileType.Floor && !Furnished;

        public GridTile(int x, int y)
        {
            X = x;
            Y = y;
        }
    }

    public class GridManager
    {
        public int Width { get; }
        public int Height { get; }
        public GridTile[,] Tiles { get; }
        public int TerrainVersion { get; private set; }
        public RoomScene Room { get; private set; }

        private readonly HashSet<GridPosition> pillars = new();
        public bool IsPillar(int x, int y) => pillars.Contains(new GridPosition(x, y));
        // A pillar stands on a slab. Empty cells beyond the walls have no surface.
        public bool HasSurface(int x, int y) =>
            IsInBounds(x, y) && (Tiles[x, y].Type == TileType.Floor || IsPillar(x, y));

        public double TileWidth { get; set; } = 68.0;
        public double TileHeight { get; set; } = 34.0;
        public double OriginX { get; set; } = 460.0;
        public double OriginY { get; set; } = 90.0;

        private static readonly (int dx, int dy)[] CardinalDirs =
        {
            (0, -1), (1, 0), (0, 1), (-1, 0)
        };

        public GridManager(int width = 12, int height = 12)
        {
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            Width = width;
            Height = height;
            Room = new RoomScene(width, height);
            Tiles = new GridTile[width, height];

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    Tiles[x, y] = new GridTile(x, y);
                }
            }
        }

        public Point GridToScreen(int gx, int gy)
        {
            return GridToScreen((double)gx, gy);
        }

        public Point GridToScreen(double gx, double gy)
        {
            double sx = OriginX + (gx - gy) * (TileWidth / 2.0);
            double sy = OriginY + (gx + gy) * (TileHeight / 2.0);
            return new Point(sx, sy);
        }

        public Point ScreenToWorld(double screenX, double screenY)
        {
            double relX = screenX - OriginX;
            double relY = screenY - OriginY;
            double fx = (relX / (TileWidth / 2.0) + relY / (TileHeight / 2.0)) / 2.0;
            double fy = (relY / (TileHeight / 2.0) - relX / (TileWidth / 2.0)) / 2.0;
            return new Point(fx, fy);
        }

        public GridPosition? WorldToGrid(double worldX, double worldY)
        {
            int gx = (int)Math.Round(worldX, MidpointRounding.AwayFromZero);
            int gy = (int)Math.Round(worldY, MidpointRounding.AwayFromZero);
            if (!IsInBounds(gx, gy)) return null;
            return Math.Abs(worldX - gx) + Math.Abs(worldY - gy) <= 1.02
                ? new GridPosition(gx, gy)
                : null;
        }

        // Cross each half-integer cell boundary exactly. Sampling along a long
        // route used to miss thin corner crossings which a shorter frame step hit.
        internal bool ClearSegment(double startX, double startY, double endX, double endY)
        {
            if (WorldToGrid(startX, startY) is not { } from ||
                WorldToGrid(endX, endY) is not { } to) return false;
            bool Open(int x, int y) => IsInBounds(x, y) && Tiles[x, y].IsWalkable;
            int x = from.X, y = from.Y;
            int sx = Math.Sign(to.X - x), sy = Math.Sign(to.Y - y);
            while (Open(x, y))
            {
                if (x == to.X && y == to.Y) return true;
                double tx = x == to.X ? double.PositiveInfinity : (x + .5 * sx - startX) / (endX - startX);
                double ty = y == to.Y ? double.PositiveInfinity : (y + .5 * sy - startY) / (endY - startY);
                if (Math.Abs(tx - ty) < 1e-10)
                {
                    if (!Open(x + sx, y) || !Open(x, y + sy)) return false;
                    x += sx;
                    y += sy;
                }
                else if (tx < ty) x += sx;
                else y += sy;
            }
            return false;
        }

        public PointCollection GetDiamondPoints(int gx, int gy)
        {
            Point center = GridToScreen(gx, gy);
            double halfW = TileWidth / 2.0;
            double halfH = TileHeight / 2.0;

            return new PointCollection
            {
                new Point(center.X, center.Y - halfH),
                new Point(center.X + halfW, center.Y),
                new Point(center.X, center.Y + halfH),
                new Point(center.X - halfW, center.Y)
            };
        }

        public GridPosition? ScreenToGrid(double screenX, double screenY)
        {
            double relX = screenX - OriginX;
            double relY = screenY - OriginY;

            double halfW = TileWidth / 2.0;
            double halfH = TileHeight / 2.0;

            double fx = (relX / halfW + relY / halfH) / 2.0;
            double fy = (relY / halfH - relX / halfW) / 2.0;

            int gx = (int)Math.Round(fx);
            int gy = (int)Math.Round(fy);

            if (!IsInBounds(gx, gy))
                return null;

            Point center = GridToScreen(gx, gy);
            double normDist = Math.Abs(screenX - center.X) / halfW + Math.Abs(screenY - center.Y) / halfH;
            return normDist <= 1.02 ? new GridPosition(gx, gy) : null;
        }

        public bool IsInBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        public int GetManhattanDistance(int x1, int y1, int x2, int y2) =>
            Math.Abs(x1 - x2) + Math.Abs(y1 - y2);

        public int GetChebyshevDistance(int x1, int y1, int x2, int y2) =>
            Math.Max(Math.Abs(x1 - x2), Math.Abs(y1 - y2));

        public bool IsCellOccupied(int x, int y, IEnumerable<UnitBase> units, UnitBase? ignoreUnit = null)
        {
            return units.Any(u => u.IsAlive && u != ignoreUnit && u.GridX == x && u.GridY == y);
        }

        public bool CanStandOn(int x, int y, IEnumerable<UnitBase> units, UnitBase? ignoreUnit = null)
        {
            return IsInBounds(x, y) && Tiles[x, y].IsWalkable && !IsCellOccupied(x, y, units, ignoreUnit);
        }

        public Dictionary<GridPosition, int> GetReachableCells(
            int startX,
            int startY,
            int moveRange,
            IEnumerable<UnitBase> allUnits,
            UnitBase? movingUnit = null)
        {
            var distances = new Dictionary<GridPosition, int>();
            if (moveRange <= 0 || !IsInBounds(startX, startY))
                return distances;

            var occupied = new HashSet<GridPosition>(
                allUnits.Where(u => u.IsAlive && u != movingUnit).Select(u => u.Position));

            var queue = new Queue<(int x, int y, int dist)>();
            var startPos = new GridPosition(startX, startY);
            queue.Enqueue((startX, startY, 0));
            distances[startPos] = 0;

            while (queue.Count > 0)
            {
                var (cx, cy, dist) = queue.Dequeue();
                if (dist >= moveRange) continue;

                foreach (var (dx, dy) in CardinalDirs)
                {
                    int nx = cx + dx;
                    int ny = cy + dy;
                    var nextPos = new GridPosition(nx, ny);

                    if (!IsInBounds(nx, ny) || !Tiles[nx, ny].IsWalkable) continue;
                    if (occupied.Contains(nextPos)) continue;
                    if (distances.ContainsKey(nextPos)) continue;

                    distances[nextPos] = dist + 1;
                    queue.Enqueue((nx, ny, dist + 1));
                }
            }

            distances.Remove(startPos);
            return distances;
        }

        public List<GridPosition> FindPath(
            int startX,
            int startY,
            int targetX,
            int targetY,
            IEnumerable<UnitBase> allUnits,
            UnitBase? movingUnit = null,
            bool allowOccupiedTarget = false,
            Func<GridPosition,GridPosition,bool>? canStep = null)
        {
            var start = new GridPosition(startX, startY);
            var goal = new GridPosition(targetX, targetY);

            if (!IsInBounds(targetX, targetY) || start == goal)
                return new List<GridPosition>();

            var occupied = new HashSet<GridPosition>(
                allUnits.Where(u => u.IsAlive && u != movingUnit).Select(u => u.Position));

            if (!allowOccupiedTarget && (!Tiles[targetX, targetY].IsWalkable || occupied.Contains(goal)))
                return new List<GridPosition>();

            var openSet = new PriorityQueue<GridPosition, int>();
            var cameFrom = new Dictionary<GridPosition, GridPosition>();
            var gScore = new Dictionary<GridPosition, int> { [start] = 0 };

            openSet.Enqueue(start, GetManhattanDistance(startX, startY, targetX, targetY));

            while (openSet.Count > 0)
            {
                var current = openSet.Dequeue();
                if (current == goal)
                    return ReconstructPath(cameFrom, current, start);

                foreach (var (dx, dy) in CardinalDirs)
                {
                    int nx = current.X + dx;
                    int ny = current.Y + dy;
                    var neighbor = new GridPosition(nx, ny);

                    if (!IsInBounds(nx, ny) || !Tiles[nx, ny].IsWalkable) continue;
                    if (occupied.Contains(neighbor) && !(allowOccupiedTarget && neighbor == goal)) continue;

                    int tentativeG = gScore[current] + 1;
                    if (!gScore.TryGetValue(neighbor, out int existingG) || tentativeG < existingG)
                    {
                        if (canStep != null && !canStep(current,neighbor)) continue;
                        cameFrom[neighbor] = current;
                        gScore[neighbor] = tentativeG;
                        int fScore = tentativeG + GetManhattanDistance(nx, ny, targetX, targetY);
                        openSet.Enqueue(neighbor, fScore);
                    }
                }
            }

            return new List<GridPosition>();
        }

        private static List<GridPosition> ReconstructPath(
            Dictionary<GridPosition, GridPosition> cameFrom,
            GridPosition current,
            GridPosition start)
        {
            var path = new List<GridPosition>();
            while (current != start)
            {
                path.Add(current);
                current = cameFrom[current];
            }
            path.Reverse();
            return path;
        }

        public List<GridPosition> GetCellsInRadius(int centerX, int centerY, int radius, bool includeCenter = true)
        {
            var result = new List<GridPosition>();
            for (int x = centerX - radius; x <= centerX + radius; x++)
            {
                for (int y = centerY - radius; y <= centerY + radius; y++)
                {
                    if (!IsInBounds(x, y)) continue;
                    if (!includeCenter && x == centerX && y == centerY) continue;
                    if (GetManhattanDistance(centerX, centerY, x, y) <= radius)
                        result.Add(new GridPosition(x, y));
                }
            }
            return result;
        }

        public List<GridPosition> GetLineCells(int startX, int startY, int dirX, int dirY, int length, bool stopAtObstacle = true)
        {
            var cells = new List<GridPosition>();
            int stepX = Math.Sign(dirX);
            int stepY = Math.Sign(dirY);
            if (stepX == 0 && stepY == 0) return cells;

            if (Math.Abs(dirX) >= Math.Abs(dirY)) stepY = 0;
            else stepX = 0;

            for (int i = 1; i <= length; i++)
            {
                int nx = startX + stepX * i;
                int ny = startY + stepY * i;
                if (!IsInBounds(nx, ny)) break;
                if (stopAtObstacle && !Tiles[nx, ny].IsWalkable) break;
                cells.Add(new GridPosition(nx, ny));
            }
            return cells;
        }

        public List<GridPosition> GetConeCells(int originX, int originY, FacingDirection direction, int range)
        {
            var cells = new List<GridPosition>();
            (int fx, int fy) = direction switch
            {
                FacingDirection.North => (0, -1),
                FacingDirection.South => (0, 1),
                FacingDirection.East => (1, 0),
                _ => (-1, 0)
            };

            (int px, int py) = (fy, -fx);

            for (int dist = 1; dist <= range; dist++)
            {
                int spread = dist - 1;
                for (int offset = -spread; offset <= spread; offset++)
                {
                    int nx = originX + fx * dist + px * offset;
                    int ny = originY + fy * dist + py * offset;
                    if (IsInBounds(nx, ny) && Tiles[nx, ny].IsWalkable)
                        cells.Add(new GridPosition(nx, ny));
                }
            }
            return cells;
        }

        public GridPosition GetKnockbackDestination(
            int originX,
            int originY,
            int targetX,
            int targetY,
            int pushDistance,
            IEnumerable<UnitBase> allUnits,
            UnitBase? targetUnit = null)
        {
            int dx = targetX - originX;
            int dy = targetY - originY;
            int stepX = Math.Abs(dx) >= Math.Abs(dy) ? Math.Sign(dx) : 0;
            int stepY = Math.Abs(dy) > Math.Abs(dx) ? Math.Sign(dy) : 0;
            if (stepX == 0 && stepY == 0) stepX = 1;

            int curX = targetX;
            int curY = targetY;

            for (int step = 0; step < pushDistance; step++)
            {
                int nx = curX + stepX;
                int ny = curY + stepY;
                if (!CanStandOn(nx, ny, allUnits, targetUnit))
                    break;

                curX = nx;
                curY = ny;
            }

            return new GridPosition(curX, curY);
        }

        public GridPosition? FindNearestFreeCell(int centerX, int centerY, int maxRadius, IEnumerable<UnitBase> allUnits)
        {
            for (int r = 1; r <= maxRadius; r++)
            {
                var candidates = GetCellsInRadius(centerX, centerY, r, includeCenter: false)
                    .Where(c => CanStandOn(c.X, c.Y, allUnits))
                    .OrderBy(c => GetManhattanDistance(centerX, centerY, c.X, c.Y))
                    .ToList();

                if (candidates.Count > 0)
                    return candidates[0];
            }
            return null;
        }

        public void ClearMoveAndAttackHighlights()
        {
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    Tiles[x, y].IsMoveHighlighted = false;
                    Tiles[x, y].IsAttackHighlighted = false;
                }
            }
        }

        public void ClearDangerHighlights()
        {
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    Tiles[x, y].IsDangerHighlighted = false;
                    Tiles[x, y].DangerLabel = string.Empty;
                }
            }
        }

        public void HighlightMoveZone(IEnumerable<GridPosition> cells)
        {
            foreach (var c in cells)
            {
                if (IsInBounds(c.X, c.Y))
                    Tiles[c.X, c.Y].IsMoveHighlighted = true;
            }
        }

        public void HighlightAttackZone(IEnumerable<GridPosition> cells)
        {
            foreach (var c in cells)
            {
                if (IsInBounds(c.X, c.Y))
                    Tiles[c.X, c.Y].IsAttackHighlighted = true;
            }
        }

        public void HighlightDangerZone(IEnumerable<GridPosition> cells, string label = "!")
        {
            foreach (var c in cells)
            {
                if (IsInBounds(c.X, c.Y))
                {
                    Tiles[c.X, c.Y].IsDangerHighlighted = true;
                    Tiles[c.X, c.Y].DangerLabel = label;
                }
            }
        }

        public void SetHazard(int x, int y, TileHazard hazard)
        {
            if (IsInBounds(x, y) && Tiles[x, y].IsWalkable)
            {
                Tiles[x, y].Hazard = hazard;
                TerrainVersion++;
            }
        }

        public void TickHazards()
        {
            bool changed = false;
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    var hazard = Tiles[x, y].Hazard;
                    if (hazard == null) continue;

                    hazard.RemainingTurns--;
                    if (hazard.RemainingTurns <= 0)
                    {
                        Tiles[x, y].Hazard = null;
                        changed = true;
                    }
                }
            }
            if (changed) TerrainVersion++;
        }

        internal int LayoutPlan { get; private set; }
        internal bool Mirrored { get; private set; }

        public void GenerateRoomLayout(BiomeType biome, Random rng)
            => ApplyLayout(rng.Next(4), rng.Next(2) == 0);

        internal void ApplyLayout(int plan, bool mirror)
        {
            if (plan is < 0 or > 3) throw new ArgumentOutOfRangeException(nameof(plan));
            LayoutPlan = plan;
            Mirrored = mirror;
            pillars.Clear();
            int middle = Height / 2;
            int spine = Width / 2;
            int side = Width >= 9 && Height >= 8 && plan != 0 ? (mirror ? 1 : -1) : 0;
            Room = new RoomScene(Width, Height, side);
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    // Два тамбура на одной оси. Каждая боковая ниша выходит в доступный неф.
                    int row = mirror ? Height - 1 - y : y;
                    bool crossing = Math.Abs(y - middle) <= 1;
                    bool nave = x >= 3 && x <= Width - 4 && y >= 1 && y <= Height - 2;
                    bool chamber = plan switch
                    {
                        0 => row >= 2 && row <= Height - 3 || Math.Abs(x - spine) <= 1,
                        1 => Math.Abs(x - spine) > 1 || row >= 3 && row <= Height - 4,
                        2 => x < spine ? row >= 1 && row <= middle + 1 : row >= middle - 1,
                        _ => row >= 2 && row <= Height - 3 || x == 3 || x == Width - 4
                    };
                    bool floor = Width < 9 || Height < 8 || (x >= 1 && x <= Width - 2 && crossing) || (nave && chamber);
                    if (side != 0 && x == spine && y >= Math.Min(middle, Room.Exit.Y)
                        && y <= Math.Max(middle, Room.Exit.Y)) floor = true;
                    Tiles[x, y].Type = floor ? TileType.Floor : TileType.Obstacle;
                    Tiles[x, y].Furnished = false;
                    Tiles[x, y].Hazard = null;
                    Tiles[x, y].IsMoveHighlighted = false;
                    Tiles[x, y].IsDangerHighlighted = false;
                    Tiles[x, y].IsAttackHighlighted = false;
                    Tiles[x, y].DangerLabel = string.Empty;
                }
            }

            if (Width >= 10 && Height >= 10)
                foreach (int x in new[] { 4, Width - 5 }.Distinct())
                foreach (int y in new[] { middle - 2, middle + 2 })
                {
                    if (new GridPosition(x, y) != Room.Exit && Tiles[x, y].IsWalkable && CardinalDirs.All(d => Tiles[x+d.dx, y+d.dy].IsWalkable))
                    {
                        pillars.Add(new GridPosition(x, y));
                        Tiles[x, y].Type = TileType.Obstacle;
                    }
                }
            TerrainVersion++;
        }

        public GridPosition? PlaceFurnishing(IEnumerable<UnitBase> units, Random rng)
        {
            var living = units.Where(u => u.IsAlive).ToList();
            var candidates = Tiles.Cast<GridTile>()
                .Where(t => t.X >= 3 && t.X < Width - 3 && Math.Abs(t.Y - Height / 2) > 1 && GetManhattanDistance(t.X,t.Y,Room.Exit.X,Room.Exit.Y) > 1 &&
                    t.IsWalkable && CardinalDirs.Any(d => !IsInBounds(t.X+d.dx,t.Y+d.dy) || !Tiles[t.X+d.dx,t.Y+d.dy].IsWalkable))
                .Where(t => living.All(u => Math.Abs(u.WorldX - t.X) > 0.8 || Math.Abs(u.WorldY - t.Y) > 0.8))
                .OrderBy(_ => rng.Next()).ToList();
            foreach (GridTile candidate in candidates)
            {
                candidate.Furnished = true;
                int walkable = Tiles.Cast<GridTile>().Count(t => t.IsWalkable);
                int reachable = GetReachableCells(Room.Entrance.X, Room.Entrance.Y, Width * Height, Array.Empty<UnitBase>()).Count + 1;
                if (walkable == reachable) return new GridPosition(candidate.X, candidate.Y);
                candidate.Furnished = false;
            }
            return null;
        }

        public void ClearHazards()
        {
            if (!Tiles.Cast<GridTile>().Any(t => t.Hazard != null)) return;
            foreach (GridTile tile in Tiles) tile.Hazard = null;
            TerrainVersion++;
        }
    }
}
