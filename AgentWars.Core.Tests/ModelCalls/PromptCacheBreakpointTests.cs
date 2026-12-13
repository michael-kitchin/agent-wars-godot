using System.Text.Json.Nodes;
using AgentWars.Core.ModelCalls;

namespace AgentWars.Core.Tests.ModelCalls;

/// <summary>Tests the cache mark and the joined opening messages.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's prompt cache breakpoint test.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PromptCacheBreakpointTests
{
    /// <summary>Makes a message.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: For every message of a test.</para>
    /// <para>Expected outcome: A new object with a role and a content.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static JsonObject Message(string role, string content) => new() { ["role"] = role, ["content"] = content };

    /// <summary>The breakpoint goes on the system message only, and the input is unchanged.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the google body case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A marked first message, plain others, and the input untouched.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBreakpointGoesOnTheSystemMessageOnly()
    {
        JsonObject[] messages = [Message("system", "rules"), Message("user", "lead"), Message("user", "live")];
        IReadOnlyList<JsonObject> marked = PromptCacheBreakpoint.ApplySystemBreakpoint(messages);
        Assert.Equal("text", (string?)marked[0]["content"]![0]!["type"]);
        Assert.Equal("rules", (string?)marked[0]["content"]![0]!["text"]);
        Assert.Equal("ephemeral", (string?)marked[0]["content"]![0]!["cache_control"]!["type"]);
        Assert.Equal("lead", (string?)marked[1]["content"]);
        Assert.Equal("live", (string?)marked[2]["content"]);
        Assert.Equal("rules", (string?)messages[0]["content"]);

        // A message that is already marked has no text content, so it is left alone.
        IReadOnlyList<JsonObject> again = PromptCacheBreakpoint.ApplySystemBreakpoint(marked);
        Assert.Same(marked, again);
    }

    /// <summary>Only anthropic and google models are marked.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the openai case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True for the two vendors only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyAnthropicAndGoogleModelsUseTheMark()
    {
        Assert.False(PromptCacheBreakpoint.UsesExplicitCache("openai/gpt"));
        Assert.True(PromptCacheBreakpoint.UsesExplicitCache("google/gemini"));
        Assert.True(PromptCacheBreakpoint.UsesExplicitCache("anthropic/claude"));
    }

    /// <summary>The error phrases are read as the reference does.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the rejection checks.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Cache matches case-sensitively, and the roles phrases ignore case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RejectionPhrasesAreMatched()
    {
        Assert.True(PromptCacheBreakpoint.IsCacheRejection("provider rejected cache_control"));
        Assert.False(PromptCacheBreakpoint.IsCacheRejection("bad schema"));
        Assert.False(PromptCacheBreakpoint.IsCacheRejection("CACHE_CONTROL"));
        Assert.True(PromptCacheBreakpoint.IsConsecutiveUserRejection("Roles must alternate"));
        Assert.True(PromptCacheBreakpoint.IsConsecutiveUserRejection("no two user messages allowed"));
        Assert.True(PromptCacheBreakpoint.IsConsecutiveUserRejection("User messages in a row"));
        Assert.True(PromptCacheBreakpoint.IsConsecutiveUserRejection("Consecutive User turns"));
        Assert.False(PromptCacheBreakpoint.IsConsecutiveUserRejection("bad schema"));
    }

    /// <summary>Two opening user messages are joined with a newline.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the join case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Three messages remain, and the input still has four.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoOpeningUserMessagesAreJoined()
    {
        JsonObject[] messages = [Message("system", "rules"), Message("user", "lead"), Message("user", "# Current Situation"), Message("assistant", "later")];
        IReadOnlyList<JsonObject> joined = PromptCacheBreakpoint.JoinOpeningUserMessages(messages);
        Assert.Equal(3, joined.Count);
        Assert.Equal("rules", (string?)joined[0]["content"]);
        Assert.Equal("lead\n# Current Situation", (string?)joined[1]["content"]);
        Assert.Equal("assistant", (string?)joined[2]["role"]);
        Assert.Equal(4, messages.Length);
        JsonObject[] short2 = [Message("system", "a"), Message("user", "b")];
        Assert.Same(short2, PromptCacheBreakpoint.JoinOpeningUserMessages(short2));
    }
}
