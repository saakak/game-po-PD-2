using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private enum Pocket { Все, Вещи, Запас, Сырьё, Трофеи, Задачи }
    private sealed record PackEntry(string Key,Pocket Group,string Name,ImageSource Icon,string Hint,
        int Count=1,GearQuality Grade=GearQuality.Common,bool Worn=false,
        string Action="",Func<bool>? Use=null,Gear? Piece=null,string Sound="equip");
    private static string ShadeOf(GearQuality grade)=>grade switch
    {
        GearQuality.Rare=>"#76C8FF",GearQuality.Epic=>"#CA9CFF",GearQuality.Legendary=>"#FFBD54",_=>"#ABBCCD"
    };
    private static string QualityName(GearQuality grade)=>grade switch
    {
        GearQuality.Rare=>"Редкий",GearQuality.Epic=>"Эпический",GearQuality.Legendary=>"Легендарный",_=>"Обычный"
    };
    private ImageSource StockIcon(string id)=>Art("stock/"+id,24,24,a=>a.Stock(id));
    private IEnumerable<PackEntry> PackEntries()
    {
        bool change=fight==null;
        foreach(var item in story.Bag.Where(Outfitting.Wearable).Reverse())
        {
            var icon=Outfitting.Profile(item) is {} plan?DesignArt(plan):
                item.Slot==Chronicle.WeaponSlot?ToolArt("basic"):GearIcon(item.Slot);
            bool worn=item.Worn;
            bool usable=change && (worn || item.Durability>0) && !story.WouldLoseLastHp(item);
            yield return new(item.Id.ToString(),Pocket.Вещи,item.Name,icon,GearEffect(item),Grade:item.Quality,
                Worn:worn,Action:usable?worn?"Снять":"Надеть":"",Use:usable?()=>worn?story.Unequip(item):story.Equip(item):null,Piece:item);
        }
        yield return new("base",Pocket.Вещи,story.StarterName,ToolArt("starter"),
            "Базовая атака. Не ломается. Улучшения недоступны.",Worn:story.UsingStarter);
        if(story.Service is {} order)
            yield return new("service",Pocket.Задачи,order.Name,HudArt.Chest,"Оплачено. Ящик Лиана в Тарве.",Grade:order.Quality);
        foreach(var food in Chronicle.Snacks.Where(t=>story.Get(t.Name)>0))
        {
            bool usable=change && story.Energy<story.MaxEnergy;
            var icon=food.Name is NorthBank.Bun or NorthBank.FishPie?SnackIcon(food.Name):
                food.Name==Chronicle.Tonic?ProductBadge(food.Name):StockIcon(food.Name);
            string hint=$"+{story.SnackStrength(food.Restore)} энергии";
            if(story.Energy>=story.MaxEnergy)hint+="   ·   Силы полны";
            if(story.Has("spent"))hint+="\nУсталость снимает сон.";
            bool drink=food.Name is Chronicle.Tonic or "Настой звездолиста";
            yield return new(food.Name,Pocket.Запас,food.Name,icon,hint,story.Get(food.Name),
                Action:usable?drink?"Выпить":"Съесть":"",Use:usable?()=>story.Eat(food.Name):null,Sound:"heal");
        }
        foreach(var recipe in Chronicle.BenchRecipes)
        {
            string item=recipe.Product;
            bool prepared=story.Has("ready."+item);
            if(item==Chronicle.Tonic || story.Get(item)<=0 && !prepared)continue;
            string label="",effect=recipe.Effect;
            Func<bool>? use=null;
            if(item==Chronicle.RepairKit)
            {
                var target=story.Bag.Where(g=>g.Durability<12 && g.Slot is Chronicle.WeaponSlot or Chronicle.CoatSlot)
                    .OrderByDescending(g=>g.Worn).ThenBy(g=>g.Durability).FirstOrDefault();
                if(target!=null && change)
                {
                    effect=$"{target.Name}\nПрочность  {target.Durability} → {Math.Min(12,target.Durability+6)}";
                    label="Применить ремкомплект";
                    use=()=>story.MendOnRoad(target);
                }
            }
            else if(prepared)effect="Готово к бою. "+effect;
            else if(!recipe.Unique && change)
            {
                label=item==Chronicle.Spring?"Установить":"Выпить";
                use=()=>story.PrepareForFight(item);
            }
            yield return new(item,Pocket.Запас,item,ProductBadge(item),effect,story.Get(item),GearQuality.Rare,
                prepared || recipe.Unique,label,use,Sound:item==Chronicle.RepairKit?"forge-2":item==Chronicle.Spring?"equip":"heal");
        }
        foreach(var pack in story.Bag.Where(g=>g.Slot!="Заказ" && !Outfitting.Wearable(g)))
            yield return new(pack.Id.ToString(),Pocket.Сырьё,pack.Name,HudArt.Chest,pack.Label);
        foreach(var key in new[]{"Железо","Уголь"}.Where(s=>story.Get(s)>0))
            yield return new(key,Pocket.Сырьё,key,StockIcon(key),"Ковка и закалка у Торна.",story.Get(key));
        foreach(var g in Chronicle.Goods.Where(t=>story.Get(t.Name)>0 && !Chronicle.Snacks.Any(s=>s.Name==t.Name)))
        {
            if(Chronicle.TrophyForSale(g))
            {
                yield return new(g.Name,Pocket.Трофеи,g.Name,StockIcon(g.Name),g.Use,story.Get(g.Name),StockGrade(g));
                continue;
            }
            string use=g.Name==Chronicle.Starleaf
                ?$"Свежие ×{story.FreshLeaves}   ·   Сушёные ×{story.Get(g.Name)-story.FreshLeaves}\nДля чернил нужен один свежий. Для настоев и рун подойдут любые."
                :g.Use;
            yield return new(g.Name,Pocket.Сырьё,g.Name,StockIcon(g.Name),use,story.Get(g.Name),
                StockGrade(g));
        }
        foreach(var s in Chronicle.IslandStock.Where(g=>g.Name!="Лимонник" && story.Get(g.Name)>0))
            yield return new(s.Name,Pocket.Сырьё,s.Name,StockIcon(s.Name),s.Purpose,story.Get(s.Name),GearQuality.Rare);
        var orders=new List<string>();
        if(story.OnJob("letter"))orders.Add(story.StepOf("letter")==0?"Лекарство Веси   ·   Эйре":"Узел Эйры   ·   Доска Тарвы");
        if(story.StepOf("search")==2)orders.Add("Записка Тессы   ·   Доска Тарвы");
        if(story.Has("lens") && !story.Has("beacon")) orders.Add("Янтарное стекло   ·   Западный створ Тарвы");
        if(story.Has("chart.taken") && !story.Has("chart.paid"))orders.Add($"Оттиски {story.Readings}/2   ·   Ильте в Синюю гавань");
        if(story.Has("watch.badge") && !story.Has("watch.paid"))orders.Add("Жетон пропавшего дозора   ·   Вельту");
        if(story.Get("Заготовка Леты")>0)orders.Add("Заготовка Леты   ·   Кузница Торна");
        if(story.OrderBlade!=null)orders.Add("Клинок Леты   ·   Передать в архив");
        if(story.Has("parcel.taken") && !story.Has("parcel.paid"))
            orders.Add(story.Has("parcel.signed")?"Расписка Торна   ·   Почта Тарвы":"Посылка для Торна   ·   Кузница Велиса");
        if(story.Hired)orders.Add($"Наёмный конь   ·   На трактах ещё {story.Get("mount")-story.Minutes} мин.");
        if(story.Has("seal.stone") && !story.Has("lift.open"))orders.Add("Ключ Этта   ·   Нижняя клеть в Кристальной штольне");
        foreach(string text in orders)
        {
            var parts=text.Split('·',2,StringSplitOptions.TrimEntries);
            var icon=text.StartsWith("Клинок")?ToolArt("leta"):text.StartsWith("Жетон")?HudArt.Crown:HudArt.Order;
            yield return new(text,Pocket.Задачи,parts[0],icon,parts.ElementAtOrDefault(1)??"");
        }
        if(story.Has("bell.restored"))yield return new("bell",Pocket.Задачи,"Малый колокол",HudArt.Bell,story.SealStatus);
        else if(story.Has("bell.fragment"))yield return new("bell",Pocket.Задачи,"Осколок колокола",HudArt.Bell,"Сохраняет голоса дозора");
    }
}
