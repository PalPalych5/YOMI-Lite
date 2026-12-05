using YomiLite.Core;

namespace YomiLite.Rendering.Models;

/// <summary>Projects the Core snapshot into the coordinate space used by the scene.</summary>
public static class RenderFrameAdapter
{
    private const double VisibleHeight = 6;

    public static RenderFrame FromSnapshot(FrameSnapshot snapshot) =>
        new(
            FrameIndex: snapshot.FrameIndex,
            WorldLeft: ToWorldUnits(snapshot.Arena.LeftBound),
            WorldRight: ToWorldUnits(snapshot.Arena.RightBound),
            WorldFloorY: ToWorldUnits(snapshot.Arena.FloorY),
            ArenaHeight: VisibleHeight,
            Player1: ToRenderFighter(snapshot.Player1),
            Player2: ToRenderFighter(snapshot.Player2));

    private static RenderFighter ToRenderFighter(FighterSnapshot fighter) =>
        new(ToWorldUnits(fighter.Position.X),
            ToWorldUnits(fighter.Position.Y),
            fighter.Facing == FacingDirection.Left ? -1 : 1);

    private static double ToWorldUnits(int coordinate) =>
        coordinate / (double)SimulationConstants.UnitsPerWorldUnit;
}
