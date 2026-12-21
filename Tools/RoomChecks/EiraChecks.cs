using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

internal static class EiraChecks
{
    internal static void Run()
    {
        static void Expect(bool ok,string detail)
        {
            if(!ok)throw new InvalidOperationException("Эйра · "+detail);
        }
        foreach(string role in new[]{"Мечник","Друид","Крюкарь"})
        {
            var owner=new Chronicle{Name=role,BearHp=21};
            Expect(EiraLesson.Available(owner)==(role!="Друид"),"уход до урока");
            if(role=="Друид")owner.Flags.Add("cub.fed");
            var a=new EiraLesson(owner);
            Expect(!a.Claim() && !a.Choose(a.Target) && a.Room.State.Turn==0,"нет обхода урока");
            switch(role)
            {
                case "Мечник":
                    Expect(!a.Skill() && a.Choose(EiraLesson.Step) && a.Room.Marked(a.Room.Player),"замах");
                    Expect(a.Choose(a.Target) && a.Retry && a.Room.Replies[0].Lost==8 && !a.Claim(),"без щита");
                    a=new EiraLesson(owner);
                    Expect(a.Choose(EiraLesson.Step) && a.Skill() && a.Room.Replies[0].Lost==2 && a.Room.CounterDealt==12,"ответ щитом");
                    break;
                case "Друид":
                    Expect(a.Skill() && a.Room.Deployed && a.Room.Bear!.Id==owner.BearId && a.Room.Bear.CurrentHp==21 &&
                        a.Room.BearStruck && !a.Skill() && a.Choose(a.Target) && a.Room.BearStruck && a.Room.Won,"зов и совместный удар");
                    break;
                default:
                    Expect(a.Skill() && a.Room.Aiming && !a.Choose(EiraLesson.BehindWall) &&
                        !a.Choose(EiraLesson.Diagonal) && a.Room.State.Turn==0,"линия крюка");
                    a.Room.Grid.Tiles[5,6].Furnished=true;
                    Expect(!a.Choose(a.Target) && a.Room.Aiming && a.Room.State.Turn==0,"занятая клетка");
                    a.Room.Grid.Tiles[5,6].Furnished=false;
                    Expect(a.Room.Landing==CaveEncounter.Trap && a.Choose(a.Target) && a.Room.TrapFired &&
                        a.Room.HitsThisTurn.Any(hit=>hit.Source==HitSource.Spike),"ловушка");
                    break;
            }
            Expect(a.Finished && !a.Choose(a.Target) && !a.Skill() && a.Claim() && !a.Claim(),"только одна награда");
            Expect(owner.BearHp==21 && owner.Battle==null && owner.Energy==100 && owner.Coins==120 &&
                owner.Rank==1 && owner.Get(owner.Technique)==1 && owner.Experience==80 && !owner.Has("cave"),"без потерь и лишних наград");
            Console.WriteLine("Эйра · "+role+" · "+a.Note);
        }
    }
}
