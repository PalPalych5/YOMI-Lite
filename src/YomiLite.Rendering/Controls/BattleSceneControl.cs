
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using YomiLite.Rendering.Geometry;
using YomiLite.Rendering.Models;
using YomiLite.Rendering.Renderers;

namespace YomiLite.Rendering.Controls;

public class BattleSceneControl : Control
{
    private const double Padding = 24;

    // Временное демонстрационное состояние.
    // TODO: Подключить данные из Core.FrameSnapshot.
    public static readonly StyledProperty<RenderFrame> FrameProperty =
        AvaloniaProperty.Register<BattleSceneControl, RenderFrame>(
            nameof(Frame),
            defaultValue: new RenderFrame(
                FrameIndex: 0,
                ArenaWidth: 20,
                ArenaHeight: 10,
                Player1: new RenderFighter(-3, 0, 1),
                Player2: new RenderFighter(3, 0, -1)));

    static BattleSceneControl()
    {
        AffectsRender<BattleSceneControl>(FrameProperty);
    }

    public RenderFrame Frame
    {
        get => GetValue(FrameProperty);
        set => SetValue(FrameProperty, value);
    }

    private readonly FighterRenderer _fighterRenderer = new();

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        RenderFrame frame = Frame;

        var transform = new CoordinateTransform(
            Bounds.Size,
            frame.ArenaWidth,
            frame.ArenaHeight,
            Padding);

        ArenaRenderer.Draw(
            context,
            in transform,
            Bounds.Size);

        if (!transform.IsValid)
            return;

        _fighterRenderer.Draw(
            context,
            in transform,
            frame.Player1.X,
            frame.Player1.Y,
            frame.Player1.Facing,
            isPlayerOne: true);

        _fighterRenderer.Draw(
            context,
            in transform,
            frame.Player2.X,
            frame.Player2.Y,
            frame.Player2.Facing,
            isPlayerOne: false);
    }
}
