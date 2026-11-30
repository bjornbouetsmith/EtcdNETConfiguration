using ROOT.Etcd.CLI.Services;

namespace ROOT.Etcd.CLI.ViewModels;

public sealed class ConnectViewModel : ObservableObject
{
    private string _connectionString;

    public ConnectViewModel(IConnectionStringProvider connectionStringProvider)
    {
        _connectionString = connectionStringProvider.GetConnectionString();
    }

    public string ConnectionString
    {
        get => _connectionString;
        set => SetProperty(ref _connectionString, value);
    }
}
