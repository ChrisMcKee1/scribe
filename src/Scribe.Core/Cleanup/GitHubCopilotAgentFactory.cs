namespace Scribe.Core.Cleanup;

/// <summary>
/// Builds the cleanup agent for the GitHub Copilot provider through the typed SDK surface.
/// </summary>
/// <remarks>
/// <para>
/// A class of its own, referenced only from <c>TextCleanupService.InitGitHubCopilotAsync</c>, so the
/// Copilot assemblies still load only for a user who selects this provider: the CLR resolves a type
/// the first time code that names it is compiled, and nothing on the startup path names this class.
/// </para>
/// <para>
/// The session configuration replaces the runtime's system prompt with the instructions, offers no tools
/// and has no permission handler, so nothing in the Copilot runtime's coding-agent toolset is offered or
/// approved (see <see cref="BuildSessionConfig"/>). <c>Model</c> is forwarded into the create-session
/// request; a blank model stays null and leaves the choice to the CLI.
/// </para>
/// <para>
/// <see cref="GitHubCopilotCleanupAgent"/> runs it rather than Agent Framework's agent, so the
/// session's creation and its send are each handed over through the library vocabulary's admission
/// point (contract 2.10). The agent never owns the client: the client is released with the service,
/// and an owning agent would dispose it every time a setting changed. Every agent receives that
/// same client's lifetime owner, whose closed admission prevents a late cleanup from restarting it.
/// </para>
/// </remarks>
internal static class GitHubCopilotAgentFactory
{
    /// <summary>A fresh configuration per call, so no two agents share a mutable instance.</summary>
    /// <remarks>
    /// A cleanup is a rewrite, not a coding task, so the session gets no tools and Scribe's instructions in place of
    /// the command-line tool's system prompt. Agent Framework's overload appended to that prompt and left every tool
    /// available, and in December 2026 each cleanup request then carried 111,000 to 176,000 input tokens, which Claude
    /// Sonnet 5.5 refused outright ("static system messages and tool definitions exceed this model's context budget").
    /// The blind judge runs this way too. Its other switches (custom instructions, configuration discovery, skills,
    /// the session store) are left alone: the pinned SDK sends them in a separate options.update request after the
    /// session is created, which this agent's admission point does not hand over on its own.
    /// </remarks>
    internal static GitHub.Copilot.SessionConfig BuildSessionConfig(string instructions, string? model) => new()
    {
        Model = string.IsNullOrWhiteSpace(model) ? null : model.Trim(),
        SystemMessage = new GitHub.Copilot.SystemMessageConfig
        {
            Mode = GitHub.Copilot.SystemMessageMode.Replace,
            Content = instructions,
        },
        AvailableTools = [],

        // Scripts in a repository's .github/hooks must never run for a dictation.
        EnableFileHooks = false,
    };

    /// <summary>An agent over the shared client, which the service keeps and releases.</summary>
    internal static Microsoft.Agents.AI.AIAgent Create(
        GitHub.Copilot.CopilotClient client,
        GitHubCopilotClientLifetime owner,
        string instructions,
        string? model,
        string name,
        Microsoft.Extensions.Logging.ILogger? logger = null) =>
        new GitHubCopilotCleanupAgent(client, owner, BuildSessionConfig(instructions, model), name, logger);
}
