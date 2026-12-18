using System;
using System.Collections.Generic;
using System.Linq;
using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients.Models
{
    public abstract class HeroBase : UnitBase
    {
        public HeroClass ClassType { get; protected set; }
        public int Gold { get; set; } = 28;
        public int SkillPoints { get; set; } = 1;
        public int SoulsCount { get; set; } = 0;

        public Dictionary<string, SkillDefinition> Skills { get; protected set; }
        public Dictionary<string, int> SkillLevels { get; } = new();
        public Dictionary<string, int> SkillCooldowns { get; } = new();

        protected HeroBase(HeroClass heroClass, string name)
        {
            ClassType = heroClass;
            Name = name;
            IsPlayerTeam = true;
            IsHero = true;
            MaxInventorySlots = 4;
            Skills = SkillCatalog.GetSkillsForClass(heroClass);

            foreach (var key in Skills.Keys)
            {
                SkillLevels[key] = key == "Q" ? 1 : 0;
                SkillCooldowns[key] = 0;
            }
        }

        public int GetSkillLevel(string key) => SkillLevels.TryGetValue(key, out int lvl) ? lvl : 0;
        public int GetCooldown(string key) => SkillCooldowns.TryGetValue(key, out int cd) ? cd : 0;

        public SkillUpgradePopup? UpgradeSkill(string key)
        {
            if (!Skills.TryGetValue(key, out var def)) return null;
            int current = GetSkillLevel(key);
            if (SkillPoints <= 0 || current >= 3) return null;

            SkillPoints--;
            int next = current + 1;
            SkillLevels[key] = next;

            return new SkillUpgradePopup
            {
                SkillKey = key,
                SkillName = def.Name,
                NewLevel = next,
                ExactFormula = def.FormulaByLevel[next],
                RadiusInfo = def.RadiusByLevel[next],
                TacticalTip = def.TacticalTip
            };
        }

        public const int SoulPrice = 5;
        public int SaleValue => SoulsCount * SoulPrice;

        public int SellAllSouls()
        {
            int earned = SaleValue;
            Gold += earned;
            SoulsCount = 0;
            return earned;
        }

        public override void OnTurnStart(List<string> combatLog, Random rng)
        {
            base.OnTurnStart(combatLog, rng);
            foreach (var key in SkillCooldowns.Keys.ToList())
            {
                if (SkillCooldowns[key] > 0)
                    SkillCooldowns[key]--;
            }
        }
    }

    public class SwordsmanHero : HeroBase
    {
        public int ShieldBlockCharges { get; set; }
        public int DragonFormTurns { get; set; }
        public bool IsDragonForm => DragonFormTurns > 0;

        public SwordsmanHero() : base(HeroClass.Swordsman, "Мечник")
        {
            DisplayGlyph = "⚔";
            ColorHex = "#EF5350";
            BaseStats = new UnitStats
            {
                MaxHp = 225,
                DamageReduction = 0.09,
                MaxMana = 0,
                Damage = 28,
                MoveRange = 3,
                AttackRange = 1,
                DodgeChance = 0.05
            };
            CurrentHp = BaseStats.MaxHp;
        }

        public override int EffectiveAttackRange
        {
            get
            {
                if (!IsDragonForm) return BaseStats.AttackRange;
                return GetSkillLevel("E") switch
                {
                    1 => 2,
                    2 => 3,
                    _ => 4
                };
            }
        }

        public int GetDragonAoeRadius()
        {
            return GetSkillLevel("E") switch
            {
                1 => 1,
                2 => 2,
                _ => 3
            };
        }

        public double GetBerserkDamageMultiplier()
        {
            int qLvl = GetSkillLevel("Q");
            if (qLvl <= 0) return 1.0;

            double missingRatio = Math.Clamp(1.0 - (CurrentHp / EffectiveMaxHp), 0.0, 1.0);
            double maxBonus = qLvl switch { 1 => 0.25, 2 => 0.40, _ => 0.60 };
            return 1.0 + missingRatio * maxBonus;
        }

        public int AttacksPerTurn
        {
            get
            {
                int qLvl = GetSkillLevel("Q");
                double hpRatio = CurrentHp / EffectiveMaxHp;
                double threshold = qLvl switch { 1 => 0.30, 2 => 0.40, 3 => 0.50, _ => 0.0 };
                return hpRatio < threshold ? 2 : 1;
            }
        }

        public string CastShieldW(out bool applied)
        {
            applied = false;
            int wLvl = GetSkillLevel("W");
            if (wLvl <= 0) return "Навык Защитный Щит (W) еще не изучен.";
            if (GetCooldown("W") > 0) return $"Защитный Щит перезаряжается ({GetCooldown("W")} ход.).";
            if (!Statuses.CanCast) return "Мечник не может использовать щит под контролем.";

            ShieldBlockCharges = wLvl switch { 1 => 3, 2 => 5, _ => 7 };
            SkillCooldowns["W"] = Skills["W"].CooldownByLevel[wLvl];
            applied = true;
            return $"Защитный Щит активирован: блок {ShieldBlockCharges} ударов и бонус к криту.";
        }

        public string CastDragonE(out bool applied)
        {
            applied = false;
            int eLvl = GetSkillLevel("E");
            if (eLvl <= 0) return "Навык Превращение в Дракона (E) еще не изучен.";
            if (GetCooldown("E") > 0) return $"Превращение в Дракона перезаряжается ({GetCooldown("E")} ход.).";
            if (!Statuses.CanCast) return "Мечник не может превратиться в дракона под контролем.";

            DragonFormTurns = 3;
            SkillCooldowns["E"] = Skills["E"].CooldownByLevel[eLvl];
            applied = true;
            return $"Мечник принял облик Дракона на 3 хода (дальность {EffectiveAttackRange} кл.).";
        }

        public double CalculateAttackDamage(Random rng, out bool isCrit)
        {
            isCrit = false;
            int wLvl = GetSkillLevel("W");
            double critBonus = 1.0;

            if (wLvl > 0 && (ShieldBlockCharges > 0 || rng.NextDouble() < 0.25))
            {
                isCrit = true;
                double extraCrit = wLvl switch { 1 => 0.10, 2 => 0.15, _ => 0.20 };
                critBonus = 1.25 + extraCrit;
            }

            double dragonMult = IsDragonForm
                ? GetSkillLevel("E") switch { 1 => 1.30, 2 => 1.55, _ => 1.85 }
                : 1.0;

            return Math.Round(EffectiveDamage * GetBerserkDamageMultiplier() * critBonus * dragonMult, 1);
        }

        public override DamageResult TakeDamage(
            double rawAmount,
            DamageType damageType,
            int attackerX,
            int attackerY,
            Random rng,
            bool canDodge = true)
        {
            if (IsAlive && ShieldBlockCharges > 0 && rawAmount > 0)
            {
                ShieldBlockCharges--;
                return new DamageResult(0, false, true, false, false);
            }

            return base.TakeDamage(rawAmount, damageType, attackerX, attackerY, rng, canDodge);
        }

        public override void OnTurnStart(List<string> combatLog, Random rng)
        {
            base.OnTurnStart(combatLog, rng);
            if (!IsAlive) return;

            int qLvl = GetSkillLevel("Q");
            if (qLvl > 0)
            {
                double missingHp = EffectiveMaxHp - CurrentHp;
                double regenRate = qLvl switch { 1 => 0.06, 2 => 0.10, _ => 0.15 };
                double healed = Heal(missingHp * regenRate);
                if (healed > 0)
                    combatLog.Add($"Ярость Берсерка восстанавливает Мечнику +{healed} HP.");
            }

            if (DragonFormTurns > 0)
            {
                DragonFormTurns--;
                if (DragonFormTurns == 0)
                    combatLog.Add("Облик Дракона рассеялся.");
            }
        }
    }

    public class BearUnit : UnitBase
    {
        public int VisualStage { get; internal set; } = 1;
        public int RemainingLives { get; set; } = 3;
        public int DeathCount { get; set; } = 0;
        public int HitCounter { get; set; } = 0;
        public bool IsAssaultMode { get; set; } = false;

        internal BearUnit(Guid companionId) : this() => Id=companionId;

        public BearUnit()
        {
            Name = "Дух Медведя";
            DisplayGlyph = "🐻";
            ColorHex = "#8D6E63";
            IsPlayerTeam = true;
            IsBearCompanion = true;
            MaxInventorySlots = 4;
            BaseStats = new UnitStats
            {
                MaxHp = 195,
                MaxMana = 0,
                Damage = 22,
                MoveRange = 3,
                AttackRange = 1,
                DamageReduction = 0.05
            };
            CurrentHp = BaseStats.MaxHp;
        }

        public DamageResult PerformAutoAttack(UnitBase target, double bonusMultiplier, Random rng, List<string> combatLog)
        {
            UpdateFacingTowards(target.GridX, target.GridY);
            HitCounter++;

            double rawDamage = Math.Round(EffectiveDamage * bonusMultiplier, 1);
            var result = target.TakeDamage(rawDamage, DamageType.Physical, GridX, GridY, rng);

            if (result.Dodged)
            {
                combatLog.Add($"{target.Name} уклоняется от лапы Духа Медведя.");
                return result;
            }

            if (result.FinalDamage > 0)
            {
                double lifesteal = ApplyLifesteal(result.FinalDamage);
                string lsText = lifesteal > 0 ? $" (+{lifesteal} HP)" : string.Empty;
                combatLog.Add($"Дух Медведя бьет {target.Name} на {result.FinalDamage} урона{lsText}.");
            }

            if (HitCounter % 5 == 0 && target.IsAlive)
            {
                target.Statuses.ApplyStun(2);
                combatLog.Add($"Пассивка Медведя (5-й удар): {target.Name} в Оцепенении на 2 хода!");
            }

            return result;
        }

        public override DamageResult TakeDamage(
            double rawAmount,
            DamageType damageType,
            int attackerX,
            int attackerY,
            Random rng,
            bool canDodge = true)
        {
            bool wasAlive = IsAlive;
            var result = base.TakeDamage(rawAmount, damageType, attackerX, attackerY, rng, canDodge);

            if (wasAlive && !IsAlive)
            {
                DeathCount++;
                RemainingLives = Math.Max(0, 3 - DeathCount);
            }

            return result;
        }
    }

    public class DruidHero : HeroBase
    {
        public BearUnit Bear { get; }

        public DruidHero() : this(new BearUnit()) { }

        internal DruidHero(BearUnit bear) : base(HeroClass.Druid, "Друид")
        {
            DisplayGlyph = "🌿";
            ColorHex = "#66BB6A";
            BaseStats = new UnitStats
            {
                MaxHp = 206,
                MaxMana = 100,
                Damage = 26,
                RegenPerTurn = 3.4,
                MoveRange = 3,
                AttackRange = 3,
                DodgeChance = 0.05
            };
            CurrentHp = BaseStats.MaxHp;
            CurrentMana = BaseStats.MaxMana;
            Bear = bear;
        }

        public double GetBearAssaultBonusMultiplier()
        {
            if (!Bear.IsAssaultMode) return 1.0;
            return GetSkillLevel("R") switch
            {
                1 => 1.15,
                2 => 1.25,
                3 => 1.35,
                _ => 1.0
            };
        }

        public string CastTeleportBearQ(GridManager grid, IEnumerable<UnitBase> allUnits, out bool applied)
        {
            applied = false;
            int qLvl = GetSkillLevel("Q");
            if (qLvl <= 0) return "Навык Телепорт Зверя (Q) еще не изучен.";
            if (GetCooldown("Q") > 0) return $"Телепорт Зверя перезаряжается ({GetCooldown("Q")} ход.).";
            if (!Bear.IsAlive) return "Медведь погиб — сначала используйте Воскрешение (E).";
            if (!Statuses.CanCast) return "Друид не может кастовать под контролем.";

            var freeCell = grid.FindNearestFreeCell(GridX, GridY, 2, allUnits);
            if (freeCell == null) return "Нет свободной клетки рядом с Друидом.";

            Bear.GridX = freeCell.Value.X;
            Bear.GridY = freeCell.Value.Y;
            SkillCooldowns["Q"] = Skills["Q"].CooldownByLevel[qLvl];
            applied = true;
            return "Дух Медведя мгновенно перенесен к Друиду.";
        }

        public string CastMutualRoarW(GridManager grid, IEnumerable<UnitBase> enemies, out bool applied)
        {
            applied = false;
            int wLvl = GetSkillLevel("W");
            if (wLvl <= 0) return "Навык Взаимный Рык (W) еще не изучен.";
            if (GetCooldown("W") > 0) return $"Взаимный Рык перезаряжается ({GetCooldown("W")} ход.).";
            if (!Statuses.CanCast) return "Друид не может кастовать под контролем.";

            int affected = 0;
            foreach (var enemy in enemies.Where(e => e.IsAlive))
            {
                bool nearDruid = grid.GetManhattanDistance(GridX, GridY, enemy.GridX, enemy.GridY) <= 2;
                bool nearBear = Bear.IsAlive && grid.GetManhattanDistance(Bear.GridX, Bear.GridY, enemy.GridX, enemy.GridY) <= 2;

                if (nearDruid || nearBear)
                {
                    enemy.Statuses.ApplyFear(wLvl);
                    affected++;
                }
            }

            SkillCooldowns["W"] = Skills["W"].CooldownByLevel[wLvl];
            applied = true;
            return $"Взаимный Рык наложил «Страх» на {wLvl} ход(а) по {affected} врагам.";
        }

        public string CastResurrectBearE(GridManager grid, IEnumerable<UnitBase> allUnits)
        {
            int eLvl = GetSkillLevel("E");
            if (eLvl <= 0) return "Навык Воскрешение (E) еще не изучен.";
            if (Bear.IsAlive) return "Дух Медведя сейчас жив.";
            if (Bear.RemainingLives <= 0) return "У медведя закончились все 3 жизни на этот забег.";
            if (GetCooldown("E") > 0) return $"Воскрешение перезаряжается ({GetCooldown("E")} ход.).";
            if (!Statuses.CanCast) return "Друид не может кастовать под контролем.";

            var spawnCell = grid.FindNearestFreeCell(GridX, GridY, 2, allUnits);
            if (spawnCell == null) return "Нет свободной клетки рядом с Друидом для призыва.";

            Bear.GridX = spawnCell.Value.X;
            Bear.GridY = spawnCell.Value.Y;
            Bear.CurrentHp = Bear.EffectiveMaxHp;
            Bear.Statuses.StunTurns = 0;
            Bear.Statuses.FreezeTurns = 0;
            Bear.Statuses.PetrifyTurns = 0;
            Bear.Statuses.FearTurns = 0;

            SkillCooldowns["E"] = Bear.DeathCount <= 1 ? 0 : Skills["E"].CooldownByLevel[eLvl];
            return $"Дух Медведя воскрешен! Осталось жизней: {Bear.RemainingLives}/3.";
        }

        public string ToggleBearAssaultR()
        {
            int rLvl = GetSkillLevel("R");
            if (rLvl <= 0) return "Навык Приказ Наступать (R) еще не изучен.";
            if (!Bear.IsAlive) return "Медведь погиб.";

            Bear.IsAssaultMode = !Bear.IsAssaultMode;
            return Bear.IsAssaultMode
                ? "Приказ Наступать активен: медведь сам идет вглубь зала и атакует врагов."
                : "Медведь переведен в стандартный режим сопровождения.";
        }
    }

    public class PhantomUnit : UnitBase
    {
        public int TurnsRemaining { get; set; }

        public PhantomUnit(double maxHp, int x, int y, int durationTurns)
        {
            Name = "Призрачный Двойник";
            DisplayGlyph = "◈";
            ColorHex = "#80DEEA";
            IsPlayerTeam = true;
            IsSummon = true;
            MaxInventorySlots = 0;
            BaseStats = new UnitStats
            {
                MaxHp = Math.Max(15, Math.Round(maxHp, 1)),
                MaxMana = 0,
                Damage = 6,
                MoveRange = 2,
                AttackRange = 1,
                DodgeChance = 0.15
            };
            CurrentHp = BaseStats.MaxHp;
            GridX = x;
            GridY = y;
            TurnsRemaining = durationTurns;
        }

        public override void OnTurnEnd()
        {
            base.OnTurnEnd();
            TurnsRemaining--;
            if (TurnsRemaining <= 0)
                CurrentHp = 0;
        }
    }

    public class AbyssOracleHero : HeroBase
    {
        public List<ElementSphere> ActiveSpheres { get; } = new(3);

        public int FrostTouchTurns { get; set; }
        public int MoltenArmorCharges { get; set; }
        public double MoltenArmorReflectPercent { get; set; }
        public bool AbyssGazeUsedThisTurn { get; set; }

        public AbyssOracleHero() : base(HeroClass.AbyssOracle, "Оракул Бездны")
        {
            DisplayGlyph = "✦";
            ColorHex = "#BA68C8";
            BaseStats = new UnitStats
            {
                MaxHp = 190,
                MaxMana = 400,
                Damage = 30,
                RegenPerTurn = 2,
                MoveRange = 3,
                AttackRange = 4,
                DodgeChance = 0.05
            };
            CurrentHp = BaseStats.MaxHp;
            CurrentMana = BaseStats.MaxMana;

            SkillLevels["Q"] = 1;
            SkillLevels["W"] = 1;
            SkillLevels["E"] = 1;

            ActiveSpheres.Add(ElementSphere.Q_Frost);
            ActiveSpheres.Add(ElementSphere.W_Lightning);
            ActiveSpheres.Add(ElementSphere.E_Fire);
        }

        public void AddSphere(ElementSphere sphere)
        {
            if (ActiveSpheres.Count >= 3)
                ActiveSpheres.RemoveAt(0);
            ActiveSpheres.Add(sphere);
        }

        public string GetSpheresCode()
        {
            return string.Concat(ActiveSpheres.Select(s => s switch
            {
                ElementSphere.Q_Frost => "Q",
                ElementSphere.W_Lightning => "W",
                _ => "E"
            }));
        }

        public OracleSpell GetCurrentSpell()
        {
            int q = ActiveSpheres.Count(s => s == ElementSphere.Q_Frost);
            int w = ActiveSpheres.Count(s => s == ElementSphere.W_Lightning);
            int e = ActiveSpheres.Count(s => s == ElementSphere.E_Fire);

            if (q == 3) return OracleSpell.QQQ_FrostTouch;
            if (w == 3) return OracleSpell.WWW_VoidSphere;
            if (e == 3) return OracleSpell.EEE_AbyssGaze;
            if (q == 2 && w == 1) return OracleSpell.QQW_ShadowShroud;
            if (w == 1 && e == 2) return OracleSpell.WEE_HeavenlyWrath;
            if (q == 1 && w == 1 && e == 1) return OracleSpell.QWE_TitanEye;
            if (q == 2 && e == 1) return OracleSpell.QQE_MoltenArmor;
            if (q == 1 && w == 2) return OracleSpell.QWW_PhantomDouble;
            if (w == 2 && e == 1) return OracleSpell.WWE_StormSurge;
            return OracleSpell.QEE_LavaSeal;
        }

        public void ApplyFrostTouchOnAutoAttack(UnitBase target, List<string> combatLog)
        {
            if (FrostTouchTurns <= 0 || !target.IsAlive) return;
            target.Statuses.ApplyFreeze(1);
            int qLvl = Math.Max(1, GetSkillLevel("Q"));
            string freezeSec = qLvl switch { 1 => "0.1", 2 => "0.2", _ => "0.3" };
            combatLog.Add($"Ледяное касание замораживает {target.Name} ({freezeSec} сек / 1 ход).");
        }

        public string CastCurrentSpell(
            GridManager grid,
            List<UnitBase> allUnits,
            UnitBase? targetUnit,
            GridPosition? targetCell,
            Random rng,
            List<string> combatLog,
            out bool consumesTurn, out bool applied)
        {
            applied = true;
            consumesTurn = true;
            if (!Statuses.CanCast)
            {
                consumesTurn = false;
                applied = false;
                return "Оракул не может применять заклинания под контролем или немотой.";
            }

            OracleSpell spell = GetCurrentSpell();
            int qLvl = Math.Max(1, GetSkillLevel("Q"));
            int wLvl = Math.Max(1, GetSkillLevel("W"));
            int eLvl = Math.Max(1, GetSkillLevel("E"));
            double spellMult = EffectiveSpellPowerMultiplier;
            var enemies = allUnits.Where(u => u.IsAlive && !u.IsPlayerTeam).ToList();

            switch (spell)
            {
                case OracleSpell.QQQ_FrostTouch:
                {
                    FrostTouchTurns = 3;
                    string sec = qLvl switch { 1 => "0.1", 2 => "0.2", _ => "0.3" };
                    return $"Ледяное касание (QQQ): автоатаки замораживают врагов ({sec} сек) на 3 хода.";
                }

                case OracleSpell.WWW_VoidSphere:
                {
                    GridPosition center = targetCell ?? targetUnit?.Position ?? Position;
                    double manaPct = wLvl switch { 1 => 0.02, 2 => 0.05, _ => 0.09 };
                    double rawDmg = Math.Round(EffectiveMaxMana * manaPct * spellMult, 1);
                    int pulled = 0;

                    foreach (var enemy in enemies.Where(en => grid.GetManhattanDistance(center.X, center.Y, en.GridX, en.GridY) <= 3))
                    {
                        var pullDest = grid.FindNearestFreeCell(center.X, center.Y, 1, allUnits);
                        if (pullDest.HasValue && grid.GetManhattanDistance(center.X, center.Y, enemy.GridX, enemy.GridY) > 1)
                        {
                            enemy.GridX = pullDest.Value.X;
                            enemy.GridY = pullDest.Value.Y;
                        }
                        enemy.TakeDamage(rawDmg, DamageType.Magical, GridX, GridY, rng, canDodge: false);
                        pulled++;
                    }
                    return $"Сфера Пустоты (WWW): притянуто {pulled} врагов, урон {rawDmg} ({manaPct * 100:0}% макс. маны).";
                }

                case OracleSpell.EEE_AbyssGaze:
                {
                    consumesTurn = false;
                    if (AbyssGazeUsedThisTurn)
                    {
                        applied = false;
                        return "Взор Бездны уже применён. Дождись следующей секунды.";
                    }
                    GridPosition aim = targetUnit?.Position ?? targetCell ?? new GridPosition(GridX + 1, GridY);
                    var line = grid.GetLineCells(GridX, GridY, aim.X - GridX, aim.Y - GridY, 6, stopAtObstacle: false);
                    double pct = eLvl switch { 1 => 0.02, 2 => 0.03, _ => 0.05 };
                    int hits = 0;

                    foreach (var cell in line)
                    {
                        var enemy = enemies.FirstOrDefault(en => en.GridX == cell.X && en.GridY == cell.Y);
                        if (enemy != null)
                        {
                            double dmg = Math.Round(Math.Max(6.0, enemy.EffectiveMaxHp * pct) * spellMult, 1);
                            enemy.TakeDamage(dmg, DamageType.Magical, GridX, GridY, rng, canDodge: false);
                            hits++;
                        }
                    }

                    AbyssGazeUsedThisTurn = true;
                    return $"Взор Бездны (EEE): луч задел {hits} врагов (ход не потрачен, можно кастовать еще).";
                }

                case OracleSpell.QQW_ShadowShroud:
                {
                    double dodge = qLvl switch { 1 => 0.10, 2 => 0.20, _ => 0.30 };
                    double slow = qLvl switch { 1 => 0.10, 2 => 0.20, _ => 0.30 };
                    double regen = qLvl switch { 1 => 0.02, 2 => 0.05, _ => 0.08 };
                    Statuses.ApplyShadowShroud(3, dodge, slow, regen);
                    return $"Покров Тени (QQW): 50% невидимость, +{dodge * 100:0}% уклонения, +{regen * 100:0}% регена HP, -{slow * 100:0}% скорости.";
                }

                case OracleSpell.WEE_HeavenlyWrath:
                {
                    var victim = targetUnit ?? enemies.OrderByDescending(en => en.CurrentHp).FirstOrDefault();
                    if (victim == null)
                    {
                        consumesTurn = false;
                        applied = false;
                        return "Нет цели для Кары Небес.";
                    }

                    double hpPct = eLvl switch { 1 => 0.30, 2 => 0.40, _ => 0.50 };
                    double dmg = Math.Round(victim.CurrentHp * hpPct * spellMult, 1);
                    var res = victim.TakeDamage(dmg, DamageType.Magical, GridX, GridY, rng, canDodge: false);
                    return $"Кара Небес (WEE): метеорит сносит {res.FinalDamage} HP у {victim.Name} ({hpPct * 100:0}% текущего HP).";
                }

                case OracleSpell.QWE_TitanEye:
                {
                    GridPosition center = targetCell ?? targetUnit?.Position ?? Position;
                    var cells = grid.GetCellsInRadius(center.X, center.Y, 2);
                    foreach (var c in cells)
                    {
                        grid.SetHazard(c.X, c.Y, new TileHazard
                        {
                            Type = HazardType.TitanRune,
                            RemainingTurns = 3,
                            SlowPercent = 0.35,
                            DamagePerTurn = 0,
                            OwnerUnitId = Id
                        });
                    }
                    return "Око Титана (QWE): рунный круг замедляет врагов и лечит Оракула от их атак (3 хода).";
                }

                case OracleSpell.QQE_MoltenArmor:
                {
                    MoltenArmorCharges = qLvl switch { 1 => 2, 2 => 3, _ => 4 };
                    MoltenArmorReflectPercent = eLvl switch { 1 => 0.35, 2 => 0.50, _ => 0.65 };
                    return $"Раскаленный Доспех (QQE): блок {MoltenArmorCharges} ударов и возврат {MoltenArmorReflectPercent * 100:0}% урона огнем.";
                }

                case OracleSpell.QWW_PhantomDouble:
                {
                    var freeCell = grid.FindNearestFreeCell(GridX, GridY, 2, allUnits);
                    if (freeCell == null)
                    {
                        consumesTurn = false;
                        applied = false;
                        return "Нет свободной клетки для Призрачного Двойника.";
                    }

                    int duration = qLvl switch { 1 => 4, 2 => 6, _ => 8 };
                    double cloneHp = EffectiveMaxHp * 0.20;
                    var phantom = new PhantomUnit(cloneHp, freeCell.Value.X, freeCell.Value.Y, duration);
                    allUnits.Add(phantom);
                    return $"Призрачный Двойник (QWW): создана копия на {duration} ходов ({phantom.EffectiveMaxHp} HP).";
                }

                case OracleSpell.WWE_StormSurge:
                {
                    int silenceTurns = wLvl switch { 1 => 2, 2 => 3, _ => 4 };
                    string silenceSec = wLvl switch { 1 => "1.5", 2 => "2.5", _ => "3.5" };
                    int pushed = 0;

                    foreach (var enemy in enemies.Where(en => grid.GetManhattanDistance(GridX, GridY, en.GridX, en.GridY) <= 3))
                    {
                        var dest = grid.GetKnockbackDestination(GridX, GridY, enemy.GridX, enemy.GridY, 3, allUnits, enemy);
                        enemy.GridX = dest.X;
                        enemy.GridY = dest.Y;
                        enemy.Statuses.ApplySilence(silenceTurns);
                        pushed++;
                    }
                    return $"Штормовой Всплеск (WWE): отброшено {pushed} врагов на 3 кл., немота {silenceSec} сек.";
                }

                case OracleSpell.QEE_LavaSeal:
                {
                    GridPosition center = targetCell ?? targetUnit?.Position ?? Position;
                    double dot = Math.Round((12 + eLvl * 6) * spellMult, 1);
                    var cells = grid.GetCellsInRadius(center.X, center.Y, 2);
                    foreach (var c in cells)
                    {
                        grid.SetHazard(c.X, c.Y, new TileHazard
                        {
                            Type = HazardType.LavaSeal,
                            RemainingTurns = 3,
                            SlowPercent = 0.40,
                            DamagePerTurn = dot,
                            OwnerUnitId = Id
                        });
                    }
                    return $"Лавовая Печать (QEE): разлом замедляет на 40% и наносит {dot} огненного урона 3 хода.";
                }

                default:
                    consumesTurn = false;
                    applied = false;
                    return "Неизвестная комбинация сфер.";
            }
        }

        public double TryConsumeMoltenArmorReflect(double incomingRawDamage)
        {
            if (MoltenArmorCharges <= 0 || incomingRawDamage <= 0) return 0;
            MoltenArmorCharges--;
            return Math.Round(incomingRawDamage * MoltenArmorReflectPercent * EffectiveSpellPowerMultiplier, 1);
        }

        public override void OnTurnStart(List<string> combatLog, Random rng)
        {
            base.OnTurnStart(combatLog, rng);
            AbyssGazeUsedThisTurn = false;
            if (FrostTouchTurns > 0)
                FrostTouchTurns--;
        }
    }
}
