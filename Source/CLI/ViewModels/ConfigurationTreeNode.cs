using System;
using System.Collections.Generic;

namespace ROOT.Etcd.Configuration.CLI.ViewModels;

/// <summary>
/// A node in the configuration tree. Each node represents one slash-separated segment of a
/// configuration key, and leaf nodes carry the value of the key they were created from.
/// </summary>
public sealed class ConfigurationTreeNode
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ConfigurationTreeNode"/> class.
    /// </summary>
    /// <param name="name">The key segment represented by this node.</param>
    /// <param name="value">The value when this node is a leaf, otherwise <see langword="null"/>.</param>
    /// <param name="children">The child nodes, sorted ascending by <paramref name="name"/>.</param>
    public ConfigurationTreeNode(string name, string? value, IReadOnlyList<ConfigurationTreeNode> children)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Value = value;
        Children = children ?? throw new ArgumentNullException(nameof(children));
    }

    /// <summary>
    /// Gets the key segment represented by this node.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the value when this node is a leaf, otherwise <see langword="null"/>.
    /// </summary>
    public string? Value { get; }

    /// <summary>
    /// Gets the child nodes, sorted ascending by <see cref="Name"/>.
    /// </summary>
    public IReadOnlyList<ConfigurationTreeNode> Children { get; }

    /// <summary>
    /// Gets a value indicating whether this node has no children.
    /// </summary>
    public bool IsLeaf => Children.Count == 0;

    /// <summary>
    /// Gets the text displayed for this node. Nodes that carry a value show it as <c>name = value</c>.
    /// </summary>
    public string DisplayText => Value is null ? Name : $"{Name} = {Value}";
}
