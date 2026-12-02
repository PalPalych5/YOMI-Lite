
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

        if (frameIndex < 60)
        {
            // Сближение.
            double t = frameIndex / 60.0;

            x1 = -3 + 1.5 * t;
            x2 = 3 - 1.5 * t;

            pose1 = FighterPoseKind.Move;
            pose2 = FighterPoseKind.Move;
        }
        else if (frameIndex < 120)
        {
            // Прыжок первого бойца.
            double t = (frameIndex - 60) / 60.0;

            x1 = -1.5;
            x2 = 1.5;

            y1 = 2 * Math.Sin(Math.PI * t);

            pose1 = FighterPoseKind.Jump;
            pose2 = FighterPoseKind.Idle;
        }
        else if (frameIndex < 180)
        {
            // Возвращение на исходные позиции.
            double t = (frameIndex - 120) / 60.0;

            x1 = -1.5 - 1.5 * t;
            x2 = 1.5 + 1.5 * t;

            facing1 = -1;
            facing2 = 1;

            pose1 = FighterPoseKind.Move;
            pose2 = FighterPoseKind.Move;
        }
        else if (frameIndex < 240)
        {
            pose1 = FighterPoseKind.Attack;
            pose2 = FighterPoseKind.Block;
        }
        else if (frameIndex < 300)
        {
            pose1 = FighterPoseKind.Idle;
            pose2 = FighterPoseKind.Hitstun;
        }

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
                pose1),
            Player2: new RenderFighter(
                x2,
                y2 + WorldFloorY,
                facing2,
                pose2));
    }

}
