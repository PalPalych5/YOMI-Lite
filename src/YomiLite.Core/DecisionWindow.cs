using System.Collections.Generic;
using System.Linq;

namespace YomiLite.Core
{
   public sealed record PlayerDecisionPrompt(
       PlayerId PlayerId,
       IReadOnlyList<DecisionReason> Reasons,
       IReadOnlyList<AvailableChoice> AvailableChoices);

   /// <summary>
   /// Окно принятия решения в конкретном кадре.
   /// Содержит записи только для игроков, которым доступно решение в этот момент.
   /// </summary>
   public sealed record DecisionWindow(
       int TurnIndex,
       int FrameIndex,
       IReadOnlyList<PlayerDecisionPrompt> Prompts)
   {
      public bool RequiresPlayer(PlayerId playerId) =>
          Prompts.Any(p => p.PlayerId == playerId);

      public PlayerDecisionPrompt? GetPrompt(PlayerId playerId) =>
          Prompts.FirstOrDefault(p => p.PlayerId == playerId);
   }
}