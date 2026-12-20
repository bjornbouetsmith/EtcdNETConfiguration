using Microsoft.Extensions.DependencyInjection;
using ROOT.Etcd.Configuration.CLI.Services;

namespace ROOT.Etcd.Configuration.CLI.Tests;

public sealed class ServiceCollectionExtensionsTests
{
    [Fact]
    public void AddCliServices_ReturnsTheSameServiceCollection()
    {
        var services = new ServiceCollection();

        var result = services.AddCliServices();

        Assert.Same(services, result);
    }

    [Fact]
    public void AddCliServices_RegistersValidatedEtcdOptionsAndRepository()
    {
        var services = new ServiceCollection();
        services.AddCliServices();

        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<EtcdOptions>();
        Assert.Equal("http://127.0.0.1:2379", options.EndPoints);
        Assert.IsType<EtcdClientFactory>(provider.GetRequiredService<IEtcdClientFactory>());
        Assert.IsType<EtcdRepository>(provider.GetRequiredService<IEtcdRepository>());
    }
}
