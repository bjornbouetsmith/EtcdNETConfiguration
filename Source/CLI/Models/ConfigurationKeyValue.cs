using System;

namespace ROOT.Etcd.Configuration.CLI.Models;

/// <summary>
/// A single configuration entry as returned by etcd, consisting of a slash-separated key and its value.
/// </summary>
public sealed record ConfigurationKeyValue
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ConfigurationKeyValue"/> record.
    /// </summary>
    /// <param name="key">The slash-separated configuration key, for example <c>/domain/abc.com/someother</c>.</param>
    /// <param name="value">The value stored under <paramref name="key"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="key"/> or <paramref name="value"/> is <see langword="null"/>.</exception>
    public ConfigurationKeyValue(string key, string value)
    {
        Key = key ?? throw new ArgumentNullException(nameof(key));
        Value = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>
    /// Gets the slash-separated configuration key.
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// Gets the value stored under <see cref="Key"/>.
    /// </summary>
    public string Value { get; }
}
