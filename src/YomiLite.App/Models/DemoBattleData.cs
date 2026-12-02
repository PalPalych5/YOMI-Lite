using System;
using System.Collections.Generic;
using YomiLite.App.ViewModels;

namespace YomiLite.App.Models;

internal static class DemoBattleData
{
    public const string Timer = "00:45";
    public const int Turn = 1;
    public const int Frame = 0;
    public const string CurrentPlayer = "Player 1";

    public static FighterHudDisplay BlueFighter { get; } = new(CurrentPlayer, 100, 100, 100, 0, 1, 2);
    public static FighterHudDisplay RedFighter { get; } = new("Player 2", 100, 100, 100, 0, 1, 2);

    public static IReadOnlyList<DirectionOption> Directions { get; } =
        Array.AsReadOnly(new DirectionOption[] { new("Forward", "↑"), new("Backward", "↓") });
    public static IReadOnlyList<string> Intensities { get; } = Array.AsReadOnly(new[] { "Low", "Medium", "High" });

    public static IReadOnlyList<ActionGroup> CreateActionGroups() =>
    [
        new("Movement", [new("Step", requiresParameters: true, "»")]),
        new("System", [new("Wait", requiresParameters: false, "Ⅱ")])
    ];
}

public sealed record FighterHudDisplay(
    string Name, int Health, int MaxHealth, int BurstPercent, int SuperPercent, int AirOptions, int FreeCancels)
{
    public string HealthText => $"{Health} / {MaxHealth} HP";
    public bool HasAirOption => AirOptions > 0;
    public bool HasFreeCancel => FreeCancels > 0;
    public bool HasSecondFreeCancel => FreeCancels > 1;
}
