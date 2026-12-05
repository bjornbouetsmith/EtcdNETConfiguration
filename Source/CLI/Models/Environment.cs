using System;
using System.Collections.Generic;
using System.Linq;

namespace ROOT.Etcd.Configuration.CLI.Models;

/// <summary>
/// A named etcd environment consisting of one or more server URLs.
/// </summary>
public sealed class Environment
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Environment"/> class.
    /// Required by the JSON serializer.
    /// </summary>
    public Environment()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Environment"/> class.
    /// </summary>
    /// <param name="name">The environment name.</param>
    /// <param name="servers">The environment server URLs.</param>
    public Environment(string name, IEnumerable<string>? servers = null)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Servers = servers?.ToList() ?? [];
    }

    /// <summary>
    /// Gets or sets the environment name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the environment server URLs.
    /// </summary>
    public List<string> Servers { get; set; } = [];

    /// <summary>
    /// Creates a deep copy of this environment.
    /// </summary>
    /// <returns>A copy that can be edited without changing this instance.</returns>
    public Environment Clone()
    {
        return new Environment(Name, Servers);
    }
}
