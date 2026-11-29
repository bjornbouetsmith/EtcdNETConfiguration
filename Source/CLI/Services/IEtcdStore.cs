using System.Collections.Generic;
using ROOT.Etcd.Configuration.CLI.Models;

namespace ROOT.Etcd.Configuration.CLI.Services;

public interface IEtcdStore
{
    IReadOnlyList<RootEntry> Roots { get; }

    RootEntry AddRoot(string root, int priority);

    void RemoveRoot(RootEntry root);

    KeyValueEntry AddKeyValue(RootEntry root, string key, string value);

    void RemoveKeyValue(RootEntry root, KeyValueEntry keyValue);
}
