using System;
using System.Collections.Generic;

namespace YomiLite.Core
{
   public sealed record FighterSnapshot
   {
      public PlayerId Id { get; init; }
      public IntVector2 Position { get; init; }
      public IntVector2 Velocity { get; init; }
      public FacingDirection Facing { get; init; }
      public bool Grounded { get; init; }

      public int Health { get; init; }
      public int MaxHealth { get; init; }
      public int SuperMeter { get; init; }
      public int BurstMeter { get; init; }
      public bool BurstAvailable { get; init; }
      public int FreeCancelCharges { get; init; }
      public int AirOptionsRemaining { get; init; }

      public FighterAnimationState AnimationState { get; init; }
      public string? CurrentActionId { get; init; }
      public int MoveFrame { get; init; }
      public MovePhase MovePhase { get; init; }

      public int HitstunFrames { get; init; }
      public int BlockstunFrames { get; init; }
      public int KnockdownFrames { get; init; }
      public bool IsKnockedDown { get; init; }
      public int InvulnerabilityFrames { get; init; }

      public DIDirection DISelection { get; init; }
      public int ComboHitCount { get; init; }

      public IReadOnlyList<IntRect> WorldHurtboxes { get; init; } = Array.Empty<IntRect>();
      public IReadOnlyList<IntRect> WorldHitboxes { get; init; } = Array.Empty<IntRect>();
   }

   public sealed record ProjectileSnapshot(
       int Id,
       PlayerId OwnerId,
       IntVector2 Position,
       IntVector2 Velocity,
       IntRect WorldHitbox);

   /// <summary>
   /// Неизменяемый снимок одного кадра для подсистемы отрисовки, прогноза и повтора.
   /// </summary>
   public sealed record FrameSnapshot
   {
      public int FrameIndex { get; init; }
      public int TurnIndex { get; init; }
      public int RemainingMatchFrames { get; init; }
      public MatchStatus MatchStatus { get; init; }
      public ArenaState Arena { get; init; } = ArenaState.Default;

      public required FighterSnapshot Player1 { get; init; }
      public required FighterSnapshot Player2 { get; init; }

      public IReadOnlyList<ProjectileSnapshot> Projectiles { get; init; } = Array.Empty<ProjectileSnapshot>();
      public IReadOnlyList<CombatEvent> Events { get; init; } = Array.Empty<CombatEvent>();
      public DecisionWindow? ActiveDecisionWindow { get; init; }
      public MatchOutcome Outcome { get; init; } = MatchOutcome.None;
   }

   public static class SnapshotMapper
   {
      private static readonly IntRect DefaultStandingHurtbox = new(-250, 0, 700, 2000); // Марк попросил

      public static FrameSnapshot CreateSnapshot(
          GameState state,
          DefaultActionCatalog? catalog = null,
          IReadOnlyList<CombatEvent>? events = null)
      {
         ArgumentNullException.ThrowIfNull(state);

         var projectileSnapshots = new List<ProjectileSnapshot>(state.Projectiles.Count);
         foreach (var p in state.Projectiles)
         {
            var worldBox = ToWorldRect(p.Position, FacingDirection.Right, p.LocalHitbox);
            projectileSnapshots.Add(new ProjectileSnapshot(p.Id, p.OwnerId, p.Position, p.Velocity, worldBox));
         }

         return new FrameSnapshot
         {
            FrameIndex = state.FrameIndex,
            TurnIndex = state.TurnIndex,
            RemainingMatchFrames = state.RemainingMatchFrames,
            MatchStatus = state.MatchStatus,
            Arena = state.Arena,
            Player1 = MapFighter(state.Player1, catalog),
            Player2 = MapFighter(state.Player2, catalog),
            Projectiles = projectileSnapshots.AsReadOnly(),
            Events = events ?? Array.Empty<CombatEvent>(),
            ActiveDecisionWindow = state.PendingDecisionWindow,
            Outcome = state.Outcome
         };
      }

      private static FighterSnapshot MapFighter(FighterState f, DefaultActionCatalog? catalog)
      {
         ActionDefinition? action = f.CurrentMoveId is not null
             ? catalog?.GetById(f.CurrentMoveId)
             : null;

         var hurtboxes = new List<IntRect>();
         var hitboxes = new List<IntRect>();

         if (action is not null)
         {
            foreach (var box in action.HurtboxTimeline)
            {
               if (f.MoveFrame >= box.StartFrame && f.MoveFrame <= box.EndFrame)
                  hurtboxes.Add(ToWorldRect(f.Position, f.Facing, box.LocalBox));
            }

            foreach (var box in action.HitboxTimeline)
            {
               if (f.MoveFrame >= box.StartFrame && f.MoveFrame <= box.EndFrame)
                  hitboxes.Add(ToWorldRect(f.Position, f.Facing, box.LocalBox));
            }
         }

         if (hurtboxes.Count == 0 && !f.IsKnockedDown)
            hurtboxes.Add(ToWorldRect(f.Position, f.Facing, DefaultStandingHurtbox));

         return new FighterSnapshot
         {
            Id = f.Id,
            Position = f.Position,
            Velocity = f.Velocity,
            Facing = f.Facing,
            Grounded = f.Grounded,
            Health = f.Health,
            MaxHealth = f.MaxHealth,
            SuperMeter = f.SuperMeter,
            BurstMeter = f.BurstMeter,
            BurstAvailable = f.BurstAvailable,
            FreeCancelCharges = f.FreeCancelCharges,
            AirOptionsRemaining = f.AirOptionsRemaining,
            AnimationState = ResolveAnimationState(f, action),
            CurrentActionId = f.CurrentMoveId,
            MoveFrame = f.MoveFrame,
            MovePhase = f.MovePhase,
            HitstunFrames = f.HitstunFrames,
            BlockstunFrames = f.BlockstunFrames,
            KnockdownFrames = f.KnockdownFrames,
            IsKnockedDown = f.IsKnockedDown,
            InvulnerabilityFrames = f.InvulnerabilityFrames,
            DISelection = f.DISelection,
            ComboHitCount = f.Combo.HitCount,
            WorldHurtboxes = hurtboxes.AsReadOnly(),
            WorldHitboxes = hitboxes.AsReadOnly()
         };
      }

      private static FighterAnimationState ResolveAnimationState(FighterState f, ActionDefinition? action)
      {
         if (f.Health <= 0) return FighterAnimationState.Defeat;
         if (f.IsKnockedDown) return FighterAnimationState.Knockdown;
         if (f.HitstunFrames > 0) return FighterAnimationState.Hitstun;
         if (f.BlockstunFrames > 0) return FighterAnimationState.Blockstun;
         if (action is not null) return action.AnimationState;
         return f.Grounded ? FighterAnimationState.Idle : FighterAnimationState.Jump;
      }

      public static IntRect ToWorldRect(IntVector2 origin, FacingDirection facing, IntRect localRect)
      {
         int dir = (int)facing;
         int worldX = dir >= 0
             ? origin.X + localRect.X
             : origin.X - localRect.X - localRect.Width;

         return new IntRect(worldX, origin.Y + localRect.Y, localRect.Width, localRect.Height);
      }
   }
}