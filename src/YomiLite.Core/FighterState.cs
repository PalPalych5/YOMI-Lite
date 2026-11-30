using System.Collections.Generic;

namespace YomiLite.Core
{
   public sealed class ComboState
   {
      public int HitCount { get; set; }
      public int DamageScalingMilli { get; set; } = SimulationConstants.UnitsPerWorldUnit;

      public ComboState Clone() => new() // Это для прогнозирования.
      {
         HitCount = HitCount,
         DamageScalingMilli = DamageScalingMilli
      };

      public void Reset()
      {
         HitCount = 0;
         DamageScalingMilli = SimulationConstants.UnitsPerWorldUnit;
      }
   }

   /// <summary>
   /// Внутреннее авторитетное состояние одного бойца в симуляции (начальное).
   /// </summary>
   public sealed class FighterState
   {
      public PlayerId Id { get; set; }

      public IntVector2 Position { get; set; } = IntVector2.Zero;
      public IntVector2 Velocity { get; set; } = IntVector2.Zero;
      public FacingDirection Facing { get; set; } = FacingDirection.Right;
      public bool Grounded { get; set; } = true;

      public int Health { get; set; } = SimulationConstants.DefaultMaxHealth;
      public int MaxHealth { get; set; } = SimulationConstants.DefaultMaxHealth;
      public int SuperMeter { get; set; }
      public int BurstMeter { get; set; } = SimulationConstants.MaxBurstMeter;
      public bool BurstAvailable => BurstMeter >= SimulationConstants.MaxBurstMeter;

      public int FreeCancelCharges { get; set; } = SimulationConstants.DefaultMaxFreeCancelCharges;
      public int MaxFreeCancelCharges { get; set; } = SimulationConstants.DefaultMaxFreeCancelCharges;
      public int AirOptionsRemaining { get; set; } = SimulationConstants.DefaultMaxAirOptions;

      public string? CurrentMoveId { get; set; }
      public int MoveFrame { get; set; }
      public MovePhase MovePhase { get; set; } = MovePhase.None;
      public MoveDirection CurrentMoveDirection { get; set; } = MoveDirection.Neutral;
      public MoveIntensity CurrentMoveIntensity { get; set; } = MoveIntensity.Medium;
      public bool IsFreeCancelArmed { get; set; }
      public bool FreeCancelOfferedInCurrentWindow { get; set; }

      public int HitstunFrames { get; set; }
      public int BlockstunFrames { get; set; }
      public int KnockdownFrames { get; set; }
      public bool IsKnockedDown { get; set; }
      public int InvulnerabilityFrames { get; set; }
      public int? BlockStartedFrame { get; set; }

      public DIDirection DISelection { get; set; } = DIDirection.Neutral;
      public ComboState Combo { get; set; } = new();
      public HashSet<PlayerId> AttackHitRegistry { get; set; } = new();

      public bool IsReadyForNewMove =>
          CurrentMoveId is null &&
          HitstunFrames <= 0 &&
          BlockstunFrames <= 0 &&
          !IsKnockedDown;
      /// <summary>
      /// Создание нового бойца.
      /// </summary>
      public FighterState Clone() => new()
      {
         Id = Id,
         Position = Position,
         Velocity = Velocity,
         Facing = Facing,
         Grounded = Grounded,
         Health = Health,
         MaxHealth = MaxHealth,
         SuperMeter = SuperMeter,
         BurstMeter = BurstMeter,
         FreeCancelCharges = FreeCancelCharges,
         MaxFreeCancelCharges = MaxFreeCancelCharges,
         AirOptionsRemaining = AirOptionsRemaining,
         CurrentMoveId = CurrentMoveId,
         MoveFrame = MoveFrame,
         MovePhase = MovePhase,
         CurrentMoveDirection = CurrentMoveDirection,
         CurrentMoveIntensity = CurrentMoveIntensity,
         IsFreeCancelArmed = IsFreeCancelArmed,
         FreeCancelOfferedInCurrentWindow = FreeCancelOfferedInCurrentWindow,
         HitstunFrames = HitstunFrames,
         BlockstunFrames = BlockstunFrames,
         KnockdownFrames = KnockdownFrames,
         IsKnockedDown = IsKnockedDown,
         InvulnerabilityFrames = InvulnerabilityFrames,
         BlockStartedFrame = BlockStartedFrame,
         DISelection = DISelection,
         Combo = Combo.Clone(),
         AttackHitRegistry = new HashSet<PlayerId>(AttackHitRegistry)
      };
   }
}