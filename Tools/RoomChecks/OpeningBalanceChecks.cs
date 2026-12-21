using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

internal static class OpeningBalanceChecks
{
    private enum Plan { Basic, Skill, Sidestep, Backtrack }
    private readonly record struct Result(bool Won,int Turns,int Loss,int Steps,int Attacks,int? BearHp,int? Skills)
    {
        public override string ToString()=>$"{(Won?"":"×")}{Turns}/{Loss}/{Steps}:{Attacks}"+
            (BearHp is {} hp?"м"+hp:"")+(Skills is {} n?"Q"+n:"");
    }

    internal static void Run()
    {
        Console.WriteLine("Старт · база, с Q, шаг вбок, шаг и возврат · ходы/потеря %/шаги:атаки врагов · м = ОЗ Мороша, Q = применений, × = поражение");
        var all=new List<(Result Cave,Result? Crypt)>();
        int openings=0;
        foreach(string role in new[]{"Мечник","Друид","Крюкарь"})
        foreach(var difficulty in new[]{JourneyDifficulty.Easy,JourneyDifficulty.Medium,JourneyDifficulty.Hard})
        {
            var runs=Enum.GetValues<Plan>().Select(plan=>Journey(role,difficulty,plan)).ToArray();
            all.AddRange(runs);
            Console.WriteLine($"{role} {difficulty} · Дозор {string.Join(" ",runs.Select(r=>r.Cave))} · Склеп "+
                string.Join(" ",runs.Select(r=>r.Crypt?.ToString()??(r.Cave.Won?"сон":"—"))));
            if(runs.Any(r=>!r.Cave.Won))throw new InvalidOperationException(role+" · проигрыш на старте "+difficulty);
            if(role=="Мечник" && runs[(int)Plan.Skill].Cave.Loss>=runs[(int)Plan.Basic].Cave.Loss)
                throw new InvalidOperationException("Блок должен уменьшать потерю здоровья");
            openings+=TrySuggestions(role,difficulty);
            if(difficulty==JourneyDifficulty.Easy && !runs.Any(r=>r.Crypt is {Won:true}))
                throw new InvalidOperationException(role+" · ни одного прохода на лёгкой");
        }
        CheckRepeatedBlocks();
        Console.WriteLine($"Подсказки · вариантов старта {openings} · три героя, три сложности");
        Console.WriteLine($"Победы · Пропавший дозор {all.Count(r=>r.Cave.Won)}/{all.Count} · "+
            $"Караульная {all.Count(r=>r.Crypt is {Won:true})}/{all.Count(r=>r.Crypt.HasValue)} · "+
            $"нужен сон после пещеры {all.Count(r=>r.Cave.Won && r.Crypt==null)}");
    }

    private static Chronicle Start(string role,JourneyDifficulty difficulty)
    {
        var hero=Chronicle.NewJourney(role,40,difficulty,showcase:false);
        hero.WorldSeed=1;
        // HomeCorner and Travel award these two bonuses in MainWindow only.
        if(role=="Друид")
        {
            hero.Flags.Add("cub.fed");
            hero.BearHp=hero.BearMax;
            hero.Gain(12);
        }
        hero.Region="Долина";
        hero.Flags.Add("visited"+hero.Region);
        hero.Gain(28);
        if(!hero.LearnFirst() || !hero.TakeWatch() || !hero.UsingStarter)
            throw new InvalidOperationException("Старт кампании · "+role);
        hero.Flags.Add("door");
        return hero;
    }

    private static int TrySuggestions(string role,JourneyDifficulty difficulty)
    {
        var grid=new CaveEncounter(Start(role,difficulty));
        int count=0;
        // A novice can freely ignore the first marker. Follow the next legal
        // suggestions from every reachable starting step, plus the default.
        foreach(var step in grid.Steps().Keys.Prepend(grid.Player))
        {
            var h=Start(role,difficulty);
            var f=new CaveEncounter(h);
            if(step!=f.Player && !f.Select(step))throw new InvalidOperationException("Шаг "+step);
            int inputs=0;
            while(!f.Won && f.State.Hp>0)
            {
                var moves=f.Steps();
                int before=f.State.Turn;
                var cue=f.PatrolAdvice(moves);
                if(cue is not {} action || ++inputs>20)
                    throw new InvalidOperationException($"{role} {difficulty} · тупик после {step} · {f.Player}/{f.Enemy.Position}, {f.State.Cub}, {f.FocusLife} ОЗ · {cue}");
                if(action.Move==PatrolMove.Walk && action.Cell is {} cell &&
                   (!moves.ContainsKey(cell) || f.Marked(cell) || f.State.TrapArmed && f.RouteTo(cell).Contains(CaveEncounter.Trap)))
                    throw new InvalidOperationException("Подсказка ведёт на ловушку или под удар");
                bool spent=action.Cell is {} at?f.Select(at):f.Ability();
                if(action.Move is PatrolMove.Hook or PatrolMove.CancelHook)
                {
                    if(spent || f.State.Turn!=before || f.Aiming!=(action.Move==PatrolMove.Hook))
                        throw new InvalidOperationException("Прицеливание тратит ход");
                }
                else if(!spent || f.State.Turn!=before+1)
                    throw new InvalidOperationException($"Недоступная подсказка {action} · {f.Feedback}");
            }
            if(!f.Won || f.State.Hp<=0 || f.PatrolAdvice(f.Steps())!=null ||
                !h.Has("cave") || h.Has("watch.badge") || h.Energy!=75)
                throw new InvalidOperationException($"Неверная победа {role} {step}");
            if(step==grid.Player)
            {
                if(f.BearDown || f.State.Turn<3 || f.State.Turn>12)
                    throw new InvalidOperationException($"Стартовый темп {role} {difficulty} · {f.State.Turn} ходов");
                Console.WriteLine($"По подсказкам · {role} {difficulty} · ходов {f.State.Turn} · HP {f.State.Hp}"+
                    (f.Bear!=null?$" · Морош {h.BearHp}":""));
            }
            count++;
        }
        return count;
    }

    private static void CheckRepeatedBlocks()
    {
        var hero=Start("Мечник",JourneyDifficulty.Medium);
        var f=new CaveEncounter(hero);
        if(!f.Select(new(4,6)) || !f.Ability() || f.CounterDealt<=0 || !f.State.OpenAfterGuard)
            throw new InvalidOperationException("Щит не открыл цель");
        int life=f.FocusLife, hit=f.AttackDamage;
        for(int i=0;i<3;i++)
        {
            int hp=f.State.Hp;
            if(!f.Ability() || f.Result!=StrikeResult.Block || f.State.Hp!=hp-f.GuardLoss ||
                f.CounterDealt!=0 || f.FocusLife!=life || f.AttackDamage!=hit)
                throw new InvalidOperationException("Повторные блоки не должны наносить урон или копить бонус");
        }
        if(!f.Select(f.Enemy.Position) || f.FocusLife!=life-hit || f.State.OpenAfterGuard ||
            f.AttackDamage!=hero.BasicDamage || f.CounterDamage<=0)
            throw new InvalidOperationException("Бонус удара расходуется ровно один раз");
    }

    private static (Result Cave,Result? Crypt) Journey(string role,JourneyDifficulty difficulty,Plan plan)
    {
        var hero=Start(role,difficulty);
        var cave=new CaveEncounter(hero);
        var first=Fight(hero,cave,plan);
        if(!first.Won)return (first,null);

        if(!cave.CanExit)cave.Select(cave.Grid.Room.Exit);
        if(!cave.CanExit)throw new InvalidOperationException("Закрыт выход из пещеры");
        hero.Battle=null;
        if(!hero.CollectBadge() || !hero.DeliverBadge())throw new InvalidOperationException("Жетон дозора");
        var site=RoadDungeon.Find("crypt")!;
        hero.X=site.Door.X;hero.Y=site.Door.Y+1;
        var crypt=hero.Descend(site);
        if(crypt==null && cave.BearDown)return (first,null);
        if(crypt==null)throw new InvalidOperationException(hero.DescentProblem(site)??site.Name);
        return (first,Fight(hero,crypt,plan));
    }

    private static Result Fight(Chronicle hero,CaveEncounter room,Plan plan)
    {
        var state=room.State;
        string label=$"{hero.Name} {hero.DifficultyName} · {room.RoomName} · {plan}";
        int steps=0,replies=0,skills=0;
        while(!room.Won && state.Hp>0)
        {
            int before=state.Turn;
            if(before>=50 || !Act(hero,room,plan,out bool skill) || state.Turn!=before+1)
                throw new InvalidOperationException($"{label} · ход {before+1} · {room.Feedback}");
            if(skill)skills++;
            // Pulls and arriving reinforcements are not voluntary movement.
            steps+=room.TrailThisTurn.Count(s=>s.Unit is EnemyBase && s.Unit!=room.ArrivedThisTurn &&
                !(skill && hero.Name=="Крюкарь" && s.Unit==room.ActedAgainst));
            replies+=room.Replies.Count; // Includes misses, blocks and hits on the bear.
        }
        if(state.Practice || plan==Plan.Skill && room.Dungeon==null && skills==0)
            throw new InvalidOperationException(label+" · сценарий не выполнен");
        int loss=(int)Math.Round(100.0*(state.MaxHealth-state.Hp)/state.MaxHealth);
        return new(room.Won && state.Hp>0,state.Turn,loss,steps,replies,
            room.Bear==null?null:hero.BearHp,plan==Plan.Skill?skills:null);
    }

    private static bool Act(Chronicle hero,CaveEncounter room,Plan plan,out bool skill)
    {
        skill=false;
        // Mistakes cost real movement turns. Invalid clicks would cost nothing.
        if(plan is Plan.Sidestep or Plan.Backtrack && room.State.Turn==0)
            return room.Select(room.Steps().Where(p=>p.Value==1 && p.Key.X==room.Player.X).MinBy(p=>p.Key.Y).Key);
        if(plan==Plan.Backtrack && room.State.Turn==1)return room.Select(room.Grid.Room.Entrance);

        bool attack=room.AttackProblem==null;
        if(plan==Plan.Skill && !(attack && room.FocusLife<=room.AttackDamage))
        {
            skill=hero.Name switch
            {
                "Мечник"=>room.Marked(room.Player) && room.CounterDamage>0,
                "Крюкарь"=>room.State.TrapArmed && room.Landing==CaveEncounter.Trap,
                // Save the bear from a marked hit. Don't spend a clear shot calling it back.
                "Друид"=>room.Deployed ? room.Marked(room.Bear!.Position) :
                    !attack && !room.WaitingForBear && !room.BearDown,
                _=>false
            };
            if(skill)return room.Ability() || room.Aiming && room.Select(room.Enemy.Position);
        }
        if(attack)return room.Select(room.Enemy.Position);
        // Walk only as far as needed to get the highlighted enemy in range.
        int Distance(GridPosition p)=>room.Grid.GetManhattanDistance(p.X,p.Y,room.Enemy.GridX,room.Enemy.GridY);
        var step=room.Steps().MinBy(p=>(Math.Max(0,Distance(p.Key)-room.AttackRange),p.Value,p.Key.Y,p.Key.X));
        return room.Select(step.Key);
    }
}
