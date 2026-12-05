using System;
using System.Collections.Generic;
using System.Linq;
using ROOT.Etcd.Configuration.CLI.Models;
using Environment = ROOT.Etcd.Configuration.CLI.Models.Environment;

namespace ROOT.Etcd.Configuration.CLI.Services;

/// <summary>
/// Validates environment names and server URLs before they are persisted.
/// </summary>
public static class EnvironmentValidator
{
    /// <summary>
    /// Validates an environment name.
    /// </summary>
    /// <param name="name">The proposed name.</param>
    /// <param name="environments">All known environments, including the one being edited.</param>
    /// <param name="currentName">The persisted name of the environment being edited, if any.</param>
    /// <returns>An error message, or <see langword="null"/> when the name is valid.</returns>
    public static string? ValidateName(
        string? name,
        IEnumerable<Environment> environments,
        string? currentName = null)
    {
        ArgumentNullException.ThrowIfNull(environments);

        var trimmed = name?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            return "Name is required.";
        }

        if (environments.Any(environment =>
                !string.Equals(environment.Name, currentName, StringComparison.Ordinal) &&
                string.Equals(environment.Name, trimmed, StringComparison.Ordinal)))
        {
            return "Name must be unique.";
        }

        return null;
    }

    /// <summary>
    /// Validates a server URL. A server must be an absolute http or https URL with an optional
    /// port and no path, query, fragment or user information.
    /// </summary>
    /// <param name="server">The proposed server URL.</param>
    /// <returns>An error message, or <see langword="null"/> when the URL is valid.</returns>
    public static string? ValidateServer(string? server)
    {
        var trimmed = server?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            return "Server is required.";
        }

        if (trimmed.Any(char.IsWhiteSpace))
        {
            return "Server must be a valid http or https URL.";
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
        {
            return "Server must be a valid http or https URL.";
        }

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return "Server must use http or https.";
        }

        if (string.IsNullOrWhiteSpace(uri.Host))
        {
            return "Server must include a host.";
        }

        if (uri.UserInfo.Length > 0)
        {
            return "Server cannot contain user information.";
        }

        if (!string.Equals(uri.AbsolutePath, "/", StringComparison.Ordinal))
        {
            return "Server cannot contain a path.";
        }

        if (uri.Query.Length > 0 || uri.Fragment.Length > 0)
        {
            return "Server cannot contain a query or fragment.";
        }

        return null;
    }
}
