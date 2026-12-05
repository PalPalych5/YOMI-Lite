
using Avalonia.Controls;
using Avalonia.Media;
using YomiLite.Rendering.Geometry;
using YomiLite.Rendering.Models;
using YomiLite.Rendering.Renderers;

namespace YomiLite.Rendering.Controls.Layers;

/// <summary>
/// Независимый слой визуальных эффектов.
/// </summary>
internal sealed class EffectsLayer : Control
{
    private readonly double _padding;

    private readonly HitEffectRenderer _renderer =
        new();

    private RenderFrame _frame;

    public EffectsLayer(double padding)
    {
        _padding = padding;
        IsHitTestVisible = false;
    }

    public void UpdateFrame(in RenderFrame frame)
    {
        bool changed =
            _frame.Impact != frame.Impact ||

            (frame.Impact.HasValue &&
            (
                _frame.WorldLeft != frame.WorldLeft ||
                _frame.WorldRight != frame.WorldRight ||
                _frame.WorldFloorY != frame.WorldFloorY ||
                _frame.ArenaHeight != frame.ArenaHeight
            ));

        _frame = frame;

        if (changed)
            InvalidateVisual();
    }

    protected override void OnSizeChanged(
        SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);

        if (_frame.Impact.HasValue)
            InvalidateVisual();
    }

    public override void Render(
        DrawingContext context)
    {
        base.Render(context);

        if (_frame.Impact is not RenderImpact impact ||
            !impact.IsVisible)
        {
            return;
        }

        var transform = new CoordinateTransform(
            Bounds.Size,
            _frame.WorldLeft,
            _frame.WorldRight,
            _frame.WorldFloorY,
            _frame.ArenaHeight,
            _padding);

        if (!transform.IsValid)
            return;

        _renderer.Draw(
            context,
            in transform,
            in impact);
    }
}
