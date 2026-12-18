using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine;

public partial class RunManager
{
    public const int HealingPrice = 18;
    public int RoomNumber => currentRoomIndex + 1;
    public int PlannedRoomCount => plannedRooms.Count;
    private int chestGold;
    private Item? chestRelic;

    private void PrepareRoomObjects()
    {
        MerchantAssortment.Clear();
        chestRelic = null;
        chestGold = 0;
        RoomScene scene = Combat.Grid.Room;
        // The extra challenge belongs to the first gate, independently of chest RNG.
        scene.Trial = NewGateTrial();
        double chance = IsCurrentRoomBoss ? 0.85 : CurrentBiome == BiomeType.Training ? 0.32 : 0.4;
        bool mine = CurrentBiome == BiomeType.CrystalMine;
        if (!mine && rng.NextDouble() >= chance) return;
        scene.Chest = Combat.Grid.PlaceFurnishing(Combat.Units, rng);
        if (!scene.Chest.HasValue) return;
        scene.RareChest = mine || IsCurrentRoomBoss || rng.NextDouble() < Math.Min(0.28, 0.1 + 0.01 * currentRoomIndex);
        chestGold = rng.Next(6, 13);
        if (mine) chestRelic = ItemCatalog.Create(ArtifactId.Quartz);
        else if (scene.RareChest) chestRelic = ItemCatalog.GetMerchantAssortment(rng, 1)[0];
    }

    private GateTrial? NewGateTrial() =>
        !IsEndlessMode && currentRoomIndex > 0 && plannedRooms[currentRoomIndex-1].Biome != CurrentBiome
        && CurrentBiome is BiomeType.HallOfTartarus or BiomeType.SunkenTemple
            ? new GateTrial(CurrentBiome) : null;

    public bool CanInteractWith(RoomObject kind)
    {
        RoomScene room = Combat.Grid.Room;
        if (!room.IsCleared || !Hero.IsAlive || room.ExitConsumed) return false;
        if (kind is RoomObject.Exit or RoomObject.Mechanism && room.GateOpenProgress < 1) return false;
        if (kind == RoomObject.Chest && room.ChestOpened) return false;
        if (room.PositionOf(kind) is not GridPosition p) return false;
        double dx = Hero.WorldX - p.X, dy = Hero.WorldY - p.Y;
        return dx * dx + dy * dy <= 1.3 * 1.3;
    }

    internal bool TryClaimTrial()
    {
        if (!CanInteractWith(RoomObject.Mechanism) || Combat.Grid.Room.Trial is not { Solved: true, Claimed: false } trial)
            return false;
        trial.Claimed = true;
        Combat.AwardGold(GateTrial.Reward);
        Combat.CombatLog.Add($"{trial.Title} · +{GateTrial.Reward} зол.");
        return true;
    }

    public bool TryOpenChest(out string message)
    {
        message = "";
        if (!CanInteractWith(RoomObject.Chest)) return false;
        // Full packs receive a small coin bonus instead of silently losing the relic.
        bool equipped = chestRelic != null && Hero.TryAddItem(chestRelic);
        int gold = chestGold + (chestRelic != null && !equipped ? 10 : 0);
        Combat.Grid.Room.ChestOpened = true;
        Combat.AwardGold(gold);
        message = equipped ? $"В сундуке {gold} монет и {chestRelic!.Name}." : $"В сундуке {gold} монет.";
        Combat.CombatLog.Add(message);
        return true;
    }

    public bool TryReceiveTreatment(out string message)
    {
        if (!CanInteractWith(RoomObject.Merchant)) message = "Подойдите к торговцу.";
        else if (Hero.CurrentHp >= Hero.EffectiveMaxHp) message = "Здоровье уже восстановлено.";
        else if (Hero.Gold < HealingPrice) message = $"Для лечения нужно {HealingPrice} монет.";
        else
        {
            Hero.Gold -= HealingPrice;
            double healed = Hero.Heal(Hero.EffectiveMaxHp * 0.35);
            message = $"Восстановлено {healed:0.#} здоровья.";
            return true;
        }
        return false;
    }

    public bool TryLeaveRoom(out bool victory)
    {
        victory = false;
        if (!CanInteractWith(RoomObject.Exit)) return false;
        Combat.Grid.Room.ExitConsumed = true;
        victory = !IsEndlessMode && currentRoomIndex == plannedRooms.Count - 1;
        if (victory) RunCompleted = true;
        else AdvanceToNextRoom();
        return true;
    }
}
