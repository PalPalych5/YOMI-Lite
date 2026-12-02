
using Avalonia;

namespace YomiLite.Rendering.Geometry;

/// <summary>
/// Преобразование мировых координат в экранные.
/// Все входные координаты выражены в игровых единицах.
/// </summary>
public readonly struct CoordinateTransform
{
    // Мировые параметры арены.
    public double WorldLeft { get; }
    public double WorldRight { get; }
    public double WorldFloorY { get; }

    // Высота видимой области, а не физическая граница.
    public double ArenaHeight { get; }

    public double ArenaWidth => WorldRight - WorldLeft;
    public double WorldTop => WorldFloorY + ArenaHeight;

    // Экранные параметры.
    public double Scale { get; }
    public double Left { get; }
    public double Top { get; }

    public double Right => Left + ArenaWidth * Scale;
    public double GroundY => Top + ArenaHeight * Scale;

    public bool IsValid =>
        double.IsFinite(Scale) && Scale > 0;

    public Rect ArenaBounds => new(
        Left,
        Top,
        ArenaWidth * Scale,
        ArenaHeight * Scale);

    // Совместимость с существующим демонстрационным режимом.
    public CoordinateTransform(
        Size viewport,
        double arenaWidth,
        double arenaHeight,
        double padding = 24)
        : this(
            viewport,
            -arenaWidth / 2,
            arenaWidth / 2,
            0,
            arenaHeight,
            padding)
    {
    }

    // Основной конструктор с произвольными границами.
    public CoordinateTransform(
        Size viewport,
        double worldLeft,
        double worldRight,
        double worldFloorY,
        double visibleHeight,
        double padding = 24)
    {
        WorldLeft = worldLeft;
        WorldRight = worldRight;
        WorldFloorY = worldFloorY;
        ArenaHeight = visibleHeight;

        Scale = 0;
        Left = 0;
        Top = 0;

        double width = worldRight - worldLeft;

        double availableWidth =
            viewport.Width - 2 * padding;

        double availableHeight =
            viewport.Height - 2 * padding;

        if (!double.IsFinite(worldLeft) ||
            !double.IsFinite(worldRight) ||
            !double.IsFinite(worldFloorY) ||
            !double.IsFinite(width) ||
            !double.IsFinite(visibleHeight) ||
            !double.IsFinite(worldFloorY + visibleHeight) ||
            !double.IsFinite(availableWidth) ||
            !double.IsFinite(availableHeight) ||
            !double.IsFinite(padding) ||
            padding < 0 ||
            width <= 0 ||
            visibleHeight <= 0 ||
            availableWidth <= 0 ||
            availableHeight <= 0)
        {
            return;
        }

        Scale = Math.Min(
            availableWidth / width,
            availableHeight / visibleHeight);

        Left = (viewport.Width - width * Scale) / 2;

        Top = (viewport.Height -
            visibleHeight * Scale) / 2;
    }

    // Мировые координаты -> экранные.
    public Point ToScreen(double x, double y)
    {
        return new Point(
            Left + (x - WorldLeft) * Scale,
            GroundY - (y - WorldFloorY) * Scale);
    }

    // Экранные координаты -> мировые.
    public Point ToWorld(Point point)
    {
        if (!IsValid)
            throw new InvalidOperationException(
                "Coordinate transform is not valid.");

        return new Point(
            WorldLeft + (point.X - Left) / Scale,
            WorldFloorY + (GroundY - point.Y) / Scale);
    }

    public double ToScreenLength(double length)
    {
        return length * Scale;
    }
}
