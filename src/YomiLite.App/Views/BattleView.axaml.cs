using System;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using YomiLite.App.ViewModels;
using Avalonia.Controls;
using Avalonia.Data.Converters;

namespace YomiLite.App.Views;

public partial class BattleView : UserControl
{
    private bool _confirmOnSpaceRelease;
    private IPointer? _movementPointer;
    private IPointer? _cameraPointer;
    private double _cameraPointerX;
    private bool _cameraDragged;

    public BattleView()
    {
        InitializeComponent();
        AddHandler(KeyDownEvent, OnCancelKey, RoutingStrategies.Tunnel);
        BattleSceneHost.PointerMoved += OnArenaPointerMoved;
        BattleSceneHost.PointerWheelChanged += (_, e) =>
        {
            if (e.Delta.Y == 0)
                return;
            BattleScene.ZoomAt(e.Delta.Y, e.GetPosition(BattleSceneHost).X);
            e.Handled = true;
        };
        BattleSceneHost.PointerReleased += OnArenaPointerReleased;
        BattleSceneHost.PointerCaptureLost += (_, e) =>
        {
            if (_cameraPointer == e.Pointer)
                _cameraPointer = null;
        };
        DataContextChanged += (_, _) => BattleScene.ResetCamera();
        MovementAxis.AddHandler(PointerPressedEvent, BeginMovementDrag, RoutingStrategies.Tunnel);
        MovementAxis.AddHandler(PointerMovedEvent, DragMovement, RoutingStrategies.Tunnel);
        MovementAxis.AddHandler(PointerReleasedEvent, EndMovementDrag, RoutingStrategies.Tunnel);
        MovementAxis.PointerCaptureLost += (_, e) =>
        {
            if (_movementPointer == e.Pointer) _movementPointer = null;
        };
        SizeChanged += (_, args) => UpdateLayoutForWidth(args.NewSize.Width);
        LostFocus += (_, args) =>
        {
            if (ReferenceEquals(args.Source, this))
                _confirmOnSpaceRelease = false;
        };
    }

    public event EventHandler<RoutedEventArgs>? MenuRequested;

    private void UpdateLayoutForWidth(double width)
    {
        if (width <= 0) return;

        Classes.Set("wide", width >= 1500);
        Classes.Set("compact", width < 1000);
        Classes.Set("compact-catalog", width < 1080);
        Classes.Set("medium-catalog", width >= 1080 && width < 1360);
        ActionLayout.Width = Math.Min(1356, Math.Max(0, width - 32));
    }

    private void OnCatalogSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (e.NewSize.Height > 0)
        {
            DecisionDeck.MinHeight = e.NewSize.Height;
        }
    }

    private void OnDiChoice(object? sender, YomiLite.App.Models.SpatialOption option)
    {
        if (DataContext is BattleViewModel battle) battle.DiSelection = option;
    }

    private void BeginMovementDrag(object? sender, PointerPressedEventArgs e)
    {
        if (_movementPointer is not null || !e.GetCurrentPoint(MovementAxis).Properties.IsLeftButtonPressed) return;
        _movementPointer = e.Pointer;
        e.Pointer.Capture(MovementAxis);
        SelectMovement(e.GetPosition(MovementAxis).X, focus: true);
        e.Handled = true;
    }

    private void DragMovement(object? sender, PointerEventArgs e)
    {
        if (e.Pointer != _movementPointer) return;
        SelectMovement(e.GetPosition(MovementAxis).X, focus: false);
        e.Handled = true;
    }

    private void EndMovementDrag(object? sender, PointerReleasedEventArgs e)
    {
        if (e.Pointer != _movementPointer || e.InitialPressMouseButton != MouseButton.Left) return;
        SelectMovement(e.GetPosition(MovementAxis).X, focus: true);
        _movementPointer = null;
        e.Pointer.Capture(null);
        e.Handled = true;
    }

    private void SelectMovement(double x, bool focus)
    {
        var closest = MovementAxis.GetVisualDescendants().OfType<ListBoxItem>()
            .MinBy(item => Math.Abs((item.TranslatePoint(new Point(item.Bounds.Width / 2, 0), MovementAxis)?.X ?? 0) - x));
        if (closest?.DataContext is not MovementPosition position) return;
        if (focus) closest.Focus(NavigationMethod.Pointer);
        if (DataContext is BattleViewModel battle) battle.SelectedPosition = position;
    }

    private void OnPauseClick(object? sender, RoutedEventArgs e)
    {
        CloseTooltips();
        MenuRequested?.Invoke(this, e);
    }

    private void OnArenaPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        Focus(NavigationMethod.Pointer);
        if (_cameraPointer is not null || e.Pointer.Type != PointerType.Mouse ||
            !e.GetCurrentPoint(BattleSceneHost).Properties.IsLeftButtonPressed)
        {
            return;
        }

        if (e.ClickCount == 2)
        {
            BattleScene.ResetCamera();
            e.Handled = true;
            return;
        }

        _cameraPointer = e.Pointer;
        _cameraPointerX = e.GetPosition(BattleSceneHost).X;
        _cameraDragged = false;
        e.Pointer.Capture(BattleSceneHost);
        e.Handled = true;
    }

    private void OnArenaPointerMoved(object? sender, PointerEventArgs e)
    {
        if (e.Pointer != _cameraPointer || BattleSceneHost.Bounds.Width <= 0)
            return;

        var x = e.GetPosition(BattleSceneHost).X;
        var delta = x - _cameraPointerX;
        if (!_cameraDragged && Math.Abs(delta) < 3)
            return;

        _cameraDragged = true;
        BattleScene.PanBy(delta);
        _cameraPointerX = x;
        e.Handled = true;
    }

    private void OnArenaPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.Pointer != _cameraPointer || e.InitialPressMouseButton != MouseButton.Left)
            return;

        _cameraPointer = null;
        e.Pointer.Capture(null);
        e.Handled = true;
    }

    private void OnResetCamera(object? sender, RoutedEventArgs e)
    {
        BattleScene.ResetCamera();
        Focus();
    }

    private void OnCancelKey(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape)
            return;

        _confirmOnSpaceRelease = false;
        var closedTooltip = CloseTooltips();
        if (DataContext is BattleViewModel battle && battle.CancelCurrentSelection())
            Focus();
        else if (!closedTooltip)
            MenuRequested?.Invoke(this, e);

        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Space && IsFocused)
        {
            _confirmOnSpaceRelease = DataContext is BattleViewModel { CanLockIn: true };
            e.Handled = true;
        }
        else if (e.Key == Key.Home && IsFocused)
        {
            BattleScene.ResetCamera();
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        // Нажатие, начавшееся на плитке действия или на экране передачи хода, не может подтверждать решение.
        if (e.Key == Key.Space)
        {
            if (_confirmOnSpaceRelease && IsFocused && ConfirmDecision.Command?.CanExecute(null) == true)
            {
                OnDecisionTransition(this, e);
                ConfirmDecision.Command.Execute(null);
                e.Handled = true;
            }

            _confirmOnSpaceRelease = false;
        }

        base.OnKeyUp(e);
    }

    private void OnActionFocus(object? sender, FocusChangedEventArgs args)
    {
        if (sender is Control control && args.NavigationMethod != NavigationMethod.Pointer)
        {
            ToolTip.SetIsOpen(control, true);
        }
    }

    private void OnActionBlur(object? sender, RoutedEventArgs args)
    {
        if (sender is Control control)
        {
            ToolTip.SetIsOpen(control, false);
        }
    }

    private void OnDecisionTransition(object? sender, RoutedEventArgs args)
    {
        CloseTooltips();

        Dispatcher.UIThread.Post(() =>
        {
            if (DataContext is not BattleViewModel battle)
            {
                return;
            }

            Control? next = battle.IsHandoff ? HandoffButton :
                battle.IsConfirmed ? this :
                ActionTray.GetVisualDescendants().OfType<RadioButton>()
                    .FirstOrDefault(button => button.IsEffectivelyEnabled);
            next?.Focus(NavigationMethod.Tab);
        }, DispatcherPriority.Loaded);
    }

    private bool CloseTooltips()
    {
        var closed = false;
        foreach (var control in this.GetVisualDescendants().OfType<Control>())
        {
            if (ToolTip.GetIsOpen(control))
            {
                ToolTip.SetIsOpen(control, false);
                closed = true;
            }
        }

        return closed;
    }
}

public sealed class BattleIconConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string key && parameter is ResourceDictionary icons && icons.TryGetValue(key, out var icon)
            ? icon
            : null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
