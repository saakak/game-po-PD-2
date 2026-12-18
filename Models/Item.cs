using System;
using System.Collections.Generic;
using System.Linq;

namespace LabyrinthOfAncients.Models
{
    public class Item
    {
        public ArtifactId Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int Price { get; set; }
        public string IconSymbol { get; set; } = "◆";
        public string AccentHex { get; set; } = "#D4AF37";

        public double DamagePercentBonus { get; set; }
        public double MaxHpBonus { get; set; }
        public double DamageReductionBonus { get; set; }
        public int MoveRangeBonus { get; set; }
        public double DodgeChanceBonus { get; set; }
        public double LifestealPercent { get; set; }
        public double SpellPowerBonus { get; set; }
        public double HpRegenPerTurn { get; set; }

        public Item Clone()
        {
            return new Item
            {
                Id = Id,
                Name = Name,
                Description = Description,
                Price = Price,
                IconSymbol = IconSymbol,
                AccentHex = AccentHex,
                DamagePercentBonus = DamagePercentBonus,
                MaxHpBonus = MaxHpBonus,
                DamageReductionBonus = DamageReductionBonus,
                MoveRangeBonus = MoveRangeBonus,
                DodgeChanceBonus = DodgeChanceBonus,
                LifestealPercent = LifestealPercent,
                SpellPowerBonus = SpellPowerBonus,
                HpRegenPerTurn = HpRegenPerTurn
            };
        }
    }

    public static class ItemCatalog
    {
        private static readonly Dictionary<ArtifactId, Item> Templates = new()
        {
            [ArtifactId.Quartz] = new() { Id = ArtifactId.Quartz, Name = "Поющий кварц", Description = "+10% силы заклинаний.",
                Price = 26, IconSymbol = "◇", AccentHex = "#C5A1EE", SpellPowerBonus = .10 },
            [ArtifactId.CopperBand] = new() { Id = ArtifactId.CopperBand, Name = "Медный обруч", Description = "+18 здоровья, +4% урона атак.",
                Price = 24, IconSymbol = "◎", AccentHex = "#DF9863", MaxHpBonus = 18, DamagePercentBonus = .04 },
            [ArtifactId.MossCharm] = new() { Id = ArtifactId.MossCharm, Name = "Моховой оберег", Description = "+1,5 HP в секунду и +5% уклонения.",
                Price = 34, IconSymbol = "❧", AccentHex = "#96C997", HpRegenPerTurn = 1.5, DodgeChanceBonus = .05 },
            [ArtifactId.JadeSeal] = new() { Id = ArtifactId.JadeSeal, Name = "Нефритовая печать", Description = "+76 здоровья, −18% входящего урона, +6% урона атак. Ниже 40% здоровья защита дополнительно растёт на 8 п. п.",
                Price = 0, IconSymbol = "⬡", AccentHex = "#85DDAB", MaxHpBonus = 76, DamageReductionBonus = .18, DamagePercentBonus = .06 },
            [ArtifactId.EchoPrism] = new() { Id = ArtifactId.EchoPrism, Name = "Призма эха", Description = "+42% силы заклинаний и +2 HP в секунду.",
                Price = 0, IconSymbol = "✧", AccentHex = "#DBB0FF", SpellPowerBonus = .42, HpRegenPerTurn = 2 },
            [ArtifactId.Bloodedge] = new() { Id = ArtifactId.Bloodedge, Name = "Кровавое жало", Description = "+28% урона атак и 19% вампиризма.",
                Price = 0, IconSymbol = "†", AccentHex = "#EF8C94", DamagePercentBonus = .28, LifestealPercent = .19 },
            [ArtifactId.PilgrimBoots] = new() { Id = ArtifactId.PilgrimBoots, Name = "Поступь странника", Description = "+0,35 ед/с скорости, +23% уклонения и +3 HP в секунду.",
                Price = 0, IconSymbol = "✥", AccentHex = "#A5D5CE", MoveRangeBonus = 1, DodgeChanceBonus = .23, HpRegenPerTurn = 3 },
            [ArtifactId.AresBlade] = new Item
            {
                Id = ArtifactId.AresBlade,
                Name = "Клинок Ареса",
                Description = "+20% к базовому урону атак.",
                Price = 62,
                IconSymbol = "⚔",
                AccentHex = "#E53935",
                DamagePercentBonus = 0.20
            },
            [ArtifactId.GorgonCarapace] = new Item
            {
                Id = ArtifactId.GorgonCarapace,
                Name = "Панцирь Горгоны",
                Description = "+50 к макс. HP и -15% входящего урона.",
                Price = 68,
                IconSymbol = "🛡",
                AccentHex = "#43A047",
                MaxHpBonus = 50,
                DamageReductionBonus = 0.15
            },
            [ArtifactId.HermesBoots] = new Item
            {
                Id = ArtifactId.HermesBoots,
                Name = "Сапоги Гермеса",
                Description = "+0,35 ед/с к скорости и +15% к уклонению.",
                Price = 48,
                IconSymbol = "⚡",
                AccentHex = "#29B6F6",
                MoveRangeBonus = 1,
                DodgeChanceBonus = 0.15
            },
            [ArtifactId.CerberusFang] = new Item
            {
                Id = ArtifactId.CerberusFang,
                Name = "Клык Цербера",
                Description = "+15% вампиризма от нанесенного атаками урона.",
                Price = 65,
                IconSymbol = "🩸",
                AccentHex = "#C62828",
                LifestealPercent = 0.15
            },
            [ArtifactId.OracleOrb] = new Item
            {
                Id = ArtifactId.OracleOrb,
                Name = "Сфера Оракула",
                Description = "+25% к урону от всех способностей и заклинаний.",
                Price = 64,
                IconSymbol = "🔮",
                AccentHex = "#AB47BC",
                SpellPowerBonus = 0.25
            },
            [ArtifactId.LifeAmulet] = new Item
            {
                Id = ArtifactId.LifeAmulet,
                Name = "Амулет Жизни",
                Description = "Восстанавливает +3 HP каждую секунду боя.",
                Price = 54,
                IconSymbol = "✚",
                AccentHex = "#66BB6A",
                HpRegenPerTurn = 3
            }
        };

        public sealed record Recipe(ArtifactId First, ArtifactId Second, ArtifactId Result)
        {
            public string Ingredients => $"{Templates[First].Name} + {Templates[Second].Name}";
            public string Product => Templates[Result].Name;

            public bool CanCraft(UnitBase owner) => owner.Inventory.Any(i => i.Id == First)
                && owner.Inventory.Any(i => i.Id == Second);

            public bool TryCraft(UnitBase owner)
            {
                if (!CanCraft(owner)) return false;
                double oldMax = owner.EffectiveMaxHp;
                int slot = owner.Inventory.FindIndex(i => i.Id == First);
                owner.Inventory[slot] = Create(Result);
                owner.Inventory.RemoveAt(owner.Inventory.FindIndex(i => i.Id == Second));
                if (owner.IsAlive) owner.CurrentHp += Math.Max(0, owner.EffectiveMaxHp - oldMax);
                owner.ClampVitals();
                return true;
            }
        }

        public static readonly IReadOnlyList<Recipe> Recipes = Array.AsReadOnly(new Recipe[]
        {
            new(ArtifactId.Quartz, ArtifactId.OracleOrb, ArtifactId.EchoPrism),
            new(ArtifactId.CopperBand, ArtifactId.GorgonCarapace, ArtifactId.JadeSeal),
            new(ArtifactId.AresBlade, ArtifactId.CerberusFang, ArtifactId.Bloodedge),
            new(ArtifactId.MossCharm, ArtifactId.HermesBoots, ArtifactId.PilgrimBoots)
        });

        public static Item Create(ArtifactId id) => Templates[id].Clone();

        public static IReadOnlyList<Item> GetAllArtifacts() => Templates.Values.Select(t => t.Clone()).ToList();

        public static List<Item> GetMerchantAssortment(Random rng, int count = 3)
        {
            return Templates.Values.Where(t => t.Price > 0)
                .OrderBy(_ => rng.Next())
                .Take(Math.Clamp(count, 1, Templates.Count))
                .Select(t => t.Clone())
                .ToList();
        }
    }
}