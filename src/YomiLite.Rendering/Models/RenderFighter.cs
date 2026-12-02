
namespace YomiLite.Rendering.Models;

/// <summary>
/// Визуальное представление состояния бойца.
/// Не содержит физической и боевой логики.
/// </summary>
public readonly record struct RenderFighter(
    double X,
    double Y,
    int Facing,
    FighterPoseKind Pose = FighterPoseKind.Idle
);
