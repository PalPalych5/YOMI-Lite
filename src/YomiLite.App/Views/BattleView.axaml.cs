using System;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Data.Converters;

namespace YomiLite.App.Views;

public partial class BattleView : UserControl
{
    public BattleView()
    {
        InitializeComponent();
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
