using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

internal sealed partial class VelisArt
{
    internal void Stock(string item)
    {
        void Gem(int x,int y,int dark,int mid,int glint)
        {
            for(int i=-7;i<=7;i++)
            {
                int r=5-Math.Abs(i)*2/3;
                Bar(x-r,y+i,2*r+1,1,Ink);
                Bar(x-r+1,y+i,r,1,mid);Bar(x+1,y+i,r-1,1,dark);
            }
            Bar(x-1,y-4,2,7,glint);Bar(x+1,y-2,1,4,mid);
            Bar(x-3,y-2,5,1,0xfffbea);
        }
        void Fruit(int x,int y,int baseColor,int light)
        {
            Oval(x,y,4,4,Ink);Oval(x,y,3,3,baseColor);Oval(x-1,y-1,2,1,light);Bar(x-2,y-2,2,1,Cream);
        }
        int trophy=Treasury.Index(item);
        if(trophy>=0){Trophy(trophy);return;}
        switch(item)
        {
            case "Спелые ягоды":case "Ягоды":
                Ray(7,4,7,6,Deep,2);Oval(9,5,4,2,Leaf);Oval(16,6,3,2,Lime);
                int berry=item=="Ягоды"?0x8263b5:0xb42d50;
                int shine=item=="Ягоды"?0xbb92ff:0xff694e;
                Fruit(8,11,berry,shine);Fruit(16,11,berry,shine);Fruit(12,17,berry,shine);break;
            case "Вяленые груши":case "Лимонник":
                Ray(12,8,2,-6,Oak,2);Oval(8,5,3,2,Leaf);Oval(9,4,2,1,Lime);
                Oval(12,11,5,5,Ink);Oval(12,15,7,6,Ink);Oval(12,11,4,4,Honey);
                Oval(12,15,6,5,Honey);Oval(10,14,4,4,item=="Лимонник"?0xf0f768:Sun);Bar(8,12,2,3,Cream);
                break;
            case "Звездолист":
                Ray(5,20,12,-16,Deep,3);
                foreach(var (x,y) in new[]{(10,6),(15,12),(6,11),(11,17)}){Oval(x,y,4,3,Deep);Oval(x,y-1,3,2,Leaf);Bar(x-1,y-2,3,1,Lime);}
                Bar(16,2,2,10,0xafffe7);Bar(12,6,10,2,0xafffe7);Box(15,5,4,4,0xffffff,Lime);break;
            case "Черничный мёд":case "Настой звездолиста":
                Box(8,2,8,9,Oak);Box(7,6,10,6,0xbdebf5);
                Oval(12,14,8,8,Ink);Oval(12,14,7,7,0xc1ebf2);
                Oval(12,15,6,5,item=="Черничный мёд"?0xe27a29:Leaf);
                Bar(7,11,10,2,item=="Черничный мёд"?Honey:Lime);
                Bar(7,10,2,5,0xffffff);Bar(6,7,12,2,Cream);break;
            case "Железо":case "Медный лом":
                int metal=item=="Железо"?0xa8c1d9:Oak;
                for(int i=0;i<8;i++){int x=4+(7-i)/2;Bar(x,9+i,15,1,Ink);if(i>0 && i<7)Bar(x+1,9+i,13,1,i<3?Cream:metal);}
                Bar(5,16,15,3,Ink);Bar(6,16,12,2,item=="Железо"?0x5d748b:Wood);
                Bar(10,7,2,6,0xfff9d8);Bar(8,9,6,2,0xfff9d8);break;
            case "Уголь":case "Тёплый шлак":case "Перегной":
                int rock=item=="Перегной"?Wood:0x343448;
                foreach(var (x,y) in new[]{(13,10),(7,15),(16,16)})
                {
                    Oval(x,y,5,5,0x291e34);Box(x-4,y-4,8,8,rock);
                    Bar(x-3,y-3,6,2,item=="Тёплый шлак"?Sun:item=="Уголь"?0x646784:Oak);
                    Bar(x-3,y-1,2,2,item=="Тёплый шлак"?Honey:Stone);
                }
                break;
            case "Полотно":case "Кожа":case "Парусная нить":
                int fabric=item=="Кожа"?Oak:item=="Полотно"?0xf0d4ac:0x7cc9d7;
                Box(5,5,14,15,fabric);Box(4,4,16,4,fabric);Box(4,16,16,4,fabric);
                Bar(6,8,2,8,Cream);Bar(11,5,3,14,Wood);Bar(12,6,1,12,Honey);Ray(4,15,14,-6,Wood,2);break;
            case "Семена":
                foreach(var (x,y) in new[]{(6,9),(14,6),(15,14),(8,17)}){Oval(x,y,3,4,Oak);Oval(x,y,2,3,Honey);Bar(x-1,y-2,1,3,Cream);}
                break;
            case "Волчий клык":
                for(int i=0;i<17;i++){int r=5-i/4;int x=15-i*i/32;Bar(x-r,i+4,2*r+1,1,Ink);Bar(x-r+1,i+4,r*2-1,1,Cream);}
                Box(9,3,13,5,Oak);Bar(10,5,10,1,Honey);break;
            case NorthBank.Perch:
                Ray(3,8,4,9,0x4ea2a4,2);Ray(6,10,-3,8,0x64cea6,2);Oval(14,12,8,5,Deep);Oval(14,12,7,4,0x70c7b9);
                Bar(9,14,9,2,Cream);Bar(17,10,2,2,Ink);Bar(12,7,4,2,Sun);break;
            case "Осколок нимба":case "Бронзовая бляха":
                Oval(12,12,9,9,Ink);Oval(12,12,8,8,Honey);Oval(12,12,6,6,Oak);Bar(11,6,2,12,Cream);Bar(6,11,12,2,Cream);
                if(item=="Осколок нимба")Oval(12,12,5,5,0x547ac3);break;
            case "Шелуха кварца":
                // Spent crystal flakes have broken, hollow faces. Whole
                // quartz is a single blue gem and is kept for crafting.
                foreach(var (x,y) in new[]{(5,11),(12,5),(14,14)})
                {
                    Ray(x+3,y-2,-4,9,Ink,3);Ray(x+4,y-2,1,7,Ink,3);
                    Ray(x,y+7,5,-2,Ink,3);
                    Ray(x+3,y-1,-3,7,0x927ac1,2);Ray(x+3,y,1,5,0xc0b3e8,1);
                    Ray(x+1,y+5,3,-1,0x594a90,2);
                    Bar(x+2,y,2,2,0xf4eeff);
                }
                break;
            case "Кварц":Gem(12,12,0x226fa0,0x52d4da,0xb9ffff);break;
            case "Янтарь":Gem(12,12,Brick,Sun,Cream);break;
            case "Перламутр":Gem(12,12,0x765787,0xe29bc7,0xffffed);break;
            case "Лунная соль":Gem(12,10,0x7197bf,0xc4e4fa,0xffffff);Gem(7,14,0x546799,0x99c0e0,Cream);break;
            default:Gem(12,12,0x226fa0,0x52d4da,0xb9ffff);break;
        }
    }
}
