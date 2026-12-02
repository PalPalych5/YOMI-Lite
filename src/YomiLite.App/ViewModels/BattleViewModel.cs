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

    public BattleViewModel()
    {
        _movementPositions = DemoBattleData.MovementPositions(_window.ActivePlayer.FacesRight);
        LockInCommand = ReactiveCommand.Create(
            LockIn,
            this.WhenAnyValue(vm => vm.CanLockIn));
        SelectActionCommand = ReactiveCommand.Create<ActionOption>(SelectAction);
        AcceptHandoffCommand = ReactiveCommand.Create(AcceptHandoff, this.WhenAnyValue(vm => vm.IsHandoff));
        ResetDemoCommand = ReactiveCommand.Create(ResetDemo);
    }

    public FighterHudDisplay BlueFighter => DemoBattleData.BlueFighter;
    public FighterHudDisplay RedFighter => DemoBattleData.RedFighter;
    public string Timer => DemoBattleData.Timer;
    public int Turn => DemoBattleData.Turn;
    public int Frame => DemoBattleData.Frame;
    public string CurrentPlayer => _window.ActivePlayer.Name;
    public bool IsSecondPlayer => _window.ActivePlayer == DemoBattleData.RedPlayer;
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

    public bool IsConfirmed => _window.IsComplete;
    public bool CanEdit => _window.CanSubmit;
    public bool CanLockIn => CanEdit && SelectedAction is { IsAvailable: true } &&
        (!ShowParameters || (SelectedDirection is not null && SelectedIntensity is not null));
    public string LockInLabel => IsConfirmed ? BattleText.Locked : BattleText.LockIn;
    public string DecisionStatus => IsConfirmed ? BattleText.Locked :
        CanLockIn ? BattleText.Ready :
        SelectedAction is null ? BattleText.ChooseAction : BattleText.SetParameters;
    public string DecisionSummary => IsConfirmed
        ? BattleText.DemoWindowComplete
        : SelectedAction is null
            ? BattleText.NoAction
            : string.Join(" · ", new[] { SelectedAction.Name, SelectedDirection?.Name, SelectedIntensity?.Name }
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

        if (action is not null)
        {
            action.IsSelected = true;
        }

        this.RaisePropertyChanged(nameof(ShowParameters));
        this.RaisePropertyChanged(nameof(ParameterHint));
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
        if (!CanLockIn || SelectedAction is not { } action ||
            !_window.TrySubmit(_window.ActivePlayer, (action.Key, ShowParameters ? SelectedPosition : null)))
        {
            return;
        }

        SelectAction(null);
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

    private void ResetDemo()
    {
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
        this.RaisePropertyChanged(nameof(LockInLabel));
        RefreshDecisionPreview();
    }
}

public sealed record ActionGroup(string Name, IReadOnlyList<ActionOption> Options);

public sealed record MovementPosition(DirectionOption? Direction, IntensityOption? Intensity, string Mark)
{
    public string Name => Direction is null
        ? BattleText.ClearStep
        : $"{Direction.Name} · {Intensity!.Name}";

    public override string ToString() => Name;
}

public sealed record DirectionOption(string Name, string IconKey)
{
    public override string ToString() => Name;
}

public sealed record IntensityOption(string Name, int Level)
{
    public bool HasSecondBar => Level >= 2;
    public bool HasThirdBar => Level >= 3;
    public override string ToString() => Name;
}

public sealed class ActionOption(string key, string name, bool usesMovementParameters, string? iconKey,
    string description, string? parameterHint = null, string? unavailableReason = null) : ReactiveObject
{
    private bool _isSelected;

    public string Key { get; } = key;
    public string Name { get; } = name;
    public string? IconKey { get; } = iconKey;
    public bool HasIcon => IconKey is not null;
    public string Description { get; } = description;
    public bool IsAvailable => unavailableReason is null;
    public string Tooltip => unavailableReason is null
        ? $"{Name} — {Description}"
        : $"{Name} — {Description}\n{unavailableReason}";
    public bool UsesMovementParameters { get; } = usesMovementParameters;
    public string? ParameterHint { get; } = parameterHint;

    public bool IsSelected
    {
        get => _isSelected;
        internal set => this.RaiseAndSetIfChanged(ref _isSelected, value);
    }
}
