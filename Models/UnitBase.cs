using System;
using System.Collections.Generic;
using System.Linq;

namespace LabyrinthOfAncients.Models
{
    public readonly record struct GridPosition(int X, int Y);

    public readonly record struct DamageResult(
        double FinalDamage,
        bool Dodged,
        bool Blocked,
        bool FrontalReduced,
        bool Killed
    );

    public abstract class UnitBase
    {
        public Guid Id { get; protected init; } = Guid.NewGuid();
        public string Name { get; set; } = "Юнит";
        public string DisplayGlyph { get; set; } = "?";
        public string ColorHex { get; set; } = "#FFFFFF";

        public bool IsPlayerTeam { get; protected set; }
        public bool IsHero { get; protected set; }
        public bool IsBearCompanion { get; protected set; }
        public bool IsBoss { get; protected set; }
        public bool IsSummon { get; protected set; }

        private int gridX;
        private int gridY;
        private double worldX;
        private double worldY;

        // Logical grid coordinates remain the combat/collision reference. WorldX/Y
        // carry the continuously animated position between tile centers.
        public int GridX
        {
            get => gridX;
            set { gridX = value; worldX = value; }
        }
        public int GridY
        {
            get => gridY;
            set { gridY = value; worldY = value; }
        }
        public double WorldX => worldX;
        public double WorldY => worldY;

        public void SetWorldPosition(double x, double y)
        {
            worldX = x;
            worldY = y;
            gridX = (int)Math.Round(x, MidpointRounding.AwayFromZero);
            gridY = (int)Math.Round(y, MidpointRounding.AwayFromZero);
        }
        public GridPosition Position => new(GridX, GridY);
        public FacingDirection Facing { get; set; } = FacingDirection.East;

        public UnitStats BaseStats { get; protected set; } = new();
        public StatusEffects Statuses { get; internal set; } = new();

        public double CurrentHp { get; set; }
        public double CurrentMana { get; set; }
        public double FrontalPhysicalReduction { get; protected set; } = 0.0;

        public int MaxInventorySlots { get; protected set; } = 4;
        public List<Item> Inventory { get; } = new();

        public bool IsAlive => CurrentHp > 0;

        public virtual double EffectiveMaxHp =>
            Math.Round(BaseStats.MaxHp + Inventory.Sum(i => i.MaxHpBonus), 1);

        public virtual double EffectiveMaxMana => BaseStats.MaxMana;

        public virtual double EffectiveDamage =>
            Math.Round(BaseStats.Damage * (1.0 + Inventory.Sum(i => i.DamagePercentBonus)), 1);

        public virtual int EffectiveMoveRange
        {
            get
            {
                double baseMove = BaseStats.MoveRange + Inventory.Sum(i => i.MoveRangeBonus);
                double totalSlow = Math.Clamp(Statuses.SlowPercent + Statuses.ShadowShroudSlowPercent, 0.0, 0.8);
                int result = (int)Math.Round(baseMove * (1.0 - totalSlow), MidpointRounding.AwayFromZero);
                return Math.Max(1, result);
            }
        }

        public virtual int EffectiveAttackRange => BaseStats.AttackRange;

        public virtual double EffectiveDodgeChance
        {
            get
            {
                double total = BaseStats.DodgeChance
                             + Inventory.Sum(i => i.DodgeChanceBonus)
                             + Statuses.ShadowShroudDodgeBonus;
                return Math.Clamp(total, 0.0, 0.75);
            }
        }

        public virtual double EffectiveDamageReduction
        {
            get
            {
                double total = BaseStats.DamageReduction + Inventory.Sum(i => i.DamageReductionBonus);
                if (CurrentHp < EffectiveMaxHp * .4 && Inventory.Any(i => i.Id == ArtifactId.JadeSeal))
                    total += .08;
                return Math.Clamp(total, 0.0, 0.75);
            }
        }

        public virtual double EffectiveSpellPowerMultiplier =>
            BaseStats.SpellPowerMultiplier + Inventory.Sum(i => i.SpellPowerBonus);

        public virtual double EffectiveLifesteal =>
            Math.Clamp(Inventory.Sum(i => i.LifestealPercent), 0.0, 0.75);

        public virtual double EffectiveRegenPerTurn =>
            BaseStats.RegenPerTurn + Inventory.Sum(i => i.HpRegenPerTurn);

        public bool CanAddItem() => Inventory.Count < MaxInventorySlots;

        public bool TryAddItem(Item item)
        {
            if (!CanAddItem()) return false;
            Inventory.Add(item);

            if (item.MaxHpBonus > 0 && IsAlive)
                CurrentHp = Math.Min(EffectiveMaxHp, CurrentHp + item.MaxHpBonus);

            return true;
        }

        public bool TryRemoveItemAt(int index, out Item? removed)
        {
            removed = null;
            if (index < 0 || index >= Inventory.Count) return false;

            removed = Inventory[index];
            Inventory.RemoveAt(index);
            ClampVitals();
            return true;
        }

        public bool TryTransferItemTo(int slotIndex, UnitBase target)
        {
            if (target == null || !target.CanAddItem()) return false;
            if (!TryRemoveItemAt(slotIndex, out var item) || item == null) return false;

            target.TryAddItem(item);
            return true;
        }

        public void ClampVitals()
        {
            CurrentHp = Math.Clamp(CurrentHp, 0, EffectiveMaxHp);
            CurrentMana = Math.Clamp(CurrentMana, 0, EffectiveMaxMana);
        }

        public void UpdateFacingTowards(int targetX, int targetY)
        {
            int dx = targetX - GridX;
            int dy = targetY - GridY;
            if (dx == 0 && dy == 0) return;

            if (Math.Abs(dx) >= Math.Abs(dy))
                Facing = dx > 0 ? FacingDirection.East : FacingDirection.West;
            else
                Facing = dy > 0 ? FacingDirection.South : FacingDirection.North;
        }

        public bool IsAttackFromFront(int attackerX, int attackerY)
        {
            int dx = attackerX - GridX;
            int dy = attackerY - GridY;

            return Facing switch
            {
                FacingDirection.North => dy < 0 && Math.Abs(dy) >= Math.Abs(dx),
                FacingDirection.South => dy > 0 && Math.Abs(dy) >= Math.Abs(dx),
                FacingDirection.East => dx > 0 && Math.Abs(dx) >= Math.Abs(dy),
                FacingDirection.West => dx < 0 && Math.Abs(dx) >= Math.Abs(dy),
                _ => false
            };
        }

        public virtual DamageResult TakeDamage(
            double rawAmount,
            DamageType damageType,
            int attackerX,
            int attackerY,
            Random rng,
            bool canDodge = true)
        {
            if (!IsAlive || rawAmount <= 0)
                return new DamageResult(0, false, false, false, false);

            if (canDodge && damageType != DamageType.True && EffectiveDodgeChance > 0)
            {
                if (rng.NextDouble() < EffectiveDodgeChance)
                    return new DamageResult(0, true, false, false, false);
            }

            double finalDamage = rawAmount;
            bool frontalReduced = false;

            if (damageType != DamageType.True)
            {
                if (damageType == DamageType.Physical && FrontalPhysicalReduction > 0 && IsAttackFromFront(attackerX, attackerY))
                {
                    finalDamage *= (1.0 - FrontalPhysicalReduction);
                    frontalReduced = true;
                }

                finalDamage *= (1.0 - EffectiveDamageReduction);
            }

            finalDamage = Math.Max(1.0, Math.Round(finalDamage, 1));
            CurrentHp = Math.Max(0, Math.Round(CurrentHp - finalDamage, 1));

            return new DamageResult(finalDamage, false, false, frontalReduced, !IsAlive);
        }

        public virtual double Heal(double amount)
        {
            if (!IsAlive || amount <= 0 || Statuses.IsHealingBlocked)
                return 0;

            double before = CurrentHp;
            CurrentHp = Math.Min(EffectiveMaxHp, Math.Round(CurrentHp + amount, 1));
            return Math.Round(CurrentHp - before, 1);
        }

        public double ApplyLifesteal(double damageDealt)
        {
            if (damageDealt <= 0 || EffectiveLifesteal <= 0) return 0;
            return Heal(damageDealt * EffectiveLifesteal);
        }

        public virtual void OnTurnStart(List<string> combatLog, Random rng)
        {
            if (!IsAlive) return;

            if (EffectiveRegenPerTurn > 0)
            {
                double healed = Heal(EffectiveRegenPerTurn);
                if (healed > 0)
                    combatLog.Add($"{Name} восстанавливает +{healed} HP.");
            }

            if (Statuses.ShadowShroudTurns > 0 && Statuses.ShadowShroudRegenPercent > 0)
            {
                double shroudHeal = Heal(EffectiveMaxHp * Statuses.ShadowShroudRegenPercent);
                if (shroudHeal > 0)
                    combatLog.Add($"{Name} (Покров Тени) регенерирует +{shroudHeal} HP.");
            }

            if (Statuses.BurnTurns > 0 && Statuses.BurnDamagePerTurn > 0)
            {
                var burnResult = TakeDamage(Statuses.BurnDamagePerTurn, DamageType.Magical, GridX, GridY, rng, canDodge: false);
                if (burnResult.FinalDamage > 0)
                    combatLog.Add($"{Name} получает {burnResult.FinalDamage} урона от огня.");
            }
        }

        public virtual void OnTurnEnd()
        {
            Statuses.TickTurnEnd();
        }
    }
}
