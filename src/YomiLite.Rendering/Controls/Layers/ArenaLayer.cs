using Avalonia.Controls;
using Avalonia.Media;
using YomiLite.Rendering.Geometry;
using YomiLite.Rendering.Renderers;

namespace YomiLite.Rendering.Controls.Layers;

internal sealed class ArenaLayer : Control
{
    private CoordinateTransform _camera;
    private ArenaPalette _palette = ArenaPalette.Default;
    private bool _showGrid = true;

    public ArenaLayer()
    {
        IsHitTestVisible = false;
    }

    public void UpdateCamera(in CoordinateTransform camera, ArenaPalette palette, bool showGrid)
    {
        _camera = camera;
        _palette = palette;
        _showGrid = showGrid;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        ArenaRenderer.Draw(context, in _camera, Bounds.Size, showGrid: _showGrid, palette: _palette);
    }
}
