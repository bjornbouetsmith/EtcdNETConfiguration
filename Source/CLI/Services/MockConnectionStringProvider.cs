namespace ROOT.Etcd.CLI.Services;

/// <summary>
/// Mock connection string provider. A real application would read this from appsettings.json.
/// </summary>
public sealed class MockConnectionStringProvider : IConnectionStringProvider
{
    private static readonly string[] Connections =
    [
        "https://127.0.0.1:2379",
        "https://127.0.0.1:2380"
    ];

    public string GetConnectionString() => string.Join(';', Connections);
}
