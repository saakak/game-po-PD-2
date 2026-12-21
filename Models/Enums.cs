namespace LabyrinthOfAncients.Models
{
    public enum GameScreenState
    {
        MainMenu,
        SetupRun,
        Battle,
        Merchant,
        SkillPopup,
        Victory,
        Defeat,
        Records,
        Settings
    }

    public enum GameMode
    {
        Fast,
        Medium,
        Long
    }

    public enum BiomeType
    {
        Training,
        ForgottenCatacombs,
        SunkenTemple,
        HallOfTartarus, CrystalMine
    }

    public enum HeroClass
    {
        Swordsman,
        Druid,
        AbyssOracle
    }

    public enum EnemyType
    {
        BoneHoplite,
        ChthonicArcher,
        TartarusPriest,
        ShadowHound,
        StoneColossus,
        BusinessCreep,
        GorgonSnake,
        GraveWalker, CursedKnight, OssuaryCaller,
        EmberImp, IronReaver, CinderMage, LavaGolem,
        FallenSentinel, HaloArcher, DuskSeraph, MineWarden, EchoWraith,
        Highwayman, Poacher
    }

    public enum BossType
    {
        None,
        AbyssMinotaur,
        GorgonEuryale,
        Cerberus,
        ChronosTimeWeaver
    }

    public enum ElementSphere
    {
        Q_Frost,
        W_Lightning,
        E_Fire
    }

    public enum OracleSpell
    {
        QQQ_FrostTouch,
        WWW_VoidSphere,
        EEE_AbyssGaze,
        QQW_ShadowShroud,
        WEE_HeavenlyWrath,
        QWE_TitanEye,
        QQE_MoltenArmor,
        QWW_PhantomDouble,
        WWE_StormSurge,
        QEE_LavaSeal
    }

    public enum DamageType
    {
        Physical,
        Magical,
        True
    }

    public enum TileType
    {
        Floor,
        Obstacle
    }

    public enum HazardType
    {
        None,
        CerberusLava,
        LavaSeal,
        TitanRune
    }

    public enum FacingDirection
    {
        North,
        East,
        South,
        West
    }

    public enum ArtifactId
    {
        AresBlade,
        GorgonCarapace,
        HermesBoots,
        CerberusFang,
        OracleOrb,
        LifeAmulet, Quartz, CopperBand, MossCharm, JadeSeal, EchoPrism, Bloodedge, PilgrimBoots
    }
}
