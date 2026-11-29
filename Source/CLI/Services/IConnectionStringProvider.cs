using System.Collections.Generic;

namespace ROOT.Etcd.Configuration.CLI.Services;

public interface IConnectionStringProvider
{
    IReadOnlyList<string> ConnectionStrings { get; }

    string DefaultConnectionString { get; }
}
