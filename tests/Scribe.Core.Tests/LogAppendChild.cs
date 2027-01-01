namespace Scribe.Core.Tests;

/// <summary>
/// tests\Scribe.LogAppendChild, the headless child process the process tests start: built beside the tests by their project
/// reference, in the same configuration.
/// </summary>
internal static class LogAppendChild
{
    /// <summary>The built child's path.</summary>
    internal static string Executable()
    {
        var baseDirectory = AppContext.BaseDirectory;
        var separator = Path.DirectorySeparatorChar;
        var marker = $"{separator}Scribe.Core.Tests{separator}bin{separator}";
        var index = baseDirectory.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        Assert.True(index >= 0, "The tests do not run from their bin folder: " + baseDirectory);

        var testsFolder = baseDirectory[..index];
        var rest = baseDirectory[(index + marker.Length)..];
        var mapped = Path.Combine(testsFolder, "Scribe.LogAppendChild", "bin", rest, "Scribe.LogAppendChild.exe");
        if (File.Exists(mapped))
        {
            return mapped;
        }

        var configuration = rest.Split(separator, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
        var bin = Path.Combine(testsFolder, "Scribe.LogAppendChild", "bin", configuration);
        var found = Directory.Exists(bin)
            ? Directory.GetFiles(bin, "Scribe.LogAppendChild.exe", SearchOption.AllDirectories)
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .FirstOrDefault()
            : null;
        Assert.True(found is not null, "Scribe.LogAppendChild.exe was not built beside the tests: " + mapped);
        return found!;
    }
}
