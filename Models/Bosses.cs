using System;
using System.Collections.Generic;
using System.Linq;
using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients.Models
{
    public abstract class BossBase : EnemyBase
    {
        public BossType BossKind { get; protected set; }

        protected BossBase(BossType bossKind, string name, int clearedRooms) : base(name, clearedRooms)
        {
            BossKind = bossKind;
            IsBoss = true;
            GoldRewardMin = 20;
            GoldRewardMax = 30;
            SoulDropChance = 1.0;
        }

        protected void FinalizeBossStats(int clearedRooms)
        {
            BaseStats.ApplyRoomScaling(clearedRooms);
            CurrentHp = BaseStats.MaxHp;
        }
    }

    public class AbyssMinotaurBoss : BossBase
    {
        public AbyssMinotaurBoss(int clearedRooms) : base(BossType.AbyssMinotaur, "Минотавр Бездны", clearedRooms)
        {
            DisplayGlyph = "🐂";
            ColorHex = "#D84315";
            BaseStats = new UnitStats
            {
                MaxHp = 360,
                Damage = 34,
                MoveRange = 3,
                AttackRange = 1,
                DamageReduction = 0.10
            };
            FinalizeBossStats(clearedRooms);
        }

        public override bool TryExecuteSpecialAction(
            GridManager grid,
            List<UnitBase> allUnits,
            UnitBase target,
            Random rng,
            List<string> combatLog)
        {
            if (HasPendingTelegraph)
            {
                if (Statuses.CanMove && Statuses.CanAttack)
                {
                    GridPosition? lastValid = null;
                    double chargeDamage = Math.Round(EffectiveDamage * 1.45, 1);
                    var struck = new HashSet<UnitBase>();

                    foreach (var cell in PendingTelegraphCells)
                    {
                        var victim = allUnits.FirstOrDefault(u => u.IsAlive && u.IsPlayerTeam && u.GridX == cell.X && u.GridY == cell.Y);
                        if (victim != null && struck.Add(victim))
                        {
                            var res = victim.TakeDamage(chargeDamage, DamageType.Physical, GridX, GridY, rng);
                            if (res.Blocked)
                                combatLog.Add($"{victim.Name} блокирует сокрушительный таран {Name}!");
                            else if (res.Dodged)
                                combatLog.Add($"{victim.Name} уходит с линии тарана {Name}.");
                            else
                                combatLog.Add($"{Name} таранит {victim.Name} на {res.FinalDamage} урона!");

                            var pushed = grid.GetKnockbackDestination(GridX, GridY, victim.GridX, victim.GridY, 1, allUnits, victim);
                            victim.GridX = pushed.X;
                            victim.GridY = pushed.Y;
                        }

                        if (grid.CanStandOn(cell.X, cell.Y, allUnits, this))
                            lastValid = cell;
                    }

                    if (lastValid.HasValue)
                    {
                        GridX = lastValid.Value.X;
                        GridY = lastValid.Value.Y;
                    }
                    combatLog.Add($"{Name} проносится тараном через весь зал!");
                }
                else
                {
                    combatLog.Add($"Таран {Name} сорван контролем!");
                }

                ClearTelegraph();
                return true;
            }

            if (TurnCounter % 2 == 0 && Statuses.CanCast)
            {
                UpdateFacingTowards(target.GridX, target.GridY);
                var line = grid.GetLineCells(GridX, GridY, target.GridX - GridX, target.GridY - GridY, 10, stopAtObstacle: true);
                if (line.Count > 0)
                {
                    PendingTelegraphCells.Clear();
                    PendingTelegraphCells.AddRange(line);
                    PendingTelegraphLabel = "ТАРАН";
                    combatLog.Add($"{Name} бьет копытом и намечает красную линию тарана через зал!");
                    return true;
                }
            }

            return false;
        }
    }

    public class GorgonEuryaleBoss : BossBase
    {
        public GorgonEuryaleBoss(int clearedRooms) : base(BossType.GorgonEuryale, "Горгона Эвриала", clearedRooms)
        {
            DisplayGlyph = "🐍";
            ColorHex = "#43A047";
            KeepsDistance = true;
            BaseStats = new UnitStats
            {
                MaxHp = 320,
                Damage = 28,
                MoveRange = 3,
                AttackRange = 5,
                DodgeChance = 0.10
            };
            FinalizeBossStats(clearedRooms);
        }

        public override bool TryExecuteSpecialAction(
            GridManager grid,
            List<UnitBase> allUnits,
            UnitBase target,
            Random rng,
            List<string> combatLog)
        {
            if (HasPendingTelegraph)
            {
                if (Statuses.CanCast)
                {
                    int petrified = 0;
                    foreach (var cell in PendingTelegraphCells)
                    {
                        var victim = allUnits.FirstOrDefault(u => u.IsAlive && u.IsPlayerTeam && u.GridX == cell.X && u.GridY == cell.Y);
                        if (victim != null)
                        {
                            var res = victim.TakeDamage(Math.Round(EffectiveDamage * 1.15, 1), DamageType.Magical, GridX, GridY, rng, canDodge: false);
                            victim.Statuses.ApplyPetrify(1);
                            petrified++;
                            combatLog.Add($"{Name} обращает {victim.Name} в камень (-{res.FinalDamage} HP, Окаменение 1 ход)!");
                        }
                    }
                    if (petrified == 0)
                        combatLog.Add($"Взгляд окаменения {Name} никого не задел.");
                }
                else
                {
                    combatLog.Add($"Окаменение {Name} прервано контролем!");
                }

                ClearTelegraph();
                return true;
            }

            if (TurnCounter % 3 == 0 && Statuses.CanCast)
            {
                UpdateFacingTowards(target.GridX, target.GridY);
                var cone = grid.GetConeCells(GridX, GridY, Facing, 4);
                if (cone.Count > 0)
                {
                    PendingTelegraphCells.Clear();
                    PendingTelegraphCells.AddRange(cone);
                    PendingTelegraphLabel = "КАМЕНЬ";
                    combatLog.Add($"{Name} готовит взгляд окаменения по конусу! Покиньте красные клетки.");
                    return true;
                }
            }

            int activeSnakes = allUnits.Count(u => u.IsAlive && u is EnemyBase eb && eb.Kind == EnemyType.GorgonSnake);
            if (TurnCounter % 2 == 1 && activeSnakes < 2 && Statuses.CanCast)
            {
                var spawnCell = grid.FindNearestFreeCell(GridX, GridY, 2, allUnits);
                if (spawnCell.HasValue)
                {
                    var snake = EnemyFactory.CreateMob(EnemyType.GorgonSnake, 0);
                    snake.GridX = spawnCell.Value.X;
                    snake.GridY = spawnCell.Value.Y;
                    allUnits.Add(snake);
                    SpecialSoundAction = "summon";
                    combatLog.Add($"{Name} призывает {snake.Name}!");
                    return true;
                }
            }

            return false;
        }
    }

    public class CerberusBoss : BossBase
    {
        public CerberusBoss(int clearedRooms) : base(BossType.Cerberus, "Цербер, Пес Аида", clearedRooms)
        {
            DisplayGlyph = "🔥";
            ColorHex = "#E53935";
            BaseStats = new UnitStats
            {
                MaxHp = 420,
                Damage = 38,
                MoveRange = 3,
                AttackRange = 1,
                DamageReduction = 0.12
            };
            FinalizeBossStats(clearedRooms);
        }

        public override bool TryExecuteSpecialAction(
            GridManager grid,
            List<UnitBase> allUnits,
            UnitBase target,
            Random rng,
            List<string> combatLog)
        {
            if (TurnCounter % 3 == 0 && Statuses.CanCast)
            {
                int feared = 0;
                foreach (var ally in allUnits.Where(u => u.IsAlive && u.IsPlayerTeam))
                {
                    if (grid.GetManhattanDistance(GridX, GridY, ally.GridX, ally.GridY) <= 3)
                    {
                        ally.Statuses.ApplyFear(1);
                        feared++;
                    }
                }
                if (feared > 0)
                {
                    combatLog.Add($"{Name} издает адский рык: «Страх» наложен на {feared} цел.!");
                    return true;
                }
            }

            if (TurnCounter % 2 == 0 && Statuses.CanCast)
            {
                SpecialSoundAction = "lava";
                var cells = grid.GetCellsInRadius(GridX, GridY, 1, includeCenter: false);
                foreach (var c in cells)
                {
                    grid.SetHazard(c.X, c.Y, new TileHazard
                    {
                        Type = HazardType.CerberusLava,
                        RemainingTurns = 3,
                        DamagePerTurn = Math.Round(EffectiveDamage * 0.55, 1),
                        SlowPercent = 0.0,
                        OwnerUnitId = Id
                    });
                }

                int dist = grid.GetManhattanDistance(GridX, GridY, target.GridX, target.GridY);
                if (dist <= 1 && Statuses.CanAttack)
                {
                    double biteDmg = Math.Round(EffectiveDamage * 1.25, 1);
                    var res = target.TakeDamage(biteDmg, DamageType.Physical, GridX, GridY, rng);
                    combatLog.Add($"{Name} заливает соседние клетки лавой и кусает {target.Name} на {res.FinalDamage} урона!");
                }
                else
                {
                    combatLog.Add($"{Name} заливает соседние клетки кипящей лавой на 3 хода!");
                }
                return true;
            }

            return false;
        }
    }

    public class ChronosBoss : BossBase
    {
        private readonly Queue<double> hpHistory = new();

        public ChronosBoss(int clearedRooms) : base(BossType.ChronosTimeWeaver, "Хронос, Ткач Времени", clearedRooms)
        {
            DisplayGlyph = "⏳";
            ColorHex = "#26C6DA";
            KeepsDistance = true;
            GoldRewardMin = 32;
            GoldRewardMax = 44;
            BaseStats = new UnitStats
            {
                MaxHp = 390,
                Damage = 32,
                MoveRange = 3,
                AttackRange = 4,
                DodgeChance = 0.12
            };
            FinalizeBossStats(clearedRooms);
            hpHistory.Enqueue(CurrentHp);
        }

        public override void OnTurnStart(List<string> combatLog, Random rng)
        {
            base.OnTurnStart(combatLog, rng);
            if (!IsAlive) return;

            hpHistory.Enqueue(CurrentHp);
            while (hpHistory.Count > 4)
                hpHistory.Dequeue();
        }

        public override bool TryExecuteSpecialAction(
            GridManager grid,
            List<UnitBase> allUnits,
            UnitBase target,
            Random rng,
            List<string> combatLog)
        {
            if (TurnCounter > 0 && TurnCounter % 4 == 0)
            {
                if (Statuses.IsHardControlled || Statuses.SilenceTurns > 0)
                {
                    combatLog.Add($"Контроль сорвал отмотку времени {Name}!");
                    return false;
                }

                double pastHp = hpHistory.Count > 0 ? hpHistory.Peek() : EffectiveMaxHp;
                if (pastHp > CurrentHp + 5)
                {
                    double restored = Heal(Math.Min(pastHp - CurrentHp, EffectiveMaxHp * 0.08));
                    if (restored > 0)
                    {
                        combatLog.Add($"{Name} отматывает время назад и возвращает +{restored} потерянного HP!");
                        return true;
                    }
                }
            }

            return false;
        }
    }

    public static class BossFactory
    {
        public static BossBase CreateBossForBiome(BiomeType biome, int clearedRooms, Random rng, out bool isSecretChronos)
        {
            if (rng.NextDouble() < 0.15)
            {
                isSecretChronos = true;
                return new ChronosBoss(clearedRooms);
            }

            isSecretChronos = false;
            return biome switch
            {
                BiomeType.ForgottenCatacombs => new AbyssMinotaurBoss(clearedRooms),
                BiomeType.SunkenTemple => new GorgonEuryaleBoss(clearedRooms),
                _ => new CerberusBoss(clearedRooms)
            };
        }
    }
}
