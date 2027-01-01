using Scribe.Core.Infrastructure;

namespace Scribe.Core.Tests;

public sealed class SystemExecutablesTests
{
    private const string Alias = @"C:\Users\someone\AppData\Local\Microsoft\WindowsApps\winget.exe";

    [Fact]
    public void Windows_programs_are_started_by_their_full_path()
    {
        foreach (var path in new[] { SystemExecutables.Tar, SystemExecutables.CommandPrompt, SystemExecutables.Explorer })
        {
            Assert.True(Path.IsPathFullyQualified(path));
            Assert.True(File.Exists(path), path);
        }
    }

    [Fact]
    public void Winget_is_never_found_through_a_relative_PATH_entry()
    {
        const string path = @".;tools;""C:\Program Files\Tools"";C:\Other";

        Assert.Equal(Alias, SystemExecutables.FindWinget(Alias, path, _ => true));
        Assert.Equal(
            @"C:\Program Files\Tools\winget.exe",
            SystemExecutables.FindWinget(Alias, path, file => file != Alias));
        Assert.Null(SystemExecutables.FindWinget(Alias, ".;tools", file => file != Alias));
        Assert.Null(SystemExecutables.FindWinget(Alias, null, _ => false));
    }

    [Fact]
    public void Product_code_starts_no_Windows_program_by_a_bare_name()
    {
        var root = RepositoryRoot();
        var bare = new System.Text.RegularExpressions.Regex(
            "(?:ProcessStartInfo\\(|FileName = |RunAsync\\()\"(?:tar|cmd|winget|explorer|powershell)(?:\\.exe)?\"");

        Assert.DoesNotContain(
            Directory.EnumerateFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
                .Where(file => !file.Contains(@"\obj\") && !file.Contains(@"\bin\")),
            file => bare.IsMatch(File.ReadAllText(file)));
    }

    private static string RepositoryRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Scribe.slnx")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("The repository was not found.");
    }
}
