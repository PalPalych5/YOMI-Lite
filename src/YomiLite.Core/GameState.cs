using System;
using System.Collections.Generic;
using System.Linq;

namespace YomiLite.Core
{
   // TODO: снаряды и прочее.
   public sealed class ProjectileState
   {
   }

   /// <summary>
   /// Полное состояние матча в Core, достаточное для продолжения симуляции без обращения к UI.
   /// </summary>
   public sealed class GameState
   {
      public int FrameIndex { get; set; }
      public int TurnIndex { get; set; }
      public int RemainingMatchFrames { get; set; } = SimulationConstants.DefaultMatchTimeLimitFrames;
      public MatchStatus MatchStatus { get; set; } = MatchStatus.Planning;
      public ArenaState Arena { get; set; } = ArenaState.Default;

      public FighterState Player1 { get; set; } = new() { Id = PlayerId.Player1 };
      public FighterState Player2 { get; set; } = new() { Id = PlayerId.Player2 };

      //public List<ProjectileState> Projectiles { get; set; } = new();
      public DecisionWindow? PendingDecisionWindow { get; set; }
      public MatchOutcome Outcome { get; set; } = MatchOutcome.None;

      public PlayerId? Winner => Outcome.Winner;
      public bool IsDraw => Outcome.Type == MatchOutcomeType.Draw;

      public FighterState GetFighter(PlayerId id) => id switch
      {
         PlayerId.Player1 => Player1,
         PlayerId.Player2 => Player2,
         _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Неизвестный идентификатор игрока.")
      };

      public GameState Clone() => new()
      {
         FrameIndex = FrameIndex,
         TurnIndex = TurnIndex,
         RemainingMatchFrames = RemainingMatchFrames,
         MatchStatus = MatchStatus,
         Arena = Arena,
         Player1 = Player1.Clone(),
         Player2 = Player2.Clone(),
         //Projectiles = Projectiles.Select(p => p.Clone()).ToList(),
         PendingDecisionWindow = PendingDecisionWindow,
         Outcome = Outcome
      };
   }
}