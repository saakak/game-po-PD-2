using System.IO;
using LabyrinthOfAncients.Engine;

internal static class RhythmChecks
{
    internal static void Run()
    {
        static void Check(bool success,string label)
        {
            if(!success)throw new Exception("Тренировки: "+label);
        }
        var hero=new Chronicle();
        var rand=new Random(76);
        int inputs=0;
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".campaign");
        try
        {
            hero.WalkTime(4.875);
            hero.Save(path);hero=Chronicle.Load(path);
            Check(hero.Minutes==480,"часы при малом шаге");
            hero.WalkTime(.125);
            Check(hero.Minutes==481 && hero.WalkRemainder==0,"дистанция между загрузками");
            while(hero.Training<100)
            {
                if(!hero.CanBox){Check(hero.BagSessions==3,"лимит");hero.Rest();}
                int prev=hero.Training,mins=hero.Minutes,dt=hero.BagDuration;
                var lesson=new TrainingDrill(hero.TrainingStage,rand,hero);
                Check(!hero.FinishBoxing(null,false) && !hero.FinishBoxing(lesson,false),"без упражнений");
                for(int set=1;set<=lesson.Rounds;set++)
                {
                    lesson.Begin(true);
                    foreach(var move in lesson.Pattern.ToArray()){inputs++;Check(lesson.Input(move),"серия");}
                    if(set<lesson.Rounds)Check(!hero.FinishBoxing(lesson,false),"пропуск раунда");
                }
                Check(hero.FinishBoxing(lesson,false) && !hero.FinishBoxing(lesson,false),"одна выдача");
                hero.Save(path);hero=Chronicle.Load(path);
                Check(hero.Training>prev && hero.Minutes==mins+dt,"время");
                if(hero.BagSessions==3)Check(!hero.CanBox,"обход лимита перезагрузкой");
            }
            Check(hero.Training==100 && hero.Day>=10 && inputs>300,"длительность");
            Console.WriteLine($"Школа щита · {inputs} действий за {hero.Day} дней, сохранение после каждой серии");
            hero=new Chronicle();
            Check(hero.FinishBoxing(null,true) && hero.FinishBoxing(null,true) && hero.TrainingStage==4,"показ");
        }
        finally{File.Delete(path);}
    }
}
