namespace YomiLite.App.ViewModels;

public class MainViewModel : ViewModelBase
{
    public BattleViewModel Battle { get; } = new();
}
