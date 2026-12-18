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
        Sheet(p.Title,repaired?"Мост опущен. Прямой путь свободен.":"Мост поднят. На севере и юге есть обход.");
        if(!repaired)
        {
            Say($"Чтобы опустить мост, одолей стража. {site.Name}   ·   ур. {site.Level}.");
            Illustrated(Choice("К арке   ·   "+site.Name,()=>Approach(site.Id)),HudArt.Skull);
        }
        void Cross(string label,int row)
        {
            int bank=story.X<c?c+2:c-1;
            Illustrated(Choice(label,()=>{CloseSheet();Walk(bank,row,null);}),HudArt.Steps);
        }
        if(repaired)Cross("Прямо через мост",25);
        Cross("По северной тропе",14);
        Cross("По южной тропе",36);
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
