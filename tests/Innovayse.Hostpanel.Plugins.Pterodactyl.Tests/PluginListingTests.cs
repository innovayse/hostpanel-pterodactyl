using System.Text.Json;
using System.Text.RegularExpressions;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Tests;

/// <summary>
/// What the marketplace shows for the plugin: the tags in <c>plugin.json</c> and the icon. The marketplace refuses a
/// package whose tags break its rules, so these tests fail first, in this repository, instead of at publish time.
/// </summary>
public sealed partial class PluginListingTests
{
    /// <summary>The most tags a manifest may list.</summary>
    private const int MaxTags = 10;

    /// <summary>A tag: 2 to 30 lowercase letters, digits or hyphens.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("^[a-z0-9-]{2,30}$", RegexOptions.CultureInvariant)]
    private static partial Regex TagPattern();

    /// <summary>Finds the repository root: the nearest folder above the test output that holds a solution file.</summary>
    /// <returns>The repository root folder.</returns>
    private static string RepositoryRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && folder.GetFiles("*.sln").Length == 0)
        {
            folder = folder.Parent;
        }

        return folder?.FullName
            ?? throw new InvalidOperationException("The repository root was not found above the test output.");
    }

    /// <summary>Gives the path of a file of the plugin project.</summary>
    /// <param name="segments">The folders and the file name below the project folder.</param>
    /// <returns>The path.</returns>
    private static string ProjectFile(params string[] segments)
    {
        var project = Path.Combine(RepositoryRoot(), "src", "Innovayse.Hostpanel.Plugins.Pterodactyl");
        return Path.Combine(segments.Prepend(project).ToArray());
    }

    /// <summary>The manifest lists a few tags, each well formed and none repeated.</summary>
    [Fact]
    public void Tags_AreWellFormedAndUnique()
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(ProjectFile("plugin.json")));
        var tags = manifest.RootElement.GetProperty("tags").EnumerateArray().Select(t => t.GetString() ?? string.Empty).ToList();

        Assert.InRange(tags.Count, 1, MaxTags);
        Assert.All(tags, tag => Assert.Matches(TagPattern(), tag));
        Assert.Equal(tags.Count, tags.Distinct(StringComparer.Ordinal).Count());
    }

    /// <summary>The icon the manifest names exists and is an SVG without script.</summary>
    [Fact]
    public void Icon_IsAnSvgWithoutScript()
    {
        var icon = File.ReadAllText(ProjectFile("assets", "icon.svg"));

        Assert.StartsWith("<svg", icon.TrimStart(), StringComparison.Ordinal);
        Assert.DoesNotContain("<script", icon, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("href", icon, StringComparison.OrdinalIgnoreCase);
    }
}
