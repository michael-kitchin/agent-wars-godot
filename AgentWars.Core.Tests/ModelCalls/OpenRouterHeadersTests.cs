using AgentWars.Core.ModelCalls;

namespace AgentWars.Core.Tests.ModelCalls;

/// <summary>Tests the header lists.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's attribution header test.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OpenRouterHeadersTests
{
    /// <summary>A made-up key. It is fake and only for tests.</summary>
    /// <remarks>
    /// <para>Purpose: The authorization header needs a key.</para>
    /// <para>When to use: In every test of this class.</para>
    /// <para>Expected outcome: Never a real key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ApiKey Key = new("test-openrouter-key");

    /// <summary>A chat request keeps the JSON headers and adds the app names.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the chat headers case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The six headers in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ChatHeadersAreTheSixOfTheReference()
    {
        Assert.Equal(
        [
            "Content-Type=application/json",
            "Authorization=Bearer test-openrouter-key",
            "Accept-Encoding=gzip, deflate, br, identity",
            "HTTP-Referer=https://github.com/michael-kitchin/agent-wars",
            "X-OpenRouter-Title=Agent Wars",
            "X-OpenRouter-Categories=game",
        ],
        OpenRouterHeaders.Chat(Key).Select(h => $"{h.Key}={h.Value}"));
    }

    /// <summary>A model list request sends only the key and the app names.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the models headers case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Four headers, with no content type or encoding.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ModelHeadersHaveNoContentTypeOrEncoding()
    {
        string[] names = [.. OpenRouterHeaders.Models(Key).Select(h => h.Key)];
        Assert.Equal(["Authorization", "HTTP-Referer", "X-OpenRouter-Title", "X-OpenRouter-Categories"], names);
    }
}
