namespace ROOT.Etcd.CLI.Services;

/// <summary>
/// Supplies the connection string(s) that are shown in the connect dialog.
/// </summary>
public interface IConnectionStringProvider
{
    string GetConnectionString();
}
