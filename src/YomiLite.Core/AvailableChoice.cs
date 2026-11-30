using System;
using System.Collections.Generic;

namespace YomiLite.Core
{
   /// <summary>
   /// Описание одного допустимого или заблокированного решения для UI в текущем окне выбора.
   /// </summary>
   public sealed record AvailableChoice
   {
      public required ChoiceKind Kind { get; init; }
      public ActionDefinition? Action { get; init; }
      public required string DisplayName { get; init; }
      public string Description { get; init; } = string.Empty;

      public bool IsAvailable { get; init; } = true;
      public UnavailableReason UnavailableReason { get; init; } = UnavailableReason.None;
      public string? UnavailableMessage { get; init; }

      public IReadOnlyList<MoveDirection> AllowedDirections { get; init; } = Array.Empty<MoveDirection>();
      public IReadOnlyList<MoveIntensity> AllowedIntensities { get; init; } = Array.Empty<MoveIntensity>();
      public IReadOnlyList<DIDirection> AllowedDIDirections { get; init; } = Array.Empty<DIDirection>();
      public bool CanArmFreeCancel { get; init; }
   }
}