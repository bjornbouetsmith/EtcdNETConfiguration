using System;
using Avalonia;
using Consolonia;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ROOT.Etcd.Configuration.CLI.Services;
using ROOT.Etcd.Configuration.CLI.ViewModels;
using ROOT.Etcd.Configuration.CLI.Views;

namespace ROOT.Etcd.Configuration.CLI;

public static class Program
{
    public static void Main(string[] args)
    {
        using var services = CreateServiceProvider();
        BuildAvaloniaApp(services).StartWithConsoleLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp(IServiceProvider services)
    {
        return AppBuilder.Configure(() => new App(services))
            .UseConsolonia()
            .UseAutoDetectedConsole()
            .LogToException();
    }

    public static ServiceProvider CreateServiceProvider()
    {
        var services = new ServiceCollection();
        ConfigureServices(services);
        return services.BuildServiceProvider();
    }

    public static void ConfigureServices(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddLogging();
        services.AddSingleton<IEnvironmentRepository, EnvironmentRepository>();
        services.AddSingleton<ApplicationCoordinator>();
        services.AddSingleton<ConnectViewModel>();
        services.AddSingleton<ConnectWindow>();
        services.AddTransient<EnvironmentEditorWindow>();
        services.AddTransient<MainWindowViewModel>();
        services.AddTransient<MainView>();
        services.AddSingleton<IEtcdRepository, EtcdRepository>();
    }
}
