using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;
using static LabyrinthOfAncients.Engine.VelisQuarter;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void WatchLink()
    {
        Illustrated(Choice($"Путевые огни   ·   {story.LitCount} из {WatchLight.All.Length}   ·   Окраины и тропы",WatchBook),HudArt.Bell);
    }

    private void WatchBook()
    {
        Sheet("Путевые огни",$"Зажжено {story.LitCount} из {WatchLight.All.Length}. Пометки старого дозора можно собирать в любом порядке. Каждый огонь даёт одну находку и 8 опыта.");
        if(story.LitCount==WatchLight.All.Length)
            Illustrated(Choice("Восьмой огонь   ·   Последняя запись",()=>ReadLeaves("watch.line")),HudArt.Book);
        foreach(var light in WatchLight.All)
        {
            string dest=NextOnFoot(light.Id);
            string state=dest switch
            {
                "door"=>"Сначала к засову",
                "eastgate"=>"Нужен ранг D",
                _ when story.Has(light.Flag)=>"Горит",
                _=>light.Item
            };
            var visit=Choice($"{light.Sign.Title}   ·   {state}\n{light.District}    {light.Sign.X}, {light.Sign.Y}",()=>Approach(dest));
            Illustrated(visit,LightFrame(light,0));
        }
        Choice("К журналу заданий",OpenJournal);
        Back();
    }

    private BitmapSource LightFrame(WatchLight p,int frame)
    {
        bool on=story.Has(p.Flag);
        return Art($"watch/{p.Id}/{on}/{frame}",58,54,a=>a.WayLight(p.Id,on,frame));
    }

    private void AtLight(WatchLight light)
    {
        bool done=story.Has(light.Flag);
        Options.Children.Add(Description(LightFrame(light,0),light.District,done?light.Note:light.Before,true,74));
        if(!done)
        {
            Illustrated(Choice($"{light.Action}   ·   {light.Item} ×1   ·   +8 опыта",()=>{
                if(!story.LightWatch(light)){FinishAction("Подойди к огню со стороны тропы.");return;}
                gameAudio.PlayCue(light.Id is "windharp" or "spyglass"?"resonance":"equip",gain:.64f);
                Sheet(light.Sign.Title+"   ·   Огонь зажжён");
                Options.Children.Add(Description(LightFrame(light,2),light.Source,light.Note,true,74));
                Say($"{light.Item} ×1   ·   Опыт +8   ·   Путевые огни {story.LitCount}/{WatchLight.All.Length}");
                if(story.LitCount==WatchLight.All.Length)
                    Choice("Сложить карту   ·   Восьмой огонь",()=>ReadLeaves("watch.line"));
                WatchLink();
                Back();
            }),HudArt.Bell);
        }
        else
        {
            Choice("Открыть запись   ·   "+light.Source,()=>ReadLeaves(light.Flag));
            WatchLink();
        }
        Back();
    }

    private void OuterLanes(int tick,Func<double,double,double,double,bool> visible,
        Action<double,Action> layer,Action<Building,Action> facade,Action<BitmapSource,int,int> put,
        Action<int,int,int,int> shade,Action<int,int> plant)
    {
        // Reeds follow the same contour as the ground and the collision
        // mask. In particular there is no bank across the road at y=45.
        foreach(int col in new[]{7,15,28,39,49,55,61,79,89,113,126,141,148,159,171,180,187})
        {
            int left=col*Tile;
            int bottom=ValleyCoast.South(left);
            if(visible(left-12,bottom-19,50,45))
            {
                put(Art("reed1",21,20,a=>a.Reeds(false)),left-9,bottom-15);
                if(col%3!=0)put(Art("lily",20,14,a=>a.Lily()),left+13,ValleyCoast.South(left+22)+12);
            }
            if(col<73)continue;
            int top=ValleyCoast.North(left);
            if(visible(left-12,top-30,50,40))
            {
                put(Art("reed0",21,20,a=>a.Reeds(true)),left-10,top-17);
                if(col%3==0)put(Art("lily",20,14,a=>a.Lily()),left+13,ValleyCoast.North(left+22)-24);
            }
        }
        // East of the watch the standard tree pass already reads the terrain.
        foreach(var (x,y) in WatchLight.Trees)if(x<55)plant(x,y);
        foreach(var (x,y,n) in WatchLight.Rails)
            if(visible(x*Tile-8,y*Tile-12,n*Tile,19))
                layer(y,()=>put(Art("fence"+n,n*Tile,18,a=>a.Fence(n)),x*Tile-8,y*Tile-11));
        foreach(var (x,y) in WatchLight.Seats)
            if(visible(x*Tile-8,y*Tile-12,32,18))
                layer(y,()=>put(Art("orchard-seat",32,18,a=>a.OrchardSeat()),x*Tile-8,y*Tile-12));
        foreach(var lamp in WatchLight.All)
        {
            var b=lamp.Footing;
            int x=b.X*Tile,y=b.Front*Tile;
            if(!visible(x-145,y-60,290,148))continue;
            int frame=(tick/2)%4;
            if(lamp.Width>1)
            {
                int scheme=lamp.Id switch{"names"=>1,"dyeworks"=>2,"spyglass" or "windharp"=>3,_=>0};
                put(Art("court/"+scheme,132,64,a=>a.LightCourt(scheme)),x-66,y-9);
                foreach(int dir in new[]{-1,1})
                {
                    var side=lamp.Side(dir);
                    int u=side.X*Tile;
                    put(Art("flowers"+scheme%3,29,17,a=>a.Flowers(scheme%3)),u-14,y+11);
                    if(lamp.Id is "names" or "hives" or "dyeworks")
                    {
                        int variant=lamp.Id=="dyeworks"?frame:0;
                        layer(b.Front,()=>facade(side,()=>put(Art($"side/{lamp.Id}/{dir}/{variant}",52,40,
                            a=>a.SideGarden(lamp.Id,dir,variant)),u-26,y-33)));
                    }
                    else
                    {
                        int phase=(frame+(dir>0?2:0))%4;
                        layer(b.Front,()=>facade(side,()=>put(Art($"crystal/{phase}",30,40,a=>a.PrismGarden(phase)),u-15,y-33)));
                    }
                }
            }
            layer(b.Front+.47,()=>facade(b,()=>{
                shade(x,y+5,lamp.Width==1?10:24,4);
                put(LightFrame(lamp,frame),x-29,y-47);
            }));
        }
    }
}
