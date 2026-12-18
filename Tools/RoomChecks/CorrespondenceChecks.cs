using System.Text.Json;
using LabyrinthOfAncients.Engine;

internal static class CorrespondenceChecks
{
    internal static void Run()
    {
        static Chronicle Reload(Chronicle s)=>JsonSerializer.Deserialize<Chronicle>(s.Snapshot())!;
        static void Check(bool ok,string step)
        {
            if(!ok)throw new InvalidOperationException("Третий рожок · "+step);
        }
        foreach(bool publish in new[]{true,false})
        {
            var s=new Chronicle{Region="Долина",X=83,Y=15,Minutes=60};
            int coins=s.Coins, trust=s.Reputation;
            s.Flags.Add("postern.open");
            Check(!s.TakeLetter(),"нет оттисков");
            s.Flags.UnionWith(["chart.taken","chart.north","chart.east","chart.paid"]);
            s.Flags.Remove("postern.open");
            Check(!s.TakeLetter(),"лаз закрыт");
            s.Flags.Add("postern.open");
            Check(s.TakeLetter() && !s.TakeLetter() && !s.CompareLetter(),"северный лаз");
            s=Reload(s);
            s.Y=35;
            Check(!s.DeliverLetter(publish) && s.LetterGoal.Place=="chart","без сверки");
            s.Region=Tideway.Isle;s.X=12;s.Y=18;
            Check(s.CompareLetter() && !s.CompareLetter() && !s.DeliverLetter(publish),"Ильта");
            s=Reload(s);
            s.Region="Долина";s.X=83;s.Y=35;
            Check(s.LetterBulletin("board")==null && s.LetterBulletin("tarvaBoard")==null,"до сдачи");
            Check(s.LetterGoal.Place=="mailSouth" && s.DeliverLetter(publish),"сдача");
            s=Reload(s);
            Check(!s.DeliverLetter(!publish) && !s.DeliverLetter(publish) && s.LetterGoal.Place=="","повтор");
            Check(s.Coins==coins+60 && s.Reputation==trust+2 && s.Minutes==60,"награда и время");
            Check(s.LetterPublic==publish && s.Leaves().Single(p=>p.Id=="third-horn").Text
                .Contains(publish?"вывесила подлинник":"копия без подписи"),"летопись");
            string before=s.Snapshot();
            var velis=s.LetterBulletin("board")!.Value;
            var tarva=s.LetterBulletin("tarvaBoard")!.Value;
            Check(velis.Button.EndsWith(publish?"Выписка из подлинника":"Копия без подписи") &&
                tarva.Button.EndsWith(publish?"Подлинник":"Копия без подписи") &&
                velis.Text!=tarva.Text && velis.Text.Contains("Уведите людей") && tarva.Text.Contains("Уведите людей") &&
                s.LetterBulletin("irdenBoard")==null && s.LetterBulletin("board")==velis &&
                before==s.Snapshot(),"объявления без повторной оплаты");
            s.Minutes=600;
            foreach(var (id,word) in new[]{("baker",publish?"Караульные":"булок"),
                ("gardener",publish?"писарь":"грушей"),("mariner",publish?"кружок":"наизусть")})
            {
                s.Values["talk."+id]=2;
                Check(s.NeighbourLine(id).Contains(word),"реакция "+id);
            }
            s.Flags.Add("rescue.taken");
            Check(s.NeighbourLine("baker").Contains("ведро") && s.NeighbourLine("gardener").Contains("верёвку"),"спасение");
            s.Contracts["alarm"]=new GuildJob{State=JobState.Active,Deadline=700};
            Check(s.NeighbourLine("baker").Contains("арки") && s.NeighbourLine("gardener").Contains("страже"),"тревога");
        }
    }
}
