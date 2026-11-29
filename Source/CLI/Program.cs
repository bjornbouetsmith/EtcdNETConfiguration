using System;
using Avalonia;
using Consolonia;
using Microsoft.Extensions.DependencyInjection;
using ROOT.Etcd.Configuration.CLI.Services;
using ROOT.Etcd.Configuration.CLI.ViewModels;
using ROOT.Etcd.Configuration.CLI.Views;

namespace ROOT.Etcd.Configuration.CLI;

public static class Program
{
    public static void Main(string[] args)
    {
        using var services = ConfigureServices();
        BuildAvaloniaApp(services).StartWithConsoleLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp(IServiceProvider services)
    {
        return AppBuilder.Configure(() => new App(services))
            .UseConsolonia()
            .UseAutoDetectedConsole()
            .LogToException();
    }

    private static ServiceProvider ConfigureServices()
    {
        var services = new ServiceCollection();

        services.AddSingleton<IConnectionStringProvider, MockConnectionStringProvider>();
        services.AddSingleton<IEtcdStore, InMemoryEtcdStore>();
        services.AddSingleton<IAppNavigator, AppNavigator>();
        services.AddSingleton<IMainViewModelFactory, MainViewModelFactory>();
        services.AddSingleton<ShellViewModel>();

        services.AddTransient<ConnectViewModel>();
        services.AddTransient<MainWindowViewModel>();
        services.AddTransient<ShellWindow>();

        return services.BuildServiceProvider();
    }
}
