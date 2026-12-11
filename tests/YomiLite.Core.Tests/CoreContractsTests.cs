using System.Collections.Generic;
using System.Linq;
using Xunit;
using YomiLite.Core;

namespace YomiLite.Core.Tests
{
   public class CoreContractsTests
   {
      private readonly DefaultActionCatalog _catalog = new();
      private readonly IGameSimulator _simulator;

      public CoreContractsTests()
      {
         _simulator = new SimulationEngine(_catalog);
      }

      [Fact]
      public void CreateInitialState_SetsOpposingFightersResourcesAndFirstWindow()
      {
         var state = _simulator.CreateInitialState();

         Assert.Equal(0, state.FrameIndex);
         Assert.Equal(1, state.TurnIndex);
         Assert.Equal(SimulationConstants.DefaultMatchTimeLimitFrames, state.RemainingMatchFrames);
         Assert.Equal(ArenaState.Default, state.Arena);
         Assert.Equal(MatchStatus.Planning, state.MatchStatus);

         Assert.Equal(PlayerId.Player1, state.Player1.Id);
         Assert.Equal(PlayerId.Player2, state.Player2.Id);
         Assert.Equal(-SimulationConstants.DefaultSpawnOffsetX, state.Player1.Position.X);
         Assert.Equal(SimulationConstants.DefaultSpawnOffsetX, state.Player2.Position.X);
         Assert.Equal(FacingDirection.Right, state.Player1.Facing);
         Assert.Equal(FacingDirection.Left, state.Player2.Facing);

         Assert.Equal(SimulationConstants.DefaultMaxHealth, state.Player1.Health);
         Assert.Equal(SimulationConstants.MaxBurstMeter, state.Player1.BurstMeter);
         Assert.Equal(0, state.Player1.StateFrame);

         Assert.NotNull(state.PendingDecisionWindow);
         Assert.True(state.PendingDecisionWindow!.RequiresPlayer(PlayerId.Player1));
         Assert.True(state.PendingDecisionWindow.RequiresPlayer(PlayerId.Player2));
      }

      [Fact]
      public void GameState_Clone_IsCompletelyIndependentFromOriginal()
      {
         var original = _simulator.CreateInitialState();
         original.Player1.StateFrame = 12;
         original.Projectiles.Add(new ProjectileState
         {
            Id = 1,
            OwnerId = PlayerId.Player1,
            Position = new IntVector2(100, 900),
            Damage = 12
         });

         var copy = original.Clone();

         copy.FrameIndex = 50;
         copy.Player1.Health = 25;
         copy.Player1.Position = new IntVector2(999, 300);
         copy.Player1.Velocity = new IntVector2(50, -20);
         copy.Player1.SuperMeter = 80;
         copy.Player1.StateFrame = 99;
         copy.Player1.Combo.HitCount = 4;
         copy.Player1.Combo.DamageScalingMilli = 700;
         copy.Player1.AttackHitRegistry.Add(PlayerId.Player2);
         copy.Projectiles[0].HasHit = true;
         copy.Projectiles[0].Position = new IntVector2(2000, 900);
         copy.Projectiles.Add(new ProjectileState { Id = 2, OwnerId = PlayerId.Player2 });

         Assert.Equal(0, original.FrameIndex);
         Assert.Equal(SimulationConstants.DefaultMaxHealth, original.Player1.Health);
         Assert.Equal(-SimulationConstants.DefaultSpawnOffsetX, original.Player1.Position.X);
         Assert.Equal(IntVector2.Zero, original.Player1.Velocity);
         Assert.Equal(0, original.Player1.SuperMeter);
         Assert.Equal(12, original.Player1.StateFrame);
         Assert.Equal(0, original.Player1.Combo.HitCount);
         Assert.Equal(1000, original.Player1.Combo.DamageScalingMilli);
         Assert.Empty(original.Player1.AttackHitRegistry);
         Assert.Single(original.Projectiles);
         Assert.False(original.Projectiles[0].HasHit);
         Assert.Equal(100, original.Projectiles[0].Position.X);
      }

      [Fact]
      public void FrameSnapshot_And_DecisionWindow_AreImmutableWhenSourceListsMutate()
      {
         var state = _simulator.CreateInitialState();
         state.Player1.StateFrame = 7;

         var eventsList = new List<CombatEvent>
            {
                new() { FrameIndex = 1, Type = CombatEventType.Hit, ActorId = PlayerId.Player1 }
            };

         var directionsList = new List<MoveDirection> { MoveDirection.Forward };
         var choicesList = new List<AvailableChoice>
            {
                new()
                {
                    Kind = ChoiceKind.StartMove,
                    DisplayName = "Шаг",
                    AllowedDirections = directionsList
                }
            };
         var reasonsList = new List<DecisionReason> { DecisionReason.Ready };
         var promptsList = new List<PlayerDecisionPrompt>
            {
                new(PlayerId.Player1, reasonsList, choicesList)
            };
         var window = new DecisionWindow(1, 0, promptsList);
         state.PendingDecisionWindow = window;

         var snapshot = _simulator.CreateSnapshot(state, eventsList);

         // Мутируем исходные списки и исходный GameState после создания снимка
         eventsList.Add(new CombatEvent { FrameIndex = 1, Type = CombatEventType.Knockout });
         directionsList.Add(MoveDirection.Backward);
         choicesList.Clear();
         reasonsList.Clear();
         promptsList.Clear();
         state.Player1.Health = 1;
         state.Player1.Position = new IntVector2(4000, 500);

         Assert.Single(snapshot.Events);
         Assert.Equal(SimulationConstants.DefaultMaxHealth, snapshot.Player1.Health);
         Assert.Equal(-SimulationConstants.DefaultSpawnOffsetX, snapshot.Player1.Position.X);
         Assert.Equal(7, snapshot.Player1.StateFrame);

         Assert.Single(snapshot.ActiveDecisionWindow!.Prompts);
         var p1Prompt = snapshot.ActiveDecisionWindow.GetPrompt(PlayerId.Player1)!;
         Assert.Single(p1Prompt.Reasons);
         Assert.Single(p1Prompt.AvailableChoices);
         Assert.Single(p1Prompt.AvailableChoices[0].AllowedDirections);
      }

      [Fact]
      public void IntRect_Intersects_HandlesOverlappingTouchingAndDegenerateRects()
      {
         var main = new IntRect(0, 0, 100, 100);

         Assert.True(main.Intersects(new IntRect(50, 50, 100, 100)));
         Assert.False(main.Intersects(new IntRect(200, 0, 50, 50)));

         // Касание границ не считается пересечением
         Assert.False(main.Intersects(new IntRect(100, 0, 50, 100)));
         Assert.False(main.Intersects(new IntRect(0, 100, 100, 50)));

         // Вырожденные прямоугольники нулевой ширины/высоты не пересекаются даже внутри области
         Assert.False(main.Intersects(new IntRect(50, 50, 0, 20)));
         Assert.False(main.Intersects(new IntRect(50, 50, 20, 0)));
         Assert.False(new IntRect(50, 50, 0, 0).Intersects(main));

         Assert.True(main.TryGetIntersection(new IntRect(40, 60, 100, 100), out var intersection));
         Assert.Equal(new IntRect(40, 60, 60, 40), intersection);
         Assert.Equal(new IntVector2(70, 80), intersection.Center);
      }

      [Fact]
      public void SnapshotMapper_ToWorldRect_MirrorsCorrectlyByFacing()
      {
         var origin = new IntVector2(1000, 0);
         var localBox = new IntRect(200, 500, 400, 300);

         var facingRight = SnapshotMapper.ToWorldRect(origin, FacingDirection.Right, localBox);
         var facingLeft = SnapshotMapper.ToWorldRect(origin, FacingDirection.Left, localBox);

         Assert.Equal(new IntRect(1200, 500, 400, 300), facingRight);
         Assert.Equal(new IntRect(400, 500, 400, 300), facingLeft);
      }

      [Fact]
      public void DecisionWindow_RequiresPlayerAndGetPrompt_WorkForOneAndTwoPlayers()
      {
         var onePlayerWindow = new DecisionWindow(
             2,
             10,
             new[] { new PlayerDecisionPrompt(PlayerId.Player2, new[] { DecisionReason.HitReaction }, new AvailableChoice[0]) });

         Assert.False(onePlayerWindow.RequiresPlayer(PlayerId.Player1));
         Assert.True(onePlayerWindow.RequiresPlayer(PlayerId.Player2));
         Assert.Null(onePlayerWindow.GetPrompt(PlayerId.Player1));
         Assert.NotNull(onePlayerWindow.GetPrompt(PlayerId.Player2));
      }
      [Fact]
      public void SnapshotMapper_ResolveAnimationState_RespectsMovePhaseAndStatePriority()
      {
         var strike = _catalog.GetById("quick_strike")!;
         var fighter = new FighterState
         {
            Id = PlayerId.Player1,
            CurrentMoveId = strike.Id,
            MovePhase = MovePhase.Startup
         };

         Assert.Equal(FighterAnimationState.AttackStartup, SnapshotMapper.ResolveAnimationState(fighter, strike));

         fighter.MovePhase = MovePhase.Active;
         Assert.Equal(FighterAnimationState.AttackActive, SnapshotMapper.ResolveAnimationState(fighter, strike));

         fighter.MovePhase = MovePhase.Recovery;
         Assert.Equal(FighterAnimationState.AttackRecovery, SnapshotMapper.ResolveAnimationState(fighter, strike));

         // Приоритет состояний над выполняемым приёмом
         fighter.BlockstunFrames = 3;
         Assert.Equal(FighterAnimationState.Blockstun, SnapshotMapper.ResolveAnimationState(fighter, strike));

         fighter.HitstunFrames = 5;
         Assert.Equal(FighterAnimationState.Hitstun, SnapshotMapper.ResolveAnimationState(fighter, strike));

         fighter.IsKnockedDown = true;
         Assert.Equal(FighterAnimationState.Knockdown, SnapshotMapper.ResolveAnimationState(fighter, strike));

         fighter.Health = 0;
         Assert.Equal(FighterAnimationState.Defeat, SnapshotMapper.ResolveAnimationState(fighter, strike));
      }

      [Fact]
      public void Simulator_ValidateChoice_AcceptsValidAndRejectsInvalidAtStart()
      {
         var state = _simulator.CreateInitialState();

         Assert.True(_simulator.ValidateChoice(state, PlayerId.Player1, DecisionChoice.StartMove("quick_strike")).IsValid);
         Assert.False(_simulator.ValidateChoice(state, PlayerId.Player1, DecisionChoice.StartMove("energy_wave")).IsValid);
         Assert.False(_simulator.ValidateChoice(state, PlayerId.Player1, DecisionChoice.Burst()).IsValid);
      }
   }
}