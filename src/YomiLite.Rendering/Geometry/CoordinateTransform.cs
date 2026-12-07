
using Avalonia;

namespace YomiLite.Rendering.Geometry;

/// <summary>
/// Преобразование мировых координат в экранные.
/// Все входные координаты выражены в игровых единицах.
/// </summary>
public readonly struct CoordinateTransform
{
    // Удерживает линию пола целиком внутри области просмотра.
    private const double FloorStrokeMargin = 1;
    // Базовая рамка кадрирования при zoom = 1 для ForViewport (удерживает постоянный масштаб бойцов при любой ширине арены).
    // Фактическая видимая область мира вычисляется в VisibleWorldBounds (viewport / Scale).
    private const double DefaultVisibleWidth = 14;
    private const double DefaultVisibleHeight = 8.75;
    public const double MinZoom = 0.55;
    public const double MaxZoom = 1.7;

    // Мировые параметры арены.
    public double WorldLeft { get; }
    public double WorldRight { get; }
    public double WorldFloorY { get; }

    // Опорная высота представления в Rendering (не физический потолок Core;
    // используется для WorldTop, ArenaBounds и старых конструкторов с подгонкой под область просмотра, но не задаёт масштаб ForViewport).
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

    public Rect VisibleWorldBounds { get; }

    public static CoordinateTransform ForViewport(
        Size viewport, double worldLeft, double worldRight, double worldFloorY, double visibleHeight,
        double horizontalPan = 0, double zoom = 1) =>
        new(viewport, worldLeft, worldRight, worldFloorY, visibleHeight, padding: 0,
            anchorFloor: true, horizontalPan, zoom);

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
        : this(viewport, worldLeft, worldRight, worldFloorY, visibleHeight, padding, anchorFloor: false, horizontalPan: 0, zoom: 1)
    {
    }

    private CoordinateTransform(
        Size viewport, double worldLeft, double worldRight, double worldFloorY,
        double visibleHeight, double padding, bool anchorFloor, double horizontalPan, double zoom)
    {
        WorldLeft = worldLeft;
        WorldRight = worldRight;
        WorldFloorY = worldFloorY;
        ArenaHeight = visibleHeight;

        Scale = 0;
        Left = 0;
        Top = 0;
        VisibleWorldBounds = default;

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

        var cameraHeight = anchorFloor
            ? availableHeight - Math.Min(FloorStrokeMargin, availableHeight / 2)
            : availableHeight;
        Scale = anchorFloor
            ? Math.Min(availableWidth / DefaultVisibleWidth, cameraHeight / DefaultVisibleHeight) *
              (double.IsFinite(zoom) ? Math.Clamp(zoom, MinZoom, MaxZoom) : 1)
            : Math.Min(availableWidth / width, cameraHeight / visibleHeight);

        var pan = double.IsFinite(horizontalPan) ? horizontalPan : 0;
        Left = (viewport.Width - width * Scale) / 2 - pan * Scale;

        var sceneHeight = visibleHeight * Scale;
        Top = anchorFloor
            ? cameraHeight - sceneHeight
            : (viewport.Height - sceneHeight) / 2;

        if (IsValid)
        {
            var bottomLeft = ToWorld(new Point(0, viewport.Height));
            double visibleWorldWidth = viewport.Width / Scale;
            double visibleWorldHeight = viewport.Height / Scale;
            if (double.IsFinite(bottomLeft.X + visibleWorldWidth) &&
                double.IsFinite(bottomLeft.Y + visibleWorldHeight))
            {
                VisibleWorldBounds = new Rect(bottomLeft, new Size(visibleWorldWidth, visibleWorldHeight));
            }
        }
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
