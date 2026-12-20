using System;
using Microsoft.Extensions.DependencyInjection;
using ROOT.Etcd.Configuration.CLI.Services;
using ROOT.Etcd.Configuration.CLI.ViewModels;
using ROOT.Etcd.Configuration.CLI.Views;

namespace ROOT.Etcd.Configuration.CLI;

/// <summary>
/// Registers the services used by the configuration CLI.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds the logging, etcd, repository, and UI services used by the CLI.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <returns>The same service collection so additional calls can be chained.</returns>
    public static IServiceCollection AddCliServices(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddLogging();
        services.AddEtcdOptions(new EtcdOptions());
        services.AddSingleton<IEtcdClientFactory, EtcdClientFactory>();
        services.AddSingleton<IEnvironmentRepository, EnvironmentRepository>();
        services.AddSingleton<ApplicationCoordinator>();
        services.AddSingleton<ConnectViewModel>();
        services.AddSingleton<ConnectWindow>();
        services.AddTransient<EnvironmentEditorWindow>();
        services.AddTransient<MainWindowViewModel>();
        services.AddTransient<MainView>();
        services.AddSingleton<IEtcdRepository, EtcdRepository>();

        return services;
    }
}
