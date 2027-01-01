using System.Text;

namespace Scribe.Core.Cleanup;

/// <summary>
/// Removes characters from a model's answer that act on the app they are typed into instead of showing as text. Scribe
/// types the answer into whatever has focus, so an escape sequence, a Ctrl+O or a Ctrl+C code would run in a terminal, and
/// a direction override can make a command read as something else.
/// </summary>
internal static class ModelTextFilter
{
    /// <summary>
    /// <paramref name="value"/> without control characters or direction overrides. Tabs and line breaks stay, and the
    /// Unicode line separators become ordinary line breaks, so the target's line-break handling sees them. Returns the
    /// same instance when there is nothing to change.
    /// </summary>
    public static string Clean(string value)
    {
        var first = IndexOfUnsafe(value);
        if (first < 0)
        {
            return value;
        }

        var builder = new StringBuilder(value.Length);
        builder.Append(value, 0, first);
        foreach (var ch in value.AsSpan(first))
        {
            if (IsLineSeparator(ch))
            {
                builder.Append('\n');
            }
            else if (!IsRemoved(ch))
            {
                builder.Append(ch);
            }
        }

        return builder.ToString();
    }

    private static int IndexOfUnsafe(string value)
    {
        for (var i = 0; i < value.Length; i++)
        {
            if (IsLineSeparator(value[i]) || IsRemoved(value[i]))
            {
                return i;
            }
        }

        return -1;
    }

    private static bool IsLineSeparator(char ch) => ch is '\u0085' or '\u2028' or '\u2029';

    private static bool IsRemoved(char ch) =>
        (char.IsControl(ch) && ch is not ('\t' or '\n' or '\r')) ||
        ch is (>= '\u202A' and <= '\u202E') or (>= '\u2066' and <= '\u2069');
}
