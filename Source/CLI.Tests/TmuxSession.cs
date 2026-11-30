using System.Diagnostics;
using System.Text;

namespace ROOT.Etcd.CLI.Tests;

/// <summary>
/// Drives the Terminal.Gui CLI inside an isolated tmux server so acceptance tests can
/// exercise the UI with keyboard input exactly like a user would.
/// </summary>
internal sealed class TmuxSession : IAsyncDisposable
{
    private const string SessionName = "cli";
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan KeyDelay = TimeSpan.FromMilliseconds(180);

    private readonly string _socket;
    private bool _disposed;

    public TmuxSession()
    {
        _socket = "etcd-cli-" + Guid.NewGuid().ToString("N")[..12];
        string assemblyPath = LocateCliAssembly();

        RunTmux(
            "new-session",
            "-d",
            "-s",
            SessionName,
            "-x",
            "140",
            "-y",
            "44",
            "--",
            "dotnet",
            assemblyPath);
    }

    public async Task SendKeysAsync(params string[] keys)
    {
        foreach (string key in keys)
        {
            RunTmux("send-keys", "-t", SessionName, key);
            await Task.Delay(KeyDelay);
        }
    }

    public async Task SendTextAsync(string text)
    {
        RunTmux("send-keys", "-t", SessionName, "-l", text);
        await Task.Delay(KeyDelay);
    }

    public async Task<string> CaptureAsync()
    {
        (int exitCode, string stdout, _) = await RunTmuxAsync("capture-pane", "-p", "-t", SessionName);
        return exitCode == 0 ? stdout : string.Empty;
    }

    public async Task WaitForTextAsync(string expected, TimeSpan? timeout = null)
    {
        string screen = await WaitForAsync(
            captured => captured.Contains(expected, StringComparison.Ordinal),
            $"text '{expected}' to appear",
            timeout);

        _ = screen;
    }

    public async Task WaitForTextToDisappearAsync(string unexpected, TimeSpan? timeout = null)
    {
        await WaitForAsync(
            captured => !captured.Contains(unexpected, StringComparison.Ordinal),
            $"text '{unexpected}' to disappear",
            timeout);
    }

    public async Task<bool> WaitForExitAsync(TimeSpan? timeout = null)
    {
        TimeSpan limit = timeout ?? DefaultTimeout;
        Stopwatch stopwatch = Stopwatch.StartNew();

        while (stopwatch.Elapsed < limit)
        {
            if (!HasSession())
            {
                return true;
            }

            await Task.Delay(PollInterval);
        }

        return !HasSession();
    }

    public bool HasSession()
    {
        (int exitCode, _, _) = RunTmux("has-session", "-t", SessionName);
        return exitCode == 0;
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        await RunTmuxAsync("kill-server");
    }

    private async Task<string> WaitForAsync(
        Func<string, bool> predicate,
        string description,
        TimeSpan? timeout)
    {
        TimeSpan limit = timeout ?? DefaultTimeout;
        Stopwatch stopwatch = Stopwatch.StartNew();
        string lastCapture = string.Empty;

        while (stopwatch.Elapsed < limit)
        {
            lastCapture = await CaptureAsync();

            if (predicate(lastCapture))
            {
                return lastCapture;
            }

            await Task.Delay(PollInterval);
        }

        throw new TimeoutException(
            $"Timed out waiting for {description}.{Environment.NewLine}Last screen:{Environment.NewLine}{lastCapture}");
    }

    private (int ExitCode, string StdOut, string StdErr) RunTmux(params string[] arguments)
    {
        return RunTmuxAsync(arguments).GetAwaiter().GetResult();
    }

    private async Task<(int ExitCode, string StdOut, string StdErr)> RunTmuxAsync(params string[] arguments)
    {
        ProcessStartInfo startInfo = new("tmux")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };

        startInfo.ArgumentList.Add("-L");
        startInfo.ArgumentList.Add(_socket);
        startInfo.ArgumentList.Add("-f");
        startInfo.ArgumentList.Add("/dev/null");

        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Failed to start tmux.");

        StringBuilder standardOutput = new();
        StringBuilder standardError = new();
        Task readOutput = process.StandardOutput.ReadToEndAsync().ContinueWith(
            task => standardOutput.Append(task.Result),
            TaskScheduler.Default);
        Task readError = process.StandardError.ReadToEndAsync().ContinueWith(
            task => standardError.Append(task.Result),
            TaskScheduler.Default);

        await process.WaitForExitAsync();
        await Task.WhenAll(readOutput, readError);

        return (process.ExitCode, standardOutput.ToString(), standardError.ToString());
    }

    private static string LocateCliAssembly()
    {
        DirectoryInfo outputDirectory = new(AppContext.BaseDirectory);

        // <repo>/Source/CLI.Tests/bin/<configuration>/net10.0/
        string configuration = outputDirectory.Parent?.Name ?? "Debug";
        DirectoryInfo? sourceDirectory = outputDirectory.Parent?.Parent?.Parent?.Parent;

        if (sourceDirectory is not null)
        {
            string candidate = Path.Combine(
                sourceDirectory.FullName,
                "CLI",
                "bin",
                configuration,
                "net10.0",
                "ROOT.Etcd.CLI.dll");

            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException(
            "Could not locate ROOT.Etcd.CLI.dll. Build the CLI project before running the CLI.Tests acceptance tests.");
    }
}
