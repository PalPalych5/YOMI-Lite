using System;
using System.Collections.Generic;
using System.Linq;

namespace YomiLite.Core
{
   public sealed class SimulationEngine : IGameSimulator
   {
      private static readonly IReadOnlyList<DIDirection> AllDIDirections =
          Enum.GetValues<DIDirection>();

      private readonly IActionCatalog _catalog;

      public SimulationEngine(IActionCatalog? catalog = null)
      {
         _catalog = catalog ?? new DefaultActionCatalog();
      }

      public GameState CreateInitialState(int timeLimitFrames = SimulationConstants.DefaultMatchTimeLimitFrames)
      {
         if (timeLimitFrames <= 0)
            throw new ArgumentOutOfRangeException(nameof(timeLimitFrames), "Длительность матча должна быть положительной.");

         var state = new GameState
         {
            FrameIndex = 0,
            TurnIndex = 1,
            RemainingMatchFrames = timeLimitFrames,
            MatchStatus = MatchStatus.Planning,
            Arena = ArenaState.Default,
            Player1 = new FighterState
            {
               Id = PlayerId.Player1,
               Position = new IntVector2(-SimulationConstants.DefaultSpawnOffsetX, SimulationConstants.DefaultArenaFloorY),
               Facing = FacingDirection.Right,
               Grounded = true
            },
            Player2 = new FighterState
            {
               Id = PlayerId.Player2,
               Position = new IntVector2(SimulationConstants.DefaultSpawnOffsetX, SimulationConstants.DefaultArenaFloorY),
               Facing = FacingDirection.Left,
               Grounded = true
            }
         };

         state.PendingDecisionWindow = new DecisionWindow(
             state.TurnIndex,
             state.FrameIndex,
             new[]
             {
                    new PlayerDecisionPrompt(
                        PlayerId.Player1,
                        new[] { DecisionReason.Ready },
                        GetAvailableChoices(state, PlayerId.Player1)),
                    new PlayerDecisionPrompt(
                        PlayerId.Player2,
                        new[] { DecisionReason.Ready },
                        GetAvailableChoices(state, PlayerId.Player2))
             });

         return state;
      }

      public FrameSnapshot CreateSnapshot(GameState state, IReadOnlyList<CombatEvent>? events = null) =>
          SnapshotMapper.CreateSnapshot(state, _catalog, events);

      public IReadOnlyList<AvailableChoice> GetAvailableChoices(GameState state, PlayerId playerId)
      {
         ArgumentNullException.ThrowIfNull(state);

         if (state.MatchStatus == MatchStatus.Finished)
            return Array.Empty<AvailableChoice>();

         var fighter = state.GetFighter(playerId);
         var choices = new List<AvailableChoice>();

         if (fighter.HitstunFrames > 0 || fighter.IsKnockedDown)
         {
            if (fighter.HitstunFrames > 0)
            {
               choices.Add(new AvailableChoice
               {
                  Kind = ChoiceKind.ReactWithDI,
                  DisplayName = "DI (направление отбрасывания)",
                  Description = "Скорректировать направление отбрасывания во время оглушения.",
                  IsAvailable = true,
                  AllowedDIDirections = AllDIDirections
               });
            }

            bool canBurst = fighter.BurstAvailable;
            choices.Add(new AvailableChoice
            {
               Kind = ChoiceKind.Burst,
               DisplayName = "Burst",
               Description = "Потратить полную шкалу Burst для попытки прервать серию ударов.",
               IsAvailable = canBurst,
               UnavailableReason = canBurst ? UnavailableReason.None : UnavailableReason.InsufficientBurst,
               UnavailableMessage = canBurst ? null : "Шкала Burst не заполнена (требуется 100%)."
            });

            if (fighter.IsKnockedDown)
            {
               foreach (var action in _catalog.GetAll().Where(a => a.AllowedStates.HasFlag(AllowedFighterState.Knockdown)))
               {
                  choices.Add(BuildActionChoice(ChoiceKind.StartMove, fighter, action));
               }
            }

            choices.Add(new AvailableChoice
            {
               Kind = ChoiceKind.Continue,
               DisplayName = "Продолжить",
               Description = "Сохранить текущее состояние без дополнительного вмешательства.",
               IsAvailable = true
            });

            return ImmutableHelpers.Freeze(choices);
         }

         if (fighter.CurrentMoveId is not null)
         {
            var currentAction = _catalog.GetById(fighter.CurrentMoveId);
            bool canFreeCancel =
                currentAction is not null &&
                currentAction.CancelRules.AllowFreeCancel &&
                fighter.FreeCancelCharges > 0;

            choices.Add(new AvailableChoice
            {
               Kind = ChoiceKind.Continue,
               DisplayName = "Hold (продолжить)",
               Description = "Продолжить выполнение текущего действия без траты заряда.",
               IsAvailable = true
            });

            if (canFreeCancel)
            {
               foreach (var action in _catalog.GetAll().Where(a => !a.AllowedStates.HasFlag(AllowedFighterState.Knockdown)))
               {
                  choices.Add(BuildActionChoice(ChoiceKind.FreeCancel, fighter, action));
               }
            }

            return ImmutableHelpers.Freeze(choices);
         }

         foreach (var action in _catalog.GetAll())
         {
            if (action.AllowedStates == AllowedFighterState.Knockdown)
               continue;

            choices.Add(BuildActionChoice(ChoiceKind.StartMove, fighter, action));
         }

         return ImmutableHelpers.Freeze(choices);
      }

      public ValidationResult ValidateChoice(GameState state, PlayerId playerId, DecisionChoice choice)
      {
         ArgumentNullException.ThrowIfNull(state);
         ArgumentNullException.ThrowIfNull(choice);

         if (state.MatchStatus == MatchStatus.Finished)
            return ValidationResult.Fail(UnavailableReason.MatchFinished, "Матч уже завершён.");

         if (state.PendingDecisionWindow is not null && !state.PendingDecisionWindow.RequiresPlayer(playerId))
            return ValidationResult.Fail(UnavailableReason.NotInDecisionWindow, "У игрока нет права выбора в текущем окне.");

         var fighter = state.GetFighter(playerId);
         var available = GetAvailableChoices(state, playerId);

         return choice switch
         {
            DecisionChoice.StartMoveChoice start => ValidateActionChoice(
                fighter, available, ChoiceKind.StartMove, start.ActionId, start.Direction, start.Intensity, start.ArmFreeCancel),

            DecisionChoice.FreeCancelChoice cancel => ValidateActionChoice(
                fighter, available, ChoiceKind.FreeCancel, cancel.NextActionId, cancel.Direction, cancel.Intensity, cancel.ArmFreeCancel),

            DecisionChoice.ContinueChoice =>
                available.Any(c => c.Kind == ChoiceKind.Continue && c.IsAvailable)
                    ? ValidationResult.Ok()
                    : ValidationResult.Fail(UnavailableReason.InvalidParameters, "Продолжение сейчас недоступно."),

            DecisionChoice.ReactWithDIChoice =>
                available.Any(c => c.Kind == ChoiceKind.ReactWithDI && c.IsAvailable)
                    ? ValidationResult.Ok()
                    : ValidationResult.Fail(UnavailableReason.InvalidParameters, "Выбор DI сейчас недоступен."),

            DecisionChoice.BurstChoice => ValidateBurst(available),

            _ => ValidationResult.Fail(UnavailableReason.InvalidParameters, "Неизвестный тип решения.")
         };
      }

      public SimulationResult ApplyChoicesAndSimulate(GameState state, IReadOnlyList<PlayerChoice> choices) =>
          throw new NotImplementedException("Issue #5");

      public PredictionResult Predict(PredictionRequest request) =>
          throw new NotImplementedException("Issue #5");

      private AvailableChoice BuildActionChoice(ChoiceKind kind, FighterState fighter, ActionDefinition action)
      {
         var (reason, message) = CheckActionAvailability(fighter, action);
         return new AvailableChoice
         {
            Kind = kind,
            Action = action,
            DisplayName = action.DisplayName,
            Description = action.Description,
            IsAvailable = reason == UnavailableReason.None,
            UnavailableReason = reason,
            UnavailableMessage = message,
            AllowedDirections = action.ParamSchema.AllowedDirections,
            AllowedIntensities = action.ParamSchema.AllowedIntensities,
            CanArmFreeCancel = action.ParamSchema.SupportsFreeCancelArming && fighter.FreeCancelCharges > 0
         };
      }

      private static (UnavailableReason Reason, string? Message) CheckActionAvailability(
          FighterState fighter,
          ActionDefinition action)
      {
         if (fighter.HitstunFrames > 0)
            return (UnavailableReason.InHitstun, "Недоступно во время оглушения (Hitstun).");

         if (fighter.BlockstunFrames > 0)
            return (UnavailableReason.InBlockstun, "Недоступно во время блокстана.");

         if (fighter.IsKnockedDown && !action.AllowedStates.HasFlag(AllowedFighterState.Knockdown))
            return (UnavailableReason.InKnockdown, "Недоступно в состоянии падения (Knockdown).");

         if (!fighter.IsKnockedDown && action.AllowedStates == AllowedFighterState.Knockdown)
            return (UnavailableReason.WrongGroundState, "Доступно только после падения.");

         bool groundOk = fighter.Grounded && action.AllowedStates.HasFlag(AllowedFighterState.Ground);
         bool airOk = !fighter.Grounded && action.AllowedStates.HasFlag(AllowedFighterState.Air);
         bool kdOk = fighter.IsKnockedDown && action.AllowedStates.HasFlag(AllowedFighterState.Knockdown);

         if (!groundOk && !airOk && !kdOk)
         {
            return fighter.Grounded
                ? (UnavailableReason.WrongGroundState, "Приём можно выполнить только в воздухе.")
                : (UnavailableReason.WrongGroundState, "Приём можно выполнить только на земле.");
         }

         if (fighter.SuperMeter < action.ResourceCost.SuperCost)
            return (UnavailableReason.InsufficientSuper, $"Требуется шкала Super ({action.ResourceCost.SuperCost}).");

         if (fighter.AirOptionsRemaining < action.ResourceCost.AirOptionCost)
            return (UnavailableReason.NoAirOptions, "Воздушный рывок уже использован до приземления.");

         return (UnavailableReason.None, null);
      }

      private static ValidationResult ValidateActionChoice(
          FighterState fighter,
          IReadOnlyList<AvailableChoice> available,
          ChoiceKind expectedKind,
          string actionId,
          MoveDirection direction,
          MoveIntensity intensity,
          bool armFreeCancel)
      {
         var entry = available.FirstOrDefault(c =>
             c.Kind == expectedKind &&
             string.Equals(c.Action?.Id, actionId, StringComparison.Ordinal));

         if (entry is null || entry.Action is null)
            return ValidationResult.Fail(UnavailableReason.InvalidParameters, $"Действие '{actionId}' недоступно в текущем контексте.");

         if (!entry.IsAvailable)
            return ValidationResult.Fail(entry.UnavailableReason, entry.UnavailableMessage ?? "Действие недоступно.");

         if (entry.AllowedDirections.Count > 0 && !entry.AllowedDirections.Contains(direction))
            return ValidationResult.Fail(UnavailableReason.InvalidParameters, $"Недопустимое направление '{direction}' для '{actionId}'.");

         if (entry.AllowedIntensities.Count > 0 && !entry.AllowedIntensities.Contains(intensity))
            return ValidationResult.Fail(UnavailableReason.InvalidParameters, $"Недопустимая интенсивность '{intensity}' для '{actionId}'.");

         if (armFreeCancel && (!entry.CanArmFreeCancel || fighter.FreeCancelCharges <= 0))
            return ValidationResult.Fail(UnavailableReason.NoFreeCancelCharges, "Нельзя пометить приём для Free Cancel (нет зарядов или приём не отменяется).");

         return ValidationResult.Ok();
      }

      private static ValidationResult ValidateBurst(IReadOnlyList<AvailableChoice> available)
      {
         var entry = available.FirstOrDefault(c => c.Kind == ChoiceKind.Burst);
         if (entry is null)
            return ValidationResult.Fail(UnavailableReason.InvalidParameters, "Burst доступен только в вынужденном состоянии.");

         return entry.IsAvailable
             ? ValidationResult.Ok()
             : ValidationResult.Fail(entry.UnavailableReason, entry.UnavailableMessage ?? "Burst недоступен.");
      }
   }
}