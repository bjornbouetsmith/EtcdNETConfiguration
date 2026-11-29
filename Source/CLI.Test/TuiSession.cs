using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ROOT.Etcd.Configuration.CLI.Test;

/// <summary>
///     Runs the CLI inside a detached tmux session and drives it through send-keys / capture-pane.
/// </summary>
internal sealed class TuiSession : IAsyncDisposable
{
    private const string TmuxExecutable = "tmux";
    private const int TerminalColumns = 120;
    private const int TerminalRows = 40;

    private static readonly TimeSpan StartupTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(100);

    private readonly string _session;
    private readonly string _socket;

    private TuiSession(string socket, string session)
    {
        _socket = socket;
        _session = session;
    }

    public static async Task<TuiSession> StartAsync()
    {
        EnsureTmuxIsAvailable();

        var socket = "cli-test-" + Guid.NewGuid().ToString("N");
        const string session = "cli";
        var command = BuildCommand();

        await RunTmuxAsync(socket,
            ["new-session", "-d", "-s", session, "-x", TerminalColumns.ToString(), "-y", TerminalRows.ToString(), command]);

        var result = new TuiSession(socket, session);

        try
        {
            await result.WaitForAsync(
                capture => Contains(capture, "Connect"),
                "the connect dialog",
                StartupTimeout);

            return result;
        }
        catch
        {
            await result.DisposeAsync();
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await RunTmuxProcessAsync(_socket, ["kill-server"], throwOnError: false);
    }

    public Task<string> CaptureAsync()
    {
        return RunTmuxAsync(_socket, ["capture-pane", "-p", "-t", _session]);
    }

    public Task SendKeysAsync(params string[] keys)
    {
        var arguments = new List<string> { "send-keys", "-t", _session };
        arguments.AddRange(keys);
        return RunTmuxAsync(_socket, arguments);
    }

    public Task SendTextAsync(string text)
    {
        return RunTmuxAsync(_socket, ["send-keys", "-l", "-t", _session, text]);
    }

    /// <summary>
    ///     Clicks a 1-based terminal cell using the X10 mouse encoding that Consolonia's ncurses backend understands.
    /// </summary>
    public Task SendMouseClickAsync(int column, int row)
    {
        var x = (char)(32 + column - 1);
        var y = (char)(32 + row - 1);
        var press = $"\u001b[M{(char)32}{x}{y}";
        var release = $"\u001b[M{(char)35}{x}{y}";

        return SendTextAsync(press + release);
    }

    public async Task<string> WaitForAsync(
        Func<string, bool> predicate,
        string description,
        TimeSpan? timeout = null)
    {
        var deadline = DateTime.UtcNow + (timeout ?? DefaultTimeout);
        var capture = string.Empty;

        while (DateTime.UtcNow < deadline)
        {
            capture = await CaptureAsync();

            if (predicate(capture))
            {
                return capture;
            }

            await Task.Delay(PollInterval);
        }

        throw new TimeoutException(
            $"Timed out waiting for {description}. Last screen:{Environment.NewLine}{capture}");
    }

    public async Task WaitForSessionExitAsync(TimeSpan? timeout = null)
    {
        var deadline = DateTime.UtcNow + (timeout ?? DefaultTimeout);

        while (DateTime.UtcNow < deadline)
        {
            if (!await HasSessionAsync())
            {
                return;
            }

            await Task.Delay(PollInterval);
        }

        throw new TimeoutException("Timed out waiting for the application to exit.");
    }

    public async Task<bool> HasSessionAsync()
    {
        var result = await RunTmuxProcessAsync(_socket, ["has-session", "-t", _session], throwOnError: false);
        return result.ExitCode == 0;
    }

    private static bool Contains(string value, string expected)
    {
        return value.IndexOf(expected, StringComparison.Ordinal) >= 0;
    }

    private static string BuildCommand()
    {
        var dotnet = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH");
        if (string.IsNullOrWhiteSpace(dotnet))
        {
            dotnet = "dotnet";
        }

        var cliAssembly = FindCliAssembly();
        return $"{Quote(dotnet)} {Quote(cliAssembly)}";
    }

    private static string FindCliAssembly()
    {
        var repositoryRoot = FindRepositoryRoot();
        var binRoot = Path.Combine(repositoryRoot, "Source", "CLI", "bin");

        if (!Directory.Exists(binRoot))
        {
            throw new InvalidOperationException(
                $"The CLI build output was not found under '{binRoot}'. Build the solution before running the TUI tests.");
        }

        var candidate = Directory
            .EnumerateFiles(binRoot, "ROOT.Etcd.Configuration.CLI.dll", SearchOption.AllDirectories)
            .Where(path => File.Exists(Path.ChangeExtension(path, ".runtimeconfig.json")))
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .FirstOrDefault();

        if (candidate is null)
        {
            throw new InvalidOperationException(
                $"No runnable ROOT.Etcd.Configuration.CLI.dll was found under '{binRoot}'. Build the solution before running the TUI tests.");
        }

        return candidate;
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Source", "CLI", "CLI.csproj")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException(
            $"Could not locate the repository root from '{AppContext.BaseDirectory}'.");
    }

    private static void EnsureTmuxIsAvailable()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip("The TUI acceptance tests require tmux and are not supported on Windows.");
        }

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = TmuxExecutable,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };

            startInfo.ArgumentList.Add("-V");

            using var process = Process.Start(startInfo)
                ?? throw new InvalidOperationException("Failed to start tmux.");

            if (!process.WaitForExit(5000))
            {
                process.Kill();
                Assert.Skip("tmux did not respond to 'tmux -V'.");
            }

            if (process.ExitCode != 0)
            {
                Assert.Skip("tmux is not available on this machine.");
            }
        }
        catch (Win32Exception exception)
        {
            Assert.Skip($"tmux is not available: {exception.Message}");
        }
    }

    private static string Quote(string value)
    {
        return '"' + value.Replace("\"", "\\\"", StringComparison.Ordinal) + '"';
    }

    private static async Task<string> RunTmuxAsync(string socket, IReadOnlyList<string> arguments)
    {
        var result = await RunTmuxProcessAsync(socket, arguments, throwOnError: true);
        return result.StandardOutput;
    }

    private static async Task<TmuxResult> RunTmuxProcessAsync(
        string socket,
        IReadOnlyList<string> arguments,
        bool throwOnError)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = TmuxExecutable,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };

        startInfo.ArgumentList.Add("-L");
        startInfo.ArgumentList.Add(socket);

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Failed to start tmux.");

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var standardOutput = process.StandardOutput.ReadToEndAsync(timeout.Token);
        var standardError = process.StandardError.ReadToEndAsync(timeout.Token);

        await process.WaitForExitAsync(timeout.Token);
        var output = await standardOutput;
        var error = await standardError;

        if (throwOnError && process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"tmux {string.Join(' ', arguments)} failed with exit code {process.ExitCode}: {error}{output}");
        }

        return new TmuxResult(process.ExitCode, output, error);
    }

    private sealed record TmuxResult(int ExitCode, string StandardOutput, string StandardError);
}
