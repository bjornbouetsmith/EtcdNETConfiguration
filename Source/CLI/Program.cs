using System;
using Avalonia;
using Consolonia;
using Microsoft.Extensions.DependencyInjection;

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
        services.AddCliServices();
        return services.BuildServiceProvider();
    }
}
