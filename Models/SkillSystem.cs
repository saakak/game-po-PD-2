using System.Collections.Generic;

namespace LabyrinthOfAncients.Models
{
    public class SkillUpgradePopup
    {
        public string SkillKey { get; set; } = string.Empty;
        public string SkillName { get; set; } = string.Empty;
        public int NewLevel { get; set; }
        public string ExactFormula { get; set; } = string.Empty;
        public string RadiusInfo { get; set; } = string.Empty;
        public string TacticalTip { get; set; } = string.Empty;
    }

    public class SkillDefinition
    {
        public string Key { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool IsPassive { get; set; }
        public int[] CooldownByLevel { get; set; } = new int[4];
        public string[] FormulaByLevel { get; set; } = new string[4];
        public string[] RadiusByLevel { get; set; } = new string[4];
        public string TacticalTip { get; set; } = string.Empty;
    }

    public static class SkillCatalog
    {
        // The live bar and the upgrade card must use the same seconds as the
        // combat clock. Turn counts belong to the separate turn-based rules.
        public static int RealtimeSeconds(HeroClass hero,string key,int level) => (hero,key) switch
        {
            (HeroClass.Swordsman,"W") => 7,
            (HeroClass.Swordsman,"E") => 24,
            (HeroClass.Druid,"Q") => level switch { >=3=>3, 2=>6, _=>9 },
            (HeroClass.Druid,"W") => 10,
            (HeroClass.Druid,"E") => level switch { >=3=>14, 2=>21, _=>35 },
            (HeroClass.Druid,"R") => 2,
            (HeroClass.AbyssOracle,"CAST" or "R") => 5,
            _ => 0
        };

        public static Dictionary<string, SkillDefinition> GetSkillsForClass(HeroClass heroClass)
        {
            return heroClass switch
            {
                HeroClass.Swordsman => new Dictionary<string, SkillDefinition>
                {
                    ["Q"] = new SkillDefinition
                    {
                        Key = "Q",
                        Name = "Ярость Берсерка",
                        IsPassive = true,
                        CooldownByLevel = new[] { 0, 0, 0, 0 },
                        FormulaByLevel = new[]
                        {
                            "",
                            "Восстанавливает 6% потерянного здоровья каждую секунду. До +25% урона, двойной удар при здоровье ниже 30%.",
                            "Восстанавливает 10% потерянного здоровья каждую секунду. До +40% урона, двойной удар при здоровье ниже 40%.",
                            "Восстанавливает 15% потерянного здоровья каждую секунду. До +60% урона, двойной удар при здоровье ниже 50%."
                        },
                        RadiusByLevel = new[] { "", "На себя", "На себя", "На себя" },
                        TacticalTip = "Держи здоровье ниже половины под защитой щита W, чтобы максимизировать регенерацию и двойные удары."
                    },
                    ["W"] = new SkillDefinition
                    {
                        Key = "W",
                        Name = "Защитный Щит",
                        IsPassive = false,
                        CooldownByLevel = new[] { 0, 4, 3, 3 },
                        FormulaByLevel = new[]
                        {
                            "",
                            "+10% к критическому урону и полный блок 3 входящих ударов",
                            "+15% к критическому урону и полный блок 5 входящих ударов",
                            "+20% к критическому урону и полный блок 7 входящих ударов"
                        },
                        RadiusByLevel = new[] { "", "На себя", "На себя", "На себя" },
                        TacticalTip = "Прожимай перед тараном Минотавра или ударом Каменного Колосса — щит обнулит входящий урон."
                    },
                    ["E"] = new SkillDefinition
                    {
                        Key = "E",
                        Name = "Превращение в Дракона",
                        IsPassive = false,
                        CooldownByLevel = new[] { 0, 6, 5, 4 },
                        FormulaByLevel = new[]
                        {
                            "",
                            "На 3 секунды атаки поражают область и наносят 130% обычного урона.",
                            "На 3 секунды атаки поражают область и наносят 155% обычного урона.",
                            "На 3 секунды атаки поражают область и наносят 185% обычного урона."
                        },
                        RadiusByLevel = new[] { "", "Дальность 2 клетки, радиус 1", "Дальность 3 клетки, радиус 2", "Дальность 4 клетки, радиус 3" },
                        TacticalTip = "В форме дракона целься в центр скопления врагов, чтобы зацепить Жреца Тартара и Лучников."
                    }
                },

                HeroClass.Druid => new Dictionary<string, SkillDefinition>
                {
                    ["Q"] = new SkillDefinition
                    {
                        Key = "Q",
                        Name = "Телепорт Зверя",
                        IsPassive = false,
                        CooldownByLevel = new[] { 0, 3, 2, 1 },
                        FormulaByLevel = new[]
                        {
                            "",
                            "Переносит живого спутника к Друиду из любой части зала.",
                            "Ускоряет повторный перенос живого спутника.",
                            "Позволяет чаще выводить спутника из-под удара."
                        },
                        RadiusByLevel = new[] { "", "До 2 клеток от героя", "До 2 клеток от героя", "До 2 клеток от героя" },
                        TacticalTip = "Выдергивай медведя из красной зоны босса или мгновенно возвращай его на защиту от Теневого Гончего."
                    },
                    ["W"] = new SkillDefinition
                    {
                        Key = "W",
                        Name = "Взаимный Рык",
                        IsPassive = false,
                        CooldownByLevel = new[] { 0, 4, 4, 3 },
                        FormulaByLevel = new[]
                        {
                            "",
                            "Герой и медведь накладывают «Страх» на 1 ход (1 сек.)",
                            "Герой и медведь накладывают «Страх» на 2 хода (2 сек.)",
                            "Герой и медведь накладывают «Страх» на 3 хода (3 сек.)"
                        },
                        RadiusByLevel = new[] { "", "5 м (2 кл.) вокруг обоих", "5 м (2 кл.) вокруг обоих", "5 м (2 кл.) вокруг обоих" },
                        TacticalTip = "Ставь Друида и медведя в разных частях зала, чтобы накрыть страхом максимальное число врагов."
                    },
                    ["E"] = new SkillDefinition
                    {
                        Key = "E",
                        Name = "Воскрешение",
                        IsPassive = false,
                        CooldownByLevel = new[] { 0, 5, 3, 2 },
                        FormulaByLevel = new[]
                        {
                            "",
                            "Возвращает павшего медведя с полным здоровьем. У него три жизни на спуск.",
                            "Возвращает медведя с полным здоровьем. Сокращает время до следующего зова.",
                            "Возвращает медведя с полным здоровьем. Самая короткая перезарядка зова."
                        },
                        RadiusByLevel = new[] { "", "До 2 клеток от героя", "До 2 клеток от героя", "До 2 клеток от героя" },
                        TacticalTip = "Береги 3 жизни медведя на весь забег и перекладывай в него Панцирь Горгоны с Клыком Цербера."
                    },
                    ["R"] = new SkillDefinition
                    {
                        Key = "R",
                        Name = "Приказ Наступать",
                        IsPassive = false,
                        CooldownByLevel = new[] { 0, 1, 1, 1 },
                        FormulaByLevel = new[]
                        {
                            "",
                            "Медведь сам идет вперед по залу и бьет ближайших мобов (+15% к урону зверя)",
                            "Медведь сам идет вперед по залу и бьет ближайших мобов (+25% к урону зверя)",
                            "Медведь сам идет вперед по залу и бьет ближайших мобов (+35% к урону зверя)"
                        },
                        RadiusByLevel = new[] { "", "Весь зал", "Весь зал", "Весь зал" },
                        TacticalTip = "Каждый 5-й удар медведя вешает «Оцепенение» на 2 хода — это срывает лечение и отмотку времени Хроноса."
                    }
                },

                HeroClass.AbyssOracle => new Dictionary<string, SkillDefinition>
                {
                    ["Q"] = new SkillDefinition
                    {
                        Key = "Q",
                        Name = "Сфера Холода (Q)",
                        IsPassive = false,
                        CooldownByLevel = new[] { 0, 0, 0, 0 },
                        FormulaByLevel = new[]
                        {
                            "",
                            "QQQ заморозка 0.1 сек; QQW уклонение +10% / реген +2% / скорость -10%; QWW копия 4 хода",
                            "QQQ заморозка 0.2 сек; QQW уклонение +20% / реген +5% / скорость -20%; QWW копия 6 ходов",
                            "QQQ заморозка 0.3 сек; QQW уклонение +30% / реген +8% / скорость -30%; QWW копия 8 ходов"
                        },
                        RadiusByLevel = new[] { "", "Парит над головой (до 3 сфер)", "Парит над головой (до 3 сфер)", "Парит над головой (до 3 сфер)" },
                        TacticalTip = "Комбинируй Q для выживаемости и контроля: QQQ замораживает боссов, а QQW спасает от таргетных заклинаний."
                    },
                    ["W"] = new SkillDefinition
                    {
                        Key = "W",
                        Name = "Сфера Молнии (W)",
                        IsPassive = false,
                        CooldownByLevel = new[] { 0, 0, 0, 0 },
                        FormulaByLevel = new[]
                        {
                            "",
                            "WWW урон 2% макс. маны; WWE немота 1.5 сек (2 хода) и отброс на 3 кл.",
                            "WWW урон 5% макс. маны; WWE немота 2.5 сек (3 хода) и отброс на 3 кл.",
                            "WWW урон 9% макс. маны; WWE немота 3.5 сек (4 хода) и отброс на 3 кл."
                        },
                        RadiusByLevel = new[] { "", "Радиус стяжки/отброса 5 м (3 кл.)", "Радиус стяжки/отброса 5 м (3 кл.)", "Радиус стяжки/отброса 5 м (3 кл.)" },
                        TacticalTip = "Штормовой Всплеск (WWE) откидывает убийц и вешает немоту на Жреца Тартара и Горгону."
                    },
                    ["E"] = new SkillDefinition
                    {
                        Key = "E",
                        Name = "Сфера Огня (E)",
                        IsPassive = false,
                        CooldownByLevel = new[] { 0, 0, 0, 0 },
                        FormulaByLevel = new[]
                        {
                            "",
                            "WEE урон 30% от текущего HP цели; EEE луч 2% макс. HP без траты хода; QEE разлом -40% скорости и DoT",
                            "WEE урон 40% от текущего HP цели; EEE луч 3% макс. HP без траты хода; QEE разлом -40% скорости и DoT",
                            "WEE урон 50% от текущего HP цели; EEE луч 5% макс. HP без траты хода; QEE разлом -40% скорости и DoT"
                        },
                        RadiusByLevel = new[] { "", "Луч 6 кл. / Метеорит вся комната", "Луч 6 кл. / Метеорит вся комната", "Луч 6 кл. / Метеорит вся комната" },
                        TacticalTip = "Открывай бой по боссу с Кары Небес (WEE), а Взор Бездны (EEE) прожимай бесплатно перед основным скиллом."
                    }
                },

                _ => new Dictionary<string, SkillDefinition>()
            };
        }

        public static string GetOracleSpellTitle(OracleSpell spell)
        {
            return spell switch
            {
                OracleSpell.QQQ_FrostTouch => "QQQ: Ледяное касание",
                OracleSpell.WWW_VoidSphere => "WWW: Сфера Пустоты",
                OracleSpell.EEE_AbyssGaze => "EEE: Взор Бездны",
                OracleSpell.QQW_ShadowShroud => "QQW: Покров Тени",
                OracleSpell.WEE_HeavenlyWrath => "WEE: Кара Небес",
                OracleSpell.QWE_TitanEye => "QWE: Око Титана",
                OracleSpell.QQE_MoltenArmor => "QQE: Раскаленный Доспех",
                OracleSpell.QWW_PhantomDouble => "QWW: Призрачный Двойник",
                OracleSpell.WWE_StormSurge => "WWE: Штормовой Всплеск",
                OracleSpell.QEE_LavaSeal => "QEE: Лавовая Печать",
                _ => string.Empty
            };
        }
    }
}
