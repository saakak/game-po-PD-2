using System;

namespace LabyrinthOfAncients.Models
{
    public class UnitStats
    {
        public double MaxHp { get; set; } = 100;
        public double MaxMana { get; set; } = 0;
        public double Damage { get; set; } = 15;
        public int MoveRange { get; set; } = 3;
        public int AttackRange { get; set; } = 1;
        public double DodgeChance { get; set; } = 0.0;
        public double DamageReduction { get; set; } = 0.0;
        public double SpellPowerMultiplier { get; set; } = 1.0;
        public double RegenPerTurn { get; set; } = 0.0;

        public UnitStats Clone()
        {
            return new UnitStats
            {
                MaxHp = MaxHp,
                MaxMana = MaxMana,
                Damage = Damage,
                MoveRange = MoveRange,
                AttackRange = AttackRange,
                DodgeChance = DodgeChance,
                DamageReduction = DamageReduction,
                SpellPowerMultiplier = SpellPowerMultiplier,
                RegenPerTurn = RegenPerTurn
            };
        }

        public void ApplyRoomScaling(int clearedRooms)
        {
            if (clearedRooms <= 0) return;
            double depth = Math.Min(40, clearedRooms);
            MaxHp = Math.Round(MaxHp * (1 + 0.035 * depth), 1);
            Damage = Math.Round(Damage * (1 + 0.026 * depth), 1);
        }
    }

    public class StatusEffects
    {
        public int StunTurns { get; set; }
        public int FreezeTurns { get; set; }
        public int PetrifyTurns { get; set; }
        public int FearTurns { get; set; }
        public int SilenceTurns { get; set; }
        public int SlowTurns { get; set; }
        public double SlowPercent { get; set; }
        public int BurnTurns { get; set; }
        public double BurnDamagePerTurn { get; set; }
        public int ShadowShroudTurns { get; set; }
        public double ShadowShroudDodgeBonus { get; set; }
        public double ShadowShroudSlowPercent { get; set; }
        public double ShadowShroudRegenPercent { get; set; }

        public bool IsHardControlled => StunTurns > 0 || FreezeTurns > 0 || PetrifyTurns > 0;
        public bool IsHealingBlocked => StunTurns > 0;
        public bool CanMove => !IsHardControlled;
        public bool CanAttack => !IsHardControlled && FearTurns <= 0;
        public bool CanCast => !IsHardControlled && FearTurns <= 0 && SilenceTurns <= 0;
        public bool IsUntargetableByDirectSpells => ShadowShroudTurns > 0;

        public void ApplyStun(int turns) => StunTurns = Math.Max(StunTurns, turns);
        public void ApplyFreeze(int turns) => FreezeTurns = Math.Max(FreezeTurns, turns);
        public void ApplyPetrify(int turns) => PetrifyTurns = Math.Max(PetrifyTurns, turns);
        public void ApplyFear(int turns) => FearTurns = Math.Max(FearTurns, turns);
        public void ApplySilence(int turns) => SilenceTurns = Math.Max(SilenceTurns, turns);

        public void ApplySlow(int turns, double slowPercent)
        {
            SlowTurns = Math.Max(SlowTurns, turns);
            SlowPercent = Math.Max(SlowPercent, Math.Clamp(slowPercent, 0.0, 0.8));
        }

        public void ApplyBurn(int turns, double damagePerTurn)
        {
            BurnTurns = Math.Max(BurnTurns, turns);
            BurnDamagePerTurn = Math.Max(BurnDamagePerTurn, damagePerTurn);
        }

        public void ApplyShadowShroud(int turns, double dodgeBonus, double slowPercent, double regenPercent)
        {
            ShadowShroudTurns = Math.Max(ShadowShroudTurns, turns);
            ShadowShroudDodgeBonus = dodgeBonus;
            ShadowShroudSlowPercent = slowPercent;
            ShadowShroudRegenPercent = regenPercent;
        }

        public void TickTurnEnd()
        {
            if (StunTurns > 0) StunTurns--;
            if (FreezeTurns > 0) FreezeTurns--;
            if (PetrifyTurns > 0) PetrifyTurns--;
            if (FearTurns > 0) FearTurns--;
            if (SilenceTurns > 0) SilenceTurns--;

            if (SlowTurns > 0)
            {
                SlowTurns--;
                if (SlowTurns == 0) SlowPercent = 0.0;
            }

            if (BurnTurns > 0)
            {
                BurnTurns--;
                if (BurnTurns == 0) BurnDamagePerTurn = 0.0;
            }

            if (ShadowShroudTurns > 0)
            {
                ShadowShroudTurns--;
                if (ShadowShroudTurns == 0)
                {
                    ShadowShroudDodgeBonus = 0.0;
                    ShadowShroudSlowPercent = 0.0;
                    ShadowShroudRegenPercent = 0.0;
                }
            }
        }
    }
}