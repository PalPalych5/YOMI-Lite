using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace YomiLite.App.Views.Design;

public partial class BattleDesignArena : UserControl
{
    public static readonly StyledProperty<string> ScenarioProperty =
        AvaloniaProperty.Register<BattleDesignArena, string>(nameof(Scenario), "ground");

    public string Scenario
    {
        get => GetValue(ScenarioProperty);
        set => SetValue(ScenarioProperty, value);
    }

    public BattleDesignArena() => InitializeComponent();
}

// Illustrations use fixture poses and coordinates. They never receive live combat data.
public sealed class BattleDesignArenaIllustration : Control
{
    public static readonly StyledProperty<string> ScenarioProperty =
        AvaloniaProperty.Register<BattleDesignArenaIllustration, string>(nameof(Scenario), "ground");
    public static readonly StyledProperty<bool> ShowTrailsProperty =
        AvaloniaProperty.Register<BattleDesignArenaIllustration, bool>(nameof(ShowTrails), true);
    public static readonly StyledProperty<bool> ShowTrajectoryProperty =
        AvaloniaProperty.Register<BattleDesignArenaIllustration, bool>(nameof(ShowTrajectory), true);
    public static readonly StyledProperty<bool> ShowFrameLineProperty =
        AvaloniaProperty.Register<BattleDesignArenaIllustration, bool>(nameof(ShowFrameLine), true);

    private static readonly IBrush Background = BrushOf("#121821");
    private static readonly IBrush Floor = BrushOf("#111720");
    private static readonly IBrush Inset = BrushOf("#151E28");
    private static readonly IBrush Blue = BrushOf("#69C5F0");
    private static readonly IBrush Pink = BrushOf("#F78691");
    private static readonly IBrush Ink = BrushOf("#EEF2F7");
    private static readonly IBrush Muted = BrushOf("#AAB5C4");
    private static readonly IPen Ground = new Pen(BrushOf("#56687D"), 1);
    private static readonly IPen Grid = new Pen(BrushOf("#243141"), 1);
    private static readonly IPen Projection = new Pen(Blue, 1, new DashStyle(new double[] { 4, 5 }, 0));
    private static readonly Typeface Typeface = new(new FontFamily("avares://YomiLite.App/Assets/Fonts/Exo2#Exo 2"));

    private static readonly Geometry AdvanceBody = Geometry.Parse(
        "M75 41l12 -14 20 -3 15 13 1 17 -11 13 -21 -1 -12 -10Z " +
        "M76 71l21 6 22 17 -3 28 -23 23 -25 -10 -19 -28 5 -23Z");
    private static readonly Geometry AdvanceLimbs = Geometry.Parse(
        "M72 84L45 95l-7 26 18 2m52 -31l26 7 11 -27 21 3M85 130l-26 30 -10 45 -29 5m79 -77l27 30 3 37 26 5");
    private static readonly Geometry AdvanceDetails = Geometry.Parse("M63 101l29 14 17 -8m-50 52-6 28m71 -16 3 19");
    private static readonly Geometry GuardBody = Geometry.Parse(
        "M69 51l14 -14 20 -2 14 13 -2 20 -17 12 -18 -5 -12 -10Z " +
        "M75 83l23 3 24 20 -4 33 -37 11 -29 -22 8 -29Z");
    private static readonly Geometry GuardLimbs = Geometry.Parse(
        "M73 105L49 91l2 -30 20 -6m35 47l17 -21 -5 -30 -14 -6m-20 94l-29 26 -9 40 -28 4m80 -70l30 32 7 34 24 5");
    private static readonly Geometry GuardDetails = Geometry.Parse("M77 55h-8m-4 60 24 13 23 -5");

    static BattleDesignArenaIllustration() =>
        AffectsRender<BattleDesignArenaIllustration>(ScenarioProperty, ShowTrailsProperty,
            ShowTrajectoryProperty, ShowFrameLineProperty);

    public string Scenario
    {
        get => GetValue(ScenarioProperty);
        set => SetValue(ScenarioProperty, value);
    }

    public bool ShowTrails
    {
        get => GetValue(ShowTrailsProperty);
        set => SetValue(ShowTrailsProperty, value);
    }

    public bool ShowTrajectory
    {
        get => GetValue(ShowTrajectoryProperty);
        set => SetValue(ShowTrajectoryProperty, value);
    }

    public bool ShowFrameLine
    {
        get => GetValue(ShowFrameLineProperty);
        set => SetValue(ShowFrameLineProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var width = Bounds.Width;
        var height = Bounds.Height;
        if (width < 200 || height < 55)
            return;

        var timeline = ShowFrameLine ? 27d : 0d;
        var floorY = Math.Min(height - timeline - 31, (height - timeline) * .81);
        var scale = Math.Min(1.15, Math.Max(0.13, (floorY - 20) / 192));
        var separation = Math.Min(width * .18, 245);
        var playerX = width / 2 - separation;
        var opponentX = width / 2 + separation;
        var isAir = Scenario == "air";
        var isDown = Scenario == "recovery";
        var isReacting = Scenario == "reaction";
        var hypothesis = Scenario switch
        {
            "air" => "Воздушный блок",
            "reaction" => "Быстрый удар",
            "cancel" => "Ожидание",
            "recovery" => "Шаг",
            _ => "Верхний блок"
        };
        var playerY = floorY - (isDown ? 43 * scale : isAir ? 38 * scale : isReacting ? 17 * scale : 0);
        var opponentY = floorY - (isAir ? 48 * scale : 0);
        var predictionX = width / 2 + separation * .16;
        var predictionY = playerY - (isAir ? 24 * scale : 0);

        context.DrawRectangle(Background, null, new Rect(0, 0, width, height - timeline));
        context.DrawRectangle(Floor, null, new Rect(0, floorY, width, 31));
        DrawField(context, width, floorY);

        using (context.PushOpacity(.20))
        {
            context.DrawEllipse(Blue, null, new Point(playerX, floorY - 2), 49 * scale, 4 * scale);
            context.DrawEllipse(Pink, null, new Point(opponentX, floorY - 2), 49 * scale, 4 * scale);
        }

        if (ShowTrails && !isDown)
        {
            using (context.PushOpacity(.18))
            {
                DrawFighter(context, new Point(width / 2 - separation * .42, playerY), scale, Blue);
            }
            using (context.PushOpacity(.34))
            {
                DrawFighter(context, new Point(predictionX, predictionY), scale, Blue);
                DrawFighter(context, new Point(opponentX + separation * .3, opponentY), scale, Pink, guard: true);
            }
        }

        if (ShowTrajectory && !isDown)
        {
            DrawTrace(context, new Point(playerX + 25 * scale, playerY - 7),
                new Point(predictionX, predictionY - 7), isAir ? 28 : 13, Projection);
            context.DrawEllipse(null, new Pen(Blue, 1), new Point(predictionX, floorY - 1), 18 * scale, 4);
        }

        DrawFighter(context, new Point(playerX, playerY), scale, Blue,
            angle: isDown ? 1.53 : isReacting ? .25 : 0);
        DrawFighter(context, new Point(opponentX, opponentY), scale, Pink, guard: true);

        DrawCaption(context, "Игрок 1", Blue, playerX, floorY + 9, centered: true);
        DrawCaption(context, "Игрок 2", Pink, opponentX, floorY + 9, centered: true);
        DrawCaption(context, "Гипотеза соперника · " + hypothesis, Pink, width - 12, 9, rightAligned: true);

        if (ShowFrameLine)
            DrawTimeline(context, width, height - timeline);
    }

    private static void DrawField(DrawingContext context, double width, double floorY)
    {
        context.DrawLine(Ground, new Point(0, floorY), new Point(width, floorY));
        context.DrawLine(Grid, new Point(0, floorY + 25), new Point(width, floorY + 25));
        for (var index = 1; index < 17; index++)
        {
            var x = width * index / 17;
            context.DrawLine(Grid, new Point(x, floorY), new Point(x, floorY + 25));
            context.DrawLine(Ground, new Point(x, floorY - (index % 4 == 0 ? 9 : 4)), new Point(x, floorY));
        }
    }

    private static void DrawFighter(DrawingContext context, Point feet, double scale, IBrush color,
        bool guard = false, double angle = 0)
    {
        var offsetY = angle > 1 ? 122 : 217;
        using var transform = context.PushTransform(
            Matrix.CreateTranslation(-92, -offsetY) *
            Matrix.CreateScale(guard ? -scale : scale, scale) *
            Matrix.CreateRotation(angle) *
            Matrix.CreateScale(1, angle > 1 ? .5 : 1) *
            Matrix.CreateTranslation(feet.X, feet.Y));
        context.DrawGeometry(null, new Pen(color, 17, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round),
            guard ? GuardLimbs : AdvanceLimbs);
        context.DrawGeometry(color, null, guard ? GuardBody : AdvanceBody);
        context.DrawGeometry(null, new Pen(Background, 4, lineCap: PenLineCap.Round),
            guard ? GuardDetails : AdvanceDetails);
        if (!guard)
            context.DrawLine(new Pen(Ink, 2), new Point(100, 42), new Point(117, 43));
    }

    private static void DrawTrace(DrawingContext context, Point start, Point end, double lift, IPen pen)
    {
        var path = new StreamGeometry();
        using (var points = path.Open())
        {
            points.BeginFigure(start, false);
            points.QuadraticBezierTo(new Point((start.X + end.X) / 2, Math.Min(start.Y, end.Y) - lift), end);
            points.EndFigure(false);
        }
        context.DrawGeometry(null, pen, path);
    }

    private static void DrawTimeline(DrawingContext context, double width, double top)
    {
        context.DrawRectangle(Inset, null, new Rect(0, top, width, 27));
        context.DrawLine(Grid, new Point(0, top), new Point(width, top));
        DrawCaption(context, "Кадры прогноза", Muted, 10, top + 8);
        for (var index = 0; index < 6; index++)
        {
            var x = 119 + (width - 140) * index / 5;
            context.DrawLine(index == 0 ? new Pen(Blue, 1) : Ground, new Point(x, top), new Point(x, top + 4));
            DrawCaption(context, (428 + index * 4).ToString(CultureInfo.InvariantCulture),
                index == 0 ? Blue : Muted, x, top + 8, centered: true);
        }
    }

    private static void DrawCaption(DrawingContext context, string value, IBrush color, double x, double y,
        bool centered = false, bool rightAligned = false)
    {
        var text = new FormattedText(value, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface, 11, color);
        var offset = centered ? text.Width / 2 : rightAligned ? text.Width : 0;
        context.DrawText(text, new Point(x - offset, y));
    }

    private static IBrush BrushOf(string value) => new SolidColorBrush(Color.Parse(value));
}
