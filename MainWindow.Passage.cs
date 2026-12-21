using System.Windows;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private bool CanProceed=>story.Hall is {} h && (h.Dungeon is {} d?story.DescentProblem(d)==null:!story.NeedsRest);

    private bool OpenPassage(string site,string? noticeText=null)
    {
        if(fight!=null || !story.EnterHall(site))return false;
        PlaceTraveller(Traveller);
        CloseSheet();
        gameAudio.PlayCue("threshold");
        if(noticeText!=null)Tell(noticeText);
        DrawProvince(false);
        return true;
    }

    private void HallAction(Landmark p)
    {
        if(p==Passage.Merchant){WaysideShop();return;}
        if(p==Passage.Back && story.WalkOut())
        {
            PlaceTraveller(Traveller);
            CloseSheet();
            gameAudio.PlayCue("threshold");
            DrawProvince(false);
            return;
        }
        if(p!=Passage.Ahead)return;
        if(story.CrossThreshold() is not {} battle)
        {
            Tell(CanProceed?"Подойди ближе к арке.":"Нужен отдых. Левая арка ведёт на дорогу.");
            return;
        }
        PlaceTraveller(Traveller);
        fight=battle;
        gameAudio.SetBiome(fight.Ambience,fight.IsKeeper);
        gameAudio.PlayCue("threshold");
        CloseSheet();
        DrawFight();
    }
    private void PassageMap()
    {
        if(story.Hall is not {} hall)return;
        Sheet(hall.Title+"   ·   "+hall.Label(story));
        int cost;
        if(hall.Dungeon is {} site)
        {
            cost=story.DescentPrice(site);
            var floor=story.RoomAt(site,hall.Next);
            Options.Children.Add(Description(HudArt.Skull,floor.Name,floor.Hint));
        }
        else
        {
            cost=story.Has("mine.pass")?0:Chronicle.MineCost;
            Say(hall.Next==3?"Впереди Звонарь без имени.":"По рельсам к следам дозора.");
        }
        if(CanProceed)Illustrated(Choice("Войти в зал   →   "+(cost>0?cost+" энергии":"бесплатно"),()=>Approach("hall.in")),HudArt.Steps);
        else Say("Нужен отдых. Уже пройденные залы сохранятся.");
        if(hall.Shop(story))Illustrated(Choice("Лавка Сайры   ·   Еда, ремонт, выкуп",()=>Approach("hall.shop")),HudArt.Coins);
        if(hall.Dungeon is {} path && Treasury.NextLegend(story,path,hall.Next-1)?.Floor==hall.Next)
            LegendPreview(path,true);
        Illustrated(Choice("Обратно к выходу   ←   Прогресс сохранится",()=>Approach("hall.out")),HudArt.Map);
        Back();
    }

    private void WaysideShop(string result="",bool spare=false)
    {
        if(!story.AtPeddler)return;
        Sheet("Сайра",spare?"Скажи, что починить. Верну в сумку, надевать не буду.":result.Length>0?result:"Есть припасы и ремни для починки. А за трофеи заплачу звонкой монетой.");
        string cash=Chronicle.Money(story.Coins);
        foreach(var item in story.Bag.Where(g=>g.Worn!=spare && story.WaysideFee(g)>0).OrderBy(g=>g.Durability))
        {
            int fee=story.WaysideFee(item);
            string label=story.Bag.Count(g=>g.Name==item.Name)>1?GearName(item):item.Name;
            var icon=Outfitting.Profile(item) is {} p?DesignArt(p):ToolArt("basic");
            PriceTag(Choice($"Починить   ·   {label}   ·   {item.Durability} → 12",()=>{
                if(!story.MendOnRoute(item))return;
                gameAudio.PlayCue("forge-2");WaysideShop($"Готово!   {item.Name}   ·   12/12");
            },story.Coins>=fee),fee,icon);
        }
        if(spare)
        {
            Choice("К товарам   ·   "+cash,()=>WaysideShop());
            Conversation(story.InPassage?"hall.shop":"wanderer","Сайра");
            return;
        }
        int count=story.Bag.Count(g=>!g.Worn && story.WaysideFee(g)>0);
        if(count>0)Illustrated(Choice("Ремонт из рюкзака   ·   "+count,()=>WaysideShop(spare:true)),HudArt.Forge);
        if(story.TrophyPurse() is >0 and var sale)
        {
            var offer=story.TrophyStock().ToArray();
            if(offer.Length>1)Illustrated(Choice("Выбрать трофеи",()=>SelectTrophies(true)),HudArt.Chest);
            PriceTag(Choice("Продать все трофеи",()=>{
                if(story.SellOnRoute(offer)){gameAudio.PlayCue("gold");WaysideShop("Держи   ·   +"+Chronicle.Money(sale));}
            }),sale,HudArt.Coins,true);
        }
        foreach(var good in Chronicle.WaysideGoods)
        {
            int restore=Chronicle.Snacks.FirstOrDefault(s=>s.Name==good.Name).Restore;
            string effect=restore>0?"   ·   +"+story.SnackStrength(restore)+" энергии":"";
            PriceTag(Choice($"{good.Name}{effect}   ·   В сумке {story.Get(good.Name)}",()=>{
                if(story.ShopOnRoute(good.Name)){gameAudio.PlayCue("trade");WaysideShop(good.Name+"   ·   Осталось "+Chronicle.Money(story.Coins));}
            },story.Coins>=good.Price),good.Price,StockIcon(good.Name));
        }
        ResumeLink();
        Choice("Уйти   ·   В кошельке "+cash,CloseSheet);
        Conversation(story.InPassage?"hall.shop":"wanderer","Сайра");
    }

    private static Rect PassageOpening(Point at)=>new(at.X-TileSize,at.Y-TileSize*2.5,TileSize*2,TileSize*3);
    private void DrawPassage(DrawingContext dc,bool moving)
    {
        var hall=story.Hall!;
        RenderOptions.SetBitmapScalingMode(Field,BitmapScalingMode.NearestNeighbor);
        var origin=Pixel(Screen(0,0));
        void Put(string key,int w,int h,Action<VelisArt> render,int x,int y)
        {
            var dest=new Rect(origin.X+x*3,origin.Y+y*3,w*3,h*3);
            if(dest.IntersectsWith(new Rect(Viewport.RenderSize)))dc.DrawImage(Art(key,w,h,render),dest);
        }
        var decor=hall.Dungeon?.Rock(hall.Next)??SealRoom.None;
        bool tide=hall.Dungeon?.Climate(hall.Next)==BiomeType.SunkenTemple;
        bool mine=hall.Site==Passage.Mine;
        int phase=(int)(Seconds*6)%4;
        dc.DrawRectangle(Ink(tide?"#102837":decor==SealRoom.Foundry?"#27151D":"#191729"),null,new Rect(Viewport.RenderSize));
        // A single, continuous ledge. Match its visible edge to the tile used
        // by WorldNavigation. Far pillars have no interaction or collision.
        int sceneX=(int)Math.Round((Viewport.ActualWidth/2-origin.X)/3-288-(camera.X-12)*2.5);
        int sceneY=(int)Math.Round((Viewport.ActualHeight/2-origin.Y)/3-144-(camera.Y-6)*2.5);
        if(mine)Put("shaft"+hall.Next,576,288,a=>a.Gallery(hall.Next),sceneX,sceneY);
        else if(tide)
        {
            int depth=1+(hall.Next-1)%3;
            Put("nave/"+depth,576,288,a=>a.TideNave(depth),sceneX,sceneY);
        }
        else Put("vault/"+decor,576,288,a=>a.VaultVista(decor),sceneX,sceneY);
        bool Path(int x,int y)=>Passage.Terrain(x,y)!='#';
        for(int y=2;y<=11;y++)
        for(int x=0;x<=24;x++)
        {
            if(Passage.ArchCell(x,y))continue;
            bool wall=!Path(x,y);
            bool along=Path(x-1,y)||Path(x+1,y);
            if(wall && !along && !Path(x,y-1) && !Path(x,y+1) && !Path(x-1,y+1) && !Path(x+1,y+1) && !Path(x+1,y-1) && !Path(x-1,y-1))continue;
            int k=(x*3+y*7+x*y+x*x+y*y*2)%11,px=x*16-8,py=y*16-8;
            bool pillar=along&&(Path(x,y-1)||Path(x,y+1));
            int mark=(x,y) switch {(2,7)=>-1,(22,4)=>1,(8,7) or (16,6)=>2,_=>0};
            string key=$"corridor/{decor}/{(mark==0?k:0)}/{wall}/{pillar}/{mark}";
            Put(key,16,16,a=>a.PassageTile(decor,k,wall,pillar,mark),px,py);
        }
        foreach(var d in new[]{Passage.Back,Passage.Ahead})
        {
            bool back=d==Passage.Back,open=back || CanProceed;
            Put($"hall-portal/{decor}/{open}/{back}",48,32,a=>a.PassageArch(decor,open,back),
                d.X*16-24,d.Y*16-40);
            if(open)Lamp(dc,Screen(d.X,d.Y-1.08),47+phase*2,back);
        }
        foreach(var (x,y) in new[]{(4,6),(7,3),(10,4),(14,4),(17,3),(20,3)})
        {
            Put("brazier"+phase,16,22,a=>a.Torch(phase),x*16-8,y*16-12);
            Lamp(dc,Screen(x,y),87+phase*4,tide);
        }
        var layers=new List<(double Depth,Action Draw)>();
        if(hall.Shop(story))WaysideStall(dc,layers,phase);
        Travellers(dc,moving,(y,draw)=>layers.Add((y,draw)));
        foreach(var layer in layers.OrderBy(s=>s.Depth))layer.Draw();
    }

    private void WaysideStall(DrawingContext dc,List<(double Depth,Action Draw)> layers,int phase)
    {
        var pos=Pixel(Screen(Passage.Merchant.X,Passage.Merchant.Y));
        layers.Add((Passage.Merchant.Y,()=>{
            dc.DrawImage(Art("saira-table",50,40,a=>a.Stall(false,true)),new Rect(pos.X-75,pos.Y-126,150,120));
            Lamp(dc,pos-new Vector(55,43),83+phase*3);
            dc.DrawImage(Art("hall.shop0/0",32,25,a=>a.CampaignActor("hall.shop",0,0)),new Rect(pos.X-45,pos.Y-58,96,75));
        }));
    }
}
