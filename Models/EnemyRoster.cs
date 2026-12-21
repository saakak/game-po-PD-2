namespace LabyrinthOfAncients.Models;

public sealed record EnemyProfile(string Name, string Color, int Hp, int Damage, int Reach,
    double Speed, double AttackSeconds, string Description, bool Kite = false, double Armor = 0);

public static class EnemyRoster
{
    public static readonly IReadOnlyList<EnemyType> Mortal = Array.AsReadOnly(new[]
    {
        EnemyType.BoneHoplite, EnemyType.ChthonicArcher, EnemyType.GraveWalker, EnemyType.CursedKnight, EnemyType.OssuaryCaller
    });
    public static readonly IReadOnlyList<EnemyType> Infernal = Array.AsReadOnly(new[]
    {
        EnemyType.EmberImp, EnemyType.ShadowHound, EnemyType.IronReaver, EnemyType.CinderMage, EnemyType.LavaGolem
    });
    public static readonly IReadOnlyList<EnemyType> Celestial = Array.AsReadOnly(new[]
    {
        EnemyType.FallenSentinel, EnemyType.HaloArcher, EnemyType.TartarusPriest, EnemyType.StoneColossus, EnemyType.DuskSeraph
    });

    public static readonly IReadOnlyList<EnemyType> Miners = Array.AsReadOnly(new[] { EnemyType.MineWarden, EnemyType.EchoWraith });

    private static readonly Dictionary<EnemyType, EnemyProfile> Stats = new()
    {
        [EnemyType.BoneHoplite] = new("Костяной гоплит", "#C9BC97", 76, 9, 1, 2.2, 1.75, "Щит поглощает четверть физического урона спереди. Раненный гоплит восстанавливает строй."),
        [EnemyType.Highwayman] = new("Разбойник с саблей", "#DB614D", 78, 12, 1, 2.4, 1.8, "Преследует на открытом месте. Зайди за укрытие, чтобы разделить его со стрелком."),
        [EnemyType.Poacher] = new("Стрелок с тракта", "#CCA36D", 48, 9, 5, 2.5, 1.9, "Отступает, чтобы выстрелить. Уходи с линии прицела или прижми его к стене.", true),
        [EnemyType.ChthonicArcher] = new("Хтонийский лучник", "#D89A56", 50, 8, 4, 2.45, 1.95, "Держит дистанцию. При половине здоровья выпускает три стрелы.", true),
        [EnemyType.GraveWalker] = new("Восставший", "#99A372", 91, 7, 1, 1.85, 2.0, "Медленно приближается. Попав в ближнем бою, похищает часть здоровья."),
        [EnemyType.CursedKnight] = new("Проклятый рыцарь", "#9795B8", 105, 11, 1, 2.1, 2.3, "Латы смягчают урон. Тяжёлый выпад заранее отмечен на земле.", Armor: 0.12),
        [EnemyType.OssuaryCaller] = new("Заклинатель костей", "#AC8CD4", 59, 8, 3, 2.25, 2.15, "Издали ставит под целью костяную ловушку, замедляющую после срабатывания.", true),
        [EnemyType.EmberImp] = new("Искровой бес", "#FFAE54", 54, 8, 2, 3.0, 1.35, "Быстро перебегает между укрытиями. Каждое попадание оставляет короткий ожог."),
        [EnemyType.ShadowHound] = new("Теневая гончая", "#B885A7", 67, 12, 1, 3.25, 1.55, "Охотится на героя, обходя медведя. Раненая гончая пытается оглушить цель."),
        [EnemyType.IronReaver] = new("Железный палач", "#D0754C", 102, 13, 1, 2.45, 2.25, "Заполняет три клетки широкой дугой топора. Цель может выйти из замаха."),
        [EnemyType.CinderMage] = new("Пепельный маг", "#EE8659", 69, 10, 4, 2.3, 2.25, "Зажигает под целью крестообразную печать. Огонь наносит дополнительный урон со временем.", true),
        [EnemyType.LavaGolem] = new("Лавовый голем", "#D15E3C", 138, 15, 1, 1.75, 2.65, "Бронированный голем готовит круговую волну вокруг себя.", Armor: 0.16),
        [EnemyType.FallenSentinel] = new("Падший страж", "#BEB895", 110, 12, 2, 2.25, 2.15, "Копьё достаёт дальше меча. Укол сдерживает приближение противника.", Armor: 0.08),
        [EnemyType.HaloArcher] = new("Стрелок нимба", "#92CFDA", 65, 12, 5, 2.5, 2.15, "Отмечает прямую линию на земле перед пронзающим выстрелом.", true),
        [EnemyType.TartarusPriest] = new("Осквернённый жрец", "#9FD6B4", 74, 8, 3, 2.1, 2.4, "Лечит раненых союзников поблизости. На половине здоровья проводит один усиленный обряд.", true),
        [EnemyType.StoneColossus] = new("Мраморный хранитель", "#B2C6D2", 146, 16, 1, 1.8, 2.6, "Замахивается перед ударом по площади. При половине здоровья расширяет зону разлома.", Armor: 0.1),
        [EnemyType.DuskSeraph] = new("Сумеречный серафим", "#DBC283", 87, 11, 3, 2.85, 1.85, "Накладывает печать затмения. Выходи из метки, чтобы избежать немоты."),
        [EnemyType.MineWarden] = new("Дозорный штольни", "#84CFBA", 94, 11, 1, 2, 2.25, "Размахивается киркой поперёк прохода. Отойди от отмеченного ряда.", Armor: .08),
        [EnemyType.EchoWraith] = new("Певчая друза", "#BA9AE7", 58, 8, 3, 2.45, 2.1, "Ставит под целью кристалл эха. Удар замедляет на две секунды.", true),
        [EnemyType.BusinessCreep] = new("Заблудший казначей", "#E4BE6B", 59, 6, 1, 2.9, 2.2, "Редкий противник. Отступает при ранении и оставляет 16–24 монеты."),
        [EnemyType.GorgonSnake] = new("Змея Горгоны", "#7BAC77", 35, 7, 1, 3.1, 1.8, "Призванная змея. Золота и душ за неё нет.")
    };

    public static EnemyProfile Get(EnemyType type) => Stats[type];

    public static IReadOnlyList<EnemyType> ForBiome(BiomeType biome) => biome switch
    {
        BiomeType.CrystalMine => Miners,
        BiomeType.HallOfTartarus => Infernal,
        BiomeType.SunkenTemple => Celestial,
        _ => Mortal
    };
}
