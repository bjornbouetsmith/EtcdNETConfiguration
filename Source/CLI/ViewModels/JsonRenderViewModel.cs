using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using ROOT.Etcd.Configuration.CLI.Models;

namespace ROOT.Etcd.Configuration.CLI.ViewModels;

/// <summary>
/// Renders a flat collection of etcd key/value entries as an indented JSON object.
/// The keys are split on '/' (ignoring a leading '/'), grouped by their common segments
/// and sorted ascending at every level.
/// </summary>
public sealed class JsonRenderViewModel
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>
    /// Initializes a new instance of the <see cref="JsonRenderViewModel"/> class.
    /// </summary>
    /// <param name="entries">The flat collection of key/value entries to render.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="entries"/> is <see langword="null"/>.</exception>
    public JsonRenderViewModel(IEnumerable<ConfigurationKeyValue> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        Json = BuildJson(ConfigurationTreeFactory.Build(entries)).ToJsonString(JsonOptions);
    }

    /// <summary>
    /// Gets the entries rendered as an indented JSON object.
    /// </summary>
    public string Json { get; }

    private static JsonObject BuildJson(IReadOnlyList<ConfigurationTreeNode> nodes)
    {
        var result = new JsonObject();

        foreach (var node in nodes)
        {
            result[node.Name] = node.Children.Count == 0
                ? JsonValue.Create(node.Value)
                : BuildJson(node.Children);
        }

        return result;
    }
}
