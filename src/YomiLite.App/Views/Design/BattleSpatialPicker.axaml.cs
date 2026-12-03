using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using YomiLite.App.Models;

namespace YomiLite.App.Views.Design;

public partial class BattleSpatialPicker : UserControl
{
    public static readonly StyledProperty<IEnumerable<SpatialOption>?> ItemsSourceProperty =
        AvaloniaProperty.Register<BattleSpatialPicker, IEnumerable<SpatialOption>?>(nameof(ItemsSource));

    public static readonly StyledProperty<SpatialOption?> SelectedItemProperty =
        AvaloniaProperty.Register<BattleSpatialPicker, SpatialOption?>(
            nameof(SelectedItem), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<bool> IsRadialProperty =
        AvaloniaProperty.Register<BattleSpatialPicker, bool>(nameof(IsRadial));

    private readonly Dictionary<SpatialOption, RadioButton> _nodes = new();

    public BattleSpatialPicker()
    {
        InitializeComponent();
        Rebuild();
    }

    public IEnumerable<SpatialOption>? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public SpatialOption? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public bool IsRadial
    {
        get => GetValue(IsRadialProperty);
        set => SetValue(IsRadialProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (Positions is null)
        {
            return;
        }

        if (change.Property == ItemsSourceProperty || change.Property == IsRadialProperty)
        {
            Rebuild();
        }
        else if (change.Property == SelectedItemProperty)
        {
            UpdateChecks();
        }
    }

    private void Rebuild()
    {
        foreach (var node in _nodes.Values)
        {
            ToolTip.SetIsOpen(node, false);
            Positions.Children.Remove(node);
        }

        _nodes.Clear();
        var options = (ItemsSource ?? Enumerable.Empty<SpatialOption>())
            .OrderBy(option => option.Y)
            .ThenBy(option => option.X)
            .ToArray();

        Positions.Width = IsRadial ? 144 : 174;
        Positions.Height = IsRadial ? 144 : Math.Max(1, options.Select(option => option.Y + 1).DefaultIfEmpty().Max()) * 37;
        CompassRing.IsVisible = IsRadial;

        foreach (var option in options)
        {
            var node = new RadioButton
            {
                Content = option.Glyph,
                Width = IsRadial ? 36 : 54,
                Height = IsRadial ? 36 : 34
            };
            node.Classes.Add("spatial-node");
            node.Classes.Set("radial", IsRadial);
            AutomationProperties.SetName(node, option.Name);
            ToolTip.SetTip(node, option.Name);
            ToolTip.SetPlacement(node, PlacementMode.Top);
            ToolTip.SetVerticalOffset(node, -4);
            node.Click += (_, _) => SetCurrentValue(SelectedItemProperty, option);
            node.GotFocus += (_, args) =>
            {
                if (args.NavigationMethod != NavigationMethod.Pointer)
                {
                    ToolTip.SetIsOpen(node, true);
                }
            };
            node.LostFocus += (_, _) => ToolTip.SetIsOpen(node, false);
            node.AddHandler(KeyDownEvent, (_, args) => MoveFocus(option, node, args), RoutingStrategies.Tunnel);

            var position = GetNodePosition(option);
            Canvas.SetLeft(node, position.X - node.Width / 2);
            Canvas.SetTop(node, position.Y - node.Height / 2);
            Positions.Children.Add(node);
            _nodes.Add(option, node);
        }

        UpdateChecks();
    }

    private Point GetNodePosition(SpatialOption option)
    {
        if (!IsRadial)
        {
            return new Point(29 + option.X * 58, 18 + option.Y * 37);
        }

        var x = option.X - 1;
        var y = option.Y - 1;
        var distance = Math.Sqrt(x * x + y * y);
        return distance == 0 ? new Point(72, 72) : new Point(72 + x * 52 / distance, 72 + y * 52 / distance);
    }

    private void MoveFocus(SpatialOption current, RadioButton node, KeyEventArgs args)
    {
        if (args.Key == Key.Escape)
        {
            if (ToolTip.GetIsOpen(node))
            {
                ToolTip.SetIsOpen(node, false);
                args.Handled = true;
            }

            return;
        }

        var (dx, dy) = args.Key switch
        {
            Key.Left => (-1, 0),
            Key.Right => (1, 0),
            Key.Up => (0, -1),
            Key.Down => (0, 1),
            _ => (0, 0)
        };
        if (dx == 0 && dy == 0)
        {
            return;
        }

        var next = _nodes.Keys
            .Where(other => (other.X - current.X) * dx + (other.Y - current.Y) * dy > 0)
            .OrderBy(other => Math.Abs((other.X - current.X) * dy - (other.Y - current.Y) * dx))
            .ThenBy(other => Math.Abs(other.X - current.X) + Math.Abs(other.Y - current.Y))
            .FirstOrDefault();

        if (next is not null)
        {
            _nodes[next].Focus(NavigationMethod.Directional);
        }

        args.Handled = true;
    }

    private void UpdateChecks()
    {
        foreach (var (option, node) in _nodes)
        {
            node.IsChecked = option == SelectedItem;
        }
    }
}
