using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Iciclecreek.Avalonia.WindowManager;
using Microsoft.Extensions.DependencyInjection;
using ROOT.Etcd.Configuration.CLI.Services;

namespace ROOT.Etcd.Configuration.CLI;

public partial class App : Application
{
    private readonly IServiceProvider? _services;

    static App()
    {
        _ = new WindowsPanel();
    }

    public App(IServiceProvider services)
    {
        _services = services;
    }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktopLifetime)
        {
            _services?.GetRequiredService<ApplicationCoordinator>().Start(desktopLifetime);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
