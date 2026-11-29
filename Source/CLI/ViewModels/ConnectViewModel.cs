using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ROOT.Etcd.Configuration.CLI.Services;

namespace ROOT.Etcd.Configuration.CLI.ViewModels;

public sealed partial class ConnectViewModel : ObservableObject
{
    private readonly IAppNavigator _navigator;

    [ObservableProperty]
    private string _connectionString;

    public ConnectViewModel(IConnectionStringProvider connectionStringProvider, IAppNavigator navigator)
    {
        _navigator = navigator;
        _connectionString = connectionStringProvider.DefaultConnectionString;
    }

    [RelayCommand]
    private void Connect()
    {
        _navigator.OpenMain(ConnectionString.Trim());
    }

    [RelayCommand]
    private void Cancel()
    {
        _navigator.Shutdown();
    }
}
