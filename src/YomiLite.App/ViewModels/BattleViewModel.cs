using System.Collections.Generic;
using System.Linq;
using System.Reactive;
using ReactiveUI;
using YomiLite.App.Models;

namespace YomiLite.App.ViewModels;

public sealed class BattleViewModel : ViewModelBase
{
    private ActionOption? _selectedAction;
    private DirectionOption? _selectedDirection;
    private string? _selectedIntensity;
    private bool _isConfirmed;

    public BattleViewModel()
    {
        LockInCommand = ReactiveCommand.Create(
            () => { IsConfirmed = true; },
            this.WhenAnyValue(vm => vm.CanLockIn));
        SelectActionCommand = ReactiveCommand.Create<ActionOption>(SelectAction);
        ResetDemoCommand = ReactiveCommand.Create(ResetDemo);
    }

    public FighterHudDisplay BlueFighter => DemoBattleData.BlueFighter;
    public FighterHudDisplay RedFighter => DemoBattleData.RedFighter;
    public string Timer => DemoBattleData.Timer;
    public int Turn => DemoBattleData.Turn;
    public int Frame => DemoBattleData.Frame;
    public string CurrentPlayer => DemoBattleData.CurrentPlayer;
    public IReadOnlyList<ActionGroup> ActionGroups { get; } = DemoBattleData.CreateActionGroups();
    public IReadOnlyList<DirectionOption> Directions => DemoBattleData.Directions;
    public IReadOnlyList<string> Intensities => DemoBattleData.Intensities;

    public ReactiveCommand<ActionOption, Unit> SelectActionCommand { get; }
    public ReactiveCommand<Unit, Unit> LockInCommand { get; }
    public ReactiveCommand<Unit, Unit> ResetDemoCommand { get; }

    public ActionOption? SelectedAction => _selectedAction;

    public DirectionOption? SelectedDirection
    {
        get => _selectedDirection;
        set
        {
            this.RaiseAndSetIfChanged(ref _selectedDirection, value);
            RefreshDecisionPreview();
        }
    }

    public string? SelectedIntensity
    {
        get => _selectedIntensity;
        set
        {
            this.RaiseAndSetIfChanged(ref _selectedIntensity, value);
            RefreshDecisionPreview();
        }
    }

    public bool IsConfirmed
    {
        get => _isConfirmed;
        private set
        {
            this.RaiseAndSetIfChanged(ref _isConfirmed, value);
            this.RaisePropertyChanged(nameof(CanEdit));
            this.RaisePropertyChanged(nameof(LockInLabel));
            RefreshDecisionPreview();
        }
    }

    public bool CanEdit => !IsConfirmed;
    public bool CanLockIn => CanEdit && SelectedAction is not null &&
        (!ShowParameters || (SelectedDirection is not null && SelectedIntensity is not null));
    public string LockInLabel => IsConfirmed ? "Locked In" : "Lock In";
    public string DecisionStatus => IsConfirmed ? "Confirmed" :
        CanLockIn ? "Ready" :
        SelectedAction is null ? "Choose an action" : "Set parameters";
    public string DecisionSummary => SelectedAction is null
        ? "No action selected"
        : string.Join(" · ", new[] { SelectedAction.Name, SelectedDirection?.Name, SelectedIntensity }
            .OfType<string>());
    public bool ShowParameters => SelectedAction?.RequiresParameters == true;
    public string ParameterHint => SelectedAction is null
        ? "Select an action to set its parameters."
        : "Wait has no parameters.";

    private void SelectAction(ActionOption? action)
    {
        if (SelectedAction == action)
        {
            return;
        }

        if (SelectedAction is not null)
        {
            SelectedAction.IsSelected = false;
        }

        SelectedDirection = null;
        SelectedIntensity = null;
        this.RaiseAndSetIfChanged(ref _selectedAction, action, nameof(SelectedAction));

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

    private void ResetDemo()
    {
        SelectAction(null);
        IsConfirmed = false;
    }
}

public sealed record ActionGroup(string Name, IReadOnlyList<ActionOption> Options);

public sealed record DirectionOption(string Name, string Symbol)
{
    public override string ToString() => Name;
}

public sealed class ActionOption(string name, bool requiresParameters, string symbol) : ReactiveObject
{
    private bool _isSelected;

    public string Name { get; } = name;
    public string Symbol { get; } = symbol;
    public bool RequiresParameters { get; } = requiresParameters;

    public bool IsSelected
    {
        get => _isSelected;
        internal set => this.RaiseAndSetIfChanged(ref _isSelected, value);
    }
}
