using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.UI;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private void BenchOffer(string trade)
    {
        bool herbs=trade==Chronicle.Alchemist;
        string room=herbs?"Лаборатория Миры":"Верстак Лиана";
        if(!story.TradeAccess)
        {
            Say($"{room}   ·   {trade}. Нужны «Клинок Леты» и ранг D. Подтверди заказы у Вельта.");
            return;
        }
        if(story.Trade==trade)
        {
            Illustrated(Choice("Открыть   ·   "+room,()=>OpenBench()),TradeBadge(trade));
            return;
        }
        if(story.Has(Chronicle.TradeMark(trade)+".lesson"))
            Illustrated(Choice("Сменить профессию   ·   "+trade,()=>ConfirmProfession(trade)),TradeBadge(trade));
        else Illustrated(Choice($"Урок   ·   {trade}   ·   {room}\nБесплатно. Лицензия после урока — {Chronicle.Money(story.TradeCost(trade))}.",
            ()=>BenchPuzzle(trade,null,false)),TradeBadge(trade));
    }

    private void ReturnToMentor(string trade)
    {
        if(trade==story.Trade)OpenBench();
        else Visit(trade==Chronicle.Alchemist?Market.Mira:Market.Lian);
    }

    private void OpenBench(string result="")
    {
        if(!story.AtBench(story.Trade))
        {
            FinishAction(result+" Мастерская открыта с 08:00 до 18:00.");
            return;
        }
        string trade=story.Trade;
        bool herbs=trade==Chronicle.Alchemist;
        Sheet(herbs?"Мира   ·   Лаборатория":"Лиан   ·   Верстак");
        SheetFrame.MaxWidth=790;
        Options.Children.Add(Description(TradeBadge(trade),$"{trade}   ·   Очки ремесла {story.CraftPoints}   ·   {Chronicle.Money(story.Coins)}",
            result.Length==0?"Первая работа по каждому рецепту даёт очко ремесла. Выбери изделие и проверь материалы.":result,true,48));
        Section("Рецепты");
        foreach(var plan in Chronicle.BenchRecipes.Where(p=>p.Trade==trade))
        {
            bool known=story.Get(plan.Skill)>=plan.Needed;
            bool made=plan.Unique && story.Get(plan.Product)>0;
            string tail=!known?$"Изучи «{plan.Skill}» до {plan.Needed}":made?"Уже изготовлено":
                story.CanMakeAtBench(plan)?"Есть сырьё":"Посмотреть состав";
            Illustrated(Choice(plan.Product+"   ·   "+tail+"\n"+plan.Effect,()=>ReviewBench(plan),!made),ProductBadge(plan.Product));
        }
        Section("Навыки   ·   1 очко за ступень");
        string basis=Chronicle.FieldSkills[herbs?0:2],branch=Chronicle.FieldSkills[herbs?1:3];
        foreach(string skill in new[]{basis,branch})
        {
            string note=skill==basis ? (herbs?"Тоник требует на 1 меру ягод меньше за ступень.":"Ремкомплект требует на 1 лом меньше за ступень.") :
                story.Get(basis)==0?$"Сначала изучи «{basis}»":herbs?"I   Живица      II   Янтарная фляга":"I   Страховочная пружина      II   Лёгкие стремена";
            Choice($"Изучить   ·   {skill}   {story.Get(skill)}/2   ·   {note}",()=>{
                if(story.Practice(skill))OpenBench($"Изучено   ·   {skill} {story.Get(skill)}/2.");
            },story.CanLearnField(skill));
        }
        if(!story.CompletedPractice)
        {
            DeadlineWarning(45);
            Choice("Смена у мастера   ·   45 минут   ·   +1 очко ремесла",()=>BenchPuzzle(trade,null,true));
        }
        else Say("Смена отработана. Завтра можно снова помочь любому мастеру.");
        Choice("Книга мастеров",TradeBook);
        Back();
    }

    private void ReviewBench(BenchRecipe plan)
    {
        Sheet(plan.Product);
        Options.Children.Add(Description(ProductBadge(plan.Product),plan.Effect,
            plan.Unique?"Постоянное улучшение. Достаточно изготовить один раз.":"Применить из рюкзака I вне боя.",true,62));
        Section("Сырьё   ·   есть / нужно      •      "+Chronicle.Money(story.Coins));
        bool otherShop=false,berries=false,leaves=false;
        foreach(var (name,amount) in new[]{(plan.Main,plan.MainCount(story)),(plan.Extra,plan.Extras)})
        {
            bool ok=story.Get(name)>=amount;
            string where=name=="Ягоды"?"Кусты на тракте или грядка Друида":Outfitting.MaterialHelp(name);
            Options.Children.Add(Line($"{name}   {story.Get(name)} / {amount}"+(ok?"":"   ·   "+where),
                16,ok?"#ADE8D3":"#FFC196"));
            if(ok)continue;
            berries|=name=="Ягоды";
            leaves|=name=="Звездолист";
            var good=Chronicle.Goods.SingleOrDefault(g=>g.Name==name);
            bool quartz=name=="Кварц";
            if(!quartz && good is not {Price:>0})continue;
            if(good is {FairOnly:true} && !story.MarketDay)
            {
                Say($"Мира привезёт {name.ToLowerInvariant()} на ярмарку в день {story.Day+(5-story.Day%3)%3}.");
                continue;
            }
            // Only buy stock sold at the current workshop. The other
            // merchant still requires a visit, and so do roadside plants.
            if(quartz!=(plan.Trade==Chronicle.Mechanic)){otherShop=true;continue;}
            int count=amount-story.Get(name);
            int price=quartz?Chronicle.ShardPrice:story.Offer(good!);
            int total=price*count;
            Choice($"Докупить   ·   {name} ×{count}   ·   {Chronicle.Money(total)}",()=>{
                if(story.AtBench(plan.Trade) && amount-story.Get(name)==count &&
                    (quartz ? story.ShopQuartz(count) :
                    story.Offer(good!)==price && story.TradeGood(good!,false,count)))gameAudio.PlayCue("gold");
                ReviewBench(plan);
            },story.Coins>=total);
        }
        if(otherShop)
        {
            var vendor=plan.Trade==Chronicle.Alchemist?Market.Lian:Market.Mira;
            Choice("За сырьём   ·   "+vendor.Title,()=>Approach(vendor.Id));
        }
        if(berries || leaves)
        {
            bool rare=leaves && story.Name=="Друид" && story.Get("Сбор")<3;
            var bush=Trail.Shrubs.Where(b=>!story.Picked(b) && (!rare || story.Quality(b)==2))
                .MinBy(b=>Math.Abs(b.X-story.X)+Math.Abs(b.Y-story.Y));
            if(bush==null && berries && rare)
            {
                rare=false;
                bush=Trail.Shrubs.Where(b=>!story.Picked(b)).MinBy(b=>Math.Abs(b.X-story.X)+Math.Abs(b.Y-story.Y));
            }
            if(bush!=null)Choice((rare?"К звездолисту":"К зарослям")+"   ·   "+bush.Title,()=>Approach(bush.Id));
            else Say("Нужные кусты дадут урожай завтра.");
        }
        if(story.Get(plan.Skill)<plan.Needed)Say($"Нужна ступень {plan.Needed} навыка «{plan.Skill}».");
        if(!story.Has("bench.made."+plan.Product))Say($"Первая работа   ·   опыт +{plan.Pattern*15}, очко ремесла +1.");
        bool ready=story.CanMakeAtBench(plan);
        Choice($"Сделать вручную   ·   сберечь 1 ед. «{plan.Extra}»",()=>BenchPuzzle(plan.Trade,plan,false),ready);
        Choice("Сделать без игры   ·   все материалы по рецепту",()=>FinishBench(plan,null),ready);
        Choice("К списку изделий",()=>OpenBench());
        Back();
    }

    private void FinishBench(BenchRecipe plan,WorkshopPuzzle? puzzle)
    {
        bool fresh=!story.Has("bench.made."+plan.Product);
        if(!story.BenchCraft(plan,puzzle)){ReviewBench(plan);return;}
        gameAudio.PlayCue(puzzle==null?"equip":"resonance");
        OpenBench("Готово   ·   "+plan.Product+"."+(puzzle==null?"":$" Сохранено 1 ед. «{plan.Extra}».")+
            (fresh?$" Опыт +{plan.Pattern*15}, ремесло +1.":""));
    }

    private void BenchPuzzle(string trade,BenchRecipe? recipe,bool shift)
    {
        bool liquid=trade==Chronicle.Alchemist;
        var puzzle=new WorkshopPuzzle(liquid,recipe?.Pattern??0,shift?story.Day:0);
        string title=recipe?.Product ?? (shift?"Рабочая смена":"Урок   ·   "+trade);
        Sheet(title,liquid?$"Налей до золотой метки в левой колбе   ·   {puzzle.Goal} из 5":
            "Все три стрелки вверх. Соседи крутятся в обратную сторону.");
        if(shift)Say($"Смена дня {story.Day}   ·   45 минут   ·   +1 очко ремесла");
        var image=PixelScene(BenchFrame(),648,204);
        var status=Line("",16,"#FFDE97",true);
        status.HorizontalAlignment=HorizontalAlignment.Center;
        Options.Children.Add(status);
        string[] labels=liquid?["Наполнить левую","Наполнить правую","Перелить  Л → П","Перелить  П → Л","Слить левую","Слить правую"]:
            ["Левая","Средняя","Правая"];
        var grid=new UniformGrid{Columns=liquid?2:3,Margin=new Thickness(0,5,0,2)};
        Options.Children.Add(grid);
        var buttons=new Button[labels.Length];
        Button finish=null!,hint=null!;
        for(int i=0;i<labels.Length;i++)
        {
            int move=i;
            var button=new Button{Content=labels[i],Margin=new Thickness(2),Padding=new Thickness(4,6,4,6),FontSize=15,Tag=i};
            button.Click+=(_,_)=>Turn(move);
            buttons[i]=button;
            grid.Children.Add(button);
        }
        if(!liquid)
        {
            image.Cursor=System.Windows.Input.Cursors.Hand;
            image.MouseLeftButtonDown+=(_,e)=>{
                e.Handled=true;
                var point=e.GetPosition(image);
                int gear=(int)Math.Round((point.X/3-54)/54);
                if(gear>=0 && gear<3 && Math.Abs(point.Y/3-37)<28)Turn(gear);
            };
        }
        finish=Choice(recipe!=null?"Завершить изделие":shift?"Сдать работу   ·   45 минут":"Завершить урок   ·   Условия лицензии",()=>{
            if(!puzzle.Complete || puzzle.Claimed)return;
            if(recipe!=null){FinishBench(recipe,puzzle);return;}
            if(shift)
            {
                if(story.BenchPractice(puzzle))OpenBench("Смена завершена. Очко ремесла +1.");
                else OpenBench("Сегодня смена уже закрыта.");
                return;
            }
            if(story.LearnBench(trade,puzzle))ConfirmProfession(trade);
            else ReturnToMentor(trade);
        });
        hint=Choice("Подсказка   ·   показать следующий ход",()=>Draw(true));
        Choice("Сбросить и попробовать снова",()=>{miniFrame=null;puzzle.Reset();Draw();});
        Choice("Назад без затрат",()=>{if(recipe!=null)ReviewBench(recipe);else ReturnToMentor(trade);});
        Draw();
        ImageSource BenchFrame()=>Art($"bench/{puzzle.Liquid}/{puzzle.Goal}/{puzzle.Position}",216,68,a=>a.TarvaBench(puzzle));
        void Turn(int key)
        {
            int previous=puzzle.Position;
            if(!puzzle.Move(key))return;
            Flutter(buttons[key],true);
            gameAudio.PlayCue(puzzle.Complete?"resonance":liquid?"heal":"equip",gain:.78f);
            Draw();
            var settled=image.Source;
            PlayMini(liquid?.38:.25,10,phase=>{
                if(phase==1){image.Source=settled;return;}
                var canvas=new VelisArt(216,68);
                canvas.TarvaBench(puzzle,previous,key,phase);
                image.Source=canvas.Image();
            });
        }
        void Draw(bool showHint=false)
        {
            if(!showHint)image.Source=BenchFrame();
            int next=showHint?puzzle.Hint():-1;
            for(int j=0;j<buttons.Length;j++)
            {
                buttons[j].IsEnabled=puzzle.Available(j);
                buttons[j].Background=Ink(j==next?"#20735D":"#5F3929");
                buttons[j].BorderBrush=Ink(j==next?"#FCD382":"#BC8251");
                buttons[j].Content=(j==next?"➜   ":"")+labels[j];
            }
            string amount=liquid?$"Левая {puzzle.Left}/5   ·   Правая {puzzle.Right}/3   ·   Цель {puzzle.Goal}/5":
                $"Смотрят вверх   {Enumerable.Range(0,3).Count(k=>puzzle.Gear(k)==0)}/3";
            status.Text=puzzle.Complete?$"Готово   ·   Ходов {puzzle.Moves}":amount+(next<0?"":$"   ·   {labels[next]}");
            finish.Visibility=puzzle.Complete?Visibility.Visible:Visibility.Collapsed;
            hint.Visibility=puzzle.Complete?Visibility.Collapsed:Visibility.Visible;
            grid.Visibility=hint.Visibility;
            if(puzzle.Complete){finish.Background=Ink("#1C6051");finish.BringIntoView();}
        }
    }
}
