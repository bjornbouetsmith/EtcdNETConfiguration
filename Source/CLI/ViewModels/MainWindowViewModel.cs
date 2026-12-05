using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using ROOT.Etcd.Configuration.CLI.Models;

namespace ROOT.Etcd.Configuration.CLI.ViewModels;

public sealed partial class MainWindowViewModel : ObservableObject
{
    [ObservableProperty]
    private string _status = "Ready";

    public MainWindowViewModel()
    {
        Tabs = new ConfigurationTabViewModel(CreateStubEntries());
    }

    public ConfigurationTabViewModel Tabs { get; }

    /// <summary>
    /// Gets the environment this window is connected to.
    /// </summary>
    public EtcdEnvironment? Environment { get; private set; }

    /// <summary>
    /// Connects the main window to an environment.
    /// </summary>
    /// <param name="etcdEnvironment">The selected environment.</param>
    public void Connect(EtcdEnvironment etcdEnvironment)
    {
        ArgumentNullException.ThrowIfNull(etcdEnvironment);
        Environment = etcdEnvironment;
        Status = $"Connected to {etcdEnvironment.Name}";
    }

    private static IEnumerable<ConfigurationKeyValue> CreateStubEntries()
    {
        yield return new ConfigurationKeyValue("/domain/abc.com/somekey/nested1", "value1");
        yield return new ConfigurationKeyValue("/domain/abc.com/somekey/nested2", "value2");
        yield return new ConfigurationKeyValue("/domain/abc.com/someother", "value3");
    }
}
