using System.Reflection;
using System.Text;
using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Commanders;
using AgentWars.Host.Protocol;
using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Keys;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Commanders;

/// <summary>Checks that a commander's key goes only where it must.</summary>
/// <remarks>
/// <para>Purpose: The key reaches the server as a bearer token and nowhere else: not a log line, not an error text, not a byte of the match file, and not a message that the client gets.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: A turn played while the server refuses with a text that repeats the key leaves the key in none of them, and no type of the protocol can hold a key or a setup.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class KeyNeverLeaksTests(MapFixture maps) : IClassFixture<MapFixture>, IDisposable
{
    /// <summary>A made-up key. It is fake and only for tests.</summary>
    /// <remarks>
    /// <para>Purpose: The text that must appear nowhere but in the request's header.</para>
    /// <para>When to use: In every test of this class.</para>
    /// <para>Expected outcome: Never a real key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string FakeKey = "test-key-not-real-leak";

    /// <summary>The captured log.</summary>
    /// <remarks>
    /// <para>Purpose: The test reads it for the key.</para>
    /// <para>When to use: In the tests below.</para>
    /// <para>Expected outcome: Holds the lines at the finest level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly KeyLogSink _sink = CaptureAll();

    /// <summary>Starts the capture.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the sink and sets the logger to the finest level.</para>
    /// <para>When to use: By the field initializer.</para>
    /// <para>Expected outcome: The sink that the logger writes to.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static KeyLogSink CaptureAll()
    {
        var sink = new KeyLogSink();
        GameLog.Configure(LogLevel.Trace, sink);
        return sink;
    }

    /// <summary>Ends the capture.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the logger back.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: The log is back at its default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    /// <summary>Plays a turn against a server that repeats the key.</summary>
    /// <remarks>
    /// <para>Purpose: The server answers every call with an error whose text holds the key, so any copy of the text would carry it.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The key is in no log line, no byte of the match file and no encoded message of the host.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheKeyIsInNoLogNoFileAndNoMessageToTheClient()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        using var folder = new TemporaryFolder();
        await using var server = new ScriptedModelServer();
        for (int index = 0; index < 40; index++)
        {
            server.Enqueue(ScriptedReply.Text(index % 2 == 0 ? 401 : 500, $"{{\"error\":{{\"message\":\"Bad key {FakeKey}\"}}}}"));
        }

        using var shelf = new ModelShelf(server.Address);
        var setup = new CommanderSetup(new ApiKey(FakeKey), "scripted/one", null, ProviderSort.Throughput);
        var request = new LocalMatchRequest([new SeatRequest(SeatKind.Human), new SeatRequest(SeatKind.Ai)], 1, folder.Path) { Commanders = [null, setup], Models = shelf };
        List<byte[]> encoded = [];
        await using (LocalMatch match = await LocalMatch.StartAsync(request, maps.Map, token))
        {
            await match.Client.SendAsync(new ClaimSeatRequest(new SeatId(1)), token);
            await match.Client.SendAsync(new ReadyRequest(1, OrderSet.Empty), token);
            await shelf.RefreshAsync(new ApiKey(FakeKey), token);
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
            limit.CancelAfter(TimeSpan.FromMinutes(5));
            while (await match.Client.ReceiveAsync(limit.Token) is { } message)
            {
                encoded.Add(MessageCodec.Encode(message));
                if (message is SeatViewUpdate { View.TurnNumber: 2 })
                {
                    break;
                }
            }
        }

        Assert.Contains(server.Requests, call => call.Path.EndsWith("chat/completions", StringComparison.Ordinal));
        Assert.All(_sink.Lines, line => Assert.DoesNotContain(FakeKey, line, StringComparison.Ordinal));
        Assert.All(encoded, bytes => Assert.DoesNotContain(FakeKey, Encoding.UTF8.GetString(bytes), StringComparison.Ordinal));
        string file = Assert.Single(Directory.GetFiles(folder.Path, "*.sqlite"));
        Assert.DoesNotContain(FakeKey, Encoding.Latin1.GetString(await File.ReadAllBytesAsync(file, token)), StringComparison.Ordinal);
    }

    /// <summary>Checks that no message of the protocol can hold a key.</summary>
    /// <remarks>
    /// <para>Purpose: A message that could hold a key or a setup could one day carry it to a client.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Walking every type reachable from the two message families finds no key and no setup.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoTypeReachableFromAMessageHoldsAKeyOrASetup()
    {
        HashSet<Type> seen = [];
        Stack<Type> pending = new(typeof(ClientMessage).Assembly.GetTypes().Where(type => typeof(ClientMessage).IsAssignableFrom(type) || typeof(HostMessage).IsAssignableFrom(type)));
        while (pending.TryPop(out Type? type))
        {
            if (!seen.Add(type))
            {
                continue;
            }

            Assert.False(type == typeof(ApiKey) || type == typeof(CommanderSetup), $"A message reaches {type.Name}.");
            foreach (Type next in Members(type))
            {
                pending.Push(next);
            }
        }

        Assert.Contains(typeof(SeatViewUpdate), seen);
        Assert.True(seen.Count > 30, "The walk reached too few types to mean anything.");
    }

    /// <summary>Lists the types that a type's members mention.</summary>
    /// <remarks>
    /// <para>Purpose: The walk follows fields, properties, constructor parameters, generic arguments and element types, and stays inside the game's own assemblies.</para>
    /// <para>When to use: By <see cref="NoTypeReachableFromAMessageHoldsAKeyOrASetup"/>.</para>
    /// <para>Expected outcome: The types to visit next.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The type.</param>
    private static IEnumerable<Type> Members(Type type)
    {
        const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        if (type.HasElementType)
        {
            yield return type.GetElementType()!;
        }

        if (type.IsGenericType)
        {
            foreach (Type argument in type.GetGenericArguments())
            {
                yield return argument;
            }
        }

        if (type.Namespace?.StartsWith("AgentWars", StringComparison.Ordinal) != true)
        {
            yield break;
        }

        foreach (FieldInfo field in type.GetFields(All))
        {
            yield return field.FieldType;
        }

        foreach (PropertyInfo property in type.GetProperties(All))
        {
            yield return property.PropertyType;
        }

        foreach (ConstructorInfo constructor in type.GetConstructors(All))
        {
            foreach (ParameterInfo parameter in constructor.GetParameters())
            {
                yield return parameter.ParameterType;
            }
        }
    }
}
