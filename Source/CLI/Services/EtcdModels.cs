namespace ROOT.Etcd.CLI.Services;

public sealed class EtcdRoot
{
    public EtcdRoot(string root, int priority)
    {
        Root = root;
        Priority = priority;
    }

    public string Root { get; set; }

    public int Priority { get; set; }

    public List<EtcdKeyValue> Values { get; } = [];
}

public sealed class EtcdKeyValue
{
    public EtcdKeyValue(string key, string value)
    {
        Key = key;
        Value = value;
    }

    public string Key { get; set; }

    public string Value { get; set; }
}
