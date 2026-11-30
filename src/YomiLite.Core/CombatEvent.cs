namespace YomiLite.Core
{
   /// <summary>
   /// Неизменяемое событие боя, зафиксированное в конкретном кадре симуляции.
   /// </summary>
   public sealed record CombatEvent
   {
      public int FrameIndex { get; init; }
      public CombatEventType Type { get; init; }
      public PlayerId ActorId { get; init; }
      public PlayerId? TargetId { get; init; }
      public string? ActionId { get; init; }
      public IntVector2? Position { get; init; }
      public int DamageDealt { get; init; }
      public string? Message { get; init; }
   }
}