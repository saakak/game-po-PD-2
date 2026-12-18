using System;
using System.Collections.Generic;
using System.Linq;
using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients.Models
{
    public class EnemyBase : UnitBase
    {
        public EnemyType Kind { get; protected set; }
        public int GoldRewardMin { get; protected set; } = 5;
        public int GoldRewardMax { get; protected set; } = 9;
        public double SoulDropChance { get; protected set; } = 0.15;
        public bool PrefersHeroOverBear { get; protected set; }
        public bool KeepsDistance { get; protected set; }
        public int TurnCounter { get; set; }
        public bool LowHealthAbilityUsed { get; set; }

        public List<GridPosition> PendingTelegraphCells { get; } = new();
        public string PendingTelegraphLabel { get; set; } = string.Empty;
        public bool HasPendingTelegraph => PendingTelegraphCells.Count > 0;

        public EnemyBase(EnemyType kind, string name, int clearedRooms)
        {
            Kind = kind;
            Name = name;
            IsPlayerTeam = false;
            MaxInventorySlots = 0;

            ConfigureBaseProfile(kind);
            BaseStats.ApplyRoomScaling(clearedRooms);
            CurrentHp = BaseStats.MaxHp;
        }

        protected EnemyBase(string name, int clearedRooms)
        {
            Name = name;
            IsPlayerTeam = false;
            MaxInventorySlots = 0;
            if (clearedRooms > 0)
                TurnCounter = 0;
        }

        private void ConfigureBaseProfile(EnemyType kind)
        {
            var profile = EnemyRoster.Get(kind);
            Name = profile.Name;
            ColorHex = profile.Color;
            KeepsDistance = profile.Kite;
            PrefersHeroOverBear = kind == EnemyType.ShadowHound;
            BaseStats = new UnitStats
            {
                MaxHp = profile.Hp,
                Damage = profile.Damage,
                MoveRange = Math.Max(1, (int)Math.Round(profile.Speed)),
                AttackRange = profile.Reach,
                DamageReduction = profile.Armor,
                DodgeChance = kind == EnemyType.ShadowHound ? 0.08 : 0
            };
            if (kind == EnemyType.BoneHoplite) FrontalPhysicalReduction = 0.25;
            if (kind == EnemyType.BusinessCreep) (GoldRewardMin, GoldRewardMax) = (16, 24);
            if (kind == EnemyType.GorgonSnake)
            {
                IsSummon = true;
                GoldRewardMin = GoldRewardMax = 0;
                SoulDropChance = 0;
            }
        }

        public string SpecialSoundAction { get; set; } = "skill";

        // Use the enemy's body, including named campaign variants. Bosses
        // share EnemyBase's default Kind, so match their own identity first.
        public string HitCue => this switch
        {
            AbyssMinotaurBoss => "impact-rock",
            ChronosBoss or GorgonEuryaleBoss => "impact-echo",
            BossBase => "impact",
            _ => Kind switch
            {
                EnemyType.CursedKnight or EnemyType.IronReaver or EnemyType.MineWarden
                    or EnemyType.FallenSentinel => "impact-iron",
                EnemyType.StoneColossus or EnemyType.LavaGolem => "impact-rock",
                EnemyType.BoneHoplite or EnemyType.GraveWalker or EnemyType.OssuaryCaller => "impact-bone",
                EnemyType.EchoWraith or EnemyType.DuskSeraph or EnemyType.HaloArcher => "impact-echo",
                _ => "impact"
            }
        };

        public string AudioCue(string action)
        {
            string voice = this is BossBase boss ? boss.BossKind.ToString() : Kind.ToString();
            return $"{voice}-{action}";
        }

        public int RollGoldReward(Random rng)
        {
            if (GoldRewardMax <= 0) return 0;
            return rng.Next(GoldRewardMin, GoldRewardMax + 1);
        }

        public bool RollSoulDrop(Random rng)
        {
            return SoulDropChance > 0 && rng.NextDouble() < SoulDropChance;
        }

        public void ClearTelegraph()
        {
            PendingTelegraphCells.Clear();
            PendingTelegraphLabel = string.Empty;
        }

        public virtual bool TryExecuteSpecialAction(
            GridManager grid,
            List<UnitBase> allUnits,
            UnitBase target,
            Random rng,
            List<string> combatLog)
        {
            if (Kind == EnemyType.TartarusPriest)
            {
                if (TurnCounter % 2 == 0 && Statuses.CanCast)
                {
                    var injuredAllies = allUnits
                        .Where(u => u.IsAlive && !u.IsPlayerTeam && u.CurrentHp < u.EffectiveMaxHp && grid.GetManhattanDistance(GridX, GridY, u.GridX, u.GridY) <= 3)
                        .ToList();

                    if (injuredAllies.Count > 0)
                    {
                        int healedCount = 0;
                        foreach (var ally in injuredAllies)
                        {
                            double healed = ally.Heal(12);
                            if (healed > 0) healedCount++;
                        }

                        if (healedCount > 0)
                        {
                            combatLog.Add($"{Name} исцеляет союзников до 12 HP ({healedCount} цел.).");
                            return true;
                        }
                    }
                }
            }

            if (HasPendingTelegraph)
            {
                if (Statuses.CanAttack)
                {
                    foreach (var victim in allUnits.Where(u => u.IsAlive && u.IsPlayerTeam && PendingTelegraphCells.Contains(u.Position)))
                    {
                        var type = Kind is EnemyType.EchoWraith or EnemyType.CinderMage or EnemyType.OssuaryCaller or EnemyType.DuskSeraph
                            ? DamageType.Magical : DamageType.Physical;
                        var hit = victim.TakeDamage(EffectiveDamage * 1.35, type, GridX, GridY, rng);
                        if (hit.FinalDamage <= 0) continue;
                        if (Kind == EnemyType.CinderMage) victim.Statuses.ApplyBurn(2, 3);
                        if (Kind is EnemyType.OssuaryCaller or EnemyType.EchoWraith) victim.Statuses.ApplySlow(2, 0.35);
                        if (Kind == EnemyType.DuskSeraph) victim.Statuses.ApplySilence(2);
                        combatLog.Add($"{Name}: {PendingTelegraphLabel} поражает {victim.Name} (−{hit.FinalDamage:0.#} HP).");
                    }
                }
                ClearTelegraph();
                return true;
            }

            if (!Statuses.CanCast || !Statuses.CanAttack) return false;
            int distance = grid.GetManhattanDistance(GridX, GridY, target.GridX, target.GridY);
            if (distance > Math.Max(2, EffectiveAttackRange)) return false;

            var center = target.Position;
            var direction = Math.Abs(center.X - GridX) >= Math.Abs(center.Y - GridY)
                ? new GridPosition(center.X >= GridX ? 1 : -1, 0)
                : new GridPosition(0, center.Y >= GridY ? 1 : -1);
            IEnumerable<GridPosition> zone;
            switch (Kind)
            {
                case EnemyType.MineWarden:
                case EnemyType.IronReaver:
                    PendingTelegraphLabel = Kind == EnemyType.MineWarden ? "КИРКА" : "РАССЕЧЕНИЕ";
                    zone = Enumerable.Range(-1, 3).Select(n => new GridPosition(center.X + n * direction.Y, center.Y + n * direction.X));
                    break;
                case EnemyType.CursedKnight:
                case EnemyType.HaloArcher:
                    PendingTelegraphLabel = Kind == EnemyType.CursedKnight ? "ВЫПАД" : "ЛУЧ";
                    // Aim through the target, including diagonally offset targets.
                    int span = Kind == EnemyType.CursedKnight ? 1 : 2;
                    zone = Enumerable.Range(-span, 2 * span + 1).Select(n => new GridPosition(center.X + n * direction.X, center.Y + n * direction.Y));
                    break;
                case EnemyType.LavaGolem:
                case EnemyType.StoneColossus:
                    PendingTelegraphLabel = "УДАР";
                    zone = grid.GetCellsInRadius(GridX, GridY, 2);
                    break;
                case EnemyType.CinderMage:
                    PendingTelegraphLabel = "ПЕЧАТЬ";
                    zone = grid.GetCellsInRadius(center.X, center.Y, 1);
                    break;
                case EnemyType.EchoWraith:
                    PendingTelegraphLabel = "ЭХО";
                    zone = new[] { center };
                    break;
                case EnemyType.OssuaryCaller:
                case EnemyType.DuskSeraph:
                    PendingTelegraphLabel = Kind == EnemyType.OssuaryCaller ? "КОСТИ" : "ЗАТМЕНИЕ";
                    zone = new[] { center };
                    break;
                default: return false;
            }
            PendingTelegraphCells.AddRange(zone.Where(p => grid.IsInBounds(p.X, p.Y) && grid.Tiles[p.X, p.Y].IsWalkable));
            combatLog.Add($"{Name} готовит атаку «{PendingTelegraphLabel}».");
            return HasPendingTelegraph;
        }
    }

    public static class EnemyFactory
    {
        public static EnemyBase CreateMob(EnemyType type, int clearedRooms)
        {
            return new EnemyBase(type, EnemyRoster.Get(type).Name, clearedRooms);
        }

        public static List<EnemyBase> GenerateRoomEncounter(BiomeType biome, int clearedRooms, Random rng)
        {
            var pool = EnemyRoster.ForBiome(biome);
            int count = clearedRooms switch { 0 => 1, < 7 => 2, < 13 => 3, _ => 4 };
            // First rooms introduce one new enemy at a time. Each full biome cycle
            // samples the roster without replacement to avoid stacking healers.
            int unlocked = Math.Clamp(2 + clearedRooms, 2, pool.Count);
            var shuffled = pool.Take(unlocked).OrderBy(_ => rng.Next()).Take(count).ToList();
            if (clearedRooms == 0) shuffled[0] = EnemyType.GraveWalker;
            if (clearedRooms >= 3 && rng.NextDouble() < 0.06) shuffled[^1] = EnemyType.BusinessCreep;
            return shuffled.Select(type => CreateMob(type, clearedRooms)).ToList();
        }
    }
}
