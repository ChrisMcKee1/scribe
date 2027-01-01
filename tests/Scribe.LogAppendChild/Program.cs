// The headless child process the process tests start (no window, no input).
//
// The fixtures of BoundedChildProcessTests (DATA-IMPL-A-06):
//   fixture hold-stdout   prints "ready", then keeps both streams open doing nothing, for at most a minute
//   fixture flood-stderr  writes 4 MB to standard error, far past a pipe's buffer, then "done" to standard output
// And OllamaOwnedProcessTests' server with a child of its own:
//   ollama-fixture <role> <mapping> <ready event>
if (args is ["ollama-fixture", var role, var mapping, var readyEvent])
{
    return OllamaProcessFixture.Run(role, mapping, readyEvent);
}

if (args is ["fixture", var fixture])
{
    return Fixture.Run(fixture);
}

Console.Error.WriteLine("usage: fixture <name> | ollama-fixture <role> <mapping> <ready event>");
return 2;

internal static class Fixture
{
    // What flood-stderr writes, in characters: a pipe's buffer is a few kilobytes.
    internal const int FloodChars = 4 * 1024 * 1024;

    internal static int Run(string name)
    {
        switch (name)
        {
            case "hold-stdout":
                Console.WriteLine("ready");
                Console.Out.Flush();
                Thread.Sleep(TimeSpan.FromMinutes(1));
                return 0;
            case "flood-stderr":
                var chunk = new string('e', 4096);
                for (var written = 0; written < FloodChars; written += chunk.Length)
                {
                    Console.Error.Write(chunk);
                }

                Console.Error.Flush();
                Console.WriteLine("done");
                Console.Out.Flush();
                return 0;
            default:
                Console.Error.WriteLine("fixtures: hold-stdout, flood-stderr");
                return 2;
        }
    }
}
