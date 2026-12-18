using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private ImageSource ProductBadge(string name)=>Art("product/"+name,32,32,a=>a.TradeProduct(name));
    private ImageSource TradeBadge(string name)=>name switch
    {
        Chronicle.Alchemist=>ProductBadge(Chronicle.Tonic),
        Chronicle.Mechanic=>ProductBadge(Chronicle.RepairKit),
        Chronicle.Runecrafter=>HudArt.Rune,
        _=>HudArt.Forge
    };

    private void TradeBook()
    {
        Sheet("Книга мастеров   ·   "+story.Trade);
        SheetFrame.MaxWidth=780;
        Say("Профессия не зависит от героя. Сначала пройди урок Торна. Другие ремёсла откроются после сдачи «Клинка Леты» и подтверждения ранга D у Вельта.");
        Say($"Очки ремесла   ·   свободно {story.CraftPoints}, вложено {story.Investment-story.CraftPoints}. При смене останется {story.Investment/2}. Вещи, лицензии и боевые приёмы сохранятся.");
        void MentorLink(string name,string place,string id,string specialty)
        {
            bool current=story.Trade==name;
            int price=story.TradeCost(name);
            string fee=price==0?"Без взноса":$"Лицензия {Chronicle.Money(price)}";
            string note=current?"Твоя профессия":name==Chronicle.SmithName?"У Эйры должен быть пройден урок":fee;
            bool canWalk=story.Region is "Дом" or "Долина";
            if(story.Region=="Дом")note+="   ·   Сначала на улицу";
            else if(story.Region=="Долина" && id=="tutor" && story.Rank<2)note+="   ·   До ворот Ирдена";
            else if(!canWalk)note+="   ·   Вернись в долину";
            else if(id!="forge" && !story.Has("door") && story.X<56)note+="   ·   Сначала к заставе";
            var b=Illustrated(Choice(name+"   ·   "+place+"\n"+specialty+"\n"+note,
                ()=>Approach(NextOnFoot(id)),canWalk),TradeBadge(name));
            if(current){b.Background=Ink("#183E3E");b.BorderBrush=Ink("#74CFB2");}
        }
        MentorLink(Chronicle.SmithName,"Велис, Торн","forge","Выковать оружие и броню, закалить клинок.");
        MentorLink(Chronicle.Alchemist,"Тарва, Мира   ·   08:00–18:00","grocer","Смешивать тоники и живицу. Сделать янтарную флягу.");
        MentorLink(Chronicle.Mechanic,"Тарва, Лиан   ·   08:00–18:00","atelier","Собирать ремкомплекты, ловить шипы пружиной, улучшить седло.");
        MentorLink(Chronicle.Runecrafter,"Ирден, Сена","tutor","Чертить руны на оружии и создавать талисманы.");
        Back();
    }

}
