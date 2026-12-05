using System;
using System.Collections.Generic;
using System.Linq;

namespace YomiLite.Core
{
   /// <summary>
   /// Начальный каталог приёмов и действий.
   /// </summary>
   public sealed class DefaultActionCatalog : IActionCatalog
   {
      private static readonly IReadOnlyList<MoveDirection> ForwardBackward =
          new[] { MoveDirection.Forward, MoveDirection.Backward };

      private static readonly IReadOnlyList<MoveDirection> JumpDirections =
          new[] { MoveDirection.Neutral, MoveDirection.Forward, MoveDirection.Backward };

      private static readonly IReadOnlyList<MoveIntensity> ThreeIntensities =
          new[] { MoveIntensity.Low, MoveIntensity.Medium, MoveIntensity.High };

      private static readonly IReadOnlyList<MoveIntensity> LowHigh =
          new[] { MoveIntensity.Low, MoveIntensity.High };

      private static readonly IReadOnlyList<TimedBox> DefaultStandingHurtboxTimeline =
          new[] { new TimedBox(0, 120, SimulationConstants.DefaultStandingHurtbox) };

      private readonly Dictionary<string, ActionDefinition> _actions;
      private readonly IReadOnlyList<ActionDefinition> _ordered;

      public DefaultActionCatalog()
      {
         // TODO: Шаг Wait.
         var list = new List<ActionDefinition> { };

         _ordered = ImmutableHelpers.Freeze(list);
         _actions = list.ToDictionary(a => a.Id, StringComparer.Ordinal);
      }

      public ActionDefinition? GetById(string actionId) =>
          _actions.TryGetValue(actionId, out var def) ? def : null;

      public IReadOnlyList<ActionDefinition> GetAll() => _ordered;
   }
}