using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void Atelier()
    {
        if(story.Service is { } ready)
        {
            Say($"Лиан оставил заказ в ящике у двери. Оплачено.\n{ready.Label}");
            Choice($"Забрать заказ   ·   {ready.Name}   ·   Урон +{ready.Bonus}",()=>{
                if(!story.CollectRune()) return;
                gameAudio.PlayCue("resonance");
                FinishAction(ready.Name+(ready.Worn ? " снова в руках." : " в сумке. Надеть через I."));
            });
        }
        if(story.HoursOpen==0)
        {
            Say("Лиан принимает заказы с 08:00 до 18:00. Заказ можно забрать в любое время.");
            Choice("К постоялому двору",()=>Approach("inn"));
            Choice("Вернуться домой",()=>Approach("home"));
            return;
        }
        Say("Лиан · Чиню с восьми до шести. Руны ставлю на эпические и легендарные вещи.");
        CurrencyCard("Кошелёк",story.Coins);
        BenchOffer(Chronicle.Mechanic);
        Choice("Лавка Лиана   ·   Броня, талисманы и кварц",()=>EquipmentStall());
        PolishOptions(()=>Visit(places.Single(p=>p.Id=="atelier")));
        foreach(var item in story.Bag.Where(g=>g.Slot is Chronicle.WeaponSlot or Chronicle.CoatSlot))
        {
            string worn=item.Worn?"   ·   Надето":"";
            int price=Chronicle.RepairCost(item);
            if(price>0) PriceTag(Choice($"Починить {GearName(item)}   ·   {item.Durability}/12{worn}",()=>{
                if(!story.Repair(item)) return;
                gameAudio.PlayCue("forge-2");
                Sheet("Прочность восстановлена",item.Label);
                Atelier();
                Back();
            },story.Coins>=price),price,GearIcon(item.Slot));
            if(!item.AllowsRune || item.Slot!=Chronicle.WeaponSlot || story.Service!=null || item.Rune>=Chronicle.EnchantGrade || item.Durability<=0)continue;
            if(item.Worn && story.WouldLoseLastHp(item))
            {
                Say("Гравировка   ·   "+GearName(item)+"\n"+story.VitalGearHelp);
                continue;
            }
                PriceTag(Choice($"Отдать на гравировку   ·   {GearName(item)}   +{item.Bonus} → +{item.Power+Chronicle.EnchantGrade}{worn}",()=>{
                    Sheet("Передать оружие Лиану?",item.Label+"\nМастер заменит руну. Пока заказ в ящике, оружие недоступно. Его можно забрать сразу после работы или в другой день.");
                    DeadlineWarning(30);
                    PriceTag(Choice("Передать заказ   ·   30 минут",()=>{
                        if(!story.OrderRune(item)) return;
                        gameAudio.PlayCue("resonance");
                        Sheet("Заказ готов","Лиан · Грани теперь поют в унисон. Ключ от ящика у тебя.");
                        Atelier();
                        Back();
                    }),Chronicle.EnchantFee,HudArt.Rune);
                    Back();
                },story.Coins>=Chronicle.EnchantFee),Chronicle.EnchantFee,HudArt.Rune);
        }
        if(!story.Bag.Any(g=>g.Slot=="Оружие") && story.Service==null)
            Say("Заказные клинки здесь не принимают. Выкуй личное оружие у Торна в Велисе.");
    }

    private void ConfirmProfession(string trade)
    {
        bool toRune=trade==Chronicle.Runecrafter;
        int cost=story.TradeCost(trade);
        int total=story.Investment;
        Sheet("Смена профессии",$"{story.Trade}   →   {trade}\nОчки ремесла   {total} → {total/2}. Потеряешь {total-total/2}. Учитываются свободные и все вложенные очки.");
        Say("Ремесленные навыки обнулятся. Половина очков с округлением вниз останется свободной. Боевые умения, класс героя и вещи сохранятся.");
        string kit=toRune?"два осколка кварца":trade==Chronicle.Alchemist?"три меры ягод и вяленые груши":"три меры медного лома и полотно";
        if(cost>0)CurrencyCard("Кошелёк",story.Coins,$"Разовая лицензия и {kit}.");
        else Say("Лицензия уже есть. Плата не требуется.");
        var confirm=Choice($"Подтвердить смену   ·   {trade}   ·   {total} → {total/2}",()=>{
            if(!story.ChangeTrade(trade)){FinishAction("Смена профессии недоступна. Проверь лицензию, кошелёк и часы работы.");return;}
            gameAudio.PlayCue("resonance");
            if(toRune) RuneWorkshop("Сена · Кварц помнит свет даже в темноте. Выбери оружие для своей первой руны.");
            else if(story.FieldArtisan)OpenBench(cost>0?"Лицензия получена. Материалы для первой работы в сумке.":"Мастерская снова открыта для тебя.");
            else Workshop("Торн · Твоя наковальня свободна. Я придержал для тебя место.");
        },story.Coins>=cost);
        if(cost>0)PriceTag(confirm,cost,HudArt.Order);
        Back();
    }

    private void ApplyInscription(Gear item,bool hand)
    {
        bool first=!story.Has("rune.first");
        if(!story.Inscribe(item)){RuneWorkshop("Проверь оружие и количество кварца.");return;}
        string bonus="";
        if(hand && story.Flags.Add("hand.rune."+story.RuneGrade)){story.Gain(10);bonus=" За первый узор этой силы +10 опыта.";}
        gameAudio.PlayCue("resonance");
        RuneWorkshop($"{item.Name}   ·   Итоговый урон +{item.Bonus}."+(first?" Ремесло +1.":"")+bonus);
    }

    private void RuneWorkshop(string result="")
    {
        Sheet("Башня рунников   ·   Ирден",$"Кварц ×{story.Shards}    •    Кошелёк {Chronicle.Money(story.Coins)}    •    Очки ремесла {story.CraftPoints}");
        if(result.Length>0) Say(result);
        Choice("Рунные оправы   ·   Талисманы",()=>OpenDesigns(Chronicle.CharmSlot));
        Choice("Рунная броня   ·   Плащи",()=>OpenDesigns(Chronicle.CoatSlot));
        Choice("Дом мастеров   ·   Ремесленные ветки и вязь",()=>Approach("masters"));
        Say($"Начертание заменит прежнюю руну на +{story.RuneGrade}. Цена {story.ShardCost} кварца. Успех 100%. Вещь остаётся у тебя.");
        if(!story.Has("rune.first")) Say("За первую собственную руну Сена даст очко ремесла.");
        PolishOptions(()=>RuneWorkshop());
        var gear=story.Bag.Where(g=>g.Slot=="Оружие" && g.AllowsRune && g.Durability>0 && g.Rune<story.RuneGrade).ToList();
        if(gear.Count==0) Say("Нет подходящего оружия. Можно купить кварц впрок или улучшить начертание.");
        foreach(var item in gear)
        {
            Choice($"Начертить   ·   {item.Name}   +{item.Bonus} → +{item.Power+story.RuneGrade}"+(item.Worn?"   ·   Надето":""),
                ()=>ApplyInscription(item,false),story.Shards>=story.ShardCost);
            Illustrated(Choice("Провести искру вручную   ·   "+GearName(item)+
                (story.Has("hand.rune."+story.RuneGrade)?"":"   ·   +10 опыта за первый узор этой силы"),
                ()=>RunicLesson(new RuneBoard(),item),story.Shards>=story.ShardCost),ToolArt(item.Blueprint??"basic"));
        }
        PriceTag(Choice("Купить кварц",()=>{
            if(story.BuyQuartz()) RuneWorkshop("Кварц переливается на свету.");
        },story.Coins>=Chronicle.ShardPrice),Chronicle.ShardPrice,HudArt.Rune);
        foreach(string skill in new[]{"Начертание","Огранка"})
        {
            string bonus=skill=="Начертание" ? $"сила руны +{3+story.Get("Глубина")}":"расход 1 кварц";
            Choice($"{skill}   {story.Get(skill)}/1   ·   {bonus}",()=>{
                if(story.Practice(skill)) RuneWorkshop("Изучено   ·   "+skill);
            },story.CraftPoints>0 && story.Get(skill)==0);
        }
        Back();
    }
}
