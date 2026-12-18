using System.Windows;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

int count = args.Length == 0 ? 12 : int.Parse(args[0]);
var rosters = new[] { EnemyRoster.Mortal, EnemyRoster.Infernal, EnemyRoster.Celestial };
if (rosters.Any(r => r.Count != 5) || rosters.SelectMany(r => r).Distinct().Count() != 15)
    throw new InvalidOperationException("Неверное распределение обычных противников.");

foreach (var heroClass in Enum.GetValues<HeroClass>())
{
    int early = 0, firstBoss = 0, victories = 0, timeouts = 0;
    var depths = new List<int>();
    var purses = new List<int>();
    for (int seed = 1; seed <= count; seed++)
    {
        var run = new RunManager(new Random(seed));
        run.StartNewRun(GameMode.Long, heroClass);
        while (run.RoomNumber <= run.PlannedRoomCount)
        {
            if (run.Hero is SwordsmanHero) run.Hero.UpgradeSkill("E");
            if (run.Hero is DruidHero) run.Hero.UpgradeSkill("E");
            if (run.Hero is AbyssOracleHero) run.Hero.UpgradeSkill("E");
            var combat = run.Combat;
            int tick = 0;
            for (; tick < 1200 && !combat.IsRoomCleared && !combat.IsHeroDefeated; tick++)
            {
                if (tick % 6 == 0)
                {
                    var target = combat.Units.OfType<EnemyBase>().Where(u => u.IsAlive)
                        .OrderBy(u => Math.Pow(u.WorldX - run.Hero.WorldX, 2) + Math.Pow(u.WorldY - run.Hero.WorldY, 2))
                        .First();
                    bool visible = combat.IsPositionVisible(target.Position);
                    if (visible)
                        combat.CommandMoveToWorld(new Point(target.WorldX, target.WorldY));
                    else
                    {
                        var path = combat.Grid.FindPath(run.Hero.GridX, run.Hero.GridY, target.GridX, target.GridY, combat.Units, run.Hero, true);
                        if (path.Count > 1) combat.CommandWalkToWorld(new Point(path[^2].X, path[^2].Y));
                    }
                    if (visible) Cast(run, target);
                }
                combat.AdvanceRealtime(TimeSpan.FromSeconds(0.1), run.GetRng());
                combat.PendingVisualEvents.Clear();
            }
            if (tick == 1200) timeouts++;
            if (!combat.IsRoomCleared || combat.IsHeroDefeated)
            {
                if (args.Contains("--trace")) Console.WriteLine($"seed {seed}, room {run.RoomNumber}: {string.Join(" / ", combat.CombatLog.TakeLast(14))}");
                break;
            }
            run.OnCurrentRoomCleared(out _, out _);
            if (args.Contains("--shop")) VisitRoomObjects(run);
            if (run.RoomNumber == 2) early++;
            if (run.RoomNumber == 3) purses.Add(run.Hero.Gold);
            if (run.RoomNumber == 5) firstBoss++;
            if (run.RoomNumber == run.PlannedRoomCount) { victories++; break; }
            run.AdvanceToNextRoom();
        }
        depths.Add(run.ClearedRoomsHidden);
    }
    Console.WriteLine($"{heroClass}: room2={early}/{count} boss1={firstBoss}/{count} full={victories}/{count} timeout={timeouts}, cleared=[{string.Join(',', depths)}], gold3={(purses.Count == 0 ? 0 : purses.Average()):F1}");
    if (early < count * 0.9 || firstBoss == 0 || timeouts > 0) Environment.ExitCode = 1;
}

static void VisitRoomObjects(RunManager run)
{
    var grid = run.Combat.Grid;
    void Approach(GridPosition objectPosition)
    {
        var spot = grid.GetCellsInRadius(objectPosition.X, objectPosition.Y, 1, true)
            .First(cell => grid.CanStandOn(cell.X, cell.Y, run.Combat.Units, run.Hero));
        run.Hero.SetWorldPosition(spot.X, spot.Y);
    }
    if (grid.Room.Chest is GridPosition chest)
    {
        Approach(chest);
        run.TryOpenChest(out _);
    }
    CraftAvailable(run.Hero);
    if (grid.Room.Merchant is not GridPosition merchant) return;
    Approach(merchant);
    foreach (var offer in run.MerchantAssortment.OrderByDescending(item =>
        item.HpRegenPerTurn + item.DamageReductionBonus * 25 + item.LifestealPercent * 20).ToArray())
    {
        run.TryBuyMerchantItem(offer, false, out _);
        CraftAvailable(run.Hero);
    }
    if (run.Hero.CurrentHp < run.Hero.EffectiveMaxHp * 0.8) run.TryReceiveTreatment(out _);
}

static void CraftAvailable(UnitBase owner)
{
    foreach (var recipe in ItemCatalog.Recipes) recipe.TryCraft(owner);
}

static void Cast(RunManager run, UnitBase enemy)
{
    void Use(string key) => run.Combat.UseHeroSkill(key, enemy, enemy.Position, run.GetRng(), out _, out _, out _);
    if (run.Hero is SwordsmanHero)
    {
        Use("W");
        Use("E");
    }
    else if (run.Hero is DruidHero druid)
    {
        if (!druid.Bear.IsAlive) Use("E");
        if (!druid.Bear.IsAssaultMode) Use("R");
        Use("W");
    }
    else if (run.Combat.GetRealtimeSkillCooldown("CAST") <= 0)
    {
        Use("W");
        Use("E");
        Use("E");
        Use("CAST");
    }
}
