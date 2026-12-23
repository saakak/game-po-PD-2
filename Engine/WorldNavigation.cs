using System.Windows;

namespace LabyrinthOfAncients.Engine;

// World coordinates only. The camera, zoom and the height of a sprite play no role.
internal sealed class WorldNavigation
{
    internal Province Map { get; } = new();
    private const double HalfWidth=.30, HalfDepth=.25;
    private static readonly (int X,int Y)[] Directions=[(1,0),(-1,0),(0,1),(0,-1)];
    // Each navigator has one synchronous search at a time. Reuse its
    // scratch space for the next local leg, without retaining its route.
    private readonly Queue<Point> pending=new();
    private readonly Dictionary<Point,Point> parents=new();
    internal static int Cell(double v) => (int)Math.Floor(v+.5);

    internal bool CanStand(Chronicle state,Point at)
    {
        double world=state.GroundX(at.X);
        double left=world-HalfWidth,right=world+HalfWidth;
        bool valley=state.Region=="Долина";
        if(valley && (at.Y<9 || at.Y>=40 || at.X>=185) && Highway.At(at.X)==null &&
            !NorthBank.Dock(Cell(at.X),Cell(at.Y)) && !Byways.Inland(at.X,at.Y))return false;
        for(int column=Cell(left);column<=Cell(right);column++)
        for(int y=Cell(at.Y-HalfDepth);y<=Cell(at.Y+HalfDepth);y++)
        {
            int x=(int)state.StreetX(column);
            if(valley && Highway.At(x) is {} road)
            {
                if(!state.Overland)return false;
                // The profiles already contain every surveyed column. A
                // distant preview need not load hundreds of terrain chunks.
                char t=road.Tile(x,y);
                if(t is 't' or '#' or '~' || t=='r' && !state.Has("rope.bridge"))return false;
                continue;
            }
            if(valley && ((x==EastWatch.Column && EastWatch.Passage(y) && !state.Has("door")) || (x>=150 && state.Rank<2))) return false;
            if(!valley && (SealMap.Locked(state,x,y) ||
                SealMap.Station(state.Region) is {} station && station.X==x && station.Y==y))return false;
            if(state.Hall is {} hall && hall.Counter(state,x,y))return false;
            if(state.Region=="Дом" && Furniture(state,x,y))return false;
            char tile=Map.Tile(state.Region,x,y);
            if(tile=='s')tile=SealMap.Deck(tile,SealMap.Extended(state));
            if(valley && Byways.Blocked(state,x,y))return false;
            if(tile is '#' or 't') return false;
            if(tile=='~' && !(valley && (Trail.RopeSpan(x,y) && state.Has("rope.bridge") || Byways.Shortcut(state,x,y))) ||
                tile=='+' && !state.Has("causeway"))return false;
        }
        if(valley && left<6 && VelisQuarter.Contains(Cell(at.X),Cell(at.Y)))
        {
            double feet=at.Y+VelisQuarter.FeetPixels/(double)VelisQuarter.Tile;
            if(VelisQuarter.Wet(left,right,feet-.12) || VelisQuarter.Wet(left,right,feet+.12)) return false;
        }
        return true;
    }

    // Test the swept motion in increments smaller than the footprint. A blocked
    // component can slide along the wall, never jump to the opposite side.
    internal Point Move(Chronicle state,Point at,Vector motion)
    {
        int count=Math.Max(1,(int)Math.Ceiling(motion.Length/.10));
        var delta=motion/count;
        for(int i=0;i<count;i++)
        {
            var next=at;
            if(delta.X!=0)
            {
                double x=state.StreetX(state.GroundX(at.X)+delta.X);
                if(CanStand(state,new Point(x,at.Y)))next.X=x;
            }
            if(delta.Y!=0 && CanStand(state,new Point(at.X,at.Y+delta.Y)) &&
                (at.X==next.X || CanStand(state,new Point(next.X,at.Y+delta.Y)))) next.Y+=delta.Y;
            if(next==at) break;
            at=next;
        }
        return at;
    }

    internal bool Clear(Chronicle state,Point from,Point to) =>
        state.Between(Move(state,from,state.Between(from,to)),to).LengthSquared<1e-12;

    // A route may be sampled at any frame rate. Test the whole swept footprint
    // of each small segment, including both sides of a diagonal corner.
    internal bool Straight(Chronicle state,Point from,Point to)
    {
        if(!CanStand(state,from) || !CanStand(state,to))return false;
        Vector delta=state.Between(from,to);
        int n=Math.Max(1,(int)Math.Ceiling(delta.Length/.08));
        var last=from;
        for(int i=1;i<=n;i++)
        {
            var next=i==n ? to : state.Shift(from,delta*(i/(double)n));
            if(!CanStand(state,next))return false;
            if(last.X!=next.X && last.Y!=next.Y &&
               (!CanStand(state,new Point(last.X,next.Y)) || !CanStand(state,new Point(next.X,last.Y))))return false;
            last=next;
        }
        return true;
    }

    // The grid supplies a corridor around solid scenery only. A floor click
    // keeps its fractional endpoint. Empty space needs no grid search at all.
    internal Queue<Point>? TravelPath(Chronicle state,Point from,Point goal,bool interact=false)
    {
        if(interact && CanInteract(state,from,goal))return new();
        if(!interact && Math.Abs(state.Between(from,goal).X)<160 && Straight(state,from,goal))
        {
            var direct=new Queue<Point>();
            if(from!=goal)direct.Enqueue(goal);
            return direct;
        }
        if(!interact && !CanStand(state,goal))return null;
        var centre=interact ? goal : NearestCentre(state,goal,true);
        if(centre is not Point end || Path(state,from,end,interact) is not {} corridor)return null;
        if(!interact && goal!=end)corridor.Enqueue(goal);
        var points=corridor.ToArray();
        var result=new Queue<Point>();
        for(int i=0;i<points.Length;)
        {
            // Prefer a long visible stretch. Skip intermediate points on
            // straight roads when testing shortcuts on the regional map.
            int aim=Math.Min(points.Length-1,i+55);
            for(;aim>i;aim--)
            {
                if(aim<points.Length-1 && aim<i+55 && points[aim]-points[aim-1]==points[aim+1]-points[aim])continue;
                if(state.Overland && !FollowsRoad(from,points[aim]))continue;
                if(Straight(state,from,points[aim]))break;
            }
            if(aim==i && !Straight(state,from,points[aim]))return null;
            result.Enqueue(from=points[aim]);
            i=aim+1;
        }
        return result;
    }

    // Keep a planned journey on the ochre trail through bends. This is a
    // preference for long walks, not a collision rule. Manual controls, a
    // click in a meadow or a detour to a side trail still use free movement.
    private static bool FollowsRoad(Point from,Point to)
    {
        if(Highway.At(from.X) is not {} road || Highway.At(to.X)!=road ||
            Math.Abs(to.X-from.X)<3 || Math.Abs(road.Centre(Cell(from.X))-from.Y)>1 ||
            Math.Abs(road.Centre(Cell(to.X))-to.Y)>1)return true;
        double slope=(to.Y-from.Y)/(to.X-from.X);
        int last=(int)Math.Max(from.X,to.X);
        for(int x=(int)Math.Ceiling(Math.Min(from.X,to.X));x<last;x++)
            if(Math.Abs(road.Centre(x)-(from.Y+slope*(x-from.X)))>1.05)return false;
        return true;
    }

    // Locate a valid placement for a saved position or transition. Valid fractional
    // coordinates remain unchanged. Only the local neighbourhood needs searching.
    internal Point Spawn(Chronicle state,Point requested)
    {
        if(CanStand(state,requested)) return requested;
        return NearestCentre(state,requested,false)
            ?? throw new System.IO.InvalidDataException("Нет свободного места для появления героя.");
    }

    private Point? NearestCentre(Chronicle state,Point at,bool connected)
    {
        int x=Cell(state.GroundX(at.X)),y=Cell(at.Y);
        for(int radius=0;radius<=8;radius++)
        for(int dx=-radius;dx<=radius;dx++)
        for(int dy=-radius;dy<=radius;dy++)
        {
            if(Math.Abs(dx)+Math.Abs(dy)!=radius) continue;
            Point candidate=new(state.StreetX(x+dx),y+dy);
            if(CanStand(state,candidate) && (!connected || Straight(state,at,candidate))) return candidate;
        }
        return null;
    }

    // Plan the long parts along the surveyed road, leaving the same local
    // search at both ends (including side paths, bridge choices and NPCs).
    // No flood fill of 4,000 columns for every change of the quest marker.
    internal Queue<Point>? Path(Chronicle state,Point from,Point goal,bool interact=false)
    {
        if(!state.Overland)return LocalPath(state,from,goal,interact);
        double a=state.GroundX(from.X),b=state.GroundX(goal.X);
        if(Math.Abs(a-b)<96)return LocalPath(state,from,goal,interact);
        bool forward=a<b;
        var path=new Queue<Point>();
        foreach(var road in Highway.Both)
        {
            var leg=forward?road:Highway.Both[1-road.Index];
            int lo=Math.Max(leg.Start+28,(int)Math.Ceiling(Math.Min(a,b))+32);
            int hi=Math.Min(leg.Start+Highway.Length-29,(int)Math.Floor(Math.Max(a,b))-32);
            if(lo>=hi)continue;
            int first=leg.First+(forward?lo:hi)-leg.Start;
            int last=leg.First+(forward?hi:lo)-leg.Start;
            Point join=new(first,leg.Centre(first));
            if(LocalPath(state,from,join,false) is not {} start)return null;
            foreach(var p in start)path.Enqueue(p);
            int row=(int)join.Y;
            for(int x=first;x!=last;)
            {
                x+=forward?1:-1;
                path.Enqueue(new Point(x,row));
                int y=leg.Centre(x);
                while(row!=y){row+=Math.Sign(y-row);path.Enqueue(new Point(x,row));}
            }
            from=new Point(last,row);
        }
        if(LocalPath(state,from,goal,interact) is not {} finish)return null;
        foreach(var p in finish)path.Enqueue(p);
        return path;
    }

    private Queue<Point>? LocalPath(Chronicle state,Point from,Point goal,bool interact)
    {
        if(NearestCentre(state,from,true) is not Point start) return null;
        if(!interact && !CanStand(state,goal)) return null;
        double a=state.GroundX(start.X),b=state.GroundX(goal.X);
        double west=Math.Min(a,b)-72,east=Math.Max(a,b)+72;
        pending.Clear();
        parents.Clear();
        parents[start]=start;
        pending.Enqueue(start);
        while(pending.TryDequeue(out var here))
        {
            if(interact ? CanInteract(state,here,goal) : here==goal)
            {
                var way=new Stack<Point>();
                for(var at=here;at!=start;at=parents[at]) way.Push(at);
                if(start!=from) way.Push(start);
                return new Queue<Point>(way);
            }
            foreach(var (dx,dy) in Directions)
            {
                double world=state.GroundX(here.X)+dx;
                if(state.Overland && (world<west || world>east))continue;
                var next=new Point(state.StreetX(world),here.Y+dy);
                if(parents.ContainsKey(next) || !CanStand(state,next)) continue;
                // The western river and southern beaches run between cells.
                if(state.Region=="Долина" && Highway.At(next.X)==null &&
                    (next.X<=6 || next.X>=184 || Math.Min(next.Y,here.Y)<9 || Math.Max(next.Y,here.Y)>=40) &&
                    !Clear(state,here,next))continue;
                parents[next]=here;
                pending.Enqueue(next);
            }
        }
        return null;
    }

    // Only the bases block movement. Wall shelves, mats and the large
    // overhangs behind the furniture never cut off the route to a corner.
    internal static bool Furniture(Chronicle s,int x,int y)=>
        y==5 && (x is >=3 and <=5 || (s.Name=="Мечник"?x==13:x is >=12 and <=14)) ||
        y==4 && x is >=3 and <=5 || y==3 && (x is 2 or 3 or 4 or 15 or 16) ||
        y==7 && x is 15 or 16 ||
        y==9 && ((x is 3 or 4 && s.Has("home.furnace")) || x==5 && s.Has("home.anvil") ||
            s.Name=="Друид" && x is >=12 and <=14);

    internal const double Reach=1.9;
    internal bool CanInteract(Chronicle state,Point from,Point goal)
    {
        Vector delta=state.Between(from,goal);
        if(delta.LengthSquared>=Reach*Reach) return false;
        // A locked gate can be operated from the adjacent approach cell.
        if(state.Region=="Долина" && goal==new Point(EastWatch.Column,EastWatch.Road) && !state.Has("door"))
            return Math.Abs(from.Y-EastWatch.Road)<1;
        if(SealMap.Station(state.Region) is {} post && goal==new Point(post.X,post.Y))
            return !SealMap.Locked(state,post.X,post.Y) && CanStand(state,from) && SealMap.AtControls(post,from.X,from.Y);
        if(state.Hall is {} hall && goal==new Point(Passage.Merchant.X,Passage.Merchant.Y))
            return hall.AtCounter(state,from) && CanStand(state,from);
        if(state.Region=="Дом" && goal.Y==5 && goal.X is 4 or 13)
        {
            // Operate the bed or worktop from its free side, never stand on it.
            double inset=goal.X==4 || state.Name!="Мечник"?1.5:.5;
            if(from.Y<goal.Y-.5 || (from.Y<=goal.Y+.5 && Math.Abs(from.X-goal.X)<inset))return false;
            return CanStand(state,from);
        }
        return Clear(state,from,goal);
    }

    internal Point Follow(Chronicle state,Point at,Queue<Point> route,double budget,out bool blocked) =>
        Follow(state,at,route,budget,out blocked,out _);

    internal Point Follow(Chronicle state,Point at,Queue<Point> route,double budget,out bool blocked,out double clockDistance)
    {
        blocked=false;
        clockDistance=0;
        while(budget>1e-7 && route.TryPeek(out var target))
        {
            Vector delta=state.Between(at,target);
            double length=delta.Length;
            if(length<1e-7) { route.Dequeue(); continue; }
            double step=Math.Min(length,budget);
            var next=Move(state,at,delta*(step/length));
            if((next-at).LengthSquared<1e-14)
            {
                blocked=true;
                route.Clear();
                break;
            }
            clockDistance+=state.ClockDistance(at,next);
            at=next;
            budget-=step;
            if((at-target).LengthSquared<1e-12) { at=target; route.Dequeue(); }
        }
        return at;
    }
}
