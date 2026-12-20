using System;
using System.Diagnostics.CodeAnalysis;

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
        if (!TryValidateRelative(relativeRoot, out var parameterName, out var errorMessage))
        {
            throw new ArgumentOutOfRangeException(parameterName, errorMessage);
        }

        RelativeRoot = relativeRoot;
    }

    /// <summary>
    /// Initializes a new EtcdRoot instance with the specified absolute root path and relative root
    /// This constructor is used when reading existing roots from etcd. The absolute root path is expected to start with <see cref="SourcePrefix"/>.
    /// </summary>
    /// <param name="absoluteRoot">The absolute root path used to create the Etcd root.</param>
    /// <param name="relativeRoot">The relative root path used to create the Etcd root, i.e. the part of the absolute root that is nested under <see cref="SourcePrefix"/>. It must start with '/' and must not be exactly '/'.</param>
    public EtcdRoot(string absoluteRoot, string relativeRoot)
    {
        if (!TryValidateAbsolute(absoluteRoot, relativeRoot, out var parameterName, out var errorMessage))
        {
            throw new ArgumentOutOfRangeException(parameterName, errorMessage);
        }

        AbsoluteRoot = absoluteRoot;
        RelativeRoot = relativeRoot;
    }

    public string? AbsoluteRoot => field ?? SourcePrefix + RelativeRoot;

    /// <summary>
    /// Gets the relative root path of the configuration root. This is the part of the absolute root that is nested under <see cref="SourcePrefix"/>. It must start with '/' and must not be exactly '/'.
    /// Relative root is used when reading configuration from etcd.
    /// </summary>
    public string RelativeRoot { get; }

    /// <summary>
    /// Validates a relative root using the same rules as the relative-root constructor.
    /// </summary>
    /// <param name="relativeRoot">The relative root to validate.</param>
    /// <param name="errorMessage">The validation error message when validation fails; otherwise <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the relative root is valid; otherwise <see langword="false"/>.</returns>
    public static bool TryValidate(string? relativeRoot, [NotNullWhen(false)] out string? errorMessage)
    {
        return TryValidateRelative(relativeRoot, out _, out errorMessage);
    }

    /// <summary>
    /// Validates an absolute root and its relative root using the same rules as the absolute-root constructor.
    /// </summary>
    /// <param name="absoluteRoot">The absolute root to validate.</param>
    /// <param name="relativeRoot">The relative root to validate.</param>
    /// <param name="errorMessage">The validation error message when validation fails; otherwise <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the roots are valid; otherwise <see langword="false"/>.</returns>
    public static bool TryValidate(
        string? absoluteRoot,
        string? relativeRoot,
        [NotNullWhen(false)] out string? errorMessage)
    {
        return TryValidateAbsolute(absoluteRoot, relativeRoot, out _, out errorMessage);
    }

    private static bool TryValidateRelative(
        string? relativeRoot,
        out string? parameterName,
        [NotNullWhen(false)] out string? errorMessage)
    {
        parameterName = nameof(relativeRoot);

        if (string.IsNullOrWhiteSpace(relativeRoot))
        {
            errorMessage = "Relative root cannot be null or whitespace.";
            return false;
        }

        if (relativeRoot == "/")
        {
            errorMessage = "Relative root cannot be '/'.";
            return false;
        }

        if (relativeRoot.StartsWith(SourcePrefix, StringComparison.OrdinalIgnoreCase))
        {
            errorMessage = $"Relative root cannot start with '{SourcePrefix}'.";
            return false;
        }

        if (!relativeRoot.StartsWith('/'))
        {
            errorMessage = "Relative root must start with '/'.";
            return false;
        }

        errorMessage = null;
        return true;
    }

    private static bool TryValidateAbsolute(
        string? absoluteRoot,
        string? relativeRoot,
        out string? parameterName,
        [NotNullWhen(false)] out string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(absoluteRoot) ||
            !absoluteRoot.StartsWith(SourcePrefix, StringComparison.OrdinalIgnoreCase))
        {
            parameterName = nameof(absoluteRoot);
            errorMessage = $"Absolute root must start with '{SourcePrefix}'.";
            return false;
        }

        if (relativeRoot is null)
        {
            parameterName = nameof(relativeRoot);
            errorMessage = "Relative root cannot be null or whitespace.";
            return false;
        }

        if (!relativeRoot.StartsWith('/'))
        {
            parameterName = nameof(relativeRoot);
            errorMessage = "Relative root must start with '/'.";
            return false;
        }

        if (relativeRoot == "/")
        {
            parameterName = nameof(relativeRoot);
            errorMessage = "Relative root cannot be '/'.";
            return false;
        }

        if (!absoluteRoot.EndsWith(relativeRoot, StringComparison.OrdinalIgnoreCase))
        {
            parameterName = nameof(absoluteRoot);
            errorMessage = $"Absolute root must end with the relative root '{relativeRoot}'.";
            return false;
        }

        if (!string.Equals(
                absoluteRoot,
                SourcePrefix + relativeRoot,
                StringComparison.OrdinalIgnoreCase))
        {
            parameterName = nameof(absoluteRoot);
            errorMessage = $"Absolute root must be '{SourcePrefix}' followed by the relative root '{relativeRoot}'.";
            return false;
        }

        parameterName = null;
        errorMessage = null;
        return true;
    }
}
