using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;

namespace ROOT.Etcd.Configuration.CLI.Services;

public sealed class AppNavigator : IAppNavigator
{
    public event EventHandler<string>? MainRequested;

    public void OpenMain(string connectionString)
    {
        MainRequested?.Invoke(this, connectionString);
    }

    public void Shutdown()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Shutdown();
        }
    }
}
