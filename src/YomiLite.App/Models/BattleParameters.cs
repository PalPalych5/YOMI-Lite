using System.Collections.Generic;

namespace YomiLite.App.Models;

public static class BattleParameters
{
    public static IReadOnlyList<SpatialOption> Jump { get; } =
    [
        new("Высоко назад", 0, 0), new("Вертикально · высоко", 1, 0), new("Высоко вперёд", 2, 0),
        new("Низко назад", 0, 1), new("Вертикально · низко", 1, 1), new("Низко вперёд", 2, 1)
    ];

    public static IReadOnlyList<SpatialOption> Di { get; } =
    [
        new("Вверх-влево", 0, 0), new("Вверх", 1, 0), new("Вверх-вправо", 2, 0),
        new("Влево", 0, 1), new("Нейтраль", 1, 1), new("Вправо", 2, 1),
        new("Вниз-влево", 0, 2), new("Вниз", 1, 2), new("Вниз-вправо", 2, 2)
    ];
}

public sealed record SpatialOption(string Name, int X, int Y);
