using System.Collections.Generic;

namespace ROOT.Etcd.Configuration.CLI.Services;

/// <summary>
///     Mock replacement for the connection strings that would normally come from appsettings.json.
/// </summary>
public sealed class MockConnectionStringProvider : IConnectionStringProvider
{
    public IReadOnlyList<string> ConnectionStrings { get; } = new[]
    {
        "https://127.0.0.1:2379",
        "https://127.0.0.1:2380"
    };

    public string DefaultConnectionString => string.Join(';', ConnectionStrings);
}
