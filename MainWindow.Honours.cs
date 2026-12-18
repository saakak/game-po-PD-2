using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void GuildLedger(bool pack)
    {
        Sheet("Гильдия Велиса   ·   Ранг "+story.Badge);
        SheetFrame.MaxWidth=780;
        var goals=story.Merits();
        if(goals.Length==0)
            RankCard(false);
        else
        {
            int met=goals.Count(m=>m.Earned);
            string where=story.Rank==0?"Первый ранг откроет Эйра в жилом квартале.":
                "Вельт подтверждает заслуги в гильдии на Старой площади Велиса.";
            Options.Children.Add(Description(HudArt.Crown,$"Ранг {story.Badge} → {story.NextRank}   ·   {met} из {goals.Length}",where,met==goals.Length));
            foreach(var merit in goals)
                Options.Children.Add(Description(merit.Earned?HudArt.Crown:PlaceBadge(merit.Place),
                    merit.Title,merit.Earned?"Подтверждено":merit.Hint,merit.Earned));
        }

        string whereNext=story.Region=="Дом"?GoalPlace():story.Overseas?"pier":
            story.InChambers ? story.NextSealStep()?.Place??"":
            story.Rank==0?(story.Name=="Друид" && !story.Has("cub.fed")?"home":"mentor"):
            story.MayCertify || story.NextBadge().Ready ? "guild":
            story.Rank==1?GoalPlace():story.Rank>=5 && story.FollowingLetter?story.LetterRoute()?.Place??"":
            story.AfterwordGoal()?.Place??"";
        var options=LocalPlaces().ToArray();
        void Direction(string place,string caption)
        {
            if(options.FirstOrDefault(p=>p.Id==place) is not {} spot)return;
            Illustrated(Choice(caption+"   ·   "+spot.Title,()=>Approach(place)),PlaceBadge(place));
        }
        if(whereNext!="")Direction(whereNext,"К следующей цели");
        if(story.Region=="Долина" && story.Rank>=2 && story.Rank<5)
        {
            foreach(var merit in goals.Where(m=>!m.Earned && m.Place!=whereNext))
            {
                if(merit.Place=="rift" && !story.SeekingSeals || merit.Place=="archive" && story.Investigating)continue;
                Direction(merit.Place,"Посетить");
            }
        }
        if(story.Region=="Долина" && story.Rank>=2 && whereNext!="guild")Direction("guild","К Вельту");
        if(pack)Choice("К карточке героя",OpenPack);
        else Choice("К журналу заданий",OpenJournal);
        Back();
    }
}
