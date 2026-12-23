using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using System.Windows;
using System.Text.Json;

static void Require(bool condition, string detail)
{
    if (!condition) throw new InvalidOperationException(detail);
}

static void CheckFloor(GridManager grid)
{
    var scene = grid.Room;
    var reachable = grid.GetReachableCells(scene.Entrance.X, scene.Entrance.Y,
        grid.Width * grid.Height, Array.Empty<UnitBase>());
    Require(reachable.ContainsKey(scene.Exit), "Нет пути к выходу");
    Require(reachable.Count + 1 == grid.Tiles.Cast<GridTile>().Count(t => t.IsWalkable), "Изолированная ниша");
}

EiraChecks.Run();
OpeningBalanceChecks.Run();
LegendChecks.Run();
WorldChecks.Run();
WorldChartChecks.Run();
BywayChecks.Run();
DungeonChecks.Run();
PressureChecks.Run();
GroupChecks.Run();
TideChecks.Run();
OutfitChecks.Run();
HomeChecks.Run();
RhythmChecks.Run();
QualityChecks.Run();
MasteryChecks.Run();
MasteryGearChecks.Run();
GuildChecks.Run();
TrialChecks.Run();
CorrespondenceChecks.Run();
MarketOrderChecks.Run();
ArtisanChecks.Run();
BenchChecks.Run();
CampaignChecks.Run();
MineChecks.Run();
StoryChecks.Run();
SkillSoundChecks.Run();
Require(Chronicle.Money(0) == "0 м." && Chronicle.Money(300) == "1 з." &&
    Chronicle.Money(299) == "9 с.  29 м." && Chronicle.Money(331) == "1 з.  1 с.  1 м.", "Размен монет");
foreach (int practice in new[]{0,9,10,12,19,20,49,50,99,100})
{
    var traveller = new Chronicle { Training=practice };
    Require(traveller.TrainingStage == new[]{10,20,50,100}.Count(n=>n<=practice), "Нашивки");
    traveller.CraftPoints=practice-3;
    traveller.Values["Техника"]=2;traveller.Values["Точность"]=1;
    if(practice>=3)
    {
        traveller.Retrain("Рунник");
        Require(traveller.Investment==practice/2 && traveller.Investment==traveller.CraftPoints,"Смена профессии");
    }
}
// The path from a chest to a merchant in room five clipped the pillar at (7,4).
foreach (double step in new[] { .016, .033, .1 })
{
    var run = new RunManager(new Random(1));
    run.StartNewRun(GameMode.Long, HeroClass.Swordsman);
    var combat = run.Combat;
    var grid = combat.Grid;
    foreach (var enemy in combat.Units.Where(u => !u.IsPlayerTeam)) enemy.CurrentHp = 0;
    for (int x = 5; x <= 7; x++)
    for (int y = 3; y <= 8; y++)
    {
        grid.Tiles[x,y].Type = TileType.Floor;
        grid.Tiles[x,y].Furnished = false;
    }
    grid.Tiles[7,4].Type = TileType.Obstacle;
    const double initialX = 6.807864045000421;
    Require(!grid.ClearSegment(initialX,3,5,6) && !grid.ClearSegment(5,6,initialX,3)
        && !grid.ClearSegment(7,3,6,4), "Срезан угол у колонны");
    run.Hero.SetWorldPosition(initialX, 3);
    combat.CommandWalkToWorld(new Point(5, 8));
    for (int i = 0; i * step < 5; i++) combat.AdvanceRealtime(TimeSpan.FromSeconds(step), run.GetRng());
    Require(run.Hero.Position == new GridPosition(5,8), "Подход к торговцу прервался у колонны");
}
// Seed 1, room 10. The straight segment along row 6 passes only .5266
// tiles from a stationary ally in row 7. A valid detour goes along row 5.
foreach(double step in new[] { .016,.033,.1 })
{
    var run=new RunManager(new Random(1));
    run.StartNewRun(GameMode.Long,HeroClass.Druid);
    var c=run.Combat;
    c.Grid.ApplyLayout(0,false);
    c.Grid.Tiles[6,8].Furnished=true;
    foreach(var enemy in c.Units.Where(u=>!u.IsPlayerTeam)) enemy.CurrentHp=0;
    var hero=(DruidHero)run.Hero;
    hero.SetWorldPosition(5,8);
    hero.Bear.SetWorldPosition(6.199255094725141,6.526596644128706);
    c.CommandWalkToWorld(new Point(9,6));
    for(int i=0;i*step<6;i++)
    {
        c.AdvanceRealtime(TimeSpan.FromSeconds(step),run.GetRng());
        var separation=new Vector(hero.WorldX-hero.Bear.WorldX,hero.WorldY-hero.Bear.WorldY);
        Require(separation.Length>=.56 && c.Grid.Tiles[hero.GridX,hero.GridY].IsWalkable,"Срезан путь через спутника");
    }
    Require(hero.Position==new GridPosition(9,6),"Медведь загородил дорогу из десятого зала");
}
var sides = new HashSet<GridPosition>();
foreach (var biome in Enum.GetValues<BiomeType>())
for (int seed = 0; seed < 256; seed++)
{
    var rng = new Random(seed);
    var grid = new GridManager();
    grid.GenerateRoomLayout(biome, rng);
    CheckFloor(grid);
    var exit = grid.Room.Exit;
    var normal = grid.Room.ExitNormal;
    sides.Add(normal);
    int wallX = exit.X + normal.X, wallY = exit.Y + normal.Y;
    Require(!grid.Tiles[wallX, wallY].IsWalkable && grid.Room.HasOpening(exit.X, exit.Y, wallX, wallY),
        "Выход должен совпадать с проёмом граничной стены");
    for (int i = 0; i < 2; i++) Require(grid.PlaceFurnishing(Array.Empty<UnitBase>(), rng).HasValue, "Нет места для объекта");
    CheckFloor(grid);
}

Require(sides.Count == 3, "Ожидались обычный выход и две боковые ориентации");

foreach (var recipe in ItemCatalog.Recipes)
{
    var smith = new SwordsmanHero();
    smith.TryAddItem(ItemCatalog.Create(recipe.First));
    Require(!recipe.TryCraft(smith) && smith.Inventory.Count == 1, "Ковка без второго компонента");
    smith.TryAddItem(ItemCatalog.Create(recipe.Second));
    smith.TryAddItem(ItemCatalog.Create(ArtifactId.LifeAmulet));
    smith.TryAddItem(ItemCatalog.Create(ArtifactId.LifeAmulet));
    Require(recipe.TryCraft(smith) && smith.Inventory.Count == 3 && smith.Inventory[0].Id == recipe.Result,
        "Ковка в полном инвентаре");
    Require(!recipe.TryCraft(smith), "Повторная трата компонентов");
    if (recipe.Result == ArtifactId.JadeSeal)
    {
        double armor = smith.EffectiveDamageReduction;
        smith.CurrentHp = smith.EffectiveMaxHp * .39;
        Require(Math.Abs(smith.EffectiveDamageReduction - armor - .08) < .00001, "Защита нефритовой печати");
    }
}

int chests = 0, shops = 0, exits = 0, mechanisms = 0, suspended = 0;
foreach (var heroClass in Enum.GetValues<HeroClass>())
for (int seed = 0; seed < 10; seed++)
{
    var rng = new Random(seed);
    var run = new RunManager(rng);
    run.StartNewRun(GameMode.Long, heroClass);
    for (int n = 0; n < 30 && !run.RunCompleted; n++)
    {
        var grid = run.Combat.Grid;
        var room = grid.Room;
        var hero = run.Hero;
        Require(run.Combat.Units.All(u => grid.Tiles[u.GridX, u.GridY].IsWalkable), "Спавн внутри стены");
        Require(run.Combat.Units.Select(u => u.Position).Distinct().Count() == run.Combat.Units.Count, "Спавн пересекается");
        Require(!run.TryLeaveRoom(out _), "Открыты врата во время боя");
        Require(!run.CanSuspend, "Сохранение в бою");
        // Здесь проверяются состояния мира, экономики и выходов. Исход боя задаётся отдельно.
        foreach (var enemy in run.Combat.Units.Where(u => !u.IsPlayerTeam)) enemy.CurrentHp = 0;
        run.OnCurrentRoomCleared(out _, out _);
        var sp = hero.SkillPoints;
        run.OnCurrentRoomCleared(out _, out _);
        Require(hero.SkillPoints == sp && run.ClearedRoomsHidden == n+1, "Повторная награда зала");
        for (int k = 0; k < 10; k++) room.AdvanceAnimation(0.1);
        CheckFloor(grid);
        if (room.Chest.HasValue)
        {
            StandBy(run, room.Chest.Value);
            Require(run.TryOpenChest(out _), "Сундук недоступен");
            int gold = hero.Gold;
            Require(!run.TryOpenChest(out _) && hero.Gold == gold, "Повторное открытие сундука");
            chests++;
        }
        if (room.Merchant.HasValue)
        {
            StandBy(run, room.Merchant.Value);
            Item offer = run.MerchantAssortment.First();
            hero.Gold = 0;
            Require(!run.TryBuyMerchantItem(offer, false, out _) && run.MerchantAssortment.Contains(offer), "Покупка в долг");
            hero.Gold = offer.Price + RunManager.HealingPrice;
            hero.Inventory.Clear();
            Require(run.TryBuyMerchantItem(offer, false, out _), "Покупка недоступна");
            Require(!run.TryBuyMerchantItem(offer, false, out _), "Повторная покупка по старой кнопке");
            hero.CurrentHp = hero.EffectiveMaxHp / 2;
            Require(run.TryReceiveTreatment(out _) && hero.Gold == 0 && hero.CurrentHp > hero.EffectiveMaxHp / 2, "Оплата лечения");
            shops++;
        }
        StandBy(run, room.Exit);
        if (room.Trial is { } trial && seed % 2 == 0)
        {
            trial.Turn(1);
            Require(!run.TryClaimTrial(), "Неудачная попытка дала золото");
            trial.Reset();
            int purse = hero.Gold;
            trial.Turn(0);
            if (trial.IsSky) { trial.Turn(1); trial.Turn(1); }
            else trial.Turn(2);
            Require(run.TryClaimTrial() && !run.TryClaimTrial() && hero.Gold == purse + GateTrial.Reward,
                "Неверная награда механизма");
            mechanisms++;
        }
        var saved = JsonSerializer.Serialize(run.Suspend());
        var reloaded = RunManager.Resume(JsonSerializer.Deserialize<DescentCheckpoint>(saved)!);
        var restored = reloaded.Combat.Grid.Room;
        Require(reloaded.RoomNumber == run.RoomNumber && reloaded.Combat.Grid.LayoutPlan == grid.LayoutPlan
            && restored.Exit == room.Exit && room.ExitNormal == restored.ExitNormal && restored.IsCleared
            && reloaded.CanInteractWith(RoomObject.Exit) && restored.ChestOpened == room.ChestOpened
            && restored.Trial?.Claimed == room.Trial?.Claimed && !reloaded.TryClaimTrial()
            && reloaded.Hero.Gold == hero.Gold && reloaded.Hero.CurrentHp == hero.CurrentHp
            && reloaded.Hero.Inventory.Select(i => i.Id).SequenceEqual(hero.Inventory.Select(i => i.Id))
            && reloaded.MerchantAssortment.Select(i => i.Id).SequenceEqual(run.MerchantAssortment.Select(i => i.Id)),
            "Потеря состояния при возобновлении спуска");
        if (hero is DruidHero d)
        {
            var other=((DruidHero)reloaded.Hero).Bear;
            Require(d.Bear.Id==other.Id && d.Bear.VisualStage==other.VisualStage, "Сменился спутник или его облик");
            Require(d.Bear.VisualStage==(n>=11 ? 3 : n>=6 ? 2 : 1), "Рост спутника не соответствует этапу");
        }
        reloaded.OnCurrentRoomCleared(out _, out _);
        Require(reloaded.Hero.SkillPoints == hero.SkillPoints && reloaded.ClearedRoomsHidden == run.ClearedRoomsHidden,
            "Зал оплатился после загрузки");
        suspended++;
        Require(reloaded.TryLeaveRoom(out bool loadedVictory) && loadedVictory == (n+1 == run.PlannedRoomCount),
            "Врата после загрузки");
        Require(run.TryLeaveRoom(out bool victory), "Ручной выход недоступен");
        Require(!run.TryLeaveRoom(out _), "Двойной выход одним взаимодействием");
        Require(victory == run.RunCompleted, "Несогласованное окончание");
        exits++;
    }
    Require(run.RunCompleted, "Финал недостижим");
}
Console.WriteLine($"{Enum.GetValues<BiomeType>().Length * 256} connected layouts, 30 complete routes, {exits} exits, {chests} single-claim chests, {shops} merchant visits.");
Console.WriteLine($"{suspended} cleared-room reloads, {mechanisms} gate rewards, free passage on other routes.");
HighwayChecks.Run();

static void StandBy(RunManager run, GridPosition p)
{
    var grid = run.Combat.Grid;
    var hero = run.Hero;
    var target = grid.GetCellsInRadius(p.X,p.Y,1,true).First(c=>grid.CanStandOn(c.X,c.Y,run.Combat.Units,hero));
    hero.SetWorldPosition(target.X, target.Y);
}
