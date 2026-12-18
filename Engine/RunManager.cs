using System;
using System.Collections.Generic;
using System.Linq;
using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine
{
    public readonly record struct RoomNode(BiomeType Biome, bool IsBoss);

    public partial class RunManager
    {
        private readonly Random rng;
        private readonly List<RoomNode> plannedRooms = new();
        private int currentRoomIndex = -1;
        private int fastModeSkillPointParity = 0;

        public GameMode Mode { get; private set; }
        public HeroBase Hero { get; private set; }
        public CombatEngine Combat { get; private set; }

        public BiomeType CurrentBiome { get; private set; } = BiomeType.Training;
        public bool IsCurrentRoomBoss { get; private set; }
        public bool IsSecretChronosEncounter { get; private set; }
        public bool IsEndlessMode { get; private set; }
        public bool RunCompleted { get; private set; }

        public int ClearedRoomsHidden { get; private set; }
        public int BossesDefeated { get; private set; }
        public int TotalEnemiesKilled => Combat.EnemiesKilledCount;
        public int TotalGoldEarned => Combat.TotalGoldEarned;

        public List<Item> MerchantAssortment { get; private set; } = new();

        public double GoldMultiplier => Mode == GameMode.Fast ? 1.5 : 1.0;

        public RunManager() : this(new Random()) { }

        public RunManager(Random random)
        {
            rng = random;
            Hero = new SwordsmanHero();
            Combat = new CombatEngine(Hero);
        }

        public void StartNewRun(GameMode mode, HeroClass heroClass)
        {
            Mode = mode;
            ClearedRoomsHidden = 0;
            BossesDefeated = 0;
            MerchantAssortment.Clear();
            IsEndlessMode = false;
            RunCompleted = false;
            currentRoomIndex = -1;
            fastModeSkillPointParity = 0;

            Hero = heroClass switch
            {
                HeroClass.Swordsman => new SwordsmanHero(),
                HeroClass.Druid => new DruidHero(),
                _ => new AbyssOracleHero()
            };

            if (Hero.SkillLevels.ContainsKey("W") && Hero.SkillLevels["W"] == 0)
                Hero.SkillLevels["W"] = 1;

            Combat = new CombatEngine(Hero);
            BuildRoomPlan(mode);
            AdvanceToNextRoom();
        }

        private void BuildRoomPlan(GameMode mode)
        {
            plannedRooms.Clear();

            // The first world always introduces movement and rewards before later biomes.
            plannedRooms.Add(new RoomNode(BiomeType.Training, false));
            AddBiomeSegment(BiomeType.ForgottenCatacombs, 3);
            if (mode != GameMode.Fast) plannedRooms.Add(new RoomNode(BiomeType.CrystalMine, false));
            if (mode != GameMode.Fast) AddBiomeSegment(BiomeType.HallOfTartarus, 4);
            if (mode == GameMode.Long) AddBiomeSegment(BiomeType.SunkenTemple, 4);
        }

        private void AddBiomeSegment(BiomeType biome, int battles)
        {
            for (int i = 0; i < battles; i++)
                plannedRooms.Add(new RoomNode(biome, false));
            plannedRooms.Add(new RoomNode(biome, true));
        }

        private void UpdateCompanionAppearance()
        {
            if(Hero is not DruidHero druid) return;
            // Progress relative to the selected descent. Even the five-room
            // route reaches guardian form before its last battle.
            druid.Bear.VisualStage = IsEndlessMode || currentRoomIndex*3>=plannedRooms.Count*2 ? 3 :
                currentRoomIndex*3>=plannedRooms.Count ? 2 : 1;
        }

        public void AdvanceToNextRoom()
        {
            currentRoomIndex++;

            RoomNode node;
            if (IsEndlessMode || currentRoomIndex >= plannedRooms.Count)
            {
                var biomes = new[]
                {
                    BiomeType.ForgottenCatacombs,
                    BiomeType.HallOfTartarus,
                    BiomeType.SunkenTemple
                };
                int endlessStep = Math.Max(0, currentRoomIndex - plannedRooms.Count);
                bool bossRoom = (endlessStep + 1) % 7 == 0;
                BiomeType biome = biomes[(endlessStep / 7) % biomes.Length];
                node = new RoomNode(biome, bossRoom);
            }
            else
            {
                node = plannedRooms[currentRoomIndex];
            }

            CurrentBiome = node.Biome;
            IsCurrentRoomBoss = node.IsBoss;
            IsSecretChronosEncounter = false;

            // The mine is a side chamber between worlds, outside the original difficulty ladder.
            int encounterDepth = ClearedRoomsHidden;
            if (Mode != GameMode.Fast && currentRoomIndex > 5) encounterDepth--;
            var enemies = new List<EnemyBase>();
            if (IsCurrentRoomBoss)
            {
                var boss = BossFactory.CreateBossForBiome(CurrentBiome, encounterDepth, rng, out bool isChronos);
                IsSecretChronosEncounter = isChronos;
                enemies.Add(boss);
            }
            else
            {
                enemies.AddRange(EnemyFactory.GenerateRoomEncounter(CurrentBiome, encounterDepth, rng));
            }

            UpdateCompanionAppearance();
            Combat.InitializeRoom(CurrentBiome, enemies, Hero, GoldMultiplier, rng);
            PrepareRoomObjects();
        }

        public void OnCurrentRoomCleared(out bool merchantAppeared, out bool runVictory)
        {
            RoomScene scene = Combat.Grid.Room;
            merchantAppeared = scene.Merchant.HasValue;
            runVictory = RunCompleted;
            if (scene.IsCleared || !Combat.IsRoomCleared || !Hero.IsAlive) return;

            scene.IsCleared = true;
            Combat.Grid.ClearHazards();
            ClearedRoomsHidden++;

            if (IsCurrentRoomBoss)
                BossesDefeated++;

            int spGain = 1;
            if (Mode == GameMode.Fast)
            {
                fastModeSkillPointParity++;
                if (fastModeSkillPointParity % 2 == 0)
                    spGain = 2;
            }
            Hero.SkillPoints += spGain;

            Hero.Heal(Math.Round(Hero.EffectiveMaxHp * 0.33, 1));
            if (Hero is DruidHero druid && druid.Bear.IsAlive)
                druid.Bear.Heal(Math.Round(druid.Bear.EffectiveMaxHp * 0.40, 1));

            bool finishedPlannedRun = !IsEndlessMode && currentRoomIndex >= plannedRooms.Count - 1;
            if (finishedPlannedRun)
            {
                merchantAppeared = false;
                return;
            }

            runVictory = false;

            if (ClearedRoomsHidden % 3 == 0 || IsCurrentRoomBoss)
            {
                scene.Merchant = Combat.Grid.PlaceFurnishing(Combat.Units, rng);
                merchantAppeared = scene.Merchant.HasValue;
                if (merchantAppeared)
                {
                    MerchantAssortment = ItemCatalog.GetMerchantAssortment(rng, 4);
                    // Keep a defensive purchase and a matching component available on short visits.
                    if (!MerchantAssortment.Any(i => i.DamageReductionBonus > 0 || i.HpRegenPerTurn >= 3))
                        MerchantAssortment[0] = ItemCatalog.Create(ArtifactId.LifeAmulet);
                    foreach (var recipe in ItemCatalog.Recipes)
                    {
                        bool first = Hero.Inventory.Any(i => i.Id == recipe.First);
                        bool second = Hero.Inventory.Any(i => i.Id == recipe.Second);
                        if (first == second) continue;
                        var missing = first ? recipe.Second : recipe.First;
                        if (!MerchantAssortment.Any(i => i.Id == missing))
                            MerchantAssortment.Add(ItemCatalog.Create(missing));
                        break;
                    }
                }
            }
        }

        public void EnterEndlessMode()
        {
            IsEndlessMode = true;
            RunCompleted = false;
            AdvanceToNextRoom();
        }

        public bool TryBuyMerchantItem(Item item, bool giveToBear, out string message)
        {
            if (!CanInteractWith(RoomObject.Merchant))
            {
                message = "Подойдите к торговцу.";
                return false;
            }
            if (!MerchantAssortment.Contains(item))
            {
                message = "Предмет не найден.";
                return false;
            }

            if (Hero.Gold < item.Price)
            {
                message = $"Недостаточно золота (нужно {item.Price} зол.).";
                return false;
            }

            UnitBase recipient = Hero;
            if (giveToBear && Hero is DruidHero druid)
                recipient = druid.Bear;

            if (!recipient.CanAddItem())
            {
                message = $"У {recipient.Name} заполнены все 4 слота инвентаря.";
                return false;
            }

            recipient.TryAddItem(item.Clone());
            Hero.Gold -= item.Price;
            MerchantAssortment.Remove(item);

            message = $"{recipient.Name} получил артефакт «{item.Name}».";
            return true;
        }

        public bool TryTransferDruidItem(int slotIndex, bool fromHeroToBear, out string message)
        {
            if (Hero is not DruidHero druid)
            {
                message = "Обмен инвентарем доступен только Друиду и медведю.";
                return false;
            }

            UnitBase source = fromHeroToBear ? druid : druid.Bear;
            UnitBase target = fromHeroToBear ? druid.Bear : druid;

            if (source.TryTransferItemTo(slotIndex, target))
            {
                message = $"Предмет передан: {source.Name} -> {target.Name}.";
                return true;
            }

            message = $"Не удалось передать предмет (проверьте свободные слоты у {target.Name}).";
            return false;
        }

        public string GetCurrentBiomeTitle()
        {
            return CurrentBiome switch
            {
                BiomeType.CrystalMine => "Подземье · Кристальная штольня",
                BiomeType.Training => "Мир смертных · Преддверие",
                BiomeType.ForgottenCatacombs => "Мир смертных · Катакомбы",
                BiomeType.SunkenTemple => "Небесный мир · Обитель сумерек",
                BiomeType.HallOfTartarus => "Ад · Чертог Тартара",
                _ => "Лабиринт Древних"
            };
        }

        public Random GetRng() => rng;
    }
}
