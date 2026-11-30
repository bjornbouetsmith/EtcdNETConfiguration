using System.Text.RegularExpressions;

namespace ROOT.Etcd.CLI.Tests;

internal static class ScreenAssert
{
    public static void Contains(string screen, string expected)
    {
        Assert.True(
            screen.Contains(expected, StringComparison.Ordinal),
            $"Expected screen to contain '{expected}'.{Environment.NewLine}Screen:{Environment.NewLine}{screen}");
    }

    public static void DoesNotContain(string screen, string unexpected)
    {
        Assert.False(
            screen.Contains(unexpected, StringComparison.Ordinal),
            $"Expected screen NOT to contain '{unexpected}'.{Environment.NewLine}Screen:{Environment.NewLine}{screen}");
    }

    public static void RootRow(string screen, string root, string priority)
    {
        string pattern = $@"{Regex.Escape(root)}\s+\|\s*{Regex.Escape(priority)}\b";

        Assert.True(
            Regex.IsMatch(screen, pattern),
            $"Expected a root row '{root}' with priority '{priority}'.{Environment.NewLine}Screen:{Environment.NewLine}{screen}");
    }

    public static void NoRootRow(string screen, string root)
    {
        string pattern = $@"{Regex.Escape(root)}\s+\|";

        Assert.False(
            Regex.IsMatch(screen, pattern),
            $"Expected no root row '{root}'.{Environment.NewLine}Screen:{Environment.NewLine}{screen}");
    }

    public static void LineOrder(string screen, string first, string second)
    {
        int firstIndex = LineIndexOf(screen, first);
        int secondIndex = LineIndexOf(screen, second);

        Assert.True(firstIndex >= 0, $"Expected screen to contain '{first}'.");
        Assert.True(secondIndex >= 0, $"Expected screen to contain '{second}'.");
        Assert.True(
            firstIndex < secondIndex,
            $"Expected '{first}' (line {firstIndex}) to appear above '{second}' (line {secondIndex}).{Environment.NewLine}Screen:{Environment.NewLine}{screen}");
    }

    public static void DoesNotContainLog(string screen, string logText)
    {
        Assert.False(
            screen.Contains($" {logText}", StringComparison.Ordinal),
            $"Expected log NOT to contain '{logText}'.{Environment.NewLine}Screen:{Environment.NewLine}{screen}");
    }

    public static void DoesNotContainAboveLog(string screen, string unexpected)
    {
        string[] lines = screen.Split('\n');
        int logIndex = Array.FindIndex(lines, line => line.Contains("Log", StringComparison.Ordinal));
        string table = logIndex < 0 ? screen : string.Join('\n', lines, 0, logIndex);

        Assert.False(
            table.Contains(unexpected, StringComparison.Ordinal),
            $"Expected the table area NOT to contain '{unexpected}'.{Environment.NewLine}Screen:{Environment.NewLine}{screen}");
    }

    private static int LineIndexOf(string screen, string value)
    {
        string[] lines = screen.Split('\n');

        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i].Contains(value, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }
}
