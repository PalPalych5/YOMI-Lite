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
      private readonly int _maxFramesPerTurn;

      public SimulationEngine(
          IActionCatalog? catalog = null,
          int maxFramesPerTurn = SimulationConstants.DefaultMaxTurnSimulationFrames)
      {
         if (maxFramesPerTurn <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxFramesPerTurn), "Лимит кадров на ход должен быть положительным.");

         _catalog = catalog ?? new DefaultActionCatalog();
         _maxFramesPerTurn = maxFramesPerTurn;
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

      public SimulationResult ApplyChoicesAndSimulate(GameState state, IReadOnlyList<PlayerChoice> choices)
      {
         ArgumentNullException.ThrowIfNull(state);
         ArgumentNullException.ThrowIfNull(choices);

         if (state.MatchStatus == MatchStatus.Finished || state.RemainingMatchFrames <= 0)
            throw new InvalidOperationException("Матч уже завершён.");

         var window = state.PendingDecisionWindow
             ?? throw new InvalidOperationException("В текущем состоянии отсутствует активное окно принятия решений.");

         var validatedChoices = ValidateSubmittedChoices(state, window, choices);

         var nextState = state.Clone();
         nextState.PendingDecisionWindow = null;
         nextState.MatchStatus = MatchStatus.Simulating;

         ApplyChoicesSimultaneously(nextState, validatedChoices);

         return SimulateFrames(nextState, _maxFramesPerTurn, stopAtNextDecision: true);
      }

      public PredictionResult Predict(PredictionRequest request)
      {
         ArgumentNullException.ThrowIfNull(request);

         if (request.FrameLimit <= 0)
            throw new ArgumentOutOfRangeException(nameof(request), "Лимит кадров прогноза должен быть положительным.");

         if (request.BaseState.MatchStatus == MatchStatus.Finished || request.BaseState.RemainingMatchFrames <= 0)
            throw new InvalidOperationException("Нельзя построить прогноз для завершённого матча.");

         var window = request.BaseState.PendingDecisionWindow
             ?? throw new InvalidOperationException("В базовом состоянии отсутствует активное окно принятия решений.");

         // Изолированная копия, чтобы многократный вызов Predict не менял request.BaseState и реальный матч
         var workingState = request.BaseState.Clone();

         int p1HealthBefore = workingState.Player1.Health;
         int p1SuperBefore = workingState.Player1.SuperMeter;
         int p1BurstBefore = workingState.Player1.BurstMeter;
         int p1ChargesBefore = workingState.Player1.FreeCancelCharges;

         int p2HealthBefore = workingState.Player2.Health;
         int p2SuperBefore = workingState.Player2.SuperMeter;
         int p2BurstBefore = workingState.Player2.BurstMeter;
         int p2ChargesBefore = workingState.Player2.FreeCancelCharges;

         var validatedChoices = ValidateSubmittedChoices(workingState, window, request.HypotheticalChoices);

         workingState.PendingDecisionWindow = null;
         workingState.MatchStatus = MatchStatus.Simulating;

         ApplyChoicesSimultaneously(workingState, validatedChoices);

         var simResult = SimulateFrames(workingState, request.FrameLimit, request.StopAtNextDecision);

         var resourceDeltas = new[]
         {
                new ResourceDelta(
                    PlayerId.Player1,
                    simResult.State.Player1.Health - p1HealthBefore,
                    simResult.State.Player1.SuperMeter - p1SuperBefore,
                    simResult.State.Player1.BurstMeter - p1BurstBefore,
                    simResult.State.Player1.FreeCancelCharges - p1ChargesBefore),
                new ResourceDelta(
                    PlayerId.Player2,
                    simResult.State.Player2.Health - p2HealthBefore,
                    simResult.State.Player2.SuperMeter - p2SuperBefore,
                    simResult.State.Player2.BurstMeter - p2BurstBefore,
                    simResult.State.Player2.FreeCancelCharges - p2ChargesBefore)
            };

         return new PredictionResult
         {
            FrameSnapshots = simResult.FrameSnapshots,
            CombatEvents = simResult.CombatEvents,
            FinalState = simResult.State,
            EndpointDecisionWindow = simResult.NextDecisionWindow,
            ResourceDeltas = resourceDeltas,
            FrameAdvantageP1 = ComputeFrameAdvantageP1(simResult.State),
            Truncated = simResult.StopReason == SimulationStopReason.FrameLimitReached
         };
      }
      private int? ComputeFrameAdvantageP1(GameState state)
      {
         if (state.MatchStatus == MatchStatus.Finished || state.PendingDecisionWindow is null)
            return null;

         int? p1Remaining = GetRemainingBusyFrames(state.Player1);
         int? p2Remaining = GetRemainingBusyFrames(state.Player2);

         if (p1Remaining is null || p2Remaining is null)
            return null;

         return p2Remaining.Value - p1Remaining.Value;
      }

      private int? GetRemainingBusyFrames(FighterState fighter)
      {
         if (fighter.IsReadyForNewMove)
            return 0;

         if (fighter.CurrentMoveId is not null)
         {
            var action = _catalog.GetById(fighter.CurrentMoveId);
            return action is null ? null : Math.Max(0, action.TotalFrames - fighter.MoveFrame);
         }

         if (fighter.IsKnockedDown)
            return fighter.KnockdownFrames;

         return Math.Max(fighter.HitstunFrames, fighter.BlockstunFrames);
      }

      internal Dictionary<PlayerId, DecisionChoice> ValidateSubmittedChoices(
          GameState state,
          DecisionWindow window,
          IReadOnlyList<PlayerChoice> choices)
      {
         var result = new Dictionary<PlayerId, DecisionChoice>();

         foreach (var entry in choices)
         {
            if (entry is null || entry.Choice is null)
               throw new ArgumentException("Обнаружено пустое решение игрока.", nameof(choices));

            if (!window.RequiresPlayer(entry.PlayerId))
               throw new InvalidOperationException($"Игрок {entry.PlayerId} не участвует в текущем окне решений.");

            if (!result.TryAdd(entry.PlayerId, entry.Choice))
               throw new ArgumentException($"Для игрока {entry.PlayerId} передано более одного решения.", nameof(choices));
         }

         foreach (var prompt in window.Prompts)
         {
            if (!result.TryGetValue(prompt.PlayerId, out var choice))
               throw new ArgumentException($"Отсутствует решение игрока {prompt.PlayerId}.", nameof(choices));

            var validation = ValidateChoice(state, prompt.PlayerId, choice);
            if (!validation.IsValid)
               throw new InvalidOperationException($"Недопустимая команда для {prompt.PlayerId}: {validation.ErrorMessage}");
         }

         return result;
      }

      internal void ApplyChoicesSimultaneously(
          GameState state,
          IReadOnlyDictionary<PlayerId, DecisionChoice> choicesByPlayer)
      {
         if (choicesByPlayer.TryGetValue(PlayerId.Player1, out var p1Choice))
            ApplySingleChoice(state.Player1, p1Choice);

         if (choicesByPlayer.TryGetValue(PlayerId.Player2, out var p2Choice))
            ApplySingleChoice(state.Player2, p2Choice);
      }

      internal SimulationResult SimulateFrames(
          GameState state,
          int maxFrames,
          bool stopAtNextDecision = true)
      {
         var snapshots = new List<FrameSnapshot>();
         var allEvents = new List<CombatEvent>();

         for (int step = 0; step < maxFrames; step++)
         {
            state.FrameIndex++;
            if (state.RemainingMatchFrames > 0)
               state.RemainingMatchFrames--;

            var frameEvents = new List<CombatEvent>();

            // 1. Расчёт скоростей текущего кадра
            UpdateFighterMotionIntent(state.Player1);
            UpdateFighterMotionIntent(state.Player2);

            // 2. Перемещение, границы арены с учётом ширины тела и pushbox
            ArenaPhysics.StepMovementAndCollisions(state);

            // 3. Продвижение счётчиков кадров и обновление Facing
            AdvanceFighterFrame(state.Player1, state.Outcome);
            AdvanceFighterFrame(state.Player2, state.Outcome);
            ArenaPhysics.UpdateFacingDirections(state);

            // 4. Проверка завершения матча по времени
            if (state.RemainingMatchFrames <= 0)
            {
               ResolveTimeout(state, frameEvents);
               allEvents.AddRange(frameEvents);
               snapshots.Add(CreateSnapshot(state, frameEvents));

               return new SimulationResult
               {
                  State = state,
                  FrameSnapshots = snapshots,
                  CombatEvents = allEvents,
                  NextDecisionWindow = null,
                  StopReason = SimulationStopReason.MatchFinished,
                  Outcome = state.Outcome
               };
            }

            // 5. Проверка открытия нового окна решений
            var nextWindow = TryBuildNextDecisionWindow(state);
            if (nextWindow is not null && stopAtNextDecision)
            {
               state.TurnIndex++;
               nextWindow = nextWindow with { TurnIndex = state.TurnIndex };
               state.PendingDecisionWindow = nextWindow;
               state.MatchStatus = MatchStatus.Planning;

               allEvents.AddRange(frameEvents);
               snapshots.Add(CreateSnapshot(state, frameEvents));

               return new SimulationResult
               {
                  State = state,
                  FrameSnapshots = snapshots,
                  CombatEvents = allEvents,
                  NextDecisionWindow = nextWindow,
                  StopReason = SimulationStopReason.NextDecisionWindow,
                  Outcome = state.Outcome
               };
            }

            allEvents.AddRange(frameEvents);
            snapshots.Add(CreateSnapshot(state, frameEvents));
         }

         // Сработал защитный лимит кадров на один ход
         state.PendingDecisionWindow = null;
         state.MatchStatus = MatchStatus.Simulating;

         return new SimulationResult
         {
            State = state,
            FrameSnapshots = snapshots,
            CombatEvents = allEvents,
            NextDecisionWindow = null,
            StopReason = SimulationStopReason.FrameLimitReached,
            Outcome = state.Outcome
         };
      }

      private void ApplySingleChoice(FighterState fighter, DecisionChoice choice)
      {
         switch (choice)
         {
            case DecisionChoice.StartMoveChoice start:
               StartAction(fighter, start.ActionId, start.Direction, start.Intensity, start.ArmFreeCancel);
               break;

            case DecisionChoice.ContinueChoice:
               fighter.FreeCancelOfferedInCurrentWindow = true;
               break;

            case DecisionChoice.ReactWithDIChoice di:
               fighter.DISelection = di.Direction;
               break;

            case DecisionChoice.FreeCancelChoice cancel:
               if (fighter.FreeCancelCharges > 0)
                  fighter.FreeCancelCharges--;
               StartAction(fighter, cancel.NextActionId, cancel.Direction, cancel.Intensity, cancel.ArmFreeCancel);
               break;

            default:
               throw new NotSupportedException($"Решение типа '{choice.Kind}' пока не поддерживается базовым циклом симуляции.");
         }
      }

      private void StartAction(
          FighterState fighter,
          string actionId,
          MoveDirection direction,
          MoveIntensity intensity,
          bool armFreeCancel)
      {
         var action = _catalog.GetById(actionId)
             ?? throw new InvalidOperationException($"Неизвестное действие '{actionId}'.");

         fighter.CurrentMoveId = action.Id;
         fighter.MoveFrame = 0;
         fighter.MovePhase = ResolveMovePhase(action, 0);
         fighter.CurrentMoveDirection = direction;
         fighter.CurrentMoveIntensity = intensity;
         fighter.IsFreeCancelArmed = armFreeCancel;
         fighter.FreeCancelOfferedInCurrentWindow = false;
         fighter.StateFrame = 0;
         fighter.AttackHitRegistry.Clear();

         fighter.SuperMeter = Math.Max(0, fighter.SuperMeter - action.ResourceCost.SuperCost);
         fighter.AirOptionsRemaining = Math.Max(0, fighter.AirOptionsRemaining - action.ResourceCost.AirOptionCost);
      }

      private void UpdateFighterMotionIntent(FighterState fighter)
      {
         if (fighter.CurrentMoveId is null)
         {
            fighter.Velocity = IntVector2.Zero;
            return;
         }

         if (fighter.CurrentMoveId == "step" && fighter.MovePhase == MovePhase.Active)
         {
            int speed = fighter.CurrentMoveIntensity switch
            {
               MoveIntensity.Low => SimulationConstants.StepLowSpeedPerFrame,
               MoveIntensity.High => SimulationConstants.StepHighSpeedPerFrame,
               _ => SimulationConstants.StepMediumSpeedPerFrame
            };

            int directionSign = fighter.CurrentMoveDirection switch
            {
               MoveDirection.Forward => 1,
               MoveDirection.Backward => -1,
               _ => 0
            };

            int facingSign = (int)fighter.Facing;
            fighter.Velocity = new IntVector2(facingSign * directionSign * speed, 0);
            return;
         }

         fighter.Velocity = IntVector2.Zero;
      }

      private void AdvanceFighterFrame(FighterState fighter, MatchOutcome outcome)
      {
         if (fighter.CurrentMoveId is null)
         {
            fighter.StateFrame++;
            return;
         }

         var action = _catalog.GetById(fighter.CurrentMoveId);
         if (action is null)
         {
            fighter.CurrentMoveId = null;
            fighter.MoveFrame = 0;
            fighter.MovePhase = MovePhase.None;
            fighter.StateFrame = 0;
            return;
         }

         var previousAnim = SnapshotMapper.ResolveAnimationState(fighter, action, outcome);
         fighter.MoveFrame++;

         if (fighter.MoveFrame >= action.TotalFrames)
         {
            fighter.CurrentMoveId = null;
            fighter.MoveFrame = 0;
            fighter.MovePhase = MovePhase.None;
            fighter.CurrentMoveDirection = MoveDirection.Neutral;
            fighter.CurrentMoveIntensity = MoveIntensity.Medium;
            fighter.IsFreeCancelArmed = false;
            fighter.FreeCancelOfferedInCurrentWindow = false;
            fighter.Velocity = IntVector2.Zero;
            fighter.AttackHitRegistry.Clear();
            fighter.StateFrame = 0;
            return;
         }

         fighter.MovePhase = ResolveMovePhase(action, fighter.MoveFrame);
         var nextAnim = SnapshotMapper.ResolveAnimationState(fighter, action, outcome);
         fighter.StateFrame = nextAnim == previousAnim ? fighter.StateFrame + 1 : 0;
      }

      private DecisionWindow? TryBuildNextDecisionWindow(GameState state)
      {
         var prompts = new List<PlayerDecisionPrompt>(2);

         if (state.Player1.IsReadyForNewMove)
         {
            prompts.Add(new PlayerDecisionPrompt(
                PlayerId.Player1,
                new[] { DecisionReason.Ready },
                GetAvailableChoices(state, PlayerId.Player1)));
         }

         if (state.Player2.IsReadyForNewMove)
         {
            prompts.Add(new PlayerDecisionPrompt(
                PlayerId.Player2,
                new[] { DecisionReason.Ready },
                GetAvailableChoices(state, PlayerId.Player2)));
         }

         if (prompts.Count == 0)
            return null;

         return new DecisionWindow(state.TurnIndex, state.FrameIndex, prompts);
      }

      private static void ResolveTimeout(GameState state, List<CombatEvent> frameEvents)
      {
         state.MatchStatus = MatchStatus.Finished;
         state.PendingDecisionWindow = null;
         state.Player1.Velocity = IntVector2.Zero;
         state.Player2.Velocity = IntVector2.Zero;

         if (state.Player1.Health > state.Player2.Health)
         {
            state.Outcome = MatchOutcome.TimeoutWin(PlayerId.Player1);
            state.Player1.StateFrame = 0;
            state.Player2.StateFrame = 0;
            frameEvents.Add(new CombatEvent
            {
               FrameIndex = state.FrameIndex,
               Type = CombatEventType.Timeout,
               ActorId = PlayerId.Player1,
               TargetId = PlayerId.Player2,
               Message = "Время матча истекло: победа Player1 по очкам здоровья."
            });
         }
         else if (state.Player2.Health > state.Player1.Health)
         {
            state.Outcome = MatchOutcome.TimeoutWin(PlayerId.Player2);
            state.Player1.StateFrame = 0;
            state.Player2.StateFrame = 0;
            frameEvents.Add(new CombatEvent
            {
               FrameIndex = state.FrameIndex,
               Type = CombatEventType.Timeout,
               ActorId = PlayerId.Player2,
               TargetId = PlayerId.Player1,
               Message = "Время матча истекло: победа Player2 по очкам здоровья."
            });
         }
         else
         {
            state.Outcome = MatchOutcome.Draw();
            frameEvents.Add(new CombatEvent
            {
               FrameIndex = state.FrameIndex,
               Type = CombatEventType.Draw,
               ActorId = PlayerId.Player1,
               TargetId = PlayerId.Player2,
               Message = "Время матча истекло: ничья."
            });
         }
      }

      private static MovePhase ResolveMovePhase(ActionDefinition action, int moveFrame)
      {
         if (moveFrame < action.StartupFrames)
            return MovePhase.Startup;

         if (moveFrame < action.StartupFrames + action.ActiveFrames)
            return MovePhase.Active;

         if (moveFrame < action.TotalFrames)
            return MovePhase.Recovery;

         return MovePhase.None;
      }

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