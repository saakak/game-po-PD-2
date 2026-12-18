using System.IO;
using LabyrinthOfAncients.Engine;

internal static class OutfitChecks
{
    internal static void Run()
    {
        void Require(bool yes,string line)
        {
            if(!yes)throw new InvalidOperationException("Workshop · "+line);
        }
        foreach(string name in new[]{"Мечник","Друид","Крюкарь"})
        {
            var h=new Chronicle{Name=name,Coins=1800,Trade=Chronicle.SmithName};
            h.Flags.UnionWith(["awake","blade.paid","mine.paid","salt.paid","chart.paid","smith.license","rune.license"]);
            Require(h.BuyFixture("home.anvil") && !h.BuyFixture("home.anvil") && !h.BuyFixture("invalid") &&
                h.BuyFixture("home.furnace") && h.Coins==1705 && h.ForgeFee==0,"fixtures");
            var required=Outfitting.Plans.SelectMany(p=>p.Materials).Select(m=>m.Item).Distinct().ToList();
            foreach(string id in required)h.Add(id,200);
            Gear Build(Blueprint plan)
            {
                h.Trade=plan.Rune?Chronicle.Runecrafter:Chronicle.SmithName;
                var parts=plan.Parts.Select(id=>Build(Outfitting.Find(id)!)).ToArray();
                var input=parts.Select(p=>p.Id).ToArray();
                h.Trade=plan.Rune?Chronicle.Runecrafter:Chronicle.SmithName;
                if(parts.Length>0)
                {
                    Require(h.Equip(parts[0]),"equip before crafting");
                    string before=h.Snapshot();
                    Require(!h.Make(plan,input) && before==h.Snapshot(),"equipped piece consumed");
                    Require(h.Unequip(parts[0]),"unequip");
                    parts[0].Rune=2;
                    Require(!h.Make(plan,input),"rune consumed");
                    parts[0].Rune=0;
                    parts[0].Power++;
                    Require(!h.Make(plan,input),"upgrade consumed");
                    parts[0].Power--;
                    Require(!h.Make(plan,[Guid.NewGuid()]) &&
                        !h.Make(plan,[input[0],input[0]]),"wrong or duplicate piece");
                }
                int gold=h.Coins;
                Require(h.Make(plan,input) && !h.Bag.Any(g=>input.Contains(g.Id)) && h.Coins==gold,"craft "+plan.Id);
                if(plan.Unique || parts.Length>0)Require(!h.Make(plan,input),"repeat with stale IDs");
                var built=h.Bag[^1];
                Require(Outfitting.Profile(built)==plan && h.Equip(built),"equip crafted "+plan.Id);
                Require(h.Bag.Count(g=>g.Worn && g.Slot==built.Slot)==1,"one per slot");
                Require(h.Unequip(built),"remove "+plan.Id);
                return built;
            }
            foreach(var p in Outfitting.Plans)Build(p);
            Require(h.Bag.Select(g=>g.Id).Distinct().Count()==h.Bag.Count,"unique item IDs");
            var coat=h.Bag.Single(g=>g.Blueprint=="mantle");
            var charm=h.Bag.Single(g=>g.Blueprint=="atlas");
            var weapon=h.Bag.Single(g=>g.Blueprint=="echo");
            int hp=h.BattleHealth,dmg=h.BasicDamage;
            Require(h.Equip(coat) && h.Equip(charm) && h.Equip(weapon) && h.MaxEnergy==133 &&
                h.BattleHealth==hp+39 && h.BasicDamage==dmg+18,"all bonuses");
            h.Rest();
            Require(h.Unequip(charm) && h.Energy==115 && h.Equip(charm) && h.Energy==115,"re-equip cannot refill energy");
            var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".json");
            try
            {
                h.Save(file);
                var loaded=Chronicle.Load(file);
                Require(loaded.Bag.Count(g=>g.Worn)==3 && loaded.Has("unique.mantle") &&
                    loaded.Wears("atlas") && loaded.BattleHealth==hp+39 && loaded.Energy==115,"saved equipment");
                var battle=new CaveEncounter(loaded);
                Require(battle.State.MaxHealth==hp+39 && battle.AttackDamage==dmg+18 &&
                    !loaded.Unequip(loaded.Bag.First(g=>g.Worn)),"battle bonuses locked");
            }
            finally{ if(File.Exists(file)) File.Delete(file); }
            for(int i=0;i<15;i++)h.WearOut();
            Require(coat.Durability==0 && charm.Durability==12 && weapon.Durability==0 &&
                h.BattleHealth==hp+10 && h.BasicDamage==dmg+3 && !h.OrderRune(coat) && h.Repair(coat),"durability and repair");
            Require(h.Repair(weapon) && h.OrderRune(weapon) && !h.Equip(weapon) && h.CollectRune() &&
                !h.CollectRune() && h.Wears("echo"),"returned gear");
            h.Minutes=1440+480;
            h.Reputation=50;
            h.Values["Торг"]=5;
            Require(h.Equip(h.Bag.First(g=>g.Blueprint=="bell")) && h.Discount==25,"rep skill and relic");
            foreach(var (stock,price) in Chronicle.WaysideGoods)
                Require(h.Sale(Chronicle.Goods.Single(g=>g.Name==stock))<price,"no road resale "+stock);
            Require(h.Sale(Chronicle.Goods.Single(g=>g.Name=="Кварц"))<Chronicle.ShardPrice,"no quartz resale");
            foreach(var good in Chronicle.Goods.Where(g=>g.Price>0))
            {
                int cash=h.Coins;
                Require(h.TradeGood(good,false,2) && !h.TradeGood(good,true,-1) && (good.BuyBack==0 ||
                    h.TradeGood(good,true,2) && h.Coins<cash),"no arbitrage "+good.Name);
            }
            h.Minutes=480;
            Require(!h.TradeGood(Chronicle.Goods.First(g=>g.FairOnly),false),"fair only");
            h.Minutes=1080;
            Require(!h.TradeGood(Chronicle.Goods[0],true) && !h.BuyStockGear("guard") && !h.ShopQuartz(),"closed");
        }
        Console.WriteLine($"Outfit: {Outfitting.Plans.Length} designs × 3, protected inputs, three slots, battle, gear wear, repair, saves, fair and resale passed.");
    }
}
