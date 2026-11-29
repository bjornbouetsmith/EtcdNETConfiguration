using System.Collections.Generic;
using System.Collections.ObjectModel;
using ROOT.Etcd.Configuration.CLI.Models;

namespace ROOT.Etcd.Configuration.CLI.Services;

/// <summary>
///     In-memory mock etcd store. Nothing is written to disk or to a real etcd cluster.
/// </summary>
public sealed class InMemoryEtcdStore : IEtcdStore
{
    private readonly ObservableCollection<RootEntry> _roots = new();

    public InMemoryEtcdStore()
    {
        var domain = new RootEntry("/domain/x", 0);
        domain.KeyValues.Add(new KeyValueEntry("/domain/x/dbs/user", "db-host:123"));
        domain.KeyValues.Add(new KeyValueEntry("/domain/x/dbs/log", "db-host2:123"));
        _roots.Add(domain);

        var service = new RootEntry("/service", 10);
        service.KeyValues.Add(new KeyValueEntry("/service/api/host", "api-host:8080"));
        service.KeyValues.Add(new KeyValueEntry("/service/api/timeout", "30"));
        _roots.Add(service);
    }

    public IReadOnlyList<RootEntry> Roots => _roots;

    public RootEntry AddRoot(string root, int priority)
    {
        var entry = new RootEntry(root, priority);
        _roots.Add(entry);
        return entry;
    }

    public void RemoveRoot(RootEntry root)
    {
        _roots.Remove(root);
    }

    public KeyValueEntry AddKeyValue(RootEntry root, string key, string value)
    {
        var entry = new KeyValueEntry(key, value);
        root.KeyValues.Add(entry);
        return entry;
    }

    public void RemoveKeyValue(RootEntry root, KeyValueEntry keyValue)
    {
        root.KeyValues.Remove(keyValue);
    }
}
