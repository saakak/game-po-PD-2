using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine;

internal sealed partial class CaveEncounter
{
    internal bool InMine => State.MineDepth>0;
    internal SealArena? Trial { get; }
    internal bool IsKeeper => Chamber is {Boss:not BossType.None} || Trip?.Boss==true || State.MineDepth==3 || Trial!=null && Leader.IsBoss;
    internal bool Resonating => IsKeeper && Leader.IsAlive && Leader.CurrentHp<=Leader.EffectiveMaxHp/2;
    internal BiomeType Ambience => Dungeon?.Climate(State.Floor) ?? Trial?.Biome ?? (InMine ? BiomeType.CrystalMine : BiomeType.ForgottenCatacombs);
    internal string RoomName => Chamber?.Name ?? Trip?.Name ?? Trial?.Title ?? State.MineDepth switch
    {
        1=>"Свод эха", 2=>"Старая клеть",3=>"Подземная звонница",_=>"Пещера звона"
    };
    internal string ChamberHint => State.MineDepth switch
    {
        1=>"Певчая друза бьёт на три клетки. За каменными опорами звук глохнет.",
        2=>"Дозорный бьёт по ряду. Уйди с отмеченных клеток или подними щит.",
        _=>"Звонарь без имени • когда останется половина сил, звон расходится крестом."
    };
    internal string GateDirection => Grid.Room.ExitNormal switch
    {
        {X:1}=>"к восточным вратам", {Y:-1}=>"к северным вратам",_=>"к южным вратам"
    };

    internal static EnemyBase ChamberEnemy(int depth)
    {
        if(depth==0) return EnemyFactory.CreateMob(EnemyType.GraveWalker,0);
        var foe=EnemyFactory.CreateMob(depth==1 ? EnemyType.EchoWraith:EnemyType.MineWarden,0);
        if(depth==3) foe.Name="Звонарь без имени";
        foe.BaseStats.MaxHp=depth switch {1=>104,2=>143,_=>215};
        foe.BaseStats.Damage=depth switch {1=>10,2=>13,_=>16};
        if(depth==3) foe.BaseStats.AttackRange=2;
        foe.CurrentHp=foe.EffectiveMaxHp;
        return foe;
    }

    // Lock the whole shape on windup. A phase change during the player's
    // response must never move a warning or add unannounced cells.
    private static EnemyBase SealGuardian(SealRoom room,SealArena encounter)
    {
        EnemyBase enemy=room switch
        {
            SealRoom.Stone=>new AbyssMinotaurBoss(0),
            SealRoom.Choir=>EnemyFactory.CreateMob(EnemyType.HaloArcher,0),
            SealRoom.Prism=>new GorgonEuryaleBoss(0),
            SealRoom.Foundry=>EnemyFactory.CreateMob(EnemyType.IronReaver,0),
            SealRoom.Ember=>new CerberusBoss(0),
            SealRoom.Ancient=>new ChronosBoss(0),
            _=>throw new ArgumentOutOfRangeException(nameof(room))
        };
        enemy.Name=encounter.Guardian;
        enemy.BaseStats.MaxHp=encounter.Life;
        enemy.BaseStats.Damage=encounter.Force;
        enemy.BaseStats.AttackRange=encounter.Reach;
        enemy.CurrentHp=enemy.EffectiveMaxHp;
        return enemy;
    }

    private int NextPattern()
    {
        if(State.Strike is not { } target) return 0;
        int regular=RegularPattern(target);
        // Keep a full ordinary tell between signature attacks. On the exact
        // halfway hit the keeper still uses its familiar phase transition.
        if(!Resonating || Leader.CurrentHp>=(int)(Leader.EffectiveMaxHp/2) ||
            State.StrikePattern>=Horns || State.Echo?.Pattern>=Horns)return regular;
        int pattern=SignatureFor(State.Seal,Chamber?.Boss??BossType.None);
        return pattern!=0 && HasEscape(target,pattern)?pattern:regular;
    }

    private int RegularPattern(GridPosition target)
    {
        if(State.TowerDuel)
        {
            // Advance once per published threat. Walking, aiming and a free
            // turn after a dodge must never skip the next part of a combo.
            int step=State.TowerWindups++;
            bool first=step%2==0;
            State.QuickFollow=State.Difficulty==JourneyDifficulty.Hard && Resonating && first;
            return State.Floor switch
            {
                25=>Resonating && first?3:6,
                26=>Resonating && first?5:3,
                27=>Resonating && first?8:4,
                28=>Resonating && step%3==0?8:first?6:7,
                29=>Resonating && step%3==0?8:first?3:5,
                _=>Resonating?(step%3) switch {0=>8,1=>5,_=>4}:first?4:7
            };
        }
        if(Chamber!=null)return Resonating ? Chamber.Boss switch
        {
            BossType.Cerberus=>5,BossType.GorgonEuryale=>8,_=>3
        } : Chamber.Pattern;
        if(Trial!=null)
            return State.Seal switch
            {
                SealRoom.Choir=>Math.Abs(target.X-Leader.GridX)>Math.Abs(target.Y-Leader.GridY) ? 6:7,
                SealRoom.Prism=>Resonating ? 5:4,
                SealRoom.Foundry=>1,
                SealRoom.Ember=>Resonating ? 5:3,
                SealRoom.Ancient=>Resonating ? (State.Turn%2==0?5:8) : 1+State.Turn%4,
                _=>Resonating ? 3:2
            };
        if(Trip!=null)
            return Trip.Id switch
            {
                EncounterId.Festival=>Math.Abs(target.X-Leader.GridX)>Math.Abs(target.Y-Leader.GridY)?2:1,
                EncounterId.CopperThieves=>Math.Abs(target.X-Leader.GridX)>Math.Abs(target.Y-Leader.GridY)?2:1,
                EncounterId.Lookout or EncounterId.Windwatch or EncounterId.RuneThieves=>Math.Abs(target.X-Leader.GridX)>Math.Abs(target.Y-Leader.GridY)?6:7,
                EncounterId.Postern=>Resonating?5:3,
                EncounterId.Challenge=>TrialPattern(target),
                _=>0
            };
        if(State.MineDepth<2) return 0;
        if(Resonating) return 3;
        return Math.Abs(target.X-Leader.GridX)>Math.Abs(target.Y-Leader.GridY) ? 2:1;
    }
    private bool InPattern(GridPosition cell,GridPosition target,EnemyBase foe,int pattern)
    {
        if(Shoots(foe) && !Grid.ClearSegment(foe.WorldX,foe.WorldY,cell.X,cell.Y))return false;
        if(cell==target) return true;
        if(pattern==0 || cell==foe.Position ||
            !Grid.IsInBounds(cell.X,cell.Y) || !Grid.Tiles[cell.X,cell.Y].IsWalkable) return false;
        int dx=Math.Abs(cell.X-target.X),dy=Math.Abs(cell.Y-target.Y);
        if((Trial!=null || Trip!=null || Dungeon!=null) && !Grid.ClearSegment(target.X,target.Y,cell.X,cell.Y)) return false;
        return PatternOffset(dx,dy,pattern);
    }

    // Incoming and reflected strikes use the same local coordinates.
    internal static bool PatternOffset(int dx,int dy,int pattern)
    {
        if(dx==0 && dy==0)return true;
        return pattern switch
        {
            1=>dy==0 && dx==1,
            2=>dx==0 && dy==1,
            3=>dx+dy==1,
            4=>dx==dy && dx<=2,
            5=>Math.Max(dx,dy)==1,
            6=>dy==0 && dx<=2,
            7=>dx==0 && dy<=2,
            8=>dx*dy==0 && dx+dy<=2,
            Horns=>dx<=2 && (dy==0 || dx==2 && dy<=2),
            Crown=>Math.Max(dx,dy)==2,
            Fangs=>dx is 0 or 2 && dy<=1,
            Hourglass=>dy==2 && dx<=2 || dx==dy && dx<=1,
            _=>false
        };
    }
    internal bool Marked(GridPosition cell) => MarkCount(cell)>0;
}
