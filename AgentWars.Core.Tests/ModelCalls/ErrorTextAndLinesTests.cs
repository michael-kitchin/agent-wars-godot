using System.Text.Json;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.ModelCalls;

/// <summary>Tests the error texts and the lines about failed attempts.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's credit-limit and attempt-message tests, and the table of error texts.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ErrorTextAndLinesTests
{
    /// <summary>A made-up key. It is fake and only for tests.</summary>
    /// <remarks>
    /// <para>Purpose: The formatter redacts with a key.</para>
    /// <para>When to use: In every formatting test.</para>
    /// <para>Expected outcome: Never a real key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ApiKey Key = new("test-key-not-real");

    /// <summary>Builds an error body with a message.</summary>
    /// <remarks>
    /// <para>Purpose: Has the shape of an OpenRouter error.</para>
    /// <para>When to use: For a case that has only a message.</para>
    /// <para>Expected outcome: JSON text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static string Body(string message) => JsonSerializer.Serialize(new { error = new { message } });

    /// <summary>Formats with fresh limits.</summary>
    /// <remarks>
    /// <para>Purpose: Most cases do not look at the limits.</para>
    /// <para>When to use: For every case of the table.</para>
    /// <para>Expected outcome: The text for a player.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static string Format(int status, string body, KeyLimits? limits = null) =>
        OpenRouterErrorText.Format(status, body, Key, limits ?? new KeyLimits(new SettableTimeProvider()));

    /// <summary>A can-only-afford message gives its size.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the parser test.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 7896.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AffordableSizeIsReadFromTheMessage()
    {
        string body = Body("This request requires more credits, or fewer max_tokens. You requested up to 8192 tokens, but can only afford 7896. To increase, visit https://openrouter.ai/settings/credits");
        Assert.Equal(7896, OpenRouterErrorText.AffordableTokens(body));
        Assert.Null(OpenRouterErrorText.AffordableTokens(Body("nothing here")));
        Assert.Null(OpenRouterErrorText.AffordableTokens("not json"));
    }

    /// <summary>A reducible 402 is a credit limit and does not mark the key empty.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the classification test.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The credit-limit text, and no empty note.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void Reducible402DoesNotMarkTheKeyEmpty()
    {
        var limits = new KeyLimits(new SettableTimeProvider());
        string text = Format(402, Body("You requested up to 8192 tokens, but can only afford 7896."), limits);
        Assert.StartsWith("OpenRouter credit limit: ", text, StringComparison.Ordinal);
        Assert.Contains("can only afford 7896", text, StringComparison.Ordinal);
        Assert.False(limits.IsOutOfCredits);
    }

    /// <summary>Insufficient credits gives the fixed text and the note.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the latch test's formatting half.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The fixed text, and the key is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InsufficientCreditsMarksTheKeyEmpty()
    {
        var limits = new KeyLimits(new SettableTimeProvider());
        string text = Format(402, Body("Insufficient Credits. Add more using https://openrouter.ai/settings/credits"), limits);
        Assert.Equal(OpenRouterErrorText.InsufficientCredits, text);
        Assert.True(limits.IsOutOfCredits);
    }

    /// <summary>The table of error texts.</summary>
    /// <remarks>
    /// <para>Purpose: Checks each case of the table.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The text of each row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachCaseOfTheTableHasItsText()
    {
        Assert.Equal("Invalid API key", Format(401, Body("x")));
        Assert.Equal("OpenRouter prompt limit exceeded: Prompt tokens limit exceeded: 9 > 8", Format(402, Body("Prompt tokens limit exceeded: 9 > 8")));
        Assert.Equal("OpenRouter credit limit reached. Add credits at https://openrouter.ai or reduce max completion tokens.", Format(402, "{}"));
        Assert.Equal("API error: boom", Format(500, Body("boom")));
        Assert.Equal("API error: 503", Format(503, "<html>"));
        Assert.Equal("API error: 400", Format(400, "[1,2]"));
        Assert.Equal("API error: 400", Format(400, JsonSerializer.Serialize(new { error = new { message = 5 } })));
    }

    /// <summary>The provider's own message is kept, and cut to 300 characters.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the raw-message test and checks the cut.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The tool_choice text, and a clipped long one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ProviderDetailIsKeptAndClipped()
    {
        string inner = JsonSerializer.Serialize(new { message = "tool_choice: type \"any\" are not supported for this model." });
        string body = JsonSerializer.Serialize(new { error = new { message = "Provider returned error", code = 400, metadata = new { raw = inner } } });
        Assert.Equal("API error: Provider returned error: tool_choice: type \"any\" are not supported for this model.", Format(400, body));

        string longBody = JsonSerializer.Serialize(new { error = new { message = "Provider returned error", metadata = new { raw = new string('x', 400) } } });
        string clipped = Format(400, longBody);
        Assert.EndsWith(new string('x', 300) + "…", clipped, StringComparison.Ordinal);

        string same = JsonSerializer.Serialize(new { error = new { message = "same", metadata = new { raw = "same" } } });
        Assert.Equal("API error: same", Format(400, same));
    }

    /// <summary>A key that the server repeats is redacted before the cut.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the redaction.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No text holds the key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARepeatedKeyIsRedacted()
    {
        string body = JsonSerializer.Serialize(new { error = new { message = "bad key test-key-not-real", metadata = new { raw = "also test-key-not-real" } } });
        Assert.DoesNotContain("test-key-not-real", Format(400, body), StringComparison.Ordinal);
        Assert.DoesNotContain("test-key-not-real", Format(402, body), StringComparison.Ordinal);
    }

    /// <summary>A timeout line never says retry.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first attempt-message test.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The line ends with Not retried.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATimeoutIsNotDescribedAsARetry()
    {
        string line = ModelCallLines.Failure(ModelCallOutcome.Timeout, 1, 2, willRetry: true, timeout: TimeSpan.FromSeconds(180));
        Assert.Equal("Model call timed out after 180s (attempt 1 of 2). Not retried.", line);
    }

    /// <summary>A network error that will be sent again says so.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second attempt-message test and the other endings.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The wording of each cause.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachCauseHasItsEnding()
    {
        Assert.Equal("Model call network error (attempt 1 of 2). Retrying...", ModelCallLines.Failure(ModelCallOutcome.Network, 1, 2, true));
        Assert.Equal("Model call network error (attempt 2 of 2). No retries left.", ModelCallLines.Failure(ModelCallOutcome.Network, 2, 2, false));
        Assert.Equal("Model call failed with HTTP 408 (attempt 1 of 2). Retrying...", ModelCallLines.Failure(ModelCallOutcome.Http, 1, 2, true, httpStatus: 408));
        Assert.Equal("Model call failed with HTTP 500 (attempt 1 of 2). Not retried.", ModelCallLines.Failure(ModelCallOutcome.Http, 1, 2, false, httpStatus: 500));
        Assert.Equal("Model call failed with HTTP 503 (attempt 2 of 2). No retries left.", ModelCallLines.Failure(ModelCallOutcome.Http, 2, 2, false, httpStatus: 503));
        Assert.Equal("Model response stream stalled (attempt 1 of 2). Not retried.", ModelCallLines.Failure(ModelCallOutcome.StreamStall, 1, 2, true));
        Assert.Equal("OpenRouter credit headroom: retrying with max_tokens=7896.", ModelCallLines.CreditHeadroom(7896));
    }
}
