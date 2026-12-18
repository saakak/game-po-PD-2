using System.Windows;

namespace LabyrinthOfAncients.Engine;

// Transit between two battle boards uses the same locomotion, camera and
// interaction radius as the town. A save in transit carries its exact way out.
public sealed record Passage(string Site,int Next,double ReturnX,double ReturnY)
{
    internal const string Map="Каменный переход";
    internal const string Mine="mine";
    internal const int First=2,Last=22;
    internal static readonly Landmark Back=new(Map,First,7,"hall.out","Обратно к выходу");
    internal static readonly Landmark Ahead=new(Map,Last,4,"hall.in","Войти в зал");
    internal static readonly Landmark Merchant=new(Map,12,5,"hall.shop","Лавка Сайры");
    internal static readonly Landmark[] Doors=[Back,Ahead,Merchant];
    internal RoadDungeon? Dungeon=>RoadDungeon.Find(Site);
    internal bool Tower=>Site==RoadDungeon.Spire;
    internal string Title=>Dungeon?.Name??"Кристальная штольня";
    internal int Total(Chronicle s)=>Dungeon is {} site?s.RoomCount(site):3;
    internal string Label(Chronicle s)=>(Tower?"Этаж ":"Зал ")+Next+"/"+Total(s);
    internal bool Shop(Chronicle s)=>Tower && (Next==1 || Next%5==1 || Next<=25 && s.DrawLot(702+Next,5)==0);
    internal bool Counter(Chronicle s,int x,int y)=>y==Merchant.Y && Math.Abs(x-Merchant.X)<=1 && Shop(s);
    internal bool AtCounter(Chronicle s,Point from)=>from.Y>Merchant.Y+.5 && Shop(s) &&
        (from-new Point(Merchant.X,Merchant.Y)).LengthSquared<WorldNavigation.Reach*WorldNavigation.Reach;
    // The sill is the first walkable cell. The 3 × 2 masonry above it is
    // reserved for the arch, with no underlying floor or wall sprites.
    internal static bool ArchCell(int x,int y)=>Inside(Back,x,y) || Inside(Ahead,x,y);
    private static bool Inside(Landmark d,int x,int y)=>Math.Abs(x-d.X)<=1 && y<d.Y && y>=d.Y-2;
    internal static char Terrain(int x,int y)
    {
        if(x is <1 or >23 || y is <3 or >10)return '#';
        if(x is >=9 and <=14)return y is >=5 and <=9?'.':'#';
        if(x is >=6 and <=8 && y is >=4 and <=9)return '=';
        if(x is >=15 and <=18 && y is >=4 and <=8)return '=';
        return (x<6?y is >=7 and <=9:y is >=4 and <=6)?'=':'#';
    }
    internal bool Valid(Chronicle s)
    {
        if(s.Region!=Map || s.Battle!=null || !s.Has("awake") || Next<1 || Next>Total(s) ||
            !double.IsFinite(ReturnX) || !double.IsFinite(ReturnY) ||
            s.X<.5 || s.X>23.5 || s.Y<2.5 || s.Y>10.5 || Terrain(WorldNavigation.Cell(s.X),WorldNavigation.Cell(s.Y))=='#')return false;
        int x=Chronicle.MineX,y=Chronicle.MineY;
        if(Site==Mine)
        {
            if(!s.Investigating || s.MineProgress+1!=Next)return false;
        }
        else
        {
            if(Dungeon is not {} site || !Byways.Active(s,site.Id) || s.DepthOf(site)+1!=Next || !s.Surveyed(site))return false;
            x=site.Door.X;y=site.Door.Y;
        }
        return Math.Pow(ReturnX-x,2)+Math.Pow(ReturnY-y,2)<WorldNavigation.Reach*WorldNavigation.Reach;
    }
}

public sealed partial class Chronicle
{
    public Passage? Hall {get;set;}
    internal bool InPassage=>Hall!=null;
    internal bool EnterHall(string id)
    {
        if(InPassage || Battle!=null || !Has("awake"))return false;
        int next;
        if(id==Passage.Mine)
        {
            if(Region!="Долина" || !InReachOf("mine",MineX,MineY) || !Investigating || MineProgress>=3)return false;
            next=MineProgress+1;
        }
        else
        {
            if(RoadDungeon.Find(id) is not {} site || !Byways.Active(this,id) || !Trail.Nearby(this,site.Door) || Completed(site))return false;
            next=DepthOf(site)+1;
            Flags.Add("map."+id);
        }
        Hall=new(id,next,X,Y);
        Region=Passage.Map;X=Passage.First+2.25;Y=8;
        return true;
    }
    private bool LeaveHall(Landmark door)
    {
        if(Hall is not {} hall || !hall.Valid(this) || !InReachOf(door.Id,door.X,door.Y))return false;
        Region=hall.Dungeon?.Door.Region??"Долина";
        X=hall.ReturnX;Y=hall.ReturnY;Hall=null;
        return true;
    }
    internal bool WalkOut()=>LeaveHall(Passage.Back);
    internal CaveEncounter? CrossThreshold()
    {
        if(Hall is not {} hall || (hall.Dungeon is {} site?DescentProblem(site)!=null:NeedsRest))return null;
        var local=new Point(X,Y);
        if(!LeaveHall(Passage.Ahead))return null;
        var encounter=hall.Dungeon is {} tower?Descend(tower):OpenMine()?new CaveEncounter(this,hall.Next):null;
        if(encounter!=null)return encounter;
        Hall=hall;Region=Passage.Map;X=local.X;Y=local.Y;
        return null;
    }
}
