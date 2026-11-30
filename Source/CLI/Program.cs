using Microsoft.Extensions.DependencyInjection;
using ROOT.Etcd.CLI.Services;
using ROOT.Etcd.CLI.ViewModels;
using ROOT.Etcd.CLI.Views;
using Terminal.Gui.App;

namespace ROOT.Etcd.CLI;

public static class Program
{
    public static int Main(string[] args)
    {
        ServiceCollection services = new();
        services.AddSingleton<IConnectionStringProvider, MockConnectionStringProvider>();
        services.AddSingleton<IEtcdStore, InMemoryEtcdStore>();
        services.AddTransient<ConnectViewModel>();
        services.AddTransient<MainWindowViewModel>();

        using ServiceProvider serviceProvider = services.BuildServiceProvider();
        using IApplication app = Application.Create();
        app.Init();

        ConnectViewModel connectViewModel = serviceProvider.GetRequiredService<ConnectViewModel>();

        using (ConnectDialog connectDialog = new(connectViewModel))
        {
            app.Run(connectDialog);

            if (connectDialog.Result != 0)
            {
                return 0;
            }
        }

        MainWindowViewModel mainViewModel = serviceProvider.GetRequiredService<MainWindowViewModel>();
        mainViewModel.Initialize();

        using MainWindowView mainWindow = new(mainViewModel);
        app.Run(mainWindow);
        return 0;
    }
}
