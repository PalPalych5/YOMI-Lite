using Avalonia;
using Xunit;
using YomiLite.Core;
using YomiLite.Rendering.Geometry;
using YomiLite.Rendering.Models;

namespace YomiLite.App.Tests;

public sealed class SceneIntegrationTests
{
    [Fact]
    public void InitialCoreSnapshotProducesTheRealArenaAndSpawns()
    {
        var simulator = new SimulationEngine();
        var snapshot = simulator.CreateSnapshot(simulator.CreateInitialState());

        var frame = RenderFrameAdapter.FromSnapshot(snapshot);

        Assert.Equal(0, frame.FrameIndex);
        Assert.Equal(-6, frame.WorldLeft);
        Assert.Equal(6, frame.WorldRight);
        Assert.Equal(0, frame.WorldFloorY);
        Assert.Equal(-SimulationConstants.DefaultSpawnOffsetX / 1000.0, frame.Player1.X);
        Assert.Equal(SimulationConstants.DefaultSpawnOffsetX / 1000.0, frame.Player2.X);
        Assert.Equal(0, frame.Player1.Y);
        Assert.Equal(0, frame.Player2.Y);
        Assert.Equal(1, frame.Player1.Facing);
        Assert.Equal(-1, frame.Player2.Facing);
        Assert.Null(frame.Impact);
    }

    [Fact]
    public void SnapshotWithAsymmetricWallsPreservesTheFloorAndFootAnchors()
    {
        var snapshot = new FrameSnapshot
        {
            FrameIndex = 42,
            Arena = new ArenaState(FloorY: 1250, LeftBound: -4500, RightBound: 7750),
            Player1 = new FighterSnapshot { Position = new(-3125, 1250), Facing = FacingDirection.Left },
            Player2 = new FighterSnapshot { Position = new(2500, 3875), Facing = FacingDirection.Right }
        };

        var frame = RenderFrameAdapter.FromSnapshot(snapshot);

        Assert.Equal(42, frame.FrameIndex);
        Assert.Equal(-4.5, frame.WorldLeft);
        Assert.Equal(7.75, frame.WorldRight);
        Assert.Equal(1.25, frame.WorldFloorY);
        Assert.Equal(new RenderFighter(-3.125, 1.25, -1), frame.Player1);
        Assert.Equal(new RenderFighter(2.5, 3.875, 1), frame.Player2);
    }

    [Theory]
    [InlineData(1600, 500)]
    [InlineData(340, 800)]
    [InlineData(240, 100)]
    [InlineData(4, 0.5)]
    public void CameraKeepsBothWallsVisibleAndPinsTheFloor(double width, double height)
    {
        var camera = CoordinateTransform.ForViewport(new Size(width, height), -4.5, 7.75, 1.25, 6);
        var leftFoot = camera.ToScreen(-4.5, 1.25);
        var rightFoot = camera.ToScreen(7.75, 1.25);

        Assert.True(camera.IsValid);
        Assert.InRange(leftFoot.X, 0, width);
        Assert.InRange(rightFoot.X, leftFoot.X, width);
        Assert.Equal(height - Math.Min(1, height / 2), leftFoot.Y, 8);
        Assert.Equal(leftFoot.Y, rightFoot.Y);
        Assert.True(camera.ToScreen(2.5, 3.875).Y < leftFoot.Y);
        Assert.Equal(camera.ToScreenLength(1), camera.ToScreen(-3.5, 1.25).X - leftFoot.X, 8);
        Assert.Equal(camera.ToScreenLength(1), leftFoot.Y - camera.ToScreen(-4.5, 2.25).Y, 8);
        var roundTrip = camera.ToWorld(camera.ToScreen(2.5, 3.875));
        Assert.Equal(2.5, roundTrip.X, 8);
        Assert.Equal(3.875, roundTrip.Y, 8);
    }

    [Fact]
    public void FramingUsesTheSameScaleForAllArenaWidths()
    {
        var viewport = new Size(1920, 620);
        var normal = CoordinateTransform.ForViewport(viewport, -6, 6, 0, 6);
        var wider = CoordinateTransform.ForViewport(viewport, -18, 18, 0, 6);
        var panned = CoordinateTransform.ForViewport(viewport, -18, 18, 0, 6, 3);
        var zoom = CoordinateTransform.ForViewport(viewport, -18, 18, 0, 6, 3, 1.4);

        Assert.Equal(normal.Scale, wider.Scale);
        Assert.Equal(normal.ToScreen(-1.5, 0).X, wider.ToScreen(-1.5, 0).X, 8);
        Assert.True(wider.Left < 0);
        Assert.True(wider.Right > viewport.Width);
        Assert.Equal(wider.Scale, panned.Scale);
        Assert.Equal(wider.GroundY, zoom.GroundY, 8);
        Assert.Equal(-3 * wider.Scale, panned.Left - wider.Left, 8);
        Assert.Equal(1.4 * wider.Scale, zoom.Scale, 8);
        var world = zoom.ToWorld(zoom.ToScreen(-1.5, 2.25));
        Assert.Equal(-1.5, world.X, 8);
        Assert.Equal(2.25, world.Y, 8);
    }
}
