using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;
using YomiLite.App.ViewModels;
using YomiLite.App.Views;
using YomiLite.Rendering.Renderers;

namespace YomiLite.App;

public partial class App : Application
{
    private ResourceInclude? _paletteResources;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var model = new MainViewModel();
            ApplyTheme(model.Theme);
            Resources["BattleShowArenaGrid"] = model.ShowArenaGrid;
            model.PropertyChanged += (_, change) =>
            {
                if (change.PropertyName == nameof(MainViewModel.Theme))
                {
                    ApplyTheme(model.Theme);
                    if (desktop.MainWindow is { } currentWindow)
                        currentWindow.Classes.Set("light-palette", model.Theme == BattleTheme.Light);
                }
                else if (change.PropertyName == nameof(MainViewModel.ShowArenaGrid))
                    Resources["BattleShowArenaGrid"] = model.ShowArenaGrid;
            };

            var window = new MainWindow { DataContext = model };
            window.Classes.Set("light-palette", model.Theme == BattleTheme.Light);
            desktop.MainWindow = window;
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void ApplyTheme(BattleTheme theme)
    {
        if (_paletteResources is not null)
        {
            Resources.MergedDictionaries.Remove(_paletteResources);
            _paletteResources = null;
        }

        if (theme is BattleTheme.Black or BattleTheme.Light)
        {
            _paletteResources = new ResourceInclude(new Uri("avares://YomiLite.App/App.axaml"))
            {
                Source = new Uri($"avares://YomiLite.App/Views/BattlePalette{theme}.axaml")
            };
            Resources.MergedDictionaries.Add(_paletteResources);
        }

        Resources["BattleArenaPalette"] = theme switch
        {
            BattleTheme.Black => ArenaPalette.Black,
            BattleTheme.Light => ArenaPalette.Light,
            _ => ArenaPalette.Default
        };
        RequestedThemeVariant = theme == BattleTheme.Light ? ThemeVariant.Light : ThemeVariant.Dark;
    }
}
