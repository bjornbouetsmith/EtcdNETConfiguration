using ROOT.Etcd.Configuration.CLI.ViewModels;

namespace ROOT.Etcd.Configuration.CLI.Services;

public interface IMainViewModelFactory
{
    MainWindowViewModel Create(string connectionString);
}
