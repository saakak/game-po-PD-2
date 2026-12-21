using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine;

internal sealed partial record GuardPlan
{
    internal static GuardPlan[] Team(string? id,int floor,int depth,SealRoom seal,EncounterId trip,JourneyDifficulty difficulty)
    {
        var site=RoadDungeon.Find(id);
        bool spire=site?.Tower==true;
        if(spire && floor>=25)return []; // the summit is six consecutive duels
        int key=site?.SourceFloor(floor,difficulty)??floor;
        var guardPost=site?.Biome switch
        {
            BiomeType.SunkenTemple=>"tideVault",BiomeType.HallOfTartarus=>"kilnRoad",
            BiomeType.ForgottenCatacombs=>"crypt",_=>id
        };
        var plans=spire?TowerParty(floor):For(guardPost,key,depth,seal,trip);
        if(difficulty==JourneyDifficulty.Easy)
            return plans.Take(1).Select(p=>p with {Hp=(p.Hp*4+4)/5,Damage=(p.Damage*3+3)/4}).ToArray();
        if(floor>=3 || depth>=2 || difficulty==JourneyDifficulty.Hard)
            plans=plans.Select(g=>g with {Damage=g.Damage+1}).ToArray();
        if(difficulty!=JourneyDifficulty.Hard || site==null && depth==0)return plans;
        var kind=(spire?floor>20?BiomeType.HallOfTartarus:floor>10?BiomeType.SunkenTemple:BiomeType.ForgottenCatacombs:site?.Biome) switch
        {
            BiomeType.HallOfTartarus=>EnemyType.EmberImp,
            BiomeType.SunkenTemple=>EnemyType.GorgonSnake,
            _=>EnemyType.BoneHoplite
        };
        int stage=spire?floor+3:(site?.Level??4)+floor+depth;
        var party=plans.Select(g=>g with {Hp=g.Hp+6}).ToList();
        party.Add(new(kind,32+stage*2,5+stage/3,1,0,0,0,2));
        if((spire && floor>=11 || !spire && (floor>=4 || depth==3)))
            party.Add(new(EnemyType.EchoWraith,28+stage,5+stage/4,3,0,0,2,5));
        return party.ToArray();
    }
    private static GuardPlan[] TowerParty(int floor)
    {
        var line=new GuardPlan(floor<=10?EnemyType.BoneHoplite:floor<=20?EnemyType.FallenSentinel:EnemyType.IronReaver,
            34+floor*3,5+floor/3,1,5,3);
        if(floor<=5 && floor%2==1)return [line];
        var bow=new GuardPlan(floor<=10?EnemyType.ChthonicArcher:floor<=20?EnemyType.HaloArcher:EnemyType.CinderMage,
            27+floor*2,5+floor/3,3,8,8,1+floor%2);
        return floor<=10 && floor%2==0?[bow]:[line,bow];
    }
}

internal sealed partial class CaveEncounter
{
    private static int LeaderLife(int hp,JourneyDifficulty difficulty,bool first)
    {
        if(first)hp=130;
        return difficulty switch {JourneyDifficulty.Easy=>(hp*4+4)/5,JourneyDifficulty.Hard=>(hp*6+4)/5,_=>hp};
    }
    private static void AdjustLeader(EnemyBase foe,JourneyDifficulty difficulty,bool first)
    {
        int hp=LeaderLife((int)foe.EffectiveMaxHp,difficulty,first);
        foe.BaseStats.MaxHp=hp;
        foe.CurrentHp=hp;
        int damage=(int)foe.BaseStats.Damage;
        if(Shoots(foe))foe.BaseStats.AttackRange=Math.Max(5,foe.BaseStats.AttackRange);
        if(!first && difficulty!=JourneyDifficulty.Easy)damage+=Math.Max(1,damage/8);
        foe.BaseStats.Damage=difficulty switch
        {
            JourneyDifficulty.Easy=>Math.Max(1,(damage*3+3)/4),
            JourneyDifficulty.Hard=>damage+Math.Max(1,damage/8),
            _=>damage
        };
    }

    internal int Incoming=>State.Guards?.Count(slot=>slot.Arrival>0)??0;
    internal int ArrivalIn=>State.Guards?.Where(g=>g.Arrival>0).Select(g=>Math.Max(1,g.Arrival-State.Turn)).DefaultIfEmpty().Min()??0;
    internal EnemyBase? ArrivedThisTurn {get;private set;}
    private void AdmitReinforcements()
    {
        ArrivedThisTurn=null;
        if(State.Hp<=0 || State.Guards is not {} saved)return;
        for(int i=0;i<saved.Length;i++)
        {
            var slot=saved[i];
            if(slot.Arrival==0 || slot.Arrival>State.Turn && Remaining>0)continue;
            var unit=foes[i+1];
            var gate=Grid.Room.Exit;
            // Do not crush anyone camping in the doorway or start on top of
            // loot or a trap. The same validated route leads to the chosen tile.
            var path=Grid.GetReachableCells(gate.X,gate.Y,Grid.Width*Grid.Height,Array.Empty<UnitBase>());
            bool Open(GridPosition p)=>p!=Trap && p!=Grid.Room.Chest && Grid.CanStandOn(p.X,p.Y,units);
            var cell=Open(gate)?gate:path.Where(p=>Open(p.Key)).OrderBy(p=>p.Value)
                .ThenByDescending(p=>Distance(p.Key,Player)).First().Key;
            unit.SetWorldPosition(cell.X,cell.Y);
            unit.CurrentHp=escorts[i].Hp;
            slot.Arrival=0;
            TrailThisTurn.Add((unit,cell));
            ArrivedThisTurn=unit;
            break;
        }
    }
}
