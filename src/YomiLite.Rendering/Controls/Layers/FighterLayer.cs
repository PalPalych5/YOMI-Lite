
using Avalonia.Controls;
using Avalonia.Media;
using YomiLite.Rendering.Geometry;
using YomiLite.Rendering.Models;
using YomiLite.Rendering.Renderers;

namespace YomiLite.Rendering.Controls.Layers;

internal sealed class FighterLayer : Control
{
    private readonly double _padding;

    private readonly FighterRenderer _renderer = new();

    private RenderFrame _frame;

    public FighterLayer(double padding)
    {
        _padding = padding;
        IsHitTestVisible = false;
    }

    public void UpdateFrame(in RenderFrame frame)
    {
        // Проверяем только параметры,
        // влияющие на текущее изображение.
        bool changed =
            _frame.WorldLeft != frame.WorldLeft ||
            _frame.WorldRight != frame.WorldRight ||
            _frame.WorldFloorY != frame.WorldFloorY ||
            _frame.ArenaHeight != frame.ArenaHeight ||
            _frame.Player1 != frame.Player1 ||
            _frame.Player2 != frame.Player2;

        _frame = frame;

        if (changed)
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
            _frame.Player1.X,
            _frame.Player1.Y,
            _frame.Player1.Facing,
            _frame.Player1.Pose,
            _frame.Player1.FromPose,
            _frame.Player1.PoseBlend,
            _frame.Player1.WalkFrame,
            _frame.Player1.AnimationProgress,
            isPlayerOne: true);

        _renderer.Draw(
            context,
            in transform,
            _frame.Player2.X,
            _frame.Player2.Y,
            _frame.Player2.Facing,
            _frame.Player2.Pose,
            _frame.Player2.FromPose,
            _frame.Player2.PoseBlend,
            _frame.Player2.WalkFrame,
            _frame.Player2.AnimationProgress,
            isPlayerOne: false);
    }
}
