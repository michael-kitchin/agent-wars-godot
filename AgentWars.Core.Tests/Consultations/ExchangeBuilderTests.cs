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
    /// <summary>A made-up key for these tests only. JSON writes its plus sign as an escape.</summary>
    private const string KeyText = "made+up/key-4477";

    /// <summary>The made-up key.</summary>
    private static readonly ApiKey Key = new(KeyText);

    /// <summary>Makes a request with one message.</summary>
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

    /// <summary>Arguments that name a member twice, and cut arguments, are kept as plain text.</summary>
    /// <remarks>
    /// <para>Purpose: Proves what a model writes can never fail the call through its record, and that the key is still taken out.</para>
    /// <para>When to use: Run it after a change to the builder.</para>
    /// <para>Expected outcome: No exception, nothing withheld, and neither form of the key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The arguments of the tool call.</param>
    [Theory]
    [InlineData("""{"hex":"a","hex":"made+up/key-4477"}""")]
    [InlineData("""{"hex":"a","hex":"made\u002Bup/key-4477"}""")]
    [InlineData("""{"hex":"made\u002Bup/key-4477""")]
    public void ArgumentsThatAreNoPlainObjectAreKeptWithoutTheKey(string arguments)
    {
        var completion = new ChatCompletion { Content = "ok", HasMessage = true, ToolCalls = [new ChatToolCall("call-1", "set_build_queue", arguments)] };

        ModelExchange exchange = ExchangeBuilder.Make((new SeatId(2), Key), Request("hello"), ChatResult.Success(completion), TimeSpan.FromSeconds(1));

        Assert.False(exchange.Withheld);
        Assert.Contains(ApiKey.Placeholder, exchange.Reply, StringComparison.Ordinal);
        Assert.DoesNotContain(KeyText, exchange.Reply, StringComparison.Ordinal);
        Assert.DoesNotContain("u002Bup/key", exchange.Reply, StringComparison.Ordinal);
    }

    /// <summary>Arguments without a key stay as the model wrote them.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the record holds the model's own text, with its spaces and its numbers.</para>
    /// <para>When to use: Run it after a change to the builder.</para>
    /// <para>Expected outcome: The same text, read back from the reply.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArgumentsWithoutAKeyAreNotRewritten()
    {
        const string Arguments = """{ "hex": "a",  "count": 1.0 }""";
        var completion = new ChatCompletion { Content = "ok", HasMessage = true, ToolCalls = [new ChatToolCall("call-1", "set_build_queue", Arguments)] };

        ModelExchange exchange = ExchangeBuilder.Make((new SeatId(2), Key), Request("hello"), ChatResult.Success(completion), TimeSpan.FromSeconds(1));

        using var reply = System.Text.Json.JsonDocument.Parse(exchange.Reply!);
        Assert.Contains(Strings(reply.RootElement), text => text == Arguments);
    }

    /// <summary>Lists every string in a JSON value, at any depth.</summary>
    private static IEnumerable<string?> Strings(System.Text.Json.JsonElement element) => element.ValueKind switch
    {
        System.Text.Json.JsonValueKind.String => [element.GetString()],
        System.Text.Json.JsonValueKind.Object => element.EnumerateObject().SelectMany(member => Strings(member.Value)),
        System.Text.Json.JsonValueKind.Array => element.EnumerateArray().SelectMany(Strings),
        _ => [],
    };

    /// <summary>A key typed into the model or effort box does not reach the summary.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the one setting that a person types next to the key cannot carry it into the file.</para>
    /// <para>When to use: Run it after a change to the summary.</para>
    /// <para>Expected outcome: The placeholder in place of the key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKeyInTheModelBoxIsNotInTheSummary()
    {
        var model = new SeatModel(Key, KeyText, KeyText, ProviderSort.Throughput);
        var place = new ConsultPlace(1, null, 0);
        var logged = new LoggedModelCalls(new NoCalls(), null, (new SeatId(2), place), TimeProvider.System);

        ConsultSummary summary = ConsultSummaries.Make(new SeatId(2), ConsultKind.Orders, place, model, logged, new ConsultEnd("Done", null, TimeSpan.Zero));

        Assert.DoesNotContain(KeyText, summary.ToString(), StringComparison.Ordinal);
        Assert.Equal(ApiKey.Placeholder, summary.Model.ModelId);
    }

    /// <summary>Model calls that fail the test when one is made.</summary>
    private sealed class NoCalls : IModelCalls
    {
        /// <summary>Fails, because no test here asks for a model's facts.</summary>
        public ModelFacts FactsOf(SeatModel model) => throw new InvalidOperationException("No facts are expected.");

        /// <summary>Fails, because no test here sends a request.</summary>
        public Task<ChatResult> SendAsync(SeatModel model, ChatRequest request, CancellationToken cancellationToken) => throw new InvalidOperationException("No call is expected.");
    }
}
