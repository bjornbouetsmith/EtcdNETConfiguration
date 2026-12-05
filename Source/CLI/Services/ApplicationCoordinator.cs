using System;
using Avalonia.Controls.ApplicationLifetimes;
using Microsoft.Extensions.DependencyInjection;
using ROOT.Etcd.Configuration.CLI.Models;
using ROOT.Etcd.Configuration.CLI.Views;
using Environment = ROOT.Etcd.Configuration.CLI.Models.Environment;

namespace ROOT.Etcd.Configuration.CLI.Services;

/// <summary>
/// Starts the application with the connect dialog and switches to the main view after a successful connect.
/// </summary>
public sealed class ApplicationCoordinator
{
    private readonly IServiceProvider _services;
    private ConnectWindow? _connectWindow;

    /// <summary>
    /// Initializes a new instance of the <see cref="ApplicationCoordinator"/> class.
    /// </summary>
    /// <param name="services">The application service provider.</param>
    public ApplicationCoordinator(IServiceProvider services)
    {
        _services = services ?? throw new ArgumentNullException(nameof(services));
    }

    /// <summary>
    /// Shows the connect dialog as the initial window.
    /// </summary>
    /// <param name="lifetime">The desktop application lifetime.</param>
    public void Start(IClassicDesktopStyleApplicationLifetime lifetime)
    {
        ArgumentNullException.ThrowIfNull(lifetime);

        _connectWindow = _services.GetRequiredService<ConnectWindow>();
        _connectWindow.Connected += ConnectWindowOnConnected;
        lifetime.MainWindow = _connectWindow;
    }

    private void ConnectWindowOnConnected(object? sender, Environment environment)
    {
        var mainView = _services.GetRequiredService<MainView>();
        mainView.Connect(environment);

        if (_connectWindow is null)
        {
            return;
        }

        _connectWindow.Connected -= ConnectWindowOnConnected;
        _connectWindow.Title = "Etcd Configuration CLI";
        _connectWindow.Content = mainView;
    }
}
