namespace YomiLite.Core
{
   public sealed record TimedBox(
       int StartFrame,
       int EndFrame,
       IntRect LocalBox,
       HitboxKind Kind = HitboxKind.Strike);

   public sealed record ActionResourceCost(
       int SuperCost = 0,
       int BurstCost = 0,
       int FreeCancelCost = 0,
       int AirOptionCost = 0);

   public sealed record ActionCancelRules(
       bool AllowFreeCancel = false,
       int FreeCancelMinFrame = 0,
       bool AllowHitCancel = false,
       IReadOnlyList<string>? HitCancelTargetIds = null);

   public sealed record ActionParamSchema(
       IReadOnlyList<MoveDirection> AllowedDirections,
       IReadOnlyList<MoveIntensity> AllowedIntensities,
       bool SupportsFreeCancelArming = false);

   /// <summary>
   /// Описание игрового действия (атаки, перемещения, защиты) в виде данных.
   /// </summary>
   public sealed record ActionDefinition
   {
      public required string Id { get; init; }
      public required string DisplayName { get; init; }
      public string Description { get; init; } = string.Empty;
      public ActionCategory Category { get; init; }
      public AllowedFighterState AllowedStates { get; init; }

      public int StartupFrames { get; init; }
      public int ActiveFrames { get; init; }
      public int RecoveryFrames { get; init; }
      public int TotalFrames => StartupFrames + ActiveFrames + RecoveryFrames;

      public int Damage { get; init; }
      public int HitstunFrames { get; init; }
      public int BlockstunFrames { get; init; }
      public IntVector2 Knockback { get; init; } = IntVector2.Zero;
      public bool CausesKnockdown { get; init; }
      public AttackHeight AttackHeight { get; init; } = AttackHeight.None;

      public IReadOnlyList<TimedBox> HitboxTimeline { get; init; } = Array.Empty<TimedBox>();
      public IReadOnlyList<TimedBox> HurtboxTimeline { get; init; } = Array.Empty<TimedBox>();

      public ActionResourceCost ResourceCost { get; init; } = new();
      public ActionCancelRules CancelRules { get; init; } = new();
      public ActionParamSchema ParamSchema { get; init; } =
          new(Array.Empty<MoveDirection>(), Array.Empty<MoveIntensity>());

      public FighterAnimationState AnimationState { get; init; } = FighterAnimationState.Idle;
      public bool SpawnsProjectile { get; init; }
   }
}