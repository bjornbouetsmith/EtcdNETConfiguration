using System;
using System.Collections.Generic;
using System.Linq;
using ROOT.Etcd.Configuration.CLI.Models;

namespace ROOT.Etcd.Configuration.CLI.ViewModels;

/// <summary>
/// Binds the tree and JSON views together for the configuration tab view.
/// Both child view models are built from the same entries but remain independent.
/// </summary>
public sealed class ConfigurationTabViewModel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ConfigurationTabViewModel"/> class.
    /// </summary>
    /// <param name="entries">The flat collection of key/value entries to display.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="entries"/> is <see langword="null"/>.</exception>
    public ConfigurationTabViewModel(IEnumerable<ConfigurationKeyValue> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var materialized = entries.ToArray();
        ConfigurationTree = new ConfigurationTreeViewModel(materialized);
        JsonRender = new JsonRenderViewModel(materialized);
    }

    /// <summary>
    /// Gets the view model for the Key/Values tab.
    /// </summary>
    public ConfigurationTreeViewModel ConfigurationTree { get; }

    /// <summary>
    /// Gets the view model for the Json tab.
    /// </summary>
    public JsonRenderViewModel JsonRender { get; }
}
