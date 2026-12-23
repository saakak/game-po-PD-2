using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private static ImageSource GearIcon(string slot) => slot switch
    {
        Chronicle.CoatSlot=>HudArt.Armour,Chronicle.CharmSlot=>HudArt.Bell,_=>HudArt.Sword
    };

    private ImageSource DesignArt(Blueprint plan)=>plan.Slot==Chronicle.WeaponSlot?ToolArt(plan.Id):EquipmentPattern(plan);

    private static string GearName(Gear piece) => piece.Name+"   ·   №"+piece.Id.ToString("N")[..5];
    private static string GearEffect(Gear piece)
    {
        string benefits=Outfitting.Profile(piece)?.Effects() ?? $"Урон +{piece.Power}";
        if(piece.Slot==Chronicle.WeaponSlot && Outfitting.Profile(piece) is {} p && piece.Power!=p.Power)
            benefits=benefits.Replace($"Урон +{p.Power}",$"Урон +{piece.Power}");
        if(piece.Lining>0)benefits+=$"   ·   Подкладка +{3*piece.Lining} здоровья";
        if(piece.Rune>0)benefits+=piece.Slot switch
        {
            Chronicle.CoatSlot=>$"   ·   Вязь +{2*piece.Rune} здоровья",
            Chronicle.CharmSlot=>$"   ·   Вязь +{3*piece.Rune} энергии",
            _=>$"   ·   Руна +{piece.Rune}"
        };
        if(piece.Slot!=Chronicle.CharmSlot)benefits+=$"   ·   Прочность {piece.Durability}/12";
        return piece.Durability<=0?"Бонусы отключены. Нужен ремкомплект, Лиан или Сайра.":benefits;
    }

    private void OpenDesigns(string slot,string message="",string? forged=null)
    {
        Sheet(story.Runist?"Ирден   ·   Рунная мастерская   ·   "+slot:"Книга кузнеца   ·   "+slot);
        SheetFrame.MaxWidth=822;
        if(forged!=null)ShowPiece(forged);
        if(message.Length>0)Options.Children.Add(Description(HudArt.Forge,message,"Готовые вещи в сумке. Нажми I, чтобы их надеть.",true));
        Say($"Кошелёк   {Chronicle.Money(story.Coins)}    ·    Очки ремесла {story.CraftPoints}\nЗа первый экземпляр каждого изделия даётся опыт. За II и III ступени также получишь очко ремесла.");
        void Plan(Blueprint p)
        {
            string rank=p.Tier==3?"III   ·   Уникальный":p.Tier==2?"II":"I";
            string lockText=!story.HasDesign(p)?"Уже изготовлено":!story.DesignKnown(p)?Outfitting.Condition(p.Requires):"";
            string title=$"{rank}   ·   {p.NameFor(story)}";
            if(lockText.Length>0)
                Options.Children.Add(Description(DesignArt(p),title,p.Effects()+"\n"+lockText));
            else
            {
                var button=Illustrated(Choice(title+"\n"+p.Effects(),()=>ReviewDesign(p,[])),DesignArt(p));
                if(p.Unique){button.Background=Ink("#45324B");button.BorderBrush=Ink("#DAA465");}
            }
        }
        foreach(var p in Outfitting.Plans.Where(p=>p.Rune==story.Runist && p.Slot==slot))Plan(p);
        if(story.Runist)Choice("К рунам Сены",()=>RuneWorkshop());
        else Choice("Другие рецепты",DesignIndex);
        Back();
    }

    private void DesignIndex()
    {
        Sheet("Книга кузнеца",story.HomeForge && story.Region=="Дом"?"Дома плата за аренду не нужна.":
            $"Торн берёт {story.ForgeFee} м. за изделие. Успех гарантирован. Сначала выбери рецепт, затем проверь компоненты.");
        foreach(string slot in new[]{Chronicle.CoatSlot,Chronicle.CharmSlot,Chronicle.WeaponSlot})
        {
            var designs=Outfitting.Plans.Where(p=>!p.Rune && p.Slot==slot).ToList();
            Illustrated(Choice($"{slot}   ·   Доступно {designs.Count(story.DesignKnown)} из {designs.Count}",()=>OpenDesigns(slot)),GearIcon(slot));
        }
        Choice("К наковальне",()=>Workshop());
        Back();
    }

    private void ReviewDesign(Blueprint plan,Dictionary<int,Guid> picked)
    {
        Sheet(plan.NameFor(story));
        SheetFrame.MaxWidth=814;
        int cost=plan.Rune?0:story.ForgeFee;
        bool weapon=plan.Slot==Chronicle.WeaponSlot;
        if(weapon)ShowPiece(plan.Id);
        Options.Children.Add(Description(DesignArt(plan),plan.Effects(),
            (plan.Rune?"":$"{Chronicle.SmithMinutes} мин.   ·   ")+$"Успех 100%   ·   Аренда {cost} м.   ·   В кошельке {Chronicle.Money(story.Coins)}"+
            (plan.Unique?"\nУникальная вещь. Можно собрать один раз за кампанию.":""),true,44));
        if(GearPair.For(plan.Id) is {} pair)
        {
            var other=pair.Partner(plan.Id);
            Options.Children.Add(Description(DesignArt(other),pair.Name+"   ·   "+other.Title,pair.Effect,false,34));
        }
        if(!plan.Rune)DeadlineWarning(Chronicle.SmithMinutes);
        Section("Сырьё   ·   есть / нужно");
        foreach(var (name,amount) in plan.Materials)
        {
            bool enough=story.Get(name)>=amount;
            Options.Children.Add(Line($"{name}   {story.Get(name)} / {amount}"+(enough?"":"    ·    "+Outfitting.MaterialHelp(name)),
                15,enough?"#ADE8D3":"#FFC196"));
        }
        var inputs=new Guid[plan.Parts.Length];
        if(inputs.Length>0)
        {
            Section("Снаряжение для разборки");
            Say("В новое изделие пойдут только отмеченные экземпляры. Сними их через I. Предметы с рунами, улучшенные, сломанные или сданные мастеру вещи недоступны.");
        }
        for(int i=0;i<plan.Parts.Length;i++)
        {
            int index=i;
            string id=plan.Parts[i];
            var selection=story.Components(id).ToArray();
            if(selection.Length==0)
            {
                var part=Outfitting.Find(id)!;
                string hint=part.Price>0?"У Лиана в Тарве или в книге кузнеца":(part.Rune?"Башня рунников   ·   ":"Книга кузнеца   ·   ")+part.Slot;
                var owned=story.Bag.Where(g=>g.Blueprint==id).ToArray();
                if(owned.Any(g=>g.Worn))hint="Сними предмет в рюкзаке I. Для сборки нужен экземпляр без улучшений.";
                else if(owned.Any(g=>g.Durability==0))hint="Восстанови прочность у Лиана или ремкомплектом.";
                else if(owned.Length>0)hint="Улучшенная вещь защищена. Понадобится ещё один экземпляр.";
                Options.Children.Add(Description(DesignArt(part),"Нужен предмет   ·   "+part.NameFor(story),hint));
                continue;
            }
            Guid choice=picked.GetValueOrDefault(i);
            if(selection.Length==1)choice=selection[0].Id;
            inputs[i]=choice;
            foreach(var piece in selection)
            {
                bool consumed=piece.Id==choice;
                var button=Illustrated(Choice((consumed?"Разобрать":"Выбрать")+"   ·   "+GearName(piece)+$"   ·   {piece.Durability}/12",()=>{
                    picked[index]=piece.Id;
                    ReviewDesign(plan,picked);
                }),DesignArt(Outfitting.Find(id)!));
                if(consumed){button.Background=Ink("#51323B");button.BorderBrush=Ink("#D99174");}
            }
        }
        if(!story.Has("made."+plan.Id))Say($"Первое изделие   ·   +{10*plan.Tier} опыта"+(plan.Tier>1?"   ·   +1 очко ремесла":""));
        if(story.Coins<cost)Say("Не хватает денег на аренду.");
        void Craft(bool byHand,Metalwork grade=Metalwork.Standard)
        {
            if(!story.Make(plan,inputs,grade)){ ReviewDesign(plan,[]);return; }
            string bonus="";
            if(byHand && weapon)
                bonus=grade==Metalwork.Masterful?$"   ·   Сохранено ×1   ·   {plan.ReturnMaterial}":"   ·   Без возврата сырья";
            else
            {
                if(byHand && story.Flags.Add("hand."+plan.Id)){story.Gain(10);bonus="   ·   Сборка +10 опыта";}
                gameAudio.PlayCue(plan.Rune?"resonance":"forge-2");
            }
            OpenDesigns(plan.Slot,"Готово   ·   "+plan.NameFor(story)+bonus,weapon?plan.Id:null);
        }
        bool canMake=story.CanMake(plan,inputs);
        if(weapon)
        {
            string materials=string.Join(", ",plan.Materials.Select(m=>$"{m.Item} ×{m.Count}"));
            string parts=inputs.Length>0?" Отмеченные вещи будут разобраны.":"";
            string refund=$"{ForgeBeat.StarsFor(plan.Id,false)} ★ вернут {plan.ReturnMaterial} ×1";
            Illustrated(Choice($"Ковать вручную   ·   {refund}"+(inputs.Length>0?"   ·   разобрать отмеченные вещи":""),
                ()=>ForgeRound(new SmithJob(plan.Id,plan.Title,$"{materials}, плата {cost} м.{parts} {refund}.",
                    grade=>Craft(grade!=Metalwork.Standard,grade),()=>ReviewDesign(plan,picked))),canMake),ToolArt(plan.Id));
        }
        if(!weapon)
            Illustrated(Choice("Собрать по образцу"+(!story.Has("hand."+plan.Id)?"   ·   +10 опыта за первую ручную сборку":"")+
                (inputs.Length>0?"   ·   разобрать отмеченные вещи":""),()=>
                AssemblePattern(plan,()=>Craft(true),()=>ReviewDesign(plan,picked)),canMake),DesignArt(plan));
        Illustrated(Choice(inputs.Length>0 ? "Разобрать отмеченные вещи и собрать изделие" : "Создать изделие",()=>Craft(false),canMake),HudArt.Forge);
        Choice("Назад к рецептам",()=>OpenDesigns(plan.Slot));
        Back();
    }

    private void Fixtures()
    {
        Sheet("Кузница для дома","Торн сам установит оборудование слева от выхода. С печью и наковальней дома можно ковать и улучшать вещи без платы за аренду, даже ночью. Сырьё купи заранее.");
        CurrencyCard("Кошелёк",story.Coins);
        foreach(var (key,title) in new[]{("home.furnace","Печь"),("home.anvil","Наковальня")})
        {
            if(story.Has(key))Options.Children.Add(Description(HudArt.Forge,title+"   ·   Установлено","",true));
            else Illustrated(Choice($"Купить   ·   {title}   ·   {story.FixturePrice(key)} м.",()=>{
                if(story.BuyFixture(key)){gameAudio.PlayCue("trade");Fixtures();}
            },story.Coins>=story.FixturePrice(key)),HudArt.Forge);
        }
        if(story.HomeForge)Say("Домашняя кузница готова.");
        Choice("К Торну",()=>Workshop());
        Back();
    }
}
