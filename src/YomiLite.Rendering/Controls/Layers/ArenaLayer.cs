
using Avalonia.Controls;
using Avalonia.Media;
using YomiLite.Rendering.Geometry;
using YomiLite.Rendering.Renderers;

namespace YomiLite.Rendering.Controls.Layers;

internal sealed class ArenaLayer : Control
{
    private readonly double _padding;

    private double _arenaWidth;
    private double _arenaHeight;

    public ArenaLayer(double padding)
    {
        _padding = padding;
        IsHitTestVisible = false;
    }

    public void UpdateArena(double width, double height)
    {
        // Если параметры арены не изменились,
        // повторная отрисовка не требуется.
        if (_arenaWidth == width &&
            _arenaHeight == height)
        {
            return;
        }

        _arenaWidth = width;
        _arenaHeight = height;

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
            _arenaWidth,
            _arenaHeight,
            _padding);

        ArenaRenderer.Draw(
            context,
            in transform,
            Bounds.Size);
    }
}
