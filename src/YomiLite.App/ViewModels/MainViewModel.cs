using System;
using System.IO;
using System.Text.Json;
using ReactiveUI;

namespace YomiLite.App.ViewModels;

public enum DisplayMode { Maximized, Fullscreen, Windowed }
public enum BattleTheme { Dark, Black, Light }

public sealed class MainViewModel : ViewModelBase
{
    private BattleViewModel? _battle;
    private bool _isBattleMenuOpen;

    private static readonly string SettingsPath = Path.Combine(
        Environment.GetEnvironmentVariable("LOCALAPPDATA") ??
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "YomiLite", "settings.json");

    private bool _showActionNames;
    private DisplayMode _displayMode;
    private BattleTheme _theme;
    private bool _showArenaGrid;

    public MainViewModel()
    {
        var settings = LoadSettings();
        _showActionNames = settings.ShowActionNames;
        _displayMode = settings.Mode;
        _theme = Enum.IsDefined(settings.Theme) ? settings.Theme : BattleTheme.Dark;
        _showArenaGrid = settings.ShowArenaGrid ?? true;
    }

    public BattleTheme Theme
    {
        get => _theme;
        set
        {
            if (_theme == value) return;
            this.RaiseAndSetIfChanged(ref _theme, value);
            this.RaisePropertyChanged(nameof(ThemeLabel));
            SaveSettings();
        }
    }

    public string ThemeLabel => Theme switch
    {
        BattleTheme.Black => "Чёрная",
        BattleTheme.Light => "Светлая",
        _ => "Тёмная"
    };

    public bool ShowArenaGrid
    {
        get => _showArenaGrid;
        set
        {
            if (_showArenaGrid == value) return;
            this.RaiseAndSetIfChanged(ref _showArenaGrid, value);
            this.RaisePropertyChanged(nameof(ArenaGridLabel));
            SaveSettings();
        }
    }

    public string ArenaGridLabel => ShowArenaGrid ? "Включена" : "Выключена";

    public DisplayMode DisplayMode
    {
        get => _displayMode;
        set
        {
            if (_displayMode == value) return;
            this.RaiseAndSetIfChanged(ref _displayMode, value);
            this.RaisePropertyChanged(nameof(DisplayModeLabel));
            SaveSettings();
        }
    }

    public string DisplayModeLabel => DisplayMode switch
    {
        DisplayMode.Fullscreen => "Полный экран",
        DisplayMode.Windowed => "Окно",
        _ => "Развёрнутое окно"
    };

    public string ActionNamesLabel => ShowActionNames ? "Включены" : "Выключены";

    private sealed record DisplaySettings(bool ShowActionNames, DisplayMode Mode,
        BattleTheme Theme = BattleTheme.Dark, bool? ShowArenaGrid = null);
    private bool _isSettingsOpen;

    public bool IsSettingsOpen
    {
        get => _isSettingsOpen;
        set
        {
            this.RaiseAndSetIfChanged(ref _isSettingsOpen, value);
            this.RaisePropertyChanged(nameof(IsMainMenuVisible));
            this.RaisePropertyChanged(nameof(IsPauseVisible));
        }

    }

    public bool ShowActionNames
    {
        get => _showActionNames;
        set
        {
            if (_showActionNames == value) return;
            this.RaiseAndSetIfChanged(ref _showActionNames, value);
            this.RaisePropertyChanged(nameof(ActionNamesLabel));
            if (Battle is not null) Battle.ShowActionNames = value;

            SaveSettings();
        }
    }

    private void SaveSettings()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            File.WriteAllText(SettingsPath + ".tmp", JsonSerializer.Serialize(new DisplaySettings(ShowActionNames, DisplayMode, Theme, ShowArenaGrid)));
            File.Move(SettingsPath + ".tmp", SettingsPath, overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Настройки в памяти остаются доступными до конца текущего запуска.
        }
    }

    private static DisplaySettings LoadSettings()
    {
        try
        {
            using var json = JsonDocument.Parse(File.ReadAllText(SettingsPath));
            if (json.RootElement.ValueKind is JsonValueKind.True or JsonValueKind.False)
                return new(json.RootElement.GetBoolean(), DisplayMode.Maximized);

            var settings = json.RootElement.Deserialize<DisplaySettings>();
            if (settings is not null && Enum.IsDefined(settings.Mode)) return settings;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
        }

        return new(true, DisplayMode.Maximized);
    }

    public BattleViewModel? Battle
    {
        get => _battle;
        private set
        {
            this.RaiseAndSetIfChanged(ref _battle, value);
            this.RaisePropertyChanged(nameof(HasBattle));
            this.RaisePropertyChanged(nameof(IsMainMenuVisible));
        }
    }

    public bool IsMainMenuVisible => !HasBattle && !IsSettingsOpen;

    public bool HasBattle => Battle is not null;

    public bool IsBattleMenuOpen
    {
        get => _isBattleMenuOpen;
        set
        {
            this.RaiseAndSetIfChanged(ref _isBattleMenuOpen, value);
            this.RaisePropertyChanged(nameof(IsPauseVisible));
        }
    }

    public bool IsPauseVisible => IsBattleMenuOpen && !IsSettingsOpen;

    public void StartLocal() => Battle = new BattleViewModel { ShowActionNames = ShowActionNames };

    public void ReturnToMenu()
    {
        Battle = null;
        IsBattleMenuOpen = false;
    }
}
