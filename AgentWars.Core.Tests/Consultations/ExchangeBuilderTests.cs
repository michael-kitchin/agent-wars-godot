using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Consultations;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Tests.Consultations;

/// <summary>Builds exchanges for the full-detail log from made-up requests and replies.</summary>
/// <remarks>
/// <para>Purpose: Proves the key is taken out of every decoded string, also of JSON inside a string, and that a failed call keeps no body.</para>
/// <para>When to use: Run it after a change to <see cref="ExchangeBuilder"/>.</para>
/// <para>Expected outcome: Each test passes. Only a made-up key is used.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExchangeBuilderTests
{
    private const string KeyText = "made+up/key-4477";

    private static readonly ApiKey Key = new(KeyText);

    private static ChatRequest Request(string content) => new()
    {
        Label = "test",
        Messages = [new JsonObject { ["role"] = "user", ["content"] = content }],
    };

    /// <summary>A key in a request, in a reply and in a tool call's arguments is replaced.</summary>
    /// <remarks>
    /// <para>Purpose: Proves plain and escaped forms in decoded strings, also inside JSON in a string, are redacted.</para>
    /// <para>When to use: Run it after a change to the builder.</para>
    /// <para>Expected outcome: Not withheld, the placeholder present, neither form of the key present.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheKeyIsTakenOutOfEveryString()
    {
        var completion = new ChatCompletion
        {
            Content = """{"note":"made\u002Bup/key-4477 and made+up/key-4477"}""",
            HasMessage = true,
            ToolCalls = [new ChatToolCall("call-1", "set_build_queue", """{"hex":"made\u002Bup/key-4477"}""")],
        };

        ModelExchange exchange = ExchangeBuilder.Make((new SeatId(2), Key), Request($"hold {KeyText}"), ChatResult.Success(completion), TimeSpan.FromSeconds(1));

        Assert.False(exchange.Withheld);
        Assert.Contains(ApiKey.Placeholder, exchange.Request, StringComparison.Ordinal);
        Assert.Contains(ApiKey.Placeholder, exchange.Reply, StringComparison.Ordinal);
        Assert.DoesNotContain(KeyText, exchange.Request + exchange.Reply, StringComparison.Ordinal);
        Assert.DoesNotContain("made\\u002Bup", exchange.Request + exchange.Reply, StringComparison.Ordinal);
    }

    /// <summary>A failed call keeps its status and no body.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the provider's words are not kept.</para>
    /// <para>When to use: Run it after a change to the builder.</para>
    /// <para>Expected outcome: The status 401 and no reply.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFailedCallKeepsOnlyItsStatus()
    {
        ModelExchange exchange = ExchangeBuilder.Make((new SeatId(2), Key), Request("hello"), ChatResult.Failure($"{KeyText} refused for ACCOUNT-31", 401), TimeSpan.FromSeconds(1));

        Assert.Equal(401, exchange.HttpStatus);
        Assert.Null(exchange.Reply);
        Assert.DoesNotContain("ACCOUNT-31", exchange.Request, StringComparison.Ordinal);
    }
}
