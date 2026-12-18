using System.IO;
using System.Windows;
using LabyrinthOfAncients.Engine;

internal static class TideChecks
{
    internal static void Run()
    {
        void Require(bool yes,string line)
        {
            if(!yes)throw new InvalidOperationException("Лиор · "+line);
        }
        var hero=new Chronicle{Region="Долина",X=100,Y=25,Coins=0,Energy=0,Minutes=20*60};
        var world=new WorldNavigation();
        void Travel(string id)
        {
            var mark=Tideway.Sights.Single(p=>p.Id==id);
            Require(mark.Region==hero.Region,"неверная область "+id);
            Point goal=new(mark.X,mark.Y);
            Point here=new(hero.X,hero.Y);
            var steps=world.Path(hero,here,goal,true) ?? throw new Exception($"нет пути {here} — {id}");
            foreach(var next in steps)
            {
                Require(world.Clear(hero,here,next) && (here.X==next.X || here.Y==next.Y),"срез угла к "+id);
                here=next;
            }
            hero.X=here.X;hero.Y=here.Y;
            Require(world.CanInteract(hero,here,goal) && Tideway.At(hero,id),"подход "+id);
        }
        Require(!hero.HarbourAction("harbour") && !hero.Sail(true),"действие издалека");
        Travel("harbour");
        Require(!hero.Sail(false) && !hero.HarbourAction("westLight") && hero.HarbourAction("harbour") && !hero.HarbourAction("harbour"),"допуск к шхуне");
        Travel("float");
        Require(hero.HarbourAction("float") && !hero.HarbourAction("float"),"стекло");
        Travel("westLight");Require(hero.HarbourAction("westLight"),"створ");
        Travel("harbour");Require(hero.HarbourAction("harbour") && !hero.HarbourAction("harbour") && hero.Coins==30 && hero.Reputation==1,"плата");
        hero.Coins--;
        Require(!hero.Sail(false) && hero.Coins==29,"недостаточно средств");
        hero.Coins++;
        Require(hero.Sail(false) && hero.Coins==0 && hero.Hour==23 && !hero.Sail(false),"ночной проезд");
        Require(world.CanStand(hero,new Point(hero.X,hero.Y)) && !world.CanStand(hero,new Point(18,18)) &&
            !world.CanStand(hero,new Point(36,15)) && !world.CanStand(hero,new Point(24,6)),"препятствия");
        foreach(var p in Tideway.Sights.Where(p=>p.Region==Tideway.Isle))Travel(p.Id);
        Travel("shells");Require(!hero.BuyIslandGood("Лунная соль"),"закрытая лавка");
        Travel("pier");Require(hero.Sail(true) && hero.Coins==0 && hero.Energy==0 && hero.Hour==2,"бесплатное возвращение");
        Require(!hero.Sail(true) && !hero.Sail(false),"билет погашен");
        hero.Coins=30;Travel("harbour");Require(hero.Sail(false),"повторный путь");
        Travel("fireglass");Require(!hero.Survey("fireglass"),"сначала заказ");
        Travel("chart");Require(hero.Survey("chart") && !hero.Survey("chart"),"получение");
        Travel("fireglass");Require(hero.Survey("fireglass") && hero.SeaGoal()?.Place=="tideMark","обратный порядок");
        Travel("tideMark");Require(hero.Survey("tideMark"),"второй оттиск");
        int distance=world.Path(hero,new Point(15,18),new Point(23,21))!.Count;
        Travel("chart");Require(hero.Survey("chart") && !hero.Survey("chart") && hero.Coins==75 && hero.Reputation==3,"награда за карту");
        Require(world.Path(hero,new Point(15,18),new Point(23,21))!.Count<distance && world.CanStand(hero,new Point(18,18)),"срезка");
        var original=hero;
        hero=System.Text.Json.JsonSerializer.Deserialize<Chronicle>(original.Snapshot())!;
        Travel("drift");Require(hero.OpenDriftChest(),"сундук до заказа");
        hero.Add("Лунная соль",-3);
        Travel("salter");Require(hero.SaltOrder() && !hero.SaltOrder(),"израсходованная соль");
        hero=System.Text.Json.JsonSerializer.Deserialize<Chronicle>(hero.Snapshot())!;
        hero.Minutes=18*60;
        hero.Coins=50;
        Require(hero.SeaGoal()?.Place=="bunk" && hero.SaltShortfallCost==50,"ночлег после закрытия");
        Travel("bunk");hero.Rest();
        Require(hero.Hour==8 && hero.Coins==50 && hero.SeaGoal()?.Place=="shells","бесплатный ночлег");
        Travel("shells");
        Require(hero.BuyIslandGood("Лунная соль") && hero.Coins==25 && hero.SaltShortfallCost==25 &&
            hero.SeaGoal()?.Place=="shells","нужна ещё одна мерка");
        hero.Coins=24;
        Require(hero.SeaGoal()?.Place=="pier" && !hero.BuyIslandGood("Лунная соль"),"не хватает на вторую мерку");
        var atShop=hero;
        hero=System.Text.Json.JsonSerializer.Deserialize<Chronicle>(hero.Snapshot())!;
        Travel("pier");Require(hero.Sail(true) && hero.Coins==24 && hero.SaltCount==1 && !hero.Has("salt.paid"),"проезд оплачен");
        hero=atShop;hero.Coins=25;
        Require(hero.BuyIslandGood("Лунная соль") && hero.Coins==0 && hero.SeaGoal()?.Place=="salter","к Нису");
        Travel("salter");
        Require(hero.SaltOrder() && !hero.SaltOrder() && hero.Coins==45 && hero.SaltCount==0 &&
            hero.Get("Парусная нить")==2 && hero.SeaGoal()?.Place=="pier","разовая оплата после покупки");
        Travel("drift");Require(!hero.OpenDriftChest() && hero.SaltCount==0,"сундук не пополняется");
        hero=original;
        Travel("salter");Require(hero.SaltOrder() && !hero.SaltOrder() && hero.SeaGoal()?.Place=="drift","поиск соли");
        Travel("drift");Require(hero.OpenDriftChest() && !hero.OpenDriftChest() && hero.SaltCount==3,"сундук");
        Travel("salter");Require(hero.SaltOrder() && !hero.SaltOrder() && hero.Coins==120 && hero.Reputation==4 && hero.SaltCount==1,"оплата соли");
        Travel("shells");hero.Minutes=8*60+1440;
        Require(!hero.BuyIslandGood("Нет") && hero.BuyIslandGood("Лимонник") && hero.DrinkLemon() &&
            !hero.DrinkLemon() && hero.Energy==18 && hero.Coins==112,"покупки");
        var tmp=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".json");
        try
        {
            hero.Save(tmp);
            for(int i=1;i<=180;i+=4)for(int j=5;j<=45;j+=10)world.Map.Tile("Долина",i,j);
            int misses=world.Map.Misses;
            hero=Chronicle.Load(tmp);
            Travel("salter");Travel("chart");Travel("drift");
            Require(!hero.OpenDriftChest() && hero.Has("chart.paid") && hero.Has("salt.paid") &&
                world.CanStand(hero,new Point(18,18)) && world.Map.Misses>misses && world.Map.Loaded<=42,"выгрузка и загрузка");
        }
        finally{if(File.Exists(tmp))File.Delete(tmp);}
        Console.WriteLine("Lior: all approaches, round trip with empty purse, survey in reverse, shortcut, chest, shop, reload and eviction passed.");
    }
}
