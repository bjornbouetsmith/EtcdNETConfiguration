namespace ROOT.Etcd.CLI.Services;

/// <summary>
/// In-memory mock etcd store. Data lives for the lifetime of the process only.
/// </summary>
public sealed class InMemoryEtcdStore : IEtcdStore
{
    private readonly List<EtcdRoot> _roots;

    public InMemoryEtcdStore()
    {
        _roots =
        [
            CreateRoot(
                "/domain/x",
                0,
                ("/domain/x/dbs/user", "db-host:123"),
                ("/domain/x/dbs/log", "db-host2:123")),
            CreateRoot(
                "/service",
                10,
                ("/service/dbs/pool", "size:10"))
        ];
    }

    public IReadOnlyList<EtcdRoot> GetRoots() => _roots;

    public EtcdRoot? FindRoot(string root)
    {
        foreach (EtcdRoot entry in _roots)
        {
            if (string.Equals(entry.Root, root, StringComparison.Ordinal))
            {
                return entry;
            }
        }

        return null;
    }

    public void SaveRoot(string? originalRoot, string root, int priority)
    {
        EtcdRoot? entry = originalRoot is null ? null : FindRoot(originalRoot);

        if (entry is null)
        {
            entry = FindRoot(root);

            if (entry is null)
            {
                _roots.Add(new EtcdRoot(root, priority));
                return;
            }
        }

        if (!string.Equals(entry.Root, root, StringComparison.Ordinal))
        {
            RenameValueKeys(entry, root);
            entry.Root = root;
        }

        entry.Priority = priority;
    }

    public void DeleteRoot(string root)
    {
        EtcdRoot? entry = FindRoot(root);

        if (entry is not null)
        {
            _roots.Remove(entry);
        }
    }

    public void SaveValue(string root, string? originalKey, string key, string value)
    {
        EtcdRoot? entry = FindRoot(root);

        if (entry is null)
        {
            return;
        }

        EtcdKeyValue? existing = originalKey is null ? null : FindValue(entry, originalKey);

        if (existing is null)
        {
            existing = FindValue(entry, key);

            if (existing is null)
            {
                entry.Values.Add(new EtcdKeyValue(key, value));
                return;
            }
        }

        existing.Key = key;
        existing.Value = value;
    }

    public void DeleteValue(string root, string key)
    {
        EtcdRoot? entry = FindRoot(root);

        if (entry is null)
        {
            return;
        }

        EtcdKeyValue? existing = FindValue(entry, key);

        if (existing is not null)
        {
            entry.Values.Remove(existing);
        }
    }

    private static EtcdRoot CreateRoot(string root, int priority, params (string Key, string Value)[] values)
    {
        EtcdRoot entry = new(root, priority);

        foreach ((string key, string value) in values)
        {
            entry.Values.Add(new EtcdKeyValue(key, value));
        }

        return entry;
    }

    private static EtcdKeyValue? FindValue(EtcdRoot entry, string key)
    {
        foreach (EtcdKeyValue value in entry.Values)
        {
            if (string.Equals(value.Key, key, StringComparison.Ordinal))
            {
                return value;
            }
        }

        return null;
    }

    private static void RenameValueKeys(EtcdRoot entry, string newRoot)
    {
        string oldPrefix = entry.Root.EndsWith('/') ? entry.Root : entry.Root + "/";
        string newPrefix = newRoot.EndsWith('/') ? newRoot : newRoot + "/";

        foreach (EtcdKeyValue value in entry.Values)
        {
            if (value.Key.StartsWith(oldPrefix, StringComparison.Ordinal))
            {
                value.Key = string.Concat(newPrefix, value.Key.AsSpan(oldPrefix.Length));
            }
        }
    }
}
