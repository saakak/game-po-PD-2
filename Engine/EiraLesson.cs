using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine;

// A two-turn exercise on the same grid and turn resolver as the bell cave.
// Only LearnFirst can write to the real chronicle. Quitting discards the board.
internal sealed class EiraLesson
{
    internal static readonly GridPosition Step=new(4,6), Wall=new(2,5),
        BehindWall=new(2,4), Diagonal=new(4,4);
    internal const int Left=1,Top=4,Columns=7,Rows=4;
    private readonly Chronicle owner;
    internal string Role=>owner.Name;
    internal bool Sword=>Role=="Мечник";
    internal bool Hook=>Role=="Крюкарь";
    internal CaveEncounter Room {get;}
    internal GridPosition Target {get;}
    internal GridPosition Start {get;}
    internal bool Finished {get;private set;}
    internal bool Retry {get;private set;}
    internal bool Second=>Hook ? Room.Aiming : Room.State.Turn!=0;
    internal string Note {get;private set;}="";
    internal bool Practice {get;}
    internal bool Claim()=>Finished && !Practice && owner.LearnFirst();
    internal static bool Available(Chronicle h)=>h.Battle==null &&
        (h.Name!="Друид" || (h.Has("cub.fed") || h.Has("awake")) && h.BearHp>0);

    internal EiraLesson(Chronicle pupil)
    {
        if(!Available(pupil))throw new InvalidOperationException("Сначала подготовься к уроку.");
        owner=pupil;
        Practice=pupil.Has("awake");
        Start=Hook?new(2,6):new(3,6);
        Target=Hook?new(6,6):Sword?new(5,6):new(5,5);
        var trainee=new Chronicle
        {
            Name=Role, BearId=pupil.BearId, BearHp=pupil.BearHp, BearGrowth=pupil.BearGrowth,
            Flags=new(){"awake"}
        };
        // One thorn strike and two companion attacks exactly break the druid's target.
        int hp=Sword?60:Hook?64:trainee.BasicDamage+2*trainee.BearStrike;
        trainee.Battle=new CaveState{Practice=true,Player=Start,Enemy=Target,
            Hp=trainee.BattleHealth,MaxHealth=trainee.BattleHealth,EnemyHp=hp,TrapArmed=Hook};
        Room=new CaveEncounter(trainee);
        Yard(Room.Grid,Hook);
        Room.Enemy.BaseStats.Damage=8;
        Room.Enemy.BaseStats.MaxHp=hp;
        Room.Enemy.BaseStats.AttackRange=1;
        Room.Enemy.Name="Чучело";
    }

    internal static void Yard(GridManager grid,bool wall)
    {
        foreach(var cell in grid.Tiles)
        {
            bool yard=cell.X>=Left && cell.X<Left+Columns && cell.Y>=Top && cell.Y<Top+Rows;
            cell.Type=yard && (!wall || new GridPosition(cell.X,cell.Y)!=Wall)?TileType.Floor:TileType.Obstacle;
            cell.Furnished=false;
        }
    }

    internal string Prompt=>Role switch
    {
        "Мечник" when !Second=>"Шагни на следы перед чучелом.",
        "Мечник"=>"Красная клетка под тобой! Подними щит.",
        "Друид" when !Second=>"Позови Мороша. Он сам подойдёт к цели.",
        "Друид"=>"Ударьте вместе. Нажми на мишень.",
        _ when !Second=>"Приготовь крюк. Стяни мишень на шипы.",
        _=>"Выбери мишень по прямой. Крюк тянет на одну клетку."
    };

    private bool Reject(string hint){Note=hint;return false;}

    internal bool Skill()
    {
        if(Finished || Retry)return false;
        Note="";
        if(Sword && (!Second || !Room.Marked(Room.Player)))return Reject("Дождись замаха. Сначала шагни на следы.");
        if(!Sword && !Hook && Room.Deployed)return Reject("Морош уже здесь. Теперь ударь по мишени.");
        bool spent=Room.Ability();
        if(Hook)return true; // Q toggles targeting without spending a turn.
        if(!spent)return Reject(Room.Feedback);
        if(Sword)
        {
            Finished=Room.Result==StrikeResult.Block && Room.CounterDealt>0;
            Note=$"Щит снизил урон с {Room.Enemy.EffectiveDamage} до {Room.Replies[0].Lost}. Ответный удар −{Room.CounterDealt}.";
        }
        return true;
    }

    internal bool Choose(GridPosition at)
    {
        if(Finished || Retry)return false;
        Note="";
        if(Sword && !Second)
        {
            if(at!=Step)return Reject("Сначала встань на следы рядом с чучелом.");
            return Room.Select(at);
        }
        if(!Second)return Reject(Hook?"Сначала приготовь крюк клавишей Q.":"Сначала позови Мороша клавишей Q.");
        if(Hook && (at==BehindWall || at==Diagonal) &&
           CaveEncounter.Pull(Room.Grid,Room.Player,at,Array.Empty<UnitBase>())==null)
            return Reject(at==Diagonal?"По диагонали крюк не летит. Выбери цель в своём ряду.":"Стена остановит крюк. Ищи свободную линию.");
        if(at!=Target)return Reject(Sword?"Закройся щитом на Q.":"Нажми на круглую мишень.");
        if(!Room.Select(at))return Reject(Room.Feedback);
        if(Sword)
        {
            Retry=true;
            Note=$"Без щита ты получил {Room.Replies[0].Lost} урона. Попробуй блок на Q.";
        }
        else if(Hook)
        {
            Finished=Room.TrapFired && Room.Enemy.Position==CaveEncounter.Trap;
            Note=$"Крюк −{Room.HookDamage} и шипы −{CaveEncounter.SpikeDamage}. Мишень на ловушке!";
        }
        else
        {
            Finished=Room.BearStruck && Room.Won;
            Note=$"Твоя атака −{Room.AttackDamage}, удар Мороша −{Room.Bear!.EffectiveDamage}. Вместе сильнее!";
        }
        return true;
    }
}
