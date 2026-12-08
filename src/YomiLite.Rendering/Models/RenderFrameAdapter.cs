using YomiLite.Core;

namespace YomiLite.Rendering.Models;

/// <summary>Проецирует снимок Core в систему координат сцены.</summary>
public static class RenderFrameAdapter
{
    // Core.ArenaState не задаёт потолок; это опорная высота представления для RenderFrame.ArenaHeight.
    private const double DefaultPresentationHeight = 6;

    public static RenderFrame FromSnapshot(FrameSnapshot snapshot) =>
        new(
            FrameIndex: snapshot.FrameIndex,
            WorldLeft: ToWorldUnits(snapshot.Arena.LeftBound),
            WorldRight: ToWorldUnits(snapshot.Arena.RightBound),
            WorldFloorY: ToWorldUnits(snapshot.Arena.FloorY),
            ArenaHeight: DefaultPresentationHeight,
            Player1: ToRenderFighter(snapshot.Player1),
            Player2: ToRenderFighter(snapshot.Player2));

    private static RenderFighter ToRenderFighter(FighterSnapshot fighter) =>
        new(ToWorldUnits(fighter.Position.X),
            ToWorldUnits(fighter.Position.Y),
            fighter.Facing == FacingDirection.Left ? -1 : 1);

    private static double ToWorldUnits(int coordinate) =>
        coordinate / (double)SimulationConstants.UnitsPerWorldUnit;
}
