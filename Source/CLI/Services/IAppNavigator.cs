using System;

namespace ROOT.Etcd.Configuration.CLI.Services;

public interface IAppNavigator
{
    event EventHandler<string>? MainRequested;

    void OpenMain(string connectionString);

    void Shutdown();
}
