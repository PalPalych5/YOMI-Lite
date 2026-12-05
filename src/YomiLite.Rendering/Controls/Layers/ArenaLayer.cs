
using Avalonia.Controls;
using Avalonia.Media;
using YomiLite.Rendering.Geometry;
using YomiLite.Rendering.Renderers;

namespace YomiLite.Rendering.Controls.Layers;

internal sealed class ArenaLayer : Control
{
    private readonly double _padding;

    private double _worldLeft;
    private double _worldRight;
    private double _worldFloorY;
    private double _arenaHeight;

    public ArenaLayer(double padding)
    {
        _padding = padding;
        IsHitTestVisible = false;
    }

    public void UpdateArena(
        double worldLeft,
        double worldRight,
        double worldFloorY,
        double arenaHeight)
    {
        // Не перерисовываем неизменившуюся арену.
        if (_worldLeft == worldLeft &&
            _worldRight == worldRight &&
            _worldFloorY == worldFloorY &&
            _arenaHeight == arenaHeight)
        {
            return;
        }

        _worldLeft = worldLeft;
        _worldRight = worldRight;
        _worldFloorY = worldFloorY;
        _arenaHeight = arenaHeight;

        InvalidateVisual();
    }

    protected override void OnSizeChanged(
        SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var transform = new CoordinateTransform(
            Bounds.Size,
            _worldLeft,
            _worldRight,
            _worldFloorY,
            _arenaHeight,
            _padding);

        ArenaRenderer.Draw(
            context,
            in transform,
            Bounds.Size);
    }
}
