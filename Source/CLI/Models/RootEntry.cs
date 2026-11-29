using System.Collections.ObjectModel;

namespace ROOT.Etcd.Configuration.CLI.Models;

public sealed class RootEntry
{
    public RootEntry(string root, int priority)
    {
        Root = root;
        Priority = priority;
    }

    public string Root { get; set; }

    public int Priority { get; set; }

    public ObservableCollection<KeyValueEntry> KeyValues { get; } = new();
}
