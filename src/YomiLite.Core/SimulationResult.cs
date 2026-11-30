using System;
using System.Collections.Generic;

namespace YomiLite.Core
{
   /// <summary>
   /// Результат расчёта симуляции от текущего окна выбора до следующего окна или конца матча.
   /// </summary>
   public sealed record SimulationResult
   {
      public required GameState State { get; init; }
      public IReadOnlyList<FrameSnapshot> FrameSnapshots { get; init; } = Array.Empty<FrameSnapshot>();
      public IReadOnlyList<CombatEvent> CombatEvents { get; init; } = Array.Empty<CombatEvent>();
      public DecisionWindow? NextDecisionWindow { get; init; }
      public SimulationStopReason StopReason { get; init; }
      public MatchOutcome Outcome { get; init; } = MatchOutcome.None;
   }
}