using System.Collections.Generic;
using YomiLite.App.ViewModels;

namespace YomiLite.App.Models;

// Authored specimens for visual review. Commands never leave the designer.
public sealed record BattleDesignScenario(string Key, string Name, string BlueState, string RedState,
    FighterHudDisplay Blue, FighterHudDisplay Red)
{
    public override string ToString() => Name;

    public static IReadOnlyList<BattleDesignScenario> All { get; } =
    [
        Create("ground", "Наземный выбор", "На земле", "Готов к защите", 68),
        Create("air", "Воздушный выбор", "В воздухе", "На земле", 68),
        Create("reaction", "Реакция на удар", "Оглушение", "Продолжает атаку", 100),
        Create("cancel", "Окно свободной отмены", "Продолжает сильный удар", "Готов к решению", 68),
        Create("recovery", "Восстановление", "Нокдаун", "На земле", 54)
    ];

    private static BattleDesignScenario Create(string key, string name, string blueState, string redState, int burst) =>
        new(key, name, blueState, redState, new("Игрок 1", 760, 1000, burst, 100, 1, 2),
            new("Игрок 2", 580, 1000, 42, 76, 0, 1));

    public IReadOnlyList<ActionGroup> BuildGroups() => Key switch
    {
        "reaction" => [new("Реакция на удар",
        [
            Option("di", "DI", "Выберите направление влияния на отбрасывание.", PickerKind.Di),
            Option("burst", "Burst", "Попытаться выйти из комбо.", cost: "Стоимость · полная шкала Burst")
        ], ActionGroupRole.Special)],
        "cancel" => [new("Свободная отмена · сильный удар",
        [
            Option("hold", "Продолжить", "Сохранить текущий приём."),
            Option("free-cancel", "Отменить", "Прервать отмеченный приём в разрешённой точке.", cost: "Стоимость · один заряд отмены")
        ], ActionGroupRole.Special)],
        "recovery" => [new("После падения",
        [
            Option("getup", "Подъём", "Восстановиться после падения на месте."),
            Option("tech-roll", "Перекат", "Восстановиться со смещением.")
        ], ActionGroupRole.Defense)],
        _ => Ordinary(Key == "air")
    };

    private static IReadOnlyList<ActionGroup> Ordinary(bool air)
    {
        var groundOnly = air ? "В этом примере боец в воздухе." : null;
        var airOnly = air ? null : "В этом примере боец на земле.";
        return
        [
            new("Перемещение",
            [
                Option("step", "Шаг", "Короткое перемещение вперёд или назад.", PickerKind.Distance, groundOnly),
                Option("dash", "Рывок", "Быстро сблизиться или отступить.", PickerKind.Distance, groundOnly),
                Option("jump", "Прыжок", "Выбрать направление и высоту траектории.", PickerKind.Jump, groundOnly),
                Option("air-dash", "Воздушный рывок", "Скорректировать движение в воздухе.", PickerKind.Pending, airOnly),
                Option("wait", "Ожидание", "Коротко подождать.")
            ]),
            new("Атака",
            [
                Option("quick-strike", "Быстрый удар", "Близкая атака для перехвата инициативы.", reason: groundOnly),
                Option("heavy-strike", "Сильный удар", "Мощная атака с отбрасыванием.", reason: groundOnly, mark: true),
                Option("sweep", "Подсечка", "Низкая атака, способная сбить с ног.", reason: groundOnly),
                Option("uppercut", "Апперкот", "Удар снизу вверх против прыжка.", reason: groundOnly),
                Option("air-strike", "Воздушный удар", "Атаковать в воздухе.", reason: airOnly),
                Option("grab", "Захват", "Ближний приём, обходящий обычный блок.", reason: groundOnly)
            ], ActionGroupRole.Attack),
            new("Защита",
            [
                Option("high-block", "Верхний блок", "Защита от верхних и подходящих средних атак.", reason: groundOnly),
                Option("low-block", "Нижний блок", "Защита от нижних и подходящих средних атак.", reason: groundOnly),
                Option("air-block", "Воздушный блок", "Защита в воздухе.", reason: airOnly),
                Option("dodge", "Уклонение", "Уйти от атаки коротким смещением.", reason: groundOnly)
            ], ActionGroupRole.Defense),
            new("Super",
            [
                Option("energy-wave", "Энергетическая волна", "Прямолинейная дальняя атака.", reason: groundOnly,
                    cost: "Стоимость · полная шкала Super")
            ], ActionGroupRole.Special)
        ];
    }

    private static ActionOption Option(string key, string name, string description, PickerKind kind = PickerKind.None,
        string? reason = null, string? cost = null, bool mark = false) =>
        new(key, name, kind == PickerKind.Distance, key, description,
            parameterHint: kind == PickerKind.Pending ? "Параметры воздушного рывка ещё не согласованы." : null,
            unavailableReason: reason, resourceCost: cost, picker: kind, canArmCancel: mark);

    public static IReadOnlyList<SpatialOption> Jump { get; } =
    [
        new("Высоко назад", 0, 0, "↖"), new("Высоко вертикально", 1, 0, "↑"), new("Высоко вперёд", 2, 0, "↗"),
        new("Низко назад", 0, 1, "←"), new("Низко вертикально", 1, 1, "↑"), new("Низко вперёд", 2, 1, "→")
    ];

    public static IReadOnlyList<SpatialOption> Di { get; } =
    [
        new("Вверх-влево", 0, 0, "↖"), new("Вверх", 1, 0, "↑"), new("Вверх-вправо", 2, 0, "↗"),
        new("Влево", 0, 1, "←"), new("Нейтраль", 1, 1, "○"), new("Вправо", 2, 1, "→"),
        new("Вниз-влево", 0, 2, "↙"), new("Вниз", 1, 2, "↓"), new("Вниз-вправо", 2, 2, "↘")
    ];
}

public sealed record SpatialOption(string Name, int X, int Y, string Glyph);
