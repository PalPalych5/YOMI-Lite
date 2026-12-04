
using YomiLite.Rendering.Models;

namespace YomiLite.Rendering.Demo;

/// <summary>
/// Генератор демонстрационных кадров для проверки
/// графической подсистемы независимо от Core.
/// Не реализует физику или правила боя.
/// </summary>
public static class DemoFrameProvider
{
    public const int FramesPerSecond = 60;
    public const int FrameCount = 360;

    // Демонстрационная асимметричная арена.
    // Используется для проверки преобразования координат.
    private const double WorldLeft = -4;
    private const double WorldRight = 8;
    private const double WorldFloorY = 2;
    private const double ArenaHeight = 6;

    private const int TransitionFrames = 12;

    public static RenderFrame GetFrame(int frameIndex)
    {
        if (frameIndex < 0 || frameIndex >= FrameCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(frameIndex));
        }

        double x1 = -3;
        double y1 = 0;

        double x2 = 3;
        double y2 = 0;

        int facing1 = 1;
        int facing2 = -1;

        FighterPoseKind pose1 = FighterPoseKind.Idle;
        FighterPoseKind pose2 = FighterPoseKind.Idle;

        FighterPoseKind from1 = FighterPoseKind.Idle;
        FighterPoseKind from2 = FighterPoseKind.Idle;

        double attackProgress1 = -1.0;

        if (frameIndex < 60)
        {
            double t = frameIndex / 60.0;

            x1 = -3 + 1.5 * t;
            x2 = 3 - 1.5 * t;

            pose1 = FighterPoseKind.Move;
            pose2 = FighterPoseKind.Move;
        }
        else if (frameIndex < 120)
        {
            double t = (frameIndex - 60) / 60.0;

            x1 = -1.5;
            x2 = 1.5;

            y1 = 2 * Math.Sin(Math.PI * t);

            from1 = FighterPoseKind.Move;
            from2 = FighterPoseKind.Move;

            pose1 = FighterPoseKind.Jump;
            pose2 = FighterPoseKind.Idle;
        }
        else if (frameIndex < 180)
        {
            double t = (frameIndex - 120) / 60.0;

            x1 = -1.5 - 1.5 * t;
            x2 = 1.5 + 1.5 * t;

            facing1 = -1;
            facing2 = 1;

            from1 = FighterPoseKind.Jump;
            from2 = FighterPoseKind.Idle;

            pose1 = FighterPoseKind.Move;
            pose2 = FighterPoseKind.Move;
        }
        else if (frameIndex < 240)
        {
            from1 = FighterPoseKind.Move;
            from2 = FighterPoseKind.Move;

            pose1 = FighterPoseKind.Idle;
            pose2 = FighterPoseKind.Block;

            // Первые 12 кадров — остановка после ходьбы.
            // Затем 36 кадров — анимация удара.
            if (frameIndex >= 192 &&
                frameIndex <= 228)
            {
                pose1 = FighterPoseKind.Attack;

                attackProgress1 =
                    (frameIndex - 192) / 36.0;
            }
        }
        else if (frameIndex < 300)
        {
            from1 = FighterPoseKind.Idle;
            from2 = FighterPoseKind.Block;

            pose1 = FighterPoseKind.Idle;
            pose2 = FighterPoseKind.Hitstun;
        }
        else
        {
            from1 = FighterPoseKind.Idle;
            from2 = FighterPoseKind.Hitstun;
        }

        double blend = Math.Min(
            1.0,
            (frameIndex % 60) / (double)TransitionFrames);

        // Не обновляем параметры завершённого перехода.
        if (blend >= 1.0)
        {
            from1 = pose1;
            from2 = pose2;
        }


        int walkFrame1 =
            pose1 == FighterPoseKind.Move
                ? frameIndex % 60
                : from1 == FighterPoseKind.Move
                    ? 59
                    : -1;

        int walkFrame2 =
            pose2 == FighterPoseKind.Move
                ? frameIndex % 60
                : from2 == FighterPoseKind.Move
                    ? 59
                    : -1;

        return new RenderFrame(
            FrameIndex: frameIndex,
            WorldLeft: WorldLeft,
            WorldRight: WorldRight,
            WorldFloorY: WorldFloorY,
            ArenaHeight: ArenaHeight,

            Player1: new RenderFighter(
                x1,
                y1 + WorldFloorY,
                facing1,
                Pose: pose1,
                FromPose: from1,
                PoseBlend: from1 == pose1 ? 1.0 : blend,
                WalkFrame: walkFrame1,
                AttackProgress: attackProgress1),

            Player2: new RenderFighter(
                x2,
                y2 + WorldFloorY,
                facing2,
                Pose: pose2,
                FromPose: from2,
                PoseBlend: from2 == pose2 ? 1.0 : blend,
                WalkFrame: walkFrame2));
    }
}
