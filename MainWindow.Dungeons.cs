using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void PaintEntrance(DrawingContext dc,RoadDungeon site,int frame,Action<BitmapSource,int,int> put)
    {
        var door=site.Door;
        bool veil=ObscuresTraveller(door.X,door.Y-.55,site.Tower?6.6:3.3,site.Tower?2.45:1.75);
        if(veil)dc.PushOpacity(.42);
        bool done=story.Completed(site);
        if(site.Tower)
        {
            int lamps=story.DepthOf(site);
            put(Art($"spire/{lamps}/{frame}",67,102,a=>a.Watchfire(lamps,frame)),
                door.X*VelisQuarter.Tile-33,door.Y*VelisQuarter.Tile-95);
        }
        else put(Art($"stairs/{site.Id}/{frame}/{done}",51,56,a=>a.DescentDoor(site.Stone,frame,done)),
            door.X*VelisQuarter.Tile-25,door.Y*VelisQuarter.Tile-49);
        if(veil)dc.Pop();
    }

    private void ReturnForHelp(string reason)
    {
        Say(reason);
        if(!story.Has("awake"))
        {
            if(story.Overseas)Choice("К шхуне в Тарву",()=>Approach("pier"));
            else Choice("К наставнице в Велисе",()=>Approach("mentor"));
            return;
        }
        if(story.Overseas)
            Illustrated(Choice("К ночлегу   ·   Дом моряков, бесплатно",()=>Approach("bunk")),HudArt.House);
        else if(story.Coins>=Chronicle.InnPrice)
            Illustrated(Choice($"К ночлегу   ·   Тарва, {Chronicle.InnPrice} м.",()=>Approach("inn")),HudArt.House);
        else Illustrated(Choice("К ночлегу   ·   Дом в Велисе, бесплатно",()=>Approach("home")),HudArt.House);
    }

    private void LegendPreview(RoadDungeon site,bool detail)
    {
        if(Treasury.NextLegend(story,site,story.DepthOf(site)) is not {} reward)return;
        var item=Outfitting.Find(reward.Id)!;
        string where=site.Tower?$"Этаж {reward.Floor}":$"Финал · шанс 1 из {Treasury.LegendOdds}";
        var hint=Description(ToolArt(item.Id),item.Title+"   ·   "+where,detail?item.Extra:"",size:detail?42:30);
        hint.ToolTip=item.Extra;
        Options.Children.Add(hint);
    }

    private void AtDungeon(RoadDungeon site)
    {
        story.Flags.Add("map."+site.Id);
        Sheet(site.Name);
        int n=story.DepthOf(site);
        int size=story.RoomCount(site);
        if(story.Completed(site))
        {
            Say("Страж повержен. Все проходы свободны.");
            Say(site.Note);
            Back();return;
        }
        var next=story.RoomAt(site,n+1);
        var guards=GuardPlan.Team(site.Id,n+1,0,SealRoom.None,EncounterId.None,story.Difficulty);
        int count=1+guards.Count(g=>g.Arrival==0),extras=guards.Count(g=>g.Arrival>0);
        string warning=extras>0?"   +"+extras+" из арки":"";
        Say($"{next.Name}   ·   Врагов {count}{warning}   ·   Рек. ур. {site.Level}");
        Say(next.Hint);
        if(Byways.IsLock(site.Id))Say("За победу откроется прямой мост через реку.");
        if(site.Tower)
        {
            Say(site.Warning);
            if(story.Name=="Друид")Say("За новый огонь Морош вернёт половину здоровья. Каждые 5 этажей дают ему ещё 6 к максимуму.");
        }
        int cost=story.DescentPrice(site);
        if(story.DescentProblem(site) is {} problem)ReturnForHelp(problem);
        else Illustrated(Choice($"Пройти в коридор   ·   {(site.Tower?"Этаж":"Зал")} {n+1} из {size}   ·   {cost} энергии",()=>{
            if(!OpenPassage(site.Id))FinishAction("Подойди к арке со стороны дороги.");
        }),HudArt.Steps);
        LegendPreview(site,false);
        Choice("О пути и наградах",()=>{
            Sheet(site.Name,site.Road);
            Say(site.Warning);
            Say($"Энергия {story.Energy}/{story.MaxEnergy}   ·   Весь путь {cost}. Повторный вход бесплатный.");
            LegendPreview(site,true);
            Say(site.Tower?"Легендарное оружие ждёт за вратами этажей 10, 20, 25 и 30. У Сайры можно починить вещи.":
                $"В каждом зале есть сундук. Финал   ·   {Outfitting.Find(site.Relic)!.Title} и +1 к репутации.");
            Choice("К арке",()=>Visit(site.Door));
            Back();
        });
        Back();
    }

    private void DungeonLanding(CaveEncounter previous)
    {
        var site=previous.Dungeon!;
        int n=story.DepthOf(site);
        string paid=$"+{Chronicle.Money(previous.GateMoney)}   ·   Опыт +{previous.GateXp}";
        string? legend=previous.Prize is {} key?Outfitting.Find(key)?.Title:null;
        if(!story.Completed(site))
        {
            string label=legend!=null?"Легендарный предмет   ·   "+legend:$"{(site.Tower?"Этаж":"Зал")} {n} пройден";
            if(story.Name=="Друид" && site.Tower)label+="   ·   Морош "+story.BearHp+"/"+story.BearMax;
            if(OpenPassage(site.Id,label+"   ·   "+paid))
            {
                if(legend!=null)gameAudio.PlayCue("gold");
                return;
            }
            Tell("Проход сохранён. Вернись к арке, чтобы продолжить.");
            return;
        }
        Sheet(site.Name+"   ·   Пройдено");
        CurrencyCard(previous.Leader.Name+" повержен",previous.GateMoney,$"Опыт +{previous.GateXp}   ·   Репутация +1",true);
        Say(site.Note);
        if(legend!=null)Options.Children.Add(Description(ToolArt(previous.Prize!),legend,Legend.Rule(previous.Prize!)+"   ·   В сумке I"));
        if(!site.Tower && Outfitting.Find(site.Relic) is {} relic)
            Options.Children.Add(Description(DesignArt(relic),relic.Title,"Реликвия   ·   В сумке I"));
        TrophyReceipt(Treasury.BossBundle(site,n));
        if(story.JoinedBellNotes)Choice("Сверить три записи из подземелий",()=>ReadLeaves("vault.chime"));
        gameAudio.PlayCue("gold");
        Choice(story.Overseas?"Выйти в Лиор":"Выйти на дорогу",CloseSheet);
    }

    private void TakeDungeonChest()
    {
        if(fight is not {Dungeon:not null} f || !story.TakeDungeonChest(f))return;
        if(InClearedWalk(f))turnMotion=null;
        gameAudio.PlayCue("chest");
        SaveJourney();
        DrawFight();
    }

    private bool AimClearedRoom(GridPosition cell)
    {
        if(fight is not {Won:true} f)return false;
        if(f.Dungeon!=null && f.Grid.Room.Chest==cell)
        {
            if(f.State.ChestTaken){StatusLine.Text="Сундук уже пуст. Иди к вратам.";return true;}
            if(f.CanLoot){TakeDungeonChest();return true;}
        }
        if(cell==f.Grid.Room.Exit && f.CanExit){LeaveFight();return true;}
        var path=f.ClearedRoute(cell);
        if(path.Count==0)
        {
            if(cell!=f.Player)StatusLine.Text="Не удаётся подойти";
            return true;
        }
        var origin=TurnOrigin.Capture(f);
        ResolveAction(f.Select(path[^1]),origin);
        return true;
    }
}
