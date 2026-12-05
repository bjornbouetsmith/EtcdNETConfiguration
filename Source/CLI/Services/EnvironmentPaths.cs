using System;
using System.IO;

namespace ROOT.Etcd.Configuration.CLI.Services;

/// <summary>
/// Resolves the per-user directory where environments are stored.
/// </summary>
public static class EnvironmentPaths
{
    /// <summary>
    /// Gets the configuration directory for the current operating system.
    /// </summary>
    /// <returns>
    /// <c>%LOCALAPPDATA%\etcdconfiguration</c> on Windows and
    /// <c>~/.config/etcdconfiguration</c> elsewhere.
    /// </returns>
    public static string GetConfigurationDirectory()
    {
        if (OperatingSystem.IsWindows())
        {
            var localAppData = System.Environment.GetFolderPath(
                System.Environment.SpecialFolder.LocalApplicationData);

            return Path.Combine(localAppData, "etcdconfiguration");
        }

        var home = System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile);
        return Path.Combine(home, ".config", "etcdconfiguration");
    }
}
