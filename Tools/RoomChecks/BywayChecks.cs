using System.IO;
using System.Windows;
using LabyrinthOfAncients.Engine;

internal static class BywayChecks
{
    internal static void Run()
    {
        void Assert(bool ok,string msg)
        {
            if(!ok)throw new InvalidOperationException("Переправа · "+msg);
        }
        var nav=new WorldNavigation();
        var hero=new Chronicle{Region="Долина",Rank=2,X=61,Y=25};
        hero.Flags.UnionWith(["door","awake"]);
        double Journey(Point a,Point b,bool interact=false)
        {
            var path=nav.TravelPath(hero,a,b,interact)??throw new InvalidOperationException($"Нет пути {a} → {b}");
            double length=0;
            var at=a;
            foreach(var next in path)
            {
                Assert(nav.Straight(hero,at,next),$"угол {at} → {next}");
                length+=hero.Between(at,next).Length;at=next;
            }
            Assert(interact?nav.CanInteract(hero,at,b):at==b,$"подход {b}");
            return length;
        }

        string path=Path.GetTempFileName();
        try
        {
            hero.Save(path);
            var old=System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!.AsObject();
            old.Remove("WorldSeed");
            File.WriteAllText(path,old.ToJsonString());
            Assert(Chronicle.Load(path).WorldSeed==hero.WorldSeed && Chronicle.Load(path).WorldSeed==hero.WorldSeed,"карта старого файла");
            var rolled=new HashSet<string>();
            for(int seed=1;seed<=64;seed++)
            {
                hero.WorldSeed=seed;
                hero.Save(path);
                var other=Chronicle.Load(path);
                var now=hero.Routes.ToArray();
                Assert(now.Length==8 && now.SequenceEqual(other.Routes),"устойчивый набор арок");
                rolled.Add(Byways.Lock(hero,84).Id+"."+Byways.Lock(hero,118).Id);
                foreach(var d in Byways.Sites)
                {
                    bool here=now.Contains(d);
                    hero.X=d.Door.X;hero.Y=d.Door.Y;
                    Assert(nav.CanStand(hero,new Point(hero.X,hero.Y-1))!=here && nav.CanStand(hero,new Point(hero.X,hero.Y)),d.Id+" проходимость");
                    if(!here)Assert(!hero.EnterHall(d.Id) && hero.Descend(d)==null && !hero.Surveyed(d),d.Id+" пустая поляна");
                    else if(seed<=8)Journey(new(61,25),new(hero.X,hero.Y),true);
                }
            }
            Assert(rolled.Count==4,"варианты арок");
            foreach(int x in new[]{Byways.Copper,Byways.Rune})
            {
                var a=new Point(x-4,25);var b=new Point(x+4,25);
                Assert(Journey(a,b)>23 && !nav.CanStand(hero,new Point(x,25)),"до открытия");
                Assert(nav.Move(hero,a,b-a).X<x && nav.Move(hero,b,a-b).X>x+1,"разгон");
                foreach(int row in new[]{14,36})
                    Assert(nav.Straight(hero,new Point(x-1,row),new Point(x+2,row)),"обход");
                var d=Byways.Lock(hero,x);
                hero.Values["floor."+d.Id]=hero.RoomCount(d);
                hero.Save(path);hero=Chronicle.Load(path);
                Assert(Journey(a,b)==8 && Journey(b,a)==8 && !nav.CanStand(hero,new Point(x,23)),"короткий путь");
            }
            foreach(int x in new[]{68,131})
            {
                int east=x==68?73:137;
                Assert(Journey(new(x-1,Byways.Cross),new(east,Byways.Cross))>=Highway.Length+east-x+1 &&
                    !nav.CanStand(hero,new Point(x,Byways.Cross-1)),"южный мост");
                Assert(!nav.CanStand(hero,new Point(east,Byways.Bank(east)+1)),"берег");
                Journey(new(61,25),new(east,Byways.Cross));Journey(new(east,Byways.Cross),new(61,25));
            }
            for(int x=58;x<=147;x++)
            {
                if(Byways.Bank(x)==Province.SouthEdge || Byways.IsRiver(x))continue;
                int edge=Byways.Bank(x);
                var from=new Point(x,edge);
                while(from.Y>=46 && !nav.CanStand(hero,from))from.Y--;
                if(from.Y<46)continue;
                var stop=nav.Move(hero,from,new Vector(0,10));
                Assert(stop.Y*16+VelisQuarter.FeetPixels+1<Byways.Edge(x*16) &&
                    !nav.CanStand(hero,new Point(stop.X,stop.Y+.11)),"берег "+x);
            }
            var beforeStorm=hero;
            foreach(var coast in Byways.Coasts)
            {
                int c=coast.Channel;
                var a=new Point(c-4,25);var b=new Point(c+4,25);
                hero=Chronicle.NewJourney("Друид",40,JourneyDifficulty.Medium,false);
                hero.Region="Долина";
                hero.Flags.UnionWith(["door","awake"]);
                hero.Rank=2;
                Assert(Journey(a,b)>69 && Journey(b,a)>69 && !coast.Light(hero) && !coast.Take(hero,coast.First),
                    "первое путешествие и удалённый сбор");
                foreach(int row in new[]{14,36})
                {
                    Assert(!nav.CanStand(hero,new Point(c,row)) && !nav.Straight(hero,new Point(c-1,row),new Point(c+2,row)),
                        "мостки до сигнала "+row);
                    Assert(nav.Move(hero,new Point(c-1,row),new Vector(4,0)).X<c,"закрытые мостки с разбега");
                }
                Assert(nav.Straight(hero,new Point(c-1,Byways.CoastCross),new Point(c+2,Byways.CoastCross)) &&
                    !nav.CanStand(hero,new Point(c,Byways.CoastCross+1)),"граница дамбы");
                foreach(var p in new[]{coast.Beacon,coast.Cargo})
                {
                    Journey(a,new Point(p.X,p.Y),true);
                    Journey(new Point(p.X,p.Y),b);
                    Assert(!nav.CanStand(hero,new Point(p.X,p.Y-1)) && nav.CanStand(hero,new Point(p.X,p.Y)),"подход "+p.Id);
                }
                hero.X=c+.5;hero.Y=Byways.CoastCross;
                Assert(coast.Light(hero) && !coast.Light(hero) && !Byways.Open(hero,c),"единственный сигнал");
                hero.Save(path);hero=Chronicle.Load(path);
                Assert(Journey(b,a) is >23 and <36 && Byways.Lowered(hero,c,14) && Byways.Lowered(hero,c,36) &&
                    !nav.CanStand(hero,new Point(c,25)),"короткий путь до победы над стражем");
                hero.X=coast.Cargo.X;hero.Y=coast.Cargo.Y;
                int prior=hero.Get(coast.Second);
                Assert(!coast.Take(hero,"Монеты") && coast.Take(hero,coast.Second),"добыча только из груза");
                hero.Save(path);hero=Chronicle.Load(path);
                Assert(hero.Get(coast.Second)==prior+1 && !coast.Take(hero,coast.First) && !coast.Take(hero,coast.Second),"одноразовый выбор");
                hero.Flags.Remove(coast.Beacon.Id);
                var site=Byways.Lock(hero,c);
                hero.Values["floor."+site.Id]=hero.RoomCount(site);
                Assert(Journey(b,a)==8 && Byways.Footpaths(hero,c) && !coast.Lit(hero),"победа без маяка");
                var fast=Chronicle.NewJourney("Мечник",40,JourneyDifficulty.Medium,true);
                Assert(Byways.Footpaths(fast,c) && !Byways.Open(fast,c),"сокращённый показ");
            }
            hero=beforeStorm;
            hero.Rank=1;
            Assert(nav.TravelPath(hero,new(144,55),new(158,25))==null,"ворота Ирдена");
            hero.Flags.Remove("door");
            Assert(nav.TravelPath(hero,new(51,25),new(64,55))==null,"засов Велиса");
            hero.Flags.Add("door");
            var trader=new TownResident(Routine.ById["wanderer"]);
            trader.Bind(nav,hero);
            var post=trader.Position;
            Assert(!hero.AtPeddler && !hero.ShopOnRoute("Кварц"),"дистанционная покупка");
            double travelled=0;
            for(int i=0;i<800;i++)
            {
                hero.X=trader.Position.X;hero.Y=trader.Position.Y;
                trader.Advance(nav,hero,.05,false);
                travelled=Math.Max(travelled,(trader.Position-post).Length);
                Assert(nav.CanStand(hero,trader.Position),"маршрут Сайры");
            }
            Assert(travelled>=18 && hero.AtPeddler,$"странствующая лавка {travelled} {hero.AtPeddler}");
            int coins=hero.Coins;
            Assert(hero.ShopOnRoute("Кварц") && hero.Coins==coins-12,"покупка");
            hero.Minutes=18*60;
            Assert(!hero.AtPeddler && !hero.ShopOnRoute("Кварц"),"закрытие");
        }
        finally{File.Delete(path);}
        Console.WriteLine("Byways: 64 seeds, all 4 layouts, 6 entrances, both bypasses, two coastal crossings, single-use cargo, persisted bridges, prior saves, moving merchant and rank locks passed.");
    }
}
