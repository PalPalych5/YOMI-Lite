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
    public BattleView()
    {
        InitializeComponent();
        SizeChanged += (_, args) => UpdateLayoutForWidth(args.NewSize.Width);
    }

    public bool? CompactDesignLayout { get; set; }

    private void UpdateLayoutForWidth(double width)
    {
        if (width <= 0) return;

        var designer = DataContext is BattleViewModel { IsDesigner: true };
        var compact = designer && (CompactDesignLayout ?? width < 1480);
        DecisionDeck.MinHeight = designer ? 96 : 90;
        ActionLayout.MaxWidth = Math.Max(0, width - 32);
        var available = width - 32;
        ActionTray.MaxWidth = compact ? Math.Min(1160, available) :
            Math.Max(146, Math.Min(1160, available - 525));
        ActionTray.MaxHeight = compact ? 164 : 144;
        Grid.SetColumnSpan(ActionTray, compact ? 3 : 1);
        Grid.SetColumn(ParameterPanel, compact ? 0 : 1);
        Grid.SetRow(ParameterPanel, compact ? 1 : 0);
        Grid.SetColumn(ConfirmationPanel, compact ? 1 : 2);
        Grid.SetRow(ConfirmationPanel, compact ? 1 : 0);
    }

    private void OnScenarioChanged(object? sender, SelectionChangedEventArgs args) => CloseTooltips();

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
                battle.IsConfirmed ? CompletedReset :
                ActionTray.GetVisualDescendants().OfType<RadioButton>()
                    .FirstOrDefault(button => button.IsEffectivelyEnabled);
            next?.Focus(NavigationMethod.Tab);
        }, DispatcherPriority.Loaded);
    }
    private void CloseTooltips()
    {
        foreach (var control in this.GetVisualDescendants().OfType<Control>())
        {
            if (ToolTip.GetIsOpen(control))
                ToolTip.SetIsOpen(control, false);
        }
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
