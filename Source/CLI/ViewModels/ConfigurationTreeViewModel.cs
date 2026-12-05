using System;
using System.Collections.Generic;
using ROOT.Etcd.Configuration.CLI.Models;

namespace ROOT.Etcd.Configuration.CLI.ViewModels;

/// <summary>
/// Builds a hierarchical view model for a flat collection of etcd key/value entries.
/// Keys are split on '/' (ignoring a leading '/'), grouped by their common segments and
/// sorted ascending at every level.
/// </summary>
public sealed class ConfigurationTreeViewModel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ConfigurationTreeViewModel"/> class.
    /// </summary>
    /// <param name="entries">The flat collection of key/value entries to display.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="entries"/> is <see langword="null"/>.</exception>
    public ConfigurationTreeViewModel(IEnumerable<ConfigurationKeyValue> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        Roots = ConfigurationTreeFactory.Build(entries);
    }

    /// <summary>
    /// Gets the root nodes of the tree, sorted ascending by name.
    /// </summary>
    public IReadOnlyList<ConfigurationTreeNode> Roots { get; }
}
