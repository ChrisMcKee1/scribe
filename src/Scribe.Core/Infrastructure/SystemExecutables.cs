namespace Scribe.Core.Infrastructure;

/// <summary>
/// Full paths to the Windows programs Scribe starts. A bare name such as <c>tar.exe</c> is looked up in the process's
/// current directory before System32, and a file dialog can move that directory to a folder someone else filled.
/// </summary>
public static class SystemExecutables
{
    public static string Tar { get; } = Path.Combine(Environment.SystemDirectory, "tar.exe");

    public static string CommandPrompt { get; } = Path.Combine(Environment.SystemDirectory, "cmd.exe");

    public static string Explorer { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");

    /// <summary>winget's own alias, or the first winget.exe in an absolute PATH folder; null when it is not installed.</summary>
    public static string? FindWinget() => FindWinget(
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WindowsApps", "winget.exe"),
        Environment.GetEnvironmentVariable("PATH"),
        File.Exists);

    internal static string? FindWinget(string alias, string? path, Func<string, bool> exists)
    {
        if (exists(alias))
        {
            return alias;
        }

        return (path ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(folder => folder.Trim('"'))
            .Where(Path.IsPathFullyQualified)
            .Select(folder => Path.Combine(folder, "winget.exe"))
            .FirstOrDefault(exists);
    }
}
