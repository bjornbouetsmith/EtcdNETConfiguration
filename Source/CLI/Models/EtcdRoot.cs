using System;

namespace ROOT.Etcd.Configuration.CLI.Models;

public class EtcdRoot
{
    internal const string SourcePrefix = "/etcdnetconfiguration/roots";

    /// <summary>
    /// Initializes a new EtcdRoot instance with the specified relative root. The absolute root path is constructed by prepending <see cref="SourcePrefix"/> to the relative root.
    /// This constructor is used when creating new roots to be saved to etcd. The relative root must start with a forward slash ('/') and must not be exactly '/'.
    /// </summary>
    /// <param name="relativeRoot">The absolute root path used to create the Etcd root.</param>
    public EtcdRoot(string relativeRoot)
    {
        if (string.IsNullOrWhiteSpace(relativeRoot))
        {
            throw new ArgumentOutOfRangeException(nameof(relativeRoot), "Relative root cannot be null or whitespace.");
        }

        if (relativeRoot == "/")
        {
            throw new ArgumentOutOfRangeException(nameof(relativeRoot), "Relative root cannot be '/'.");
        }

        if (relativeRoot.StartsWith(SourcePrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentOutOfRangeException(nameof(relativeRoot), $"Relative root cannot start with '{SourcePrefix}'.");
        }

        if (!relativeRoot.StartsWith('/'))
        {
            throw new ArgumentOutOfRangeException(nameof(relativeRoot), "Relative root must start with '/'.");
        }

        Root = relativeRoot;
    }

    /// <summary>
    /// Initializes a new EtcdRoot instance with the specified absolute root path and relative root
    /// This constructor is used when reading existing roots from etcd. The absolute root path is expected to start with <see cref="SourcePrefix"/>.
    /// </summary>
    /// <param name="absoluteRoot">The absolute root path used to create the Etcd root.</param>
    /// <param name="relativeRoot">The relative root path used to create the Etcd root, i.e. the part of the absolute root that is nested under <see cref="SourcePrefix"/>. It must start with '/' and must not be exactly '/'.</param>
    public EtcdRoot(string absoluteRoot, string relativeRoot)
    {
        if(!absoluteRoot.StartsWith(SourcePrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentOutOfRangeException(nameof(absoluteRoot), $"Absolute root must start with '{SourcePrefix}'.");
        }

        if(!relativeRoot.StartsWith('/'))
        {
            throw new ArgumentOutOfRangeException(nameof(relativeRoot), "Relative root must start with '/'.");
        }

        if(relativeRoot == "/")
        {
            throw new ArgumentOutOfRangeException(nameof(relativeRoot), "Relative root cannot be '/'.");
        }

        if(!absoluteRoot.EndsWith(relativeRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentOutOfRangeException(nameof(absoluteRoot), $"Absolute root must end with the relative root '{relativeRoot}'.");
        }

        AbsoluteRoot = absoluteRoot;
        Root = relativeRoot;
    }

    public string? AbsoluteRoot => field ?? SourcePrefix + Root;

    public string Root { get; }
}
