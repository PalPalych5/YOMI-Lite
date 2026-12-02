
using Avalonia;
using Avalonia.Media;
using YomiLite.Rendering.Geometry;

namespace YomiLite.Rendering.Renderers;

public static class ArenaRenderer
{
    private static readonly IBrush Background =
        new SolidColorBrush(Color.Parse("#151A22"));

    private static readonly IBrush ArenaBackground =
        new SolidColorBrush(Color.Parse("#1C2530"));

    private static readonly Pen GridPen =
        new(Brushes.SlateGray, 0.5);

    private static readonly Pen BorderPen =
        new(Brushes.SlateGray, 1);

    private static readonly Pen GroundPen =
        new(Brushes.LightGray, 2);

    public static void Draw(
        DrawingContext context,
        in CoordinateTransform transform,
        Size viewport,
        bool showGrid = true)
    {
        context.FillRectangle(
            Background, new Rect(viewport));

        if (!transform.IsValid)
            return;

        // Фон и границы арены.
        context.DrawRectangle(
            ArenaBackground,
            BorderPen,
            transform.ArenaBounds);

        if (showGrid)
            DrawGrid(context, in transform);

        DrawGround(context, in transform);
    }


    private static void DrawGrid(
        DrawingContext context,
        in CoordinateTransform transform)
    {
        double left = transform.WorldLeft;
        double right = transform.WorldRight;

        double floor = transform.WorldFloorY;
        double top = transform.WorldTop;

        int minX = (int)Math.Ceiling(left);
        int maxX = (int)Math.Floor(right);

        int minY = (int)Math.Ceiling(floor);
        int maxY = (int)Math.Floor(top);

        // Вертикальные линии.
        for (int x = minX; x <= maxX; x++)
        {
            context.DrawLine(
                GridPen,
                transform.ToScreen(x, floor),
                transform.ToScreen(x, top));
        }

        // Горизонтальные линии.
        for (int y = minY; y <= maxY; y++)
        {
            context.DrawLine(
                GridPen,
                transform.ToScreen(left, y),
                transform.ToScreen(right, y));
        }
    }

    private static void DrawGround(
        DrawingContext context,
        in CoordinateTransform transform)
    {
        context.DrawLine(
            GroundPen,
            transform.ToScreen(
                transform.WorldLeft,
                transform.WorldFloorY),
            transform.ToScreen(
                transform.WorldRight,
                transform.WorldFloorY));
    }
}
