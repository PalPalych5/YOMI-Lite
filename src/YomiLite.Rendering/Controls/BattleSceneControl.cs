
using Avalonia;
using Avalonia.Controls;
using YomiLite.Core;
using YomiLite.Rendering.Controls.Layers;
using YomiLite.Rendering.Models;
using YomiLite.Rendering.Geometry;
using YomiLite.Rendering.Renderers;

namespace YomiLite.Rendering.Controls;

public class BattleSceneControl : Grid
{
    private readonly ArenaLayer _arenaLayer = new();
    private readonly FighterLayer _fighterLayer = new();
    private readonly EffectsLayer _effectsLayer = new();


    private double _horizontalPan;
    private double _zoom = 1;
    private CoordinateTransform _camera;

    public static readonly StyledProperty<ArenaPalette> PaletteProperty =
        AvaloniaProperty.Register<BattleSceneControl, ArenaPalette>(nameof(Palette), ArenaPalette.Default);

    public static readonly StyledProperty<bool> ShowGridProperty =
        AvaloniaProperty.Register<BattleSceneControl, bool>(nameof(ShowGrid), true);

    public ArenaPalette Palette
    {
        get => GetValue(PaletteProperty);
        set => SetValue(PaletteProperty, value);
    }

    public bool ShowGrid
    {
        get => GetValue(ShowGridProperty);
        set => SetValue(ShowGridProperty, value);
    }

    public void PanBy(double screenDelta)
    {
        if (!_camera.IsValid || !double.IsFinite(screenDelta))
            return;

        _horizontalPan -= screenDelta / _camera.Scale;
        UpdateCamera(Frame);
    }

    public void ZoomAt(double wheelDelta, double viewportX)
    {
        if (!_camera.IsValid || !double.IsFinite(wheelDelta) || !double.IsFinite(viewportX))
            return;

        var zoom = Math.Clamp(_zoom * Math.Pow(1.15, wheelDelta),
            CoordinateTransform.MinZoom, CoordinateTransform.MaxZoom);
        if (zoom == _zoom)
            return;

        var cursorOffset = viewportX - Bounds.Width / 2;
        _horizontalPan += cursorOffset / _camera.Scale * (1 - _zoom / zoom);
        _zoom = zoom;
        UpdateCamera(Frame);
    }

    public void ResetCamera()
    {
        _horizontalPan = 0;
        _zoom = 1;
        UpdateCamera(Frame);
    }

    /// <summary>
    /// App-facing frame input. A non-null snapshot is projected to <see cref="Frame"/> through
    /// <see cref="RenderFrameAdapter"/>; assigning <c>null</c> detaches the snapshot but deliberately
    /// leaves the last frame visible for stable teardown.
    /// </summary>
    public static readonly StyledProperty<FrameSnapshot?> SnapshotProperty =
        AvaloniaProperty.Register<BattleSceneControl, FrameSnapshot?>(nameof(Snapshot));

    /// <summary>
    /// App-facing frame input. A non-null value becomes the current <see cref="Frame"/>;
    /// a null value is a no-op and keeps the last rendered frame.
    /// </summary>
    public FrameSnapshot? Snapshot
    {
        get => GetValue(SnapshotProperty);
        set => SetValue(SnapshotProperty, value);
    }

    /// <summary>
    /// Low-level rendering input for standalone Rendering development and demonstrations.
    /// A direct assignment overrides the last projected snapshot until the next non-null
    /// <see cref="Snapshot"/> assignment.
    /// </summary>
    public static readonly StyledProperty<RenderFrame> FrameProperty =
        AvaloniaProperty.Register<BattleSceneControl, RenderFrame>(
            nameof(Frame),
            defaultValue: new RenderFrame(
                FrameIndex: 0,
                WorldLeft: -6,
                WorldRight: 6,
                WorldFloorY: 0,
                ArenaHeight: 6,
                Player1: new RenderFighter(-1.5, 0, 1),
                Player2: new RenderFighter(1.5, 0, -1)));

    /// <summary>
    /// Low-level rendering input. Setting this property directly overrides the last snapshot
    /// projection until a new non-null <see cref="Snapshot"/> is assigned.
    /// </summary>
    public RenderFrame Frame
    {
        get => GetValue(FrameProperty);
        set => SetValue(FrameProperty, value);
    }

    public BattleSceneControl()
    {
        // Порядок добавления определяет
        // порядок наложения слоёв.
        Children.Add(_arenaLayer);
        Children.Add(_fighterLayer);
        Children.Add(_effectsLayer);

        ClipToBounds = true;
        UpdateLayers(default, Frame);
    }

    protected override void OnPropertyChanged(
        AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        // A null snapshot is intentionally a no-op: the last rendered frame remains
        // visible until the owner supplies another snapshot or a low-level frame.
        if (change.Property == SnapshotProperty && Snapshot is { } snapshot)
            ApplySnapshot(snapshot);

        if ((change.Property == PaletteProperty || change.Property == ShowGridProperty) && _arenaLayer is not null)
            UpdateCamera(Frame);

        if (change.Property == FrameProperty &&
            _arenaLayer is not null &&
            _fighterLayer is not null &&
            _effectsLayer is not null)
        {
            UpdateLayers(change.GetOldValue<RenderFrame>(), Frame);
        }
    }
    private void ApplySnapshot(FrameSnapshot snapshot)
    {
        SetCurrentValue(FrameProperty, RenderFrameAdapter.FromSnapshot(snapshot));
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        UpdateCamera(Frame);
    }

    private void UpdateLayers(in RenderFrame previous, in RenderFrame frame)
    {
        if (previous.WorldLeft != frame.WorldLeft || previous.WorldRight != frame.WorldRight ||
            previous.WorldFloorY != frame.WorldFloorY || previous.ArenaHeight != frame.ArenaHeight)
        {
            UpdateCamera(frame);
        }

        _fighterLayer.UpdateFrame(in frame);
        _effectsLayer.UpdateFrame(in frame);
    }

    private void UpdateCamera(in RenderFrame frame)
    {
        _camera = CreateCamera(frame);
        if (_camera.IsValid)
        {
            var visibleWidth = Bounds.Width / _camera.Scale;
            var arenaWidth = frame.ArenaWidth;
            var limit = Math.Max(0, (arenaWidth - visibleWidth) / 2) + Math.Min(arenaWidth, visibleWidth) * 0.22;
            var pan = Math.Clamp(_horizontalPan, -limit, limit);
            if (pan != _horizontalPan)
            {
                _horizontalPan = pan;
                _camera = CreateCamera(frame);
            }
        }

        _arenaLayer.UpdateCamera(_camera, Palette, ShowGrid);
        _fighterLayer.UpdateCamera(_camera, Palette);
        _effectsLayer.UpdateCamera(_camera);
    }

    private CoordinateTransform CreateCamera(in RenderFrame frame)
    {
        return CoordinateTransform.ForViewport(Bounds.Size, frame.WorldLeft, frame.WorldRight,
            frame.WorldFloorY, frame.ArenaHeight, _horizontalPan, _zoom);
    }
}
