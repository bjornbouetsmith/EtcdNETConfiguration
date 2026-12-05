using System;
using System.Collections.Generic;
using System.Linq;
using ROOT.Etcd.Configuration.CLI.Models;

namespace ROOT.Etcd.Configuration.CLI.ViewModels;

/// <summary>
/// Builds the hierarchical node structure from a flat collection of key/value entries.
/// Shared by the tree and JSON view models so both render the same data independently.
/// </summary>
internal static class ConfigurationTreeFactory
{
    public static ConfigurationTreeNode[] Build(IEnumerable<ConfigurationKeyValue> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var root = new NodeBuilder();

        foreach (var entry in entries)
        {
            var segments = entry.Key.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (segments.Length == 0)
            {
                continue;
            }

            var current = root;
            foreach (var segment in segments)
            {
                if (!current.Children.TryGetValue(segment, out var child))
                {
                    child = new NodeBuilder();
                    current.Children.Add(segment, child);
                }

                current = child;
            }

            current.Value = entry.Value;
        }

        return root.CreateChildren();
    }

    private sealed class NodeBuilder
    {
        public Dictionary<string, NodeBuilder> Children { get; } = new(StringComparer.Ordinal);

        public string? Value { get; set; }

        public ConfigurationTreeNode[] CreateChildren()
        {
            return Children
                .OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => new ConfigurationTreeNode(
                    pair.Key,
                    pair.Value.Value,
                    pair.Value.CreateChildren()))
                .ToArray();
        }
    }
}
