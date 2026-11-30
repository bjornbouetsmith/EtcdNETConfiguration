namespace ROOT.Etcd.CLI.Tests;

public sealed class MainWindowTests
{
    [Fact]
    public async Task MainWindow_ShowsSeededRootsValuesAndConnectedLog()
    {
        await using TmuxSession session = await ConnectAsync();
        string screen = await session.CaptureAsync();

        ScreenAssert.Contains(screen, "Roots");
        ScreenAssert.Contains(screen, "Key and values");
        ScreenAssert.Contains(screen, "Root");
        ScreenAssert.Contains(screen, "Priority");
        ScreenAssert.Contains(screen, "Key");
        ScreenAssert.Contains(screen, "Value");
        ScreenAssert.RootRow(screen, "/domain/x", "0");
        ScreenAssert.RootRow(screen, "/service", "10");
        ScreenAssert.Contains(screen, "/domain/x/dbs/user");
        ScreenAssert.Contains(screen, "db-host:123");
        ScreenAssert.Contains(screen, "Connected...");
    }

    [Fact]
    public async Task SelectingRoot_LoadsItsKeyValues()
    {
        await using TmuxSession session = await ConnectAsync();
        ScreenAssert.Contains(await session.CaptureAsync(), "/domain/x/dbs/user");

        await session.SendKeysAsync("Down");
        await session.WaitForTextAsync("/service/dbs/pool");

        string screen = await session.CaptureAsync();
        ScreenAssert.Contains(screen, "size:10");
        ScreenAssert.DoesNotContain(screen, "/domain/x/dbs/user");
    }

    [Fact]
    public async Task NewRoot_InsertsAtTopAndSaves()
    {
        await using TmuxSession session = await ConnectAsync();

        await session.SendKeysAsync("M-n");
        await session.WaitForTextAsync("/new-root");
        ScreenAssert.LineOrder(await session.CaptureAsync(), "/new-root", "/domain/x");

        await session.SendKeysAsync("C-a");
        await session.SendTextAsync("/alpha");
        await session.SendKeysAsync("Tab", "C-a");
        await session.SendTextAsync("7");
        await session.SendKeysAsync("Enter");

        await session.WaitForTextAsync("Saved /alpha");

        string screen = await session.CaptureAsync();
        ScreenAssert.RootRow(screen, "/alpha", "7");
        ScreenAssert.DoesNotContain(screen, "/new-root");
    }

    [Fact]
    public async Task NewKeyValue_InsertsAtTopAndSaves()
    {
        await using TmuxSession session = await ConnectAsync();

        await session.SendKeysAsync("M-k");
        await session.WaitForTextAsync("/domain/x/newkey");
        ScreenAssert.LineOrder(await session.CaptureAsync(), "/domain/x/newkey", "/domain/x/dbs/user");

        await session.SendKeysAsync("Tab");
        await session.SendTextAsync("size:42");
        await session.SendKeysAsync("Enter");

        await session.WaitForTextAsync("Saved /domain/x/newkey");

        string screen = await session.CaptureAsync();
        ScreenAssert.Contains(screen, "size:42");
        ScreenAssert.LineOrder(screen, "/domain/x/newkey", "/domain/x/dbs/user");
    }

    [Fact]
    public async Task InvalidPriority_ShowsErrorAndStaysInEditMode()
    {
        await using TmuxSession session = await ConnectAsync();

        await session.SendKeysAsync("Enter", "Tab", "C-a");
        await session.SendTextAsync("not-a-number");
        await session.SendKeysAsync("Enter");

        await session.WaitForTextAsync("Priority must be an integer.");
        string editingScreen = await session.CaptureAsync();
        ScreenAssert.Contains(editingScreen, "not-a-number");

        await session.SendKeysAsync("Escape");
        await session.WaitForTextToDisappearAsync("not-a-number");
        ScreenAssert.RootRow(await session.CaptureAsync(), "/domain/x", "0");
    }

    [Fact]
    public async Task Escape_RevertsInlineEdit()
    {
        await using TmuxSession session = await ConnectAsync();

        await session.SendKeysAsync("Enter", "Tab", "C-a");
        await session.SendTextAsync("99");
        await session.SendKeysAsync("Escape");

        await session.WaitForTextToDisappearAsync("99");
        ScreenAssert.RootRow(await session.CaptureAsync(), "/domain/x", "0");
    }

    [Fact]
    public async Task Escape_RemovesFreshlyCreatedRow()
    {
        await using TmuxSession session = await ConnectAsync();

        await session.SendKeysAsync("M-n");
        await session.WaitForTextAsync("/new-root");
        await session.SendTextAsync("partially-typed");
        await session.SendKeysAsync("Escape");

        await session.WaitForTextToDisappearAsync("/new-root");

        string screen = await session.CaptureAsync();
        ScreenAssert.RootRow(screen, "/domain/x", "0");
        ScreenAssert.RootRow(screen, "/service", "10");
    }

    [Fact]
    public async Task Delete_OnlyDeletesOutsideEditMode()
    {
        await using TmuxSession session = await ConnectAsync();

        await session.SendKeysAsync("Tab", "Down", "Enter");
        await session.SendKeysAsync("DC");
        await session.SendKeysAsync("Escape");

        await session.WaitForTextAsync("/domain/x/dbs/user");

        string screen = await session.CaptureAsync();
        ScreenAssert.Contains(screen, "/domain/x/dbs/user");
        ScreenAssert.DoesNotContainLog(screen, "Deleted");
    }

    [Fact]
    public async Task DeleteRow_SelectsRowAbove()
    {
        await using TmuxSession session = await ConnectAsync();

        await session.SendKeysAsync("Tab", "Down", "Down", "DC");
        await session.WaitForTextAsync("Deleted /domain/x/dbs/log");

        // Selection moved to the row above, so a second Delete removes that row too.
        await session.SendKeysAsync("DC");
        await session.WaitForTextAsync("Deleted /domain/x/dbs/user");

        string screen = await session.CaptureAsync();
        ScreenAssert.DoesNotContainAboveLog(screen, "/domain/x/dbs/log");
        ScreenAssert.DoesNotContainAboveLog(screen, "/domain/x/dbs/user");
    }

    [Fact]
    public async Task DeleteRoot_ClearsItsRightPane()
    {
        await using TmuxSession session = await ConnectAsync();

        await session.SendKeysAsync("Down", "DC");
        await session.WaitForTextAsync("Deleted /service");

        // The row above is selected and its values are loaded.
        string afterService = await session.CaptureAsync();
        ScreenAssert.Contains(afterService, "/domain/x/dbs/user");
        ScreenAssert.DoesNotContain(afterService, "/service/dbs/pool");

        await session.SendKeysAsync("DC");
        await session.WaitForTextAsync("Deleted /domain/x");

        string screen = await session.CaptureAsync();
        ScreenAssert.DoesNotContain(screen, "/domain/x/dbs/user");
        ScreenAssert.DoesNotContain(screen, "db-host:123");
    }

    [Fact]
    public async Task ShiftTab_MovesBackBetweenInlineFields()
    {
        await using TmuxSession session = await ConnectAsync();

        await session.SendKeysAsync("Enter", "Tab", "C-a");
        await session.SendTextAsync("5");
        await session.SendKeysAsync("BTab", "C-a");
        await session.SendTextAsync("/beta");
        await session.SendKeysAsync("Enter");

        await session.WaitForTextAsync("Saved /beta");

        ScreenAssert.RootRow(await session.CaptureAsync(), "/beta", "5");
    }

    [Fact]
    public async Task SavedValue_PersistsWhenSwitchingRoots()
    {
        await using TmuxSession session = await ConnectAsync();

        await session.SendKeysAsync("Tab", "Down", "Enter", "Tab", "C-a");
        await session.SendTextAsync("db-host:999");
        await session.SendKeysAsync("Enter");
        await session.WaitForTextAsync("Saved /domain/x/dbs/user");

        await session.SendKeysAsync("BTab", "Down");
        await session.WaitForTextAsync("size:10");
        await session.SendKeysAsync("Up");
        await session.WaitForTextAsync("db-host:999");

        ScreenAssert.Contains(await session.CaptureAsync(), "db-host:999");
    }

    [Fact]
    public async Task EscapeOutsideEdit_ShowsExitConfirmation()
    {
        await using TmuxSession session = await ConnectAsync();

        await session.SendKeysAsync("Escape");
        await session.WaitForTextAsync("Exit application?");

        string dialogScreen = await session.CaptureAsync();
        ScreenAssert.Contains(dialogScreen, "OK");
        ScreenAssert.Contains(dialogScreen, "Cancel");

        await session.SendKeysAsync("Escape");
        await session.WaitForTextToDisappearAsync("Exit application?");
        ScreenAssert.Contains(await session.CaptureAsync(), "Connected...");
    }

    [Fact]
    public async Task ExitConfirmation_OkExitsApplication()
    {
        await using TmuxSession session = await ConnectAsync();

        await session.SendKeysAsync("Escape");
        await session.WaitForTextAsync("Exit application?");
        await session.SendKeysAsync("Enter");

        Assert.True(
            await session.WaitForExitAsync(),
            "Expected the application to exit when OK is confirmed.");
    }

    private static async Task<TmuxSession> ConnectAsync()
    {
        TmuxSession session = new();
        await session.WaitForTextAsync("Connect to etcd");
        await session.SendKeysAsync("Enter");
        await session.WaitForTextAsync("Connected...");
        return session;
    }
}
