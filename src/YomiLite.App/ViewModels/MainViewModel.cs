namespace YomiLite.App.ViewModels;

public class MainViewModel : ViewModelBase
{
    public MainViewModel() : this(false)
    {
    }

    public MainViewModel(bool designer) => Battle = new BattleViewModel(designer);

    public BattleViewModel Battle { get; }
}
