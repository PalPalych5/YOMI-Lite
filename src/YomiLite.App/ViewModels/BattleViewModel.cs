using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive;
using ReactiveUI;
using YomiLite.App.Localization;
using YomiLite.App.Models;
using YomiLite.App.Multiplayer;

namespace YomiLite.App.ViewModels;

public sealed class BattleViewModel : ViewModelBase
{
    private ActionOption? _selectedAction;
    private MovementPosition? _selectedPosition;
    private LocalDecisionCollection<DemoParticipant, (string Action, MovementPosition? Position)> _window =
        new(DemoBattleData.RequiredPlayers);
    private IReadOnlyList<ActionGroup> _actionGroups = DemoBattleData.CreateActionGroups();
    private IReadOnlyList<MovementPosition> _movementPositions;

    private BattleDesignScenario? _scenario;
    private SpatialOption? _spatialSelection;
    private string? _designResult;
    private bool _armCancel;
    private bool _showActionNames = true;

    public BattleViewModel() : this(false)
    {
    }

    public BattleViewModel(bool designer)
    {
        _movementPositions = DemoBattleData.MovementPositions(_window.ActivePlayer.FacesRight);
        if (designer)
        {
            _scenario = BattleDesignScenario.All[0];
            _actionGroups = _scenario.BuildGroups();
        }
        LockInCommand = ReactiveCommand.Create(
            LockIn,
            this.WhenAnyValue(vm => vm.CanLockIn));
        SelectActionCommand = ReactiveCommand.Create<ActionOption>(SelectAction);
        AcceptHandoffCommand = ReactiveCommand.Create(AcceptHandoff, this.WhenAnyValue(vm => vm.IsHandoff));
        ResetDemoCommand = ReactiveCommand.Create(ResetDemo);
    }

    public bool IsDesigner => _scenario is not null;
    public string ModeName => IsDesigner ? "Дизайнерский режим" : BattleText.DemoMatch;
    public string ScenarioKey => _scenario?.Key ?? "ground";
    public string? FighterStates => _scenario is { } scenario ? $"Игрок 1 · {scenario.BlueState}    Игрок 2 · {scenario.RedState}" : null;
    public IReadOnlyList<BattleDesignScenario> DesignScenarios => IsDesigner ? BattleDesignScenario.All : [];
    public BattleDesignScenario? SelectedScenario
    {
        get => _scenario;
        set
        {
            if (!IsDesigner || value is null || value == _scenario || !DesignScenarios.Contains(value))
                return;

            ClearDesignDraft();
            this.RaiseAndSetIfChanged(ref _scenario, value);
            this.RaiseAndSetIfChanged(ref _actionGroups, value.BuildGroups(), nameof(ActionGroups));
            this.RaisePropertyChanged(nameof(ScenarioKey));
            this.RaisePropertyChanged(nameof(FighterStates));
            this.RaisePropertyChanged(nameof(BlueFighter));
            this.RaisePropertyChanged(nameof(RedFighter));
        }
    }

    public bool ShowActionNames
    {
        get => _showActionNames;
        set => this.RaiseAndSetIfChanged(ref _showActionNames, value);
    }

    public FighterHudDisplay BlueFighter => _scenario?.Blue ?? DemoBattleData.BlueFighter;
    public FighterHudDisplay RedFighter => _scenario?.Red ?? DemoBattleData.RedFighter;
    public string Timer => IsDesigner ? "00:32" : DemoBattleData.Timer;
    public int Turn => IsDesigner ? 7 : DemoBattleData.Turn;
    public int Frame => IsDesigner ? 428 : DemoBattleData.Frame;
    public string CurrentPlayer => _window.ActivePlayer.Name;
    public bool IsSecondPlayer => _window.ActivePlayer == DemoBattleData.RedPlayer;
    public bool IsBlueActive => CanEdit && !IsSecondPlayer;
    public bool IsRedActive => CanEdit && IsSecondPlayer;
    public bool IsHandoff => _window.IsHandoff;
    public string? HandoffMessage => IsHandoff
        ? string.Format(BattleText.HandoffTo, _window.NextPlayer.Name)
        : null;

    public IReadOnlyList<ActionGroup> ActionGroups => _actionGroups;

    public ReactiveCommand<ActionOption, Unit> SelectActionCommand { get; }
    public ReactiveCommand<Unit, Unit> LockInCommand { get; }
    public ReactiveCommand<Unit, Unit> AcceptHandoffCommand { get; }
    public ReactiveCommand<Unit, Unit> ResetDemoCommand { get; }

    public ActionOption? SelectedAction => _selectedAction;

    public DirectionOption? SelectedDirection => SelectedPosition?.Direction;
    public IntensityOption? SelectedIntensity => SelectedPosition?.Intensity;
    public IReadOnlyList<MovementPosition> MovementPositions => _movementPositions;
    public string MovementHeading => _window.ActivePlayer.FacesRight
        ? BattleText.DemoFacing
        : BattleText.DemoFacingLeft;
    public string LeftDirection => _movementPositions[0].Direction!.Name;
    public string RightDirection => _movementPositions[^1].Direction!.Name;

    public MovementPosition? SelectedPosition
    {
        get => _selectedPosition;
        set
        {
            if (!CanEdit || !ShowParameters || value == _selectedPosition ||
                (value is not null && !MovementPositions.Contains(value)))
            {
                return;
            }

            SetPosition(value);
        }
    }

    private void SetPosition(MovementPosition? position)
    {
        this.RaiseAndSetIfChanged(ref _selectedPosition, position, nameof(SelectedPosition));
        this.RaisePropertyChanged(nameof(SelectedDirection));
        this.RaisePropertyChanged(nameof(SelectedIntensity));
        RefreshDecisionPreview();
    }

    public bool ShowJump => SelectedAction?.Picker == PickerKind.Jump;
    public bool ShowDi => SelectedAction?.Picker == PickerKind.Di;
    public bool ShowSpatial => ShowJump || ShowDi;
    public bool ShowHint => !ShowParameters && !ShowSpatial && ParameterHint is not null;
    public bool CanArmCancel => IsDesigner && SelectedAction?.CanArmCancel == true;
    public bool HasParameters => ShowParameters || ShowSpatial || ShowHint || CanArmCancel;
    public string SpatialTitle => ShowDi ? "Направление DI" : "Траектория прыжка";
    public IReadOnlyList<SpatialOption> SpatialOptions => ShowDi ? BattleDesignScenario.Di :
        ShowJump ? BattleDesignScenario.Jump : [];
    public SpatialOption? SpatialSelection
    {
        get => _spatialSelection;
        set
        {
            if (!CanEdit || (value is not null && !SpatialOptions.Contains(value))) return;
            this.RaiseAndSetIfChanged(ref _spatialSelection, value);
            RefreshDecisionPreview();
        }
    }

    public bool ArmCancel
    {
        get => _armCancel;
        set
        {
            if (value && !CanArmCancel) return;
            this.RaiseAndSetIfChanged(ref _armCancel, value);
            RefreshDecisionPreview();
        }
    }

    public bool IsConfirmed => IsDesigner ? _designResult is not null : _window.IsComplete;
    public bool CanEdit => IsDesigner ? !IsConfirmed : _window.CanSubmit;
    public bool CanLockIn => CanEdit && SelectedAction is { IsAvailable: true } &&
        (SelectedAction.Picker switch
        {
            PickerKind.Distance => SelectedDirection is not null && SelectedIntensity is not null,
            PickerKind.Jump or PickerKind.Di => SpatialSelection is not null,
            PickerKind.Pending => false,
            _ => true
        });
    public string? DecisionStatus => CanLockIn ? BattleText.Ready :
        SelectedAction is null ? null : BattleText.SetParameters;
    public string DecisionSummary => IsConfirmed
        ? _designResult ?? BattleText.DemoWindowComplete
        : SelectedAction is null
            ? BattleText.NoAction
            : string.Join(" · ", new[] { SelectedAction.Name, SelectedDirection?.Name, SelectedIntensity?.Name, SpatialSelection?.Name, ArmCancel ? "Отмена отмечена" : null }
                .OfType<string>());
    public bool ShowParameters => SelectedAction?.UsesMovementParameters == true;
    public string? ParameterHint => SelectedAction?.ParameterHint;

    private void SelectAction(ActionOption? action)
    {
        if (SelectedAction == action || (action is not null &&
            (!CanEdit || !action.IsAvailable || !ActionGroups.Any(group => group.Options.Contains(action)))))
        {
            return;
        }

        if (SelectedAction is not null)
        {
            SelectedAction.IsSelected = false;
        }

        this.RaiseAndSetIfChanged(ref _selectedAction, action, nameof(SelectedAction));
        SetPosition(null);
        SpatialSelection = null;
        ArmCancel = false;

        if (action is not null)
        {
            action.IsSelected = true;
        }

        this.RaisePropertyChanged(nameof(ShowParameters));
        this.RaisePropertyChanged(nameof(ParameterHint));
        this.RaisePropertyChanged(nameof(ShowJump));
        this.RaisePropertyChanged(nameof(ShowDi));
        this.RaisePropertyChanged(nameof(ShowSpatial));
        this.RaisePropertyChanged(nameof(ShowHint));
        this.RaisePropertyChanged(nameof(CanArmCancel));
        this.RaisePropertyChanged(nameof(HasParameters));
        this.RaisePropertyChanged(nameof(SpatialTitle));
        this.RaisePropertyChanged(nameof(SpatialOptions));
        RefreshDecisionPreview();
    }

    private void RefreshDecisionPreview()
    {
        this.RaisePropertyChanged(nameof(CanLockIn));
        this.RaisePropertyChanged(nameof(DecisionStatus));
        this.RaisePropertyChanged(nameof(DecisionSummary));
    }

    private void LockIn()
    {
        if (!CanLockIn || SelectedAction is not { } action)
            return;

        if (IsDesigner)
        {
            var result = $"Выбрано в сценарии · {DecisionSummary}";
            SelectAction(null);
            _designResult = result;
        }
        else
        {
            if (!_window.TrySubmit(_window.ActivePlayer, (action.Key, ShowParameters ? SelectedPosition : null)))
                return;
            SelectAction(null);
        }
        RefreshWindow();
    }

    private void AcceptHandoff()
    {
        if (_window.AcceptHandoff())
        {
            LoadPlayerOptions();
            RefreshWindow();
        }
    }

    private void ClearDesignDraft()
    {
        _designResult = null;
        SelectAction(null);
        RefreshWindow();
    }

    private void ResetDemo()
    {
        if (IsDesigner)
        {
            ClearDesignDraft();
            return;
        }

        SelectAction(null);
        _window = new(DemoBattleData.RequiredPlayers);
        LoadPlayerOptions();
        RefreshWindow();
    }

    private void LoadPlayerOptions()
    {
        this.RaiseAndSetIfChanged(ref _actionGroups, DemoBattleData.CreateActionGroups(), nameof(ActionGroups));
        this.RaiseAndSetIfChanged(ref _movementPositions,
            DemoBattleData.MovementPositions(_window.ActivePlayer.FacesRight), nameof(MovementPositions));
        this.RaisePropertyChanged(nameof(CurrentPlayer));
        this.RaisePropertyChanged(nameof(IsSecondPlayer));
        this.RaisePropertyChanged(nameof(MovementHeading));
        this.RaisePropertyChanged(nameof(LeftDirection));
        this.RaisePropertyChanged(nameof(RightDirection));
    }

    private void RefreshWindow()
    {
        this.RaisePropertyChanged(nameof(IsHandoff));
        this.RaisePropertyChanged(nameof(HandoffMessage));
        this.RaisePropertyChanged(nameof(IsConfirmed));
        this.RaisePropertyChanged(nameof(CanEdit));
        this.RaisePropertyChanged(nameof(IsBlueActive));
        this.RaisePropertyChanged(nameof(IsRedActive));
        RefreshDecisionPreview();
    }
}

public enum ActionGroupRole { Movement, Attack, Defense, Special }

public sealed record ActionGroup(string Name, IReadOnlyList<ActionOption> Options, ActionGroupRole Role = ActionGroupRole.Movement)
{
    public bool IsAttack => Role == ActionGroupRole.Attack;
    public bool IsDefense => Role == ActionGroupRole.Defense;
    public bool IsSpecial => Role == ActionGroupRole.Special;
}

public sealed record MovementPosition(DirectionOption? Direction, IntensityOption? Intensity)
{
    public string Name => Direction is null
        ? BattleText.ClearStep
        : $"{Direction.Name} · {Intensity!.Name}";

    public bool IsNeutral => Direction is null;

    public override string ToString() => Name;
}

public sealed record DirectionOption(string Name)
{
    public override string ToString() => Name;
}

public sealed record IntensityOption(string Name, int Level)
{
    public override string ToString() => Name;
}

public enum PickerKind { None, Distance, Jump, Di, Pending }

public sealed class ActionOption(string key, string name, bool usesMovementParameters, string? iconKey,
    string description, string? parameterHint = null, string? unavailableReason = null,
    string? frameDetails = null, string? resourceCost = null, PickerKind picker = PickerKind.None,
    bool canArmCancel = false) : ReactiveObject
{
    private bool _isSelected;

    public string Key { get; } = key;
    public string Name { get; } = name;
    public string? IconKey { get; } = iconKey;
    public bool NeedsWideTile => Key == "energy-wave";
    public double LabelWidth => NeedsWideTile ? 96 : 64;
    public bool HasIcon => IconKey is not null;
    public string Description { get; } = description;
    public bool IsAvailable => UnavailableReason is null;
    public string? UnavailableReason { get; } = unavailableReason;
    public string? TooltipParameters => UsesMovementParameters ? BattleText.StepParameters : null;
    public string? FrameDetails { get; } = frameDetails;
    public string? ResourceCost { get; } = resourceCost;
    public bool HasFrameDetails => !string.IsNullOrWhiteSpace(FrameDetails);
    public bool HasResourceCost => !string.IsNullOrWhiteSpace(ResourceCost);
    public string Tooltip => string.Join("\n",
        new[] { Name, Description, TooltipParameters, FrameDetails, ResourceCost, UnavailableReason }
            .Where(line => !string.IsNullOrWhiteSpace(line)));
    public PickerKind Picker { get; } = usesMovementParameters ? PickerKind.Distance : picker;
    public bool UsesMovementParameters => Picker == PickerKind.Distance;
    public bool CanArmCancel { get; } = canArmCancel;
    public string? ParameterHint { get; } = parameterHint;

    public bool IsSelected
    {
        get => _isSelected;
        internal set => this.RaiseAndSetIfChanged(ref _isSelected, value);
    }
}
