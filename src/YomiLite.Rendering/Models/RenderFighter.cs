
namespace YomiLite.Rendering.Models;

// Визуальное представление состояния бойца.
// Не содержит физической и боевой логики.
public readonly record struct RenderFighter(
    double X,
    double Y,
    int Facing
);
