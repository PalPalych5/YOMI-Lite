
using Avalonia.Controls;

namespace YomiLite.Rendering.Controls.Layers;

/// <summary>
/// Независимый слой визуальных эффектов.
///
/// Предназначен для отображения частиц,
/// следов атак, вспышек, процедурных
/// и фрактальных эффектов.
/// </summary>
internal sealed class EffectsLayer : Control
{
    public EffectsLayer()
    {
        IsHitTestVisible = false;
    }
}
