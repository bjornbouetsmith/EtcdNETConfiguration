namespace ROOT.Etcd.CLI.Services;

/// <summary>
/// Abstraction over an etcd key/value store. The spike only ships an in-memory implementation.
/// </summary>
public interface IEtcdStore
{
    IReadOnlyList<EtcdRoot> GetRoots();

    EtcdRoot? FindRoot(string root);

    void SaveRoot(string? originalRoot, string root, int priority);

    void DeleteRoot(string root);

    void SaveValue(string root, string? originalKey, string key, string value);

    void DeleteValue(string root, string key);
}
