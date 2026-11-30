
namespace YomiLite.Rendering.Models;

// Данные, необходимые для отображения одного кадра.
// Не является игровым состоянием Core.
public readonly record struct RenderFrame(
    int FrameIndex,
    double ArenaWidth,
    double ArenaHeight,
    RenderFighter Player1,
    RenderFighter Player2
);
