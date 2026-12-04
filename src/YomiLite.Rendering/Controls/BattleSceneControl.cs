
using Avalonia;
using Avalonia.Controls;
using YomiLite.Rendering.Controls.Layers;
using YomiLite.Rendering.Models;

namespace YomiLite.Rendering.Controls;

public class BattleSceneControl : Grid
{
    private const double ScenePadding = 24;

    private readonly ArenaLayer _arenaLayer =
        new(ScenePadding);

    private readonly FighterLayer _fighterLayer =
        new(ScenePadding);

    private readonly EffectsLayer _effectsLayer =
        new(ScenePadding);


    // Временное демонстрационное состояние.
    // TODO: Подключить данные из Core.FrameSnapshot.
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

        UpdateLayers(Frame);
    }

    protected override void OnPropertyChanged(
        AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == FrameProperty &&
            _arenaLayer is not null &&
            _fighterLayer is not null &&
            _effectsLayer is not null)
        {
            UpdateLayers(Frame);
        }
    }
    private void UpdateLayers(in RenderFrame frame)
    {
        _arenaLayer.UpdateArena(
            frame.WorldLeft,
            frame.WorldRight,
            frame.WorldFloorY,
            frame.ArenaHeight);

        _fighterLayer.UpdateFrame(in frame);

        _effectsLayer.UpdateFrame(in frame);
    }
}
