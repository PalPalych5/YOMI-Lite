using System;
using System.Linq;
using YomiLite.App.Localization;
using System.Collections.Generic;
using YomiLite.App.ViewModels;

namespace YomiLite.App.Models;

internal static class DemoBattleData
{
    public const string Timer = "00:45";
    public const int Turn = 1;
    public const int Frame = 0;
    public static DemoParticipant BluePlayer { get; } = new(BattleText.PlayerOne, FacesRight: true);
    public static DemoParticipant RedPlayer { get; } = new(BattleText.PlayerTwo, FacesRight: false);
    public static IReadOnlyList<DemoParticipant> RequiredPlayers { get; } =
        Array.AsReadOnly(new[] { BluePlayer, RedPlayer });

    public static FighterHudDisplay BlueFighter { get; } = new(BattleText.PlayerOne, 100, 100, 100, 0, 1, 2);
    public static FighterHudDisplay RedFighter { get; } = new(BattleText.PlayerTwo, 100, 100, 100, 0, 1, 2);

    public static IReadOnlyList<DirectionOption> Directions { get; } =
        Array.AsReadOnly(new DirectionOption[] { new(BattleText.Forward), new(BattleText.Backward) });
    public static IReadOnlyList<IntensityOption> Intensities { get; } = Array.AsReadOnly(new IntensityOption[] { new(BattleText.Low, 1), new(BattleText.Medium, 2), new(BattleText.High, 3) });

    public static IReadOnlyList<MovementPosition> MovementPositions(bool facesRight)
    {
        var left = Directions[facesRight ? 1 : 0];
        var right = Directions[facesRight ? 0 : 1];

        return Array.AsReadOnly(new MovementPosition[]
        {
            new(left, Intensities[2]),
            new(left, Intensities[1]),
            new(left, Intensities[0]),
            new(null, null),
            new(right, Intensities[0]),
            new(right, Intensities[1]),
            new(right, Intensities[2])
        });
    }

    public static IReadOnlyList<ActionGroup> CreateActionGroups() =>
    [
        new(BattleText.Movement,
        [
            new("step", BattleText.Step, usesMovementParameters: true, "step", BattleText.StepDescription),
            new("wait", BattleText.Wait, usesMovementParameters: false, "wait", BattleText.WaitDescription,
                parameterHint: BattleText.WaitParameters)
        ])
    ];
}

internal sealed record DemoParticipant(string Name, bool FacesRight);

public sealed record FighterHudDisplay(
    string Name, int Health, int MaxHealth, int BurstPercent, int SuperPercent, int AirOptions, int FreeCancels)
{
    public string HealthText => string.Format(BattleText.Health, Health, MaxHealth);
    public IEnumerable<int> AirCharges => Enumerable.Range(0, Math.Max(AirOptions, 0));
    public IEnumerable<int> CancelCharges => Enumerable.Range(0, Math.Max(FreeCancels, 0));
    public IEnumerable<int> BurstSegments => Enumerable.Range(0, 4)
        .Select(index => Math.Clamp(BurstPercent - index * 25, 0, 25));
}
