using Xunit;

namespace IS7024_GroupProject.Tests.MetroBiz;

public sealed class PartnerNavigationTests
{
    [Fact]
    public void LayoutContract_ContainsExactlyOnePartnerLink()
    {
        var layout = File.ReadAllText(FindLayoutPath());

        Assert.Equal(1, CountOccurrences(layout, "asp-page=\"/Partner\""));
        Assert.Contains(">Partner<", layout);
    }

    private static int CountOccurrences(string text, string value) =>
        text.Split(value, StringSplitOptions.None).Length - 1;

    private static string FindLayoutPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Pages", "Shared", "_Layout.cshtml")))
        {
            directory = directory.Parent;
        }

        return directory is null
            ? throw new FileNotFoundException("Could not locate the shared layout Razor page.")
            : Path.Combine(directory.FullName, "Pages", "Shared", "_Layout.cshtml");
    }
}
