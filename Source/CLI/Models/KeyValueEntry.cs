namespace ROOT.Etcd.Configuration.CLI.Models;

public sealed class KeyValueEntry
{
    public KeyValueEntry(string key, string value)
    {
        Key = key;
        Value = value;
    }

    public string Key { get; set; }

    public string Value { get; set; }
}
