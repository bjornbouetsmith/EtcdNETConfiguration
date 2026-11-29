using CommunityToolkit.Mvvm.ComponentModel;
using ROOT.Etcd.Configuration.CLI.Services;

namespace ROOT.Etcd.Configuration.CLI.ViewModels;

public sealed partial class ShellViewModel : ObservableObject
{
    private readonly IMainViewModelFactory _mainViewModelFactory;

    [ObservableProperty]
    private object _currentViewModel;

    public ShellViewModel(
        ConnectViewModel connectViewModel,
        IAppNavigator navigator,
        IMainViewModelFactory mainViewModelFactory)
    {
        Connect = connectViewModel;
        _currentViewModel = connectViewModel;
        _mainViewModelFactory = mainViewModelFactory;
        navigator.MainRequested += OnMainRequested;
    }

    public ConnectViewModel Connect { get; }

    private void OnMainRequested(object? sender, string connectionString)
    {
        CurrentViewModel = _mainViewModelFactory.Create(connectionString);
    }
}
