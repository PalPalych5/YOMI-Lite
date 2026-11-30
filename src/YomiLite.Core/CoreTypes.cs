using System;

namespace YomiLite.Core
{
    /// <summary>
    /// Согласованные константы симуляции и системы координат.
    /// Мировая система координат: (0, 0) — центр пола арены; +X — вправо, +Y — вверх.
    /// 1 игровая единица = 1000 миллиединиц (целочисленное представление для детерминизма).
    /// </summary>
    public static class SimulationConstants
    {
        public const int FramesPerSecond = 60;
        public const int DefaultMatchTimeLimitFrames = 45 * FramesPerSecond;
        public const int UnitsPerWorldUnit = 1000;

        public const int DefaultArenaFloorY = 0;
        public const int DefaultArenaLeftBound = -6000;
        public const int DefaultArenaRightBound = 6000;
        public const int DefaultSpawnOffsetX = 1500;

        public const int DefaultMaxHealth = 100;
        public const int MaxSuperMeter = 100;
        public const int MaxBurstMeter = 100;
        public const int DefaultMaxFreeCancelCharges = 2;
        public const int DefaultMaxAirOptions = 1;
        public const int DefaultPredictionFrameLimit = 180;
    }

    public readonly record struct IntVector2(int X, int Y)
    {
        public static IntVector2 Zero => new(0, 0);

        public static IntVector2 operator +(IntVector2 a, IntVector2 b) => new(a.X + b.X, a.Y + b.Y);
        public static IntVector2 operator -(IntVector2 a, IntVector2 b) => new(a.X - b.X, a.Y - b.Y);
    }

    /// <summary>
    /// Ось-выровненный прямоугольник: (X, Y) — левый нижний угол, Width и Height >= 0.
    /// </summary>
    public readonly record struct IntRect(int X, int Y, int Width, int Height)
    {
        public int Right => X + Width;
        public int Top => Y + Height;

        public bool Intersects(IntRect other) =>
            X < other.Right &&
            Right > other.X &&
            Y < other.Top &&
            Top > other.Y;
    }

    public sealed record ArenaState(int FloorY, int LeftBound, int RightBound)
    {
        public static ArenaState Default => new(
            SimulationConstants.DefaultArenaFloorY,
            SimulationConstants.DefaultArenaLeftBound,
            SimulationConstants.DefaultArenaRightBound);
    }

    public sealed record MatchOutcome(MatchOutcomeType Type, PlayerId? Winner)
    {
        public static MatchOutcome None => new(MatchOutcomeType.None, null);
        public static MatchOutcome Knockout(PlayerId winner) => new(MatchOutcomeType.Knockout, winner);
        public static MatchOutcome TimeoutWin(PlayerId winner) => new(MatchOutcomeType.TimeoutWin, winner);
        public static MatchOutcome Draw() => new(MatchOutcomeType.Draw, null);
    }

    public enum PlayerId
    {
        Player1 = 0,
        Player2 = 1
    }

    public enum FacingDirection
    {
        Left = -1,
        Right = 1
    }

    public enum MatchStatus
    {
        Planning,
        Simulating,
        Finished
    }

    public enum MatchOutcomeType
    {
        None,
        Knockout,
        TimeoutWin,
        Draw
    }

    public enum ActionCategory
    {
        Movement,
        Attack,
        Defense,
        Super,
        System
    }

    [Flags]
    public enum AllowedFighterState
    {
        None = 0,
        Ground = 1,
        Air = 2,
        Hitstun = 4,
        Blockstun = 8,
        Knockdown = 16
    }

    public enum MovePhase
    {
        None,
        Startup,
        Active,
        Recovery
    }

    public enum AttackHeight
    {
        None,
        High,
        Mid,
        Low,
        Throw
    }

    public enum HitboxKind
    {
        Strike,
        Throw,
        Burst,
        Projectile
    }

    public enum FighterAnimationState
    {
        Idle,
        WalkForward,
        WalkBackward,
        Dash,
        Jump,
        AirDash,
        AttackStartup,
        AttackActive,
        AttackRecovery,
        HighBlock,
        LowBlock,
        AirBlock,
        Dodge,
        Hitstun,
        Blockstun,
        Knockdown,
        Getup,
        TechRoll,
        Burst,
        Victory,
        Defeat
    }

    public enum DecisionReason
    {
        Ready,
        FreeCancelOpportunity,
        HitReaction,
        HitCancelOpportunity,
        BurstOpportunity,
        Wakeup
    }

    public enum DIDirection
    {
        Neutral,
        Up,
        UpRight,
        Right,
        DownRight,
        Down,
        DownLeft,
        Left,
        UpLeft
    }

    public enum ChoiceKind
    {
        StartMove,
        Continue,
        FreeCancel,
        ReactWithDI,
        Burst
    }

    public enum MoveDirection
    {
        Neutral,
        Forward,
        Backward
    }

    public enum MoveIntensity
    {
        Low,
        Medium,
        High
    }

    public enum CombatEventType
    {
        Hit,
        Block,
        Parry,
        Clash,
        Trade,
        Burst,
        FreeCancel,
        HitCancel,
        Knockdown,
        Knockout,
        Timeout,
        Draw,
        ProjectileSpawned,
        ProjectileExpired
    }

    public enum SimulationStopReason
    {
        NextDecisionWindow,
        MatchFinished,
        FrameLimitReached
    }

    public enum UnavailableReason
    {
        None,
        NotInDecisionWindow,
        WrongGroundState,
        InHitstun,
        InBlockstun,
        InKnockdown,
        MoveInProgress,
        InsufficientSuper,
        InsufficientBurst,
        NoFreeCancelCharges,
        NoAirOptions,
        MoveNotCancelable,
        InvalidParameters,
        MatchFinished
    }
}