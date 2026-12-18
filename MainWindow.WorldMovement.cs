using System.Windows;
using LabyrinthOfAncients.Engine;

namespace LabyrinthOfAncients;

public partial class MainWindow
{
    private readonly WorldNavigation navigation=new();
    private Province land => navigation.Map;
    private Point Traveller => new(story.X,story.Y);

    private readonly Dictionary<string,TownResident> residents=Routine.All
        .ToDictionary(r=>r.Id,r=>new TownResident(r));

    // A closed stall remains a destination, even after its owner has walked home.
    private Point PositionOf(Landmark p) => story.ContactAt(p.Id,new Point(p.X,p.Y));

    private IEnumerable<Landmark> Neighbours()
    {
        if(story.Region!="Долина")yield break;
        foreach(var p in Routine.Passers)
        {
            var person=residents[p.Id];
            if(person.Visible && person.Nearby(story))yield return p;
        }
    }

    private void PlaceTraveller(Point position)
    {
        EndPointer(false);
        route.Clear();
        destination=null;
        foreach(var resident in residents.Values) resident.Bind(navigation,story);
        camera=navigation.Spawn(story,position);
        story.X=camera.X; story.Y=camera.Y;
        lookLeft=bearLeft=bearWalking=false;
        bearStride=0;
        bearPosition=camera;
        bearTrail.Clear();
        if(story.Name=="Друид")
        {
            double gap=BearGap;
            foreach(var offset in new[]{new Vector(-gap,0),new Vector(gap,0),new Vector(0,-gap),
                new Vector(0,gap),new Vector(-1,0),new Vector(1,0),new Vector(0,-1),new Vector(0,1)})
            {
                var spot=camera+offset;
                if(!navigation.CanStand(story,spot) || !navigation.Clear(story,camera,spot)) continue;
                bearPosition=spot;
                break;
            }
        }
    }

    private Point bearPosition;
    private Queue<Point> bearTrail=new();
    private double BearGap => story.BearStage switch {0=>1,1=>1.35,2=>1.65,_=>1.95};
    private double BearDepth => Math.Abs(bearPosition.X-story.X)<BearGap && bearPosition.Y-story.Y<2.1
        ? Math.Min(story.Y-.001,bearPosition.Y) : bearPosition.Y;

    private void MoveWorld(Vector input,double dt)
    {
        if(story.Region=="Долина" || story.Overseas)
            foreach(var (id,npc) in residents)
                npc.Advance(navigation,story,dt,destination?.Id==id && !npc.Plan.Merchant);

        double budget=dt*(showing ? 9 : story.Pace);
        var before=Traveller;
        Point next=before;
        if(pointerDown && SteerPointer(Seconds,budget) is Vector direction)
        {
            route.Clear(); destination=null;
            next=navigation.Move(story,before,direction);
        }
        else if(input.LengthSquared>0)
        {
            route.Clear(); destination=null;
            input.Normalize();
            next=navigation.Move(story,before,input*budget);
        }
        else if(route.Count>0)
        {
            next=navigation.Follow(story,before,route,budget,out bool blocked);
            if(blocked) { destination=null; Tell("Проход закрыт."); }
        }
        else if(destination is Landmark target)
        {
            destination=null;
            if(!LocalPlaces().Concat(Neighbours()).Contains(target))
                Tell("Цель больше недоступна. Проверь журнал.");
            else if(navigation.CanInteract(story,before,PositionOf(target))) Visit(target);
            else Tell("Не удаётся подойти");
            return;
        }

        story.X=next.X; story.Y=next.Y;
        if(Math.Abs(next.X-before.X)>.0001)lookLeft=next.X<before.X;
        double distance=(next-before).Length;
        if(distance>0)
        {
            story.WalkTime(distance);
            walkCycle+=distance;
            if(walkCycle>=1)
            {
                walkCycle--;
                char tile=land.Tile(story.Region,WorldNavigation.Cell(story.X),WorldNavigation.Cell(story.Y));
                gameAudio.PlayStep(story.Mounted ? "hooves" : story.Region=="Дом" || tile is 'b' or '+' || tile=='~' ? "floorboards" :
                    story.InChambers ? "stone" : "step");
            }
        }
        var lastBear=bearPosition;
        if(story.Name=="Друид" && (distance>0 || bearTrail.Count>0)) FollowTraveller(before,next,budget);
        var bearDelta=bearPosition-lastBear;
        bearWalking=bearDelta.LengthSquared>1e-8;
        if(bearWalking)bearStride=(bearStride+bearDelta.Length)%1;
        if(Math.Abs(bearDelta.X)>.0001)bearLeft=bearDelta.X<0;
        camera+=(next-camera)*(1-Math.Exp(-11*dt));
        land.Warm(story);
        DrawProvince(distance>0);
    }

    private void FollowTraveller(Point before,Point next,double budget)
    {
        // Follow the traveller's footsteps instead of drawing the cub through a wall.
        if(before!=next && (bearTrail.Count==0 || (bearTrail.Last()-before).Length>.1)) bearTrail.Enqueue(before);
        double gap=(bearPosition-next).Length-BearGap;
        if(gap<=.01 && bearTrail.Count<Math.Ceiling(BearGap*10)+3) return;
        // Catch up after corners, even if the traveller is already standing
        // still. Follow the actual route; never interpolate across a wall.
        double step=gap>.01 ? Math.Min(gap,budget*Math.Min(1.6,1+gap*.35)) : budget;
        bearPosition=navigation.Follow(story,bearPosition,bearTrail,step,out bool blocked);
        if(blocked) bearTrail=navigation.TravelPath(story,bearPosition,next,true) ?? new();
    }
}
