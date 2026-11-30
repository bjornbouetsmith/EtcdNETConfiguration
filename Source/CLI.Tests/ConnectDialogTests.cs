namespace ROOT.Etcd.CLI.Tests;

public sealed class ConnectDialogTests
{
    private const string HardcodedConnections = "https://127.0.0.1:2379;https://127.0.0.1:2380";

    [Fact]
    public async Task ConnectDialog_PrefillsSavedConnectionStrings()
    {
        await using TmuxSession session = new();

        await session.WaitForTextAsync(HardcodedConnections);

        string screen = await session.CaptureAsync();
        ScreenAssert.Contains(screen, "Connect to etcd");
        ScreenAssert.Contains(screen, "Connect");
        ScreenAssert.Contains(screen, "Cancel");
    }

    [Fact]
    public async Task ConnectDialog_ConnectionStringIsEditable()
    {
        await using TmuxSession session = new();
        await session.WaitForTextAsync(HardcodedConnections);

        await session.SendKeysAsync("End");
        await session.SendTextAsync(";https://extra:1");

        await session.WaitForTextAsync("https://extra:1");
    }

    [Fact]
    public async Task Connect_OpensMainWindow()
    {
        await using TmuxSession session = new();
        await session.WaitForTextAsync(HardcodedConnections);

        await session.SendKeysAsync("Enter");
        await session.WaitForTextAsync("Connected...");

        string screen = await session.CaptureAsync();
        ScreenAssert.Contains(screen, "Roots");
        ScreenAssert.Contains(screen, "Key and values");
        ScreenAssert.Contains(screen, "/domain/x");
        ScreenAssert.Contains(screen, "/domain/x/dbs/user");
        ScreenAssert.Contains(screen, "db-host:123");
    }

    [Fact]
    public async Task Cancel_ExitsApplication()
    {
        await using TmuxSession session = new();
        await session.WaitForTextAsync(HardcodedConnections);

        // Tab enters the button group (Connect), a second Tab moves to Cancel.
        await session.SendKeysAsync("Tab", "Tab", "Enter");

        Assert.True(
            await session.WaitForExitAsync(),
            "Expected the application to exit when Cancel is confirmed.");
    }
}
