using System;
using LabyrinthOfAncients.Models;

namespace LabyrinthOfAncients.Engine;

public enum RoomObject { Exit, Chest, Merchant, Mechanism }

/// <summary>Объекты одного зала. Смена комнаты создаёт новый экземпляр целиком.</summary>
public sealed class RoomScene
{
    internal RoomScene(int width, int height, int side = 0)
    {
        Entrance = new GridPosition(Math.Min(1, width - 1), height / 2);
        ExitNormal = side == 0 ? new GridPosition(1, 0) : new GridPosition(0, side);
        Exit = side == 0 ? new GridPosition(Math.Max(0, width - 2), height / 2)
            : new GridPosition(width / 2, side < 0 ? 1 : height - 2);
    }

    public GridPosition Entrance { get; }
    public GridPosition ExitNormal { get; }

    internal GridPosition ExitWall=>new(Exit.X+ExitNormal.X,Exit.Y+ExitNormal.Y);
    internal bool InExitWall(int x,int y)
    {
        var wall=ExitWall;
        return ExitNormal.X!=0?x==wall.X && Math.Abs(y-wall.Y)<=1:y==wall.Y && Math.Abs(x-wall.X)<=1;
    }

    public bool HasOpening(int floorX, int floorY, int wallX, int wallY)
        => (floorX == Entrance.X && floorY == Entrance.Y && wallX == floorX - 1 && wallY == floorY)
        || (floorX == Exit.X && floorY == Exit.Y && wallX == floorX + ExitNormal.X && wallY == floorY + ExitNormal.Y);

    public GridPosition Exit { get; }
    public GridPosition? Chest { get; internal set; }
    public GridPosition? Merchant { get; internal set; }
    public bool RareChest { get; internal set; }
    public bool ChestOpened { get; internal set; }
    public bool IsCleared { get; internal set; }
    public bool ExitConsumed { get; internal set; }
    public GateTrial? Trial { get; internal set; }
    public double GateOpenProgress { get; private set; }
    public double ChestOpenProgress { get; private set; }
    public double EntranceCloseProgress { get; private set; }

    public void AdvanceAnimation(double seconds)
    {
        double dt = Math.Clamp(seconds, 0, 0.1);
        EntranceCloseProgress = Math.Min(1, EntranceCloseProgress + dt / 0.65);
        if (IsCleared) GateOpenProgress = Math.Min(1, GateOpenProgress + dt / 0.8);
        if (ChestOpened) ChestOpenProgress = Math.Min(1, ChestOpenProgress + dt / 0.45);
    }

    public GridPosition? PositionOf(RoomObject kind) => kind switch
    {
        RoomObject.Exit => Exit,
        RoomObject.Mechanism when Trial is { Claimed: false } => Exit,
        RoomObject.Chest => Chest,
        RoomObject.Merchant => Merchant,
        _ => null
    };
}
