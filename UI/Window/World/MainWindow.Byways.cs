using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void ReadFord(Landmark p)
    {
        int c=Byways.ForPost(p.Id);
        bool repaired=Byways.Open(story,c);
        var site=Byways.Lock(story,c);
        bool paths=Byways.Footpaths(story,c);
        var coast=Byways.Coast(c);
        Sheet(p.Title,repaired?"Прямой мост открыт.":paths?"Мост поднят. Выбери обход.":"Буря сорвала мостки. На юге цела дамба.");
        if(!repaired)
        {
            if(!paths)Say("Пройди по дамбе, чтобы зажечь маяк и открыть мостки.");
            Say("Победа над стражем откроет прямой мост.");
        }
        void Cross(string label,int row)
        {
            int bank=story.X<c?c+2:c-1;
            Illustrated(Choice(label,()=>WalkToPin(bank,row,row==Byways.CoastCross?"Дамба":"Переправа")),HudArt.Steps);
        }
        if(repaired)Cross("Прямо через мост",25);
        if(paths)
        {
            Cross("По северной тропе",14);
            Cross("По южной тропе",36);
        }
        Cross("Через дамбу   ·   "+coast.Beacon.Title,Byways.CoastCross);
        if(!repaired)Illustrated(Choice($"К арке   ·   {site.Name}   ·   ур. {site.Level}",()=>Approach(site.Id)),HudArt.Skull);
        Back();
    }

    private void SignalLit(CoastTrail coast,bool alreadyOpen)
    {
        gameAudio.PlayCue("resonance",gain:.75f);
        Tell(coast.Beacon.Title+(alreadyOpen?"   ·   огонь зажжён":"   ·   два коротких пути открыты"));
        SaveJourney();
    }

    private void ReadSignal(CoastTrail coast)
    {
        bool paths=Byways.Footpaths(story,coast.Channel);
        if(coast.Light(story))SignalLit(coast,paths);
        Sheet(coast.Beacon.Title,"Мостки вверх по реке открыты.");
        if(!coast.Looted(story))
            Illustrated(Choice("На поиски груза   ·   "+coast.Cargo.Title,()=>Approach(coast.Cargo.Id)),HudArt.Chest);
        Illustrated(Choice("К рынку Тарвы",()=>Approach("exchange")),HudArt.Coins);
        var fork=Byways.Posts.Single(p=>Byways.ForPost(p.Id)==coast.Channel);
        Illustrated(Choice("К указателю у моста",()=>Approach(fork.Id)),HudArt.Steps);
        Back();
    }

    private void InspectCargo(CoastTrail coast)
    {
        Sheet(coast.Cargo.Title,"Сохранился один свёрток. Выбери, что забрать.");
        foreach(string item in new[]{coast.First,coast.Second})
            Illustrated(Choice("Забрать   ·   "+item,()=>{
                if(!coast.Take(story,item)){FinishAction("Груз недоступен.");return;}
                gameAudio.PlayCue("chest");
                FinishAction(item+"   +1   ·   В сумке");
            }),HudArt.Chest);
        Back();
    }
}

internal sealed partial class VelisArt
{
    // A one-tile footbridge and a three-tile carriage bridge share the
    // same abutments. Only the raised version leaves open water in the middle.
    internal void SwingSpan(bool carriage,bool lowered)
    {
        int far=h-4;
        if(lowered)
        {
            Bar(1,4,w-2,far-2,Ink);
            for(int i=1;i<w-1;i+=5)
            {
                Bar(i,5,4,far-4,i%2==0?Oak:0xcd854e);
                Bar(i,5,1,far-4,Honey);
                Bar(i+1,7,1,1,Wood);Bar(i+1,far-2,1,1,Wood);
            }
            if(carriage)foreach(int y in new[]{14,far-9})Bar(1,y,w-2,2,Wood);
            foreach(int y in new[]{3,far})
            {
                Bar(1,y,w-2,3,Ink);Bar(2,y+1,w-4,1,Honey);
            }
        }
        foreach(int sx in new[]{0,w-7})
        {
            if(!lowered)
            {
                Box(sx+1,3,5,far,Oak);
                for(int y=4;y<far;y+=5)Bar(sx+2,y,3,2,Honey);
                for(int y=7;y<far-2;y+=8)Bar(sx+2,y,3,4,Brick);
            }
            foreach(int sy in new[]{0,far-4})
            {
                Box(sx,sy,7,8,Wood);Bar(sx+1,sy+1,5,2,Honey);
                Bar(sx+2,sy+4,3,2,lowered?0x74e1bc:Sun);
            }
        }
    }

    // Both lamps sit one tile behind their landing. Copper has a
    // terracotta cap, the eastern tower a quartz lens and blue-green slate.
    internal void CoastLamp(bool west,bool lit,int frame)
    {
        int dark=west?Brick:0x264f58,mid=west?Roof:0x2d8077,light=west?Sun:0x79dabe;
        int shimmer=lit?frame:0;
        Box(5,41,20,7,0x806970);Bar(6,42,18,2,0xd7b899);
        for(int y=0;y<21;y++)
        {
            int dx=5+y/6,level=y/5;
            Bar(15-dx,22+y,2*dx+1,1,Ink);
            Bar(16-dx,22+y,2*dx-1,1,level%2==0?0xc2a180:mid);
            Bar(16-dx,22+y,2,1,level%2==0?Cream:light);
            Bar(13+dx,22+y,2,1,level%2==0?Stone:dark);
        }
        Box(12,35,7,8,Wood);Bar(14,34,3,7,Ink);Bar(16,39,1,1,Honey);
        Box(6,19,19,5,dark);Bar(7,20,17,1,Honey);
        Box(8,9,15,11,lit?light:0x485261);
        if(lit)
        {
            Bar(12+shimmer%2,11,6,7,west?0xffd74c:0xb1ffff);
            Bar(14,13-shimmer%2,3,5,0xfffee1);
            foreach(int x in new[]{2,24})Bar(x,13+shimmer%2,4,2,light);
            Bar(3+shimmer,18-shimmer,1,1,Cream);Bar(26,11-shimmer,1,1,Cream);
        }
        for(int i=0;i<2;i++)Bar(10+9*i,10,2,9,Wood);
        Bar(5,8,21,3,Ink);
        for(int i=0;i<6;i++)
        {
            Bar(6+i,8-i,19-2*i,1,dark);Bar(7+i,8-i,13-i,1,mid);Bar(7+i,8-i,4,1,light);
        }
        Bar(14,0,3,4,Ink);Bar(14,1,3,2,Honey);
    }

    internal void StrandedCargo(bool west,bool taken)
    {
        // Open lid and loose boards stay in place after collecting the bundle.
        int rim=west?0xba623a:0x40746d;
        Ray(1,17,25,3,Ink,2);Ray(1,16,24,3,Oak,2);Ray(23,18,6,-5,Wood,2);
        Box(4,taken?0:4,22,10,Wood);
        Bar(5,taken?1:5,20,3,taken?Ink:rim);
        if(!taken)Bar(6,5,18,1,Honey);
        Box(4,10,22,9,Oak);Bar(5,10,20,2,taken?Ink:Honey);
        Bar(5,16,20,1,Wood);
        foreach(int x in new[]{6,21})
        {
            Box(x,taken?2:5,3,taken?8:6,Honey);
            Box(x,11,3,7,Stone);
        }
        if(!taken){Box(12,9,6,6,Honey);Bar(14,11,2,2,Ink);Bar(27,4,3,1,Cream);Bar(28,3,1,3,Cream);}
    }

    internal void ForkSign(bool open)
    {
        Box(10,4,5,24,Wood);
        Bar(11,5,1,21,Honey);
        Box(2,3,21,15,Oak);Bar(3,4,19,2,Honey);
        int color=open?0x8bf5c0:Cream;
        if(open)
        {
            Bar(6,10,12,2,color);
            for(int i=0;i<4;i++){Bar(15+i,7+i,2,2,color);Bar(15+i,13-i,2,2,color);}
        }
        else
        {
            for(int i=0;i<4;i++)
            {
                Bar(7-i,7+i,2+2*i,1,color);
                Bar(16-i,15-i,2+2*i,1,color);
            }
            Bar(7,11,2,4,color);Bar(16,7,2,5,color);
        }
        Bar(8,28,10,1,Deep);
    }
}
