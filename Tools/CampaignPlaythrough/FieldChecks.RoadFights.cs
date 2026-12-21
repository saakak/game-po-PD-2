#nullable disable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LabyrinthOfAncients.Engine;
using LabyrinthOfAncients.Models;

internal sealed partial class FieldChecks
{
    // Begin at the recommended level with the starter kit. Each role sees a
    // different world seed. Do not edit HP, attack, encounter or reward state.
    private void RoadFights(bool bandits=false)
    {
        int seed=19;
        foreach(var role in new[]{"Мечник","Друид","Крюкарь"})
        {
            New(role);
            State.WorldSeed=seed++;
            State.Region="Долина";
            State.Flags.UnionWith(["door","awake","cub.fed"]);
            State.Rank=2;
            foreach(var road in Highway.Both)
            {
                var place=bandits?RoadThreat.Raiders(State,road):RoadThreat.Active(State,road);
                Test(place.Bandits==bandits && RoadThreat.VisibleCamps(State,road).Distinct().Count()==2,
                    "two separate camps "+place.Place.Id);
                var e=place.Trip;
                var town=PostHouse.Stops[road.Index+1].Id;
                int x=place.Place.X;
                var start=new Point(x-14,road.Centre(x-14));
                State.Gain((e.Level-State.Level)*80);
                call("PlaceTraveller",start);tick(2);
                int price=State.EntryPrice(e),energy=State.Energy,cash=State.Coins;
                int stock=State.Get(e.Spoils),xp=State.Experience;
                Test(!State.Has(place.Discovery) && State.BeginExcursion(e)==null,"no distance activation "+role);
                // Across the encounter, without accepting it.
                for(int n=-14;n<14;n++)
                {
                    int next=x+n+1;
                    call("Walk",next,road.Centre(next),null);
                    Hike();
                }
                Test(Combat==null && State.Has(place.Discovery) && State.Energy==energy && State.Coins==cash &&
                    State.X==x+14,"walk past by choice "+e.Name);
                State.RoadDestination=town;
                KeyPress(Key.M);
                var row=Options.Children.OfType<Panel>().Single(p=>Equals(p.Tag,"atlas.stops"));
                var link=row.Children.OfType<Button>().Single(b=>Equals(b.Tag,place.Place.Id));
                if(role=="Мечник")Shot("trail-danger-map-"+road.Index);
                link.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Hike();
                Test(place.Nearby(State) && State.Coins==cash && State.Energy==energy &&
                    State.RoadDestination==town && Combat==null,"optional card "+role+" "+e.Name);
                if(role=="Мечник")
                {
                    Shot("trail-danger-card-"+road.Index);
                    KeyPress(Key.Escape);Shot("trail-danger-"+road.Index);
                    KeyPress(Key.F);
                }
                Pick("Вступить в бой");
                Test(Combat?.Trip==e && Combat.Group && State.Energy==energy-price,"combat ticket "+role);
                if(role=="Мечник")
                {
                    call("ActionButton_Click",null,new RoutedEventArgs());tick(2);
                    Reload();
                    Test(Combat==null && !State.Closed(e) && State.Coins==cash && place.Nearby(State),"retreat");
                    KeyPress(Key.F);Pick("Вступить в бой");
                    Test(Combat?.Trip==e && State.Energy==energy-price,"no second ticket after retreat");
                }
                FightTurn(Combat);
                int turn=Combat.State.Turn;
                Reload();
                Test(Combat?.Trip==e && Combat.State.Turn==turn && place.Visible(State) &&
                    State.Energy==energy-price,"mid-fight save "+role);
                if(role=="Мечник")Shot("trail-battle-"+road.Index);
                if(bandits)Test(Combat.Foes.Any(u=>u.Kind==EnemyType.Poacher) &&
                    Combat.Foes.Any(u=>u.Kind==EnemyType.Highwayman),"bow and sabre after reload");
                for(int i=0;i<60 && Combat!=null && !Combat.Won;i++)FightTurn(Combat);
                Test(Combat?.Won==true && !State.Closed(e) && State.Coins==cash,
                    $"manual exit {role} {e.Name} · HP {Combat?.State.Hp}, turn {Combat?.State.Turn}");
                Reload();
                Test(Combat?.Won==true && State.Coins==cash && !State.Closed(e),"no payout after reload");
                for(int i=0;i<20 && !Combat.CanExit;i++)
                {
                    var f=Combat;
                    var exit=f.Grid.Room.Exit;
                    var path=f.Grid.FindPath(f.Player.X,f.Player.Y,exit.X,exit.Y,Array.Empty<UnitBase>());
                    Tile(path[Math.Min(2,path.Count-1)]);
                }
                KeyPress(Key.F);
                Test(Combat==null && State.Closed(e) && State.Coins==cash+e.Purse && State.Get(e.Spoils)==stock+1 &&
                    State.Experience==xp+e.Xp && place.Nearby(State),"reward on return "+role+" "+e.Foe);
                if(role=="Мечник")Shot("trail-victory-"+road.Index);
                Pick("Продолжить путь");
                Test(((Landmark)get("destination"))?.Id==town,"resume after combat "+town);
                call("RouteButton_Click",null,new RoutedEventArgs());tick(1);Reload();
                Test(State.Closed(e) && State.BeginExcursion(e)==null && State.Coins==cash+e.Purse &&
                    State.Get(e.Spoils)==stock+1 && State.Get("wins."+e.Id)==1,"one reward across saves");
            }
            Exit();
        }
    }
}
