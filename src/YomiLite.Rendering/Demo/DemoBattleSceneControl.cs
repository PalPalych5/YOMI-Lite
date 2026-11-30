
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using YomiLite.Rendering.Controls;

namespace YomiLite.Rendering.Demo;

/// <summary>
/// Автономный демонстрационный компонент.
/// Предназначен для проверки графической подсистемы
/// независимо от игрового ядра.
/// </summary>
public sealed class DemoBattleSceneControl : BattleSceneControl
{
    private readonly Stopwatch _clock = new();

    private readonly DispatcherTimer _timer = new()
    {
        Interval = TimeSpan.FromSeconds(
            1.0 / DemoFrameProvider.FramesPerSecond)
    };

    public DemoBattleSceneControl()
    {
        _timer.Tick += OnTick;
    }

    protected override void OnAttachedToVisualTree(
        VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        Frame = DemoFrameProvider.GetFrame(0);

        if (Design.IsDesignMode)
            return;

        _clock.Restart();
        _timer.Start();
    }

    protected override void OnDetachedFromVisualTree(
        VisualTreeAttachmentEventArgs e)
    {
        _timer.Stop();
        _clock.Stop();

        base.OnDetachedFromVisualTree(e);
    }

    private void OnTick(object? sender, EventArgs e)
    {
        long elapsedFrames = (long)(
            _clock.Elapsed.TotalSeconds *
            DemoFrameProvider.FramesPerSecond);

        int frameIndex = (int)(
            elapsedFrames % DemoFrameProvider.FrameCount);

        // Не обновляем сцену повторно,
        // если номер кадра не изменился.
        if (Frame.FrameIndex == frameIndex)
            return;

        Frame = DemoFrameProvider.GetFrame(frameIndex);
    }
}
