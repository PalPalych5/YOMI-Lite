
using Avalonia;
using YomiLite.Rendering.Models;

namespace YomiLite.Rendering.Animation;

/// <summary>
/// Координаты суставов относительно точки опоры.
/// Поза описана для персонажа, смотрящего вправо.
/// </summary>
internal readonly record struct FighterPose(
    Point Head,
    Point Neck,
    Point Shoulder,
    Point Hip,
    Point FrontElbow,
    Point FrontHand,
    Point RearElbow,
    Point RearHand,
    Point FrontFoot,
    Point RearFoot
);

internal static class FighterPoses
{
    private static readonly FighterPose Idle = new(
        Head: new Point(0, 1.8),
        Neck: new Point(0, 1.6),
        Shoulder: new Point(0, 1.45),
        Hip: new Point(0, 0.8),

        FrontElbow: new Point(0.4, 1.2),
        FrontHand: new Point(0.65, 1.45),

        RearElbow: new Point(-0.3, 1.15),
        RearHand: new Point(0.15, 1.25),

        FrontFoot: new Point(0.35, 0),
        RearFoot: new Point(-0.35, 0)
    );

    private static readonly FighterPose Move =
        Idle with
        {
            Head = new Point(0.2, 1.8),
            Neck = new Point(0.17, 1.6),
            Shoulder = new Point(0.15, 1.45),

            FrontElbow = new Point(0.4, 1.15),
            FrontHand = new Point(0.55, 1.4),

            RearElbow = new Point(-0.3, 1.2),
            RearHand = new Point(-0.45, 1.4),

            FrontFoot = new Point(0.55, 0),
            RearFoot = new Point(-0.5, 0)
        };

    private static readonly FighterPose Jump =
        Idle with
        {
            Head = new Point(0, 1.7),
            Neck = new Point(0, 1.5),
            Shoulder = new Point(0, 1.35),

            FrontElbow = new Point(0.4, 1.5),
            FrontHand = new Point(0.5, 1.8),

            RearElbow = new Point(-0.35, 1.5),
            RearHand = new Point(-0.4, 1.8),

            FrontFoot = new Point(0.45, 0.35),
            RearFoot = new Point(-0.3, 0.2)
        };

    private static readonly FighterPose Attack =
        Idle with
        {
            Head = new Point(0.25, 1.75),
            Neck = new Point(0.22, 1.55),
            Shoulder = new Point(0.2, 1.4),

            FrontElbow = new Point(0.65, 1.45),
            FrontHand = new Point(1.05, 1.5),

            RearElbow = new Point(-0.25, 1.15),
            RearHand = new Point(0.1, 1.4),

            FrontFoot = new Point(0.5, 0),
            RearFoot = new Point(-0.5, 0)
        };

    private static readonly FighterPose Block =
        Idle with
        {
            Head = new Point(-0.1, 1.7),
            Neck = new Point(-0.08, 1.5),
            Shoulder = new Point(-0.05, 1.35),
            Hip = new Point(0, 0.7),

            FrontElbow = new Point(0.45, 1.35),
            FrontHand = new Point(0.4, 1.8),

            RearElbow = new Point(0.15, 1.15),
            RearHand = new Point(0.2, 1.65)
        };

    private static readonly FighterPose Hitstun =
        Idle with
        {
            Head = new Point(-0.55, 1.65),
            Neck = new Point(-0.43, 1.48),
            Shoulder = new Point(-0.35, 1.35),

            FrontElbow = new Point(-0.1, 1.05),
            FrontHand = new Point(0.3, 1),

            RearElbow = new Point(-0.7, 1.2),
            RearHand = new Point(-0.9, 1.45),

            FrontFoot = new Point(0.4, 0),
            RearFoot = new Point(-0.45, 0)
        };

    public static FighterPose Get(FighterPoseKind kind)
    {
        return kind switch
        {
            FighterPoseKind.Move => Move,
            FighterPoseKind.Jump => Jump,
            FighterPoseKind.Attack => Attack,
            FighterPoseKind.Block => Block,
            FighterPoseKind.Hitstun => Hitstun,
            _ => Idle
        };
    }
}
