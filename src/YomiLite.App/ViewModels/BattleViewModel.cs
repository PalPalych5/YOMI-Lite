using System.Collections.Generic;
using System.Reactive;
using ReactiveUI;
using YomiLite.App.Models;

namespace YomiLite.App.ViewModels;

public sealed class BattleViewModel : ViewModelBase
{
    private ActionOption? _selectedAction;
    private string? _selectedDirection;
    private string? _selectedIntensity;
    private bool _isConfirmed;

    public BattleViewModel()
    {
        LockInCommand = ReactiveCommand.Create(
            () => { IsConfirmed = true; },
            this.WhenAnyValue(
                vm => vm.SelectedAction,
                vm => vm.SelectedDirection,
                vm => vm.SelectedIntensity,
                vm => vm.IsConfirmed,
                (action, direction, intensity, confirmed) =>
                    !confirmed && action is not null &&
                    (!action.RequiresParameters || (direction is not null && intensity is not null))));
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
    public IReadOnlyList<string> Directions => DemoBattleData.Directions;
    public IReadOnlyList<string> Intensities => DemoBattleData.Intensities;

    public ReactiveCommand<ActionOption, Unit> SelectActionCommand { get; }
    public ReactiveCommand<Unit, Unit> LockInCommand { get; }
    public ReactiveCommand<Unit, Unit> ResetDemoCommand { get; }

    public ActionOption? SelectedAction => _selectedAction;

    public string? SelectedDirection
    {
        get => _selectedDirection;
        set => this.RaiseAndSetIfChanged(ref _selectedDirection, value);
    }

    public string? SelectedIntensity
    {
        get => _selectedIntensity;
        set => this.RaiseAndSetIfChanged(ref _selectedIntensity, value);
    }

    public bool IsConfirmed
    {
        get => _isConfirmed;
        private set
        {
            this.RaiseAndSetIfChanged(ref _isConfirmed, value);
            this.RaisePropertyChanged(nameof(CanEdit));
            this.RaisePropertyChanged(nameof(DecisionStatus));
        }
    }

    public bool CanEdit => !IsConfirmed;
    public string DecisionStatus => IsConfirmed ? "Confirmed for demo" : "Choosing an action";
    public bool ShowParameters => SelectedAction?.RequiresParameters == true;
    public string ParameterHint => SelectedAction is null ? "Choose an action" : "No parameters for Wait";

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
    }

    private void ResetDemo()
    {
        SelectAction(null);
        IsConfirmed = false;
    }
}

public sealed record ActionGroup(string Name, IReadOnlyList<ActionOption> Options);

public sealed class ActionOption(string name, bool requiresParameters) : ReactiveObject
{
    private bool _isSelected;

    public string Name { get; } = name;
    public bool RequiresParameters { get; } = requiresParameters;

    public bool IsSelected
    {
        get => _isSelected;
        internal set => this.RaiseAndSetIfChanged(ref _isSelected, value);
    }
}
