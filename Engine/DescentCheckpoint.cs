using System.IO;
using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine;

// Only cleared rooms can be suspended. No enemy turns or combat rewards are
// replayed at load time. The layout is reconstructed from both original choices.
internal sealed record DescentCheckpoint(
    int Version, GameMode Mode, int Room, int Bosses, bool Chronos, int Kills, int Earned, int Turns,
    int Plan, bool Mirror, GridPosition[] Explored, string[] Log,
    GridPosition? Chest, int Coins, ArtifactId? Relic, bool Rare, bool Opened,
    GridPosition? Merchant, ArtifactId[] Offers, int[]? Wheels, bool TrialPaid,
    HeroClass Class, TravellerState Hero, int Gold, int Souls, int Points,
    Dictionary<string,int> Skills, Dictionary<string,int> Cooldowns, int Blocks, int DragonTurns,
    CompanionState? Companion, ElementSphere[] Spheres, int Frost, int Armor, double Reflect, bool UsedGaze)
{
    internal const int Format = 1;
}

internal sealed record TravellerState(double X, double Y, FacingDirection Facing,
    double Health, double Mana, StatusEffects Status, ArtifactId[] Inventory)
{
    internal static TravellerState From(UnitBase unit) => new(unit.WorldX, unit.WorldY, unit.Facing,
        unit.CurrentHp, unit.CurrentMana, unit.Statuses, unit.Inventory.Select(i => i.Id).ToArray());

    internal void Apply(UnitBase unit, GridManager grid)
    {
        if (Inventory is null || Inventory.Length > unit.MaxInventorySlots || Inventory.Any(i => !Enum.IsDefined(i))
            || Status is null || Health < 0 || Mana < 0 || !Enum.IsDefined(Facing))
            throw new InvalidDataException("Состояние персонажа повреждено.");
        foreach (var id in Inventory) unit.Inventory.Add(ItemCatalog.Create(id));
        if (Health > unit.EffectiveMaxHp + .001 || Mana > unit.EffectiveMaxMana + .001)
            throw new InvalidDataException("Здоровье или мана вне диапазона.");
        unit.SetWorldPosition(X,Y);
        unit.Facing = Facing;
        unit.CurrentHp = Health;
        unit.CurrentMana = Mana;
        unit.Statuses = Status;
        if (unit.IsAlive && (grid.WorldToGrid(X,Y) is not { } p || !grid.Tiles[p.X,p.Y].IsWalkable))
            throw new InvalidDataException("Место возвращения недоступно.");
    }
}

internal sealed record CompanionState(Guid Id, TravellerState Body, int Lives, int Deaths, int Hits, bool Assault);

public partial class RunManager
{
    internal bool CanSuspend => !IsEndlessMode && !RunCompleted && Hero.IsAlive &&
        Combat.Grid.Room is { IsCleared: true, ExitConsumed: false };

    internal DescentCheckpoint Suspend()
    {
        if (!CanSuspend) throw new InvalidOperationException("Сначала зачисти зал.");
        var grid = Combat.Grid;
        var room = grid.Room;
        var sword = Hero as SwordsmanHero;
        var oracle = Hero as AbyssOracleHero;
        var bear = (Hero as DruidHero)?.Bear;
        return new(DescentCheckpoint.Format, Mode, RoomNumber, BossesDefeated, IsSecretChronosEncounter,
            TotalEnemiesKilled, TotalGoldEarned, Combat.TurnNumber, grid.LayoutPlan, grid.Mirrored,
            Combat.ExploredCells(), Combat.CombatLog.TakeLast(64).ToArray(), room.Chest, chestGold,
            chestRelic?.Id, room.RareChest, room.ChestOpened, room.Merchant,
            MerchantAssortment.Select(i => i.Id).ToArray(), room.Trial?.SaveWheels(), room.Trial?.Claimed ?? false,
            Hero.ClassType, TravellerState.From(Hero), Hero.Gold, Hero.SoulsCount, Hero.SkillPoints,
            new(Hero.SkillLevels), new(Hero.SkillCooldowns), sword?.ShieldBlockCharges ?? 0, sword?.DragonFormTurns ?? 0,
            bear == null ? null : new(bear.Id, TravellerState.From(bear), bear.RemainingLives, bear.DeathCount,
                bear.HitCounter, bear.IsAssaultMode), oracle?.ActiveSpheres.ToArray() ?? [],
            oracle?.FrostTouchTurns ?? 0, oracle?.MoltenArmorCharges ?? 0, oracle?.MoltenArmorReflectPercent ?? 0,
            oracle?.AbyssGazeUsedThisTurn ?? false);
    }

    internal static RunManager Resume(DescentCheckpoint data)
    {
        if (data.Version != DescentCheckpoint.Format || !Enum.IsDefined(data.Mode) ||
            data.Room < 1 || data.Points < 0 || data.Gold < 0 || data.Souls < 0 || data.Hero is not { Health: > 0 }
            || data.Explored == null || data.Log == null || data.Skills == null || data.Cooldowns == null ||
            data.Offers == null || data.Spheres == null || data.Turns < 1 || data.Earned < 0 || data.Kills < 0)
            throw new InvalidDataException("Спуск другой версии или повреждён.");
        var run = new RunManager
        {
            Mode = data.Mode, currentRoomIndex = data.Room - 1, ClearedRoomsHidden = data.Room,
            fastModeSkillPointParity = data.Mode == GameMode.Fast ? data.Room : 0,
            BossesDefeated = data.Bosses, IsSecretChronosEncounter = data.Chronos
        };
        run.BuildRoomPlan(data.Mode);
        if (data.Room > run.PlannedRoomCount || data.Bosses != run.plannedRooms.Take(data.Room).Count(n => n.IsBoss))
            throw new InvalidDataException("Маршрут спуска не совпадает.");
        var node = run.plannedRooms[run.currentRoomIndex];
        run.CurrentBiome = node.Biome;
        run.IsCurrentRoomBoss = node.IsBoss;
        run.Hero = data.Class switch
        {
            HeroClass.Swordsman => new SwordsmanHero { ShieldBlockCharges = data.Blocks, DragonFormTurns = data.DragonTurns },
            HeroClass.Druid when data.Companion is { Body: not null } b => new DruidHero(new BearUnit(b.Id)
            {
                RemainingLives=b.Lives, DeathCount=b.Deaths, HitCounter=b.Hits, IsAssaultMode=b.Assault
            }),
            HeroClass.AbyssOracle => new AbyssOracleHero
            {
                FrostTouchTurns=data.Frost, MoltenArmorCharges=data.Armor,
                MoltenArmorReflectPercent=data.Reflect, AbyssGazeUsedThisTurn=data.UsedGaze
            },
            _ => throw new InvalidDataException("Нет данных героя или спутника.")
        };
        var hero = run.Hero;
        run.UpdateCompanionAppearance();
        run.Combat = new CombatEngine(hero);
        var map = run.Combat.Grid;
        map.ApplyLayout(data.Plan, data.Mirror);
        var room = map.Room;
        void Furnish(GridPosition? position)
        {
            if (position is not { } cell) return;
            if (!map.IsInBounds(cell.X,cell.Y) || !map.Tiles[cell.X,cell.Y].IsWalkable ||
                cell == room.Entrance || cell == room.Exit)
                throw new InvalidDataException("Объект вне зала.");
            map.Tiles[cell.X,cell.Y].Furnished = true;
        }
        Furnish(data.Chest);
        Furnish(data.Merchant);
        room.Chest = data.Chest;
        room.RareChest = data.Rare;
        room.ChestOpened = data.Opened;
        run.chestGold = data.Coins;
        run.chestRelic = data.Relic is { } id ? ItemCatalog.Create(id) : null;
        room.Merchant = data.Merchant;
        run.MerchantAssortment.AddRange(data.Offers.Select(ItemCatalog.Create));
        room.Trial = run.NewGateTrial();
        if (room.Trial != null && data.Wheels != null) room.Trial.Resume(data.Wheels, data.TrialPaid);
        else if (room.Trial != null || data.Wheels != null || data.TrialPaid)
            throw new InvalidDataException("Не совпадает замок врат.");
        hero.Gold = data.Gold;
        hero.SoulsCount = data.Souls;
        hero.SkillPoints = data.Points;
        foreach (var key in hero.Skills.Keys)
        {
            if (!data.Skills.TryGetValue(key,out int level) || level is < 0 or > 3 ||
                !data.Cooldowns.TryGetValue(key,out int time) || time < 0)
                throw new InvalidDataException("Не совпадают навыки.");
            hero.SkillLevels[key] = level;
            hero.SkillCooldowns[key] = time;
        }
        data.Hero.Apply(hero,map);
        if (hero is DruidHero druid) data.Companion!.Body.Apply(druid.Bear,map);
        if (hero is AbyssOracleHero oracle) oracle.ActiveSpheres.AddRange(data.Spheres);
        run.Combat.ResumeClearedRoom(data.Kills, data.Earned, data.Turns, run.GoldMultiplier, data.Explored, data.Log);
        return run;
    }
}
