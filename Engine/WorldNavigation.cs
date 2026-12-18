using System.Windows;

namespace LabyrinthOfAncients.Engine;

// World coordinates only. The camera, zoom and the height of a sprite play no role.
internal sealed class WorldNavigation
{
    internal Province Map { get; } = new();
    private const double HalfWidth=.30, HalfDepth=.25;
    private static readonly (int X,int Y)[] Directions=[(1,0),(-1,0),(0,1),(0,-1)];
    internal static int Cell(double v) => (int)Math.Floor(v+.5);

    internal bool CanStand(Chronicle state,Point at)
    {
        double left=at.X-HalfWidth,right=at.X+HalfWidth;
        bool valley=state.Region=="Долина";
        if(valley && at.Y>=45.12 && !Byways.Inland(at.X,at.Y))return false;
        for(int x=Cell(left);x<=Cell(right);x++)
        for(int y=Cell(at.Y-HalfDepth);y<=Cell(at.Y+HalfDepth);y++)
        {
            if(valley && ((x==EastWatch.Column && EastWatch.Passage(y) && !state.Has("door")) || (x>=150 && state.Rank<2))) return false;
            if(!valley && SealMap.Locked(state,x,y)) return false;
            if(state.Hall is {} hall && hall.Counter(state,x,y))return false;
            if(state.Region=="Дом" && Furniture(state,x,y))return false;
            char tile=Map.Tile(state.Region,x,y);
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
            if(delta.X!=0 && CanStand(state,new Point(at.X+delta.X,at.Y))) next.X+=delta.X;
            if(delta.Y!=0 && CanStand(state,new Point(at.X,at.Y+delta.Y)) &&
                (at.X==next.X || CanStand(state,new Point(next.X,at.Y+delta.Y)))) next.Y+=delta.Y;
            if(next==at) break;
            at=next;
        }
        return at;
    }

    internal bool Clear(Chronicle state,Point from,Point to) =>
        (Move(state,from,to-from)-to).LengthSquared<1e-12;

    // A route may be sampled at any frame rate. Test the whole swept footprint
    // of each small segment, including both sides of a diagonal corner.
    internal bool Straight(Chronicle state,Point from,Point to)
    {
        if(!CanStand(state,from) || !CanStand(state,to))return false;
        Vector delta=to-from;
        int n=Math.Max(1,(int)Math.Ceiling(delta.Length/.08));
        var last=from;
        for(int i=1;i<=n;i++)
        {
            var next=i==n ? to : from+delta*(i/(double)n);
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
        if(!interact && Straight(state,from,goal))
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
            int aim=points.Length-1;
            for(;aim>i;aim--)
            {
                if(aim<points.Length-1 && points[aim]-points[aim-1]==points[aim+1]-points[aim])continue;
                if(Straight(state,from,points[aim]))break;
            }
            if(aim==i && !Straight(state,from,points[aim]))return null;
            result.Enqueue(from=points[aim]);
            i=aim+1;
        }
        return result;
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
        int x=Cell(at.X),y=Cell(at.Y);
        for(int radius=0;radius<=8;radius++)
        for(int dx=-radius;dx<=radius;dx++)
        for(int dy=-radius;dy<=radius;dy++)
        {
            if(Math.Abs(dx)+Math.Abs(dy)!=radius) continue;
            Point candidate=new(x+dx,y+dy);
            if(CanStand(state,candidate) && (!connected || Straight(state,at,candidate))) return candidate;
        }
        return null;
    }

    internal Queue<Point>? Path(Chronicle state,Point from,Point goal,bool interact=false)
    {
        if(NearestCentre(state,from,true) is not Point start) return null;
        if(!interact && !CanStand(state,goal)) return null;
        var pending=new Queue<Point>();
        var parents=new Dictionary<Point,Point> { [start]=start };
        pending.Enqueue(start);
        while(pending.TryDequeue(out var here))
        {
            if(interact ? (here-goal).LengthSquared<=1.9*1.9 && CanInteract(state,here,goal) : here==goal)
            {
                var way=new Stack<Point>();
                for(var at=here;at!=start;at=parents[at]) way.Push(at);
                if(start!=from) way.Push(start);
                return new Queue<Point>(way);
            }
            foreach(var (dx,dy) in Directions)
            {
                var next=new Point(here.X+dx,here.Y+dy);
                if(parents.ContainsKey(next) || !CanStand(state,next)) continue;
                // The western river and southern beaches run between cells.
                if(state.Region=="Долина" && (next.X<=6 || next.Y>45 || here.Y>45) && !Clear(state,here,next)) continue;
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
        Vector delta=goal-from;
        if(delta.LengthSquared>=Reach*Reach) return false;
        // A locked gate can be operated from the adjacent approach cell.
        if(state.Region=="Долина" && goal==new Point(EastWatch.Column,EastWatch.Road) && !state.Has("door"))
            return Math.Abs(from.Y-EastWatch.Road)<1;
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

    internal Point Follow(Chronicle state,Point at,Queue<Point> route,double budget,out bool blocked)
    {
        blocked=false;
        while(budget>1e-7 && route.TryPeek(out var target))
        {
            Vector delta=target-at;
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
            at=next;
            budget-=step;
            if((at-target).LengthSquared<1e-12) { at=target; route.Dequeue(); }
        }
        return at;
    }
}
