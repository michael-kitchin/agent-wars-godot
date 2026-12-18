using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Text;
using System.Text.Json;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Movement;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Protocol;

/// <summary>Checks the size and depth limits of the codec against the largest legal messages.</summary>
/// <remarks>
/// <para>Purpose: A limit that is too low would cut off an honest client, and one that is too high would let a hostile line cost the host time. These tests tie both to the real messages.</para>
/// <para>When to use: Runs with the host tests, and logs through the shared logger, so it runs apart from other tests that do.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class MessageLimitTests : IDisposable
{
    /// <summary>The lines that were logged.</summary>
    private readonly ConcurrentQueue<string> _lines = new();

    /// <summary>Starts capturing the log.</summary>
    public MessageLimitTests() => GameLog.Configure(LogLevel.Trace, new Capture(_lines));

    /// <summary>Stops capturing the log.</summary>
    public void Dispose() => GameLog.Configure(LogLevel.Info, null);

    /// <summary>Counts the deepest nesting in a JSON text.</summary>
    /// <param name="json">The UTF-8 JSON.</param>
    private static int DepthOf(byte[] json)
    {
        var reader = new Utf8JsonReader(json, new JsonReaderOptions { MaxDepth = 4096 });
        int deepest = 0;
        while (reader.Read())
        {
            deepest = Math.Max(deepest, reader.CurrentDepth + 1);
        }

        return deepest;
    }

    /// <summary>The view of every side on the global map, with nothing hidden, fits one line and one depth.</summary>
    [Fact]
    public void TheLargestViewOfEverySideOnTheGlobalMapFitsInOneMebibyte()
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), "global");
        SeatList seats = SessionTestHarness.SeatsFor("HHHHHH");
        MatchState opening = new HostedMatch(map, seats, 1, new SeededRandomSources()).State;
        var match = new HostedMatch(map, opening with { Settings = opening.Settings with { FogOfWar = false } }, new SeededRandomSources());
        ImmutableArray<SeatStatus> statuses = [.. seats.Seats.Select(seat => new SeatStatus(seat.Id, seat.Kind, "Name", SeatPhase.Planning))];

        foreach (Seat seat in seats.Seats)
        {
            byte[] line = MessageCodec.Encode<HostMessage>(new SeatViewUpdate(match.ViewFor(seat.Id), statuses));

            Assert.True(line.Length < SocketLimits.MaxLineBytes, $"{line.Length} bytes");
            Assert.True(DepthOf(line) < MessageCodec.MaxDepth, $"depth {DepthOf(line)}");
            Assert.IsType<SeatViewUpdate>(MessageCodec.Decode<HostMessage>(line));
        }
    }

    /// <summary>An order set with two thousand moves, more than any side has units, fits one line and one depth.</summary>
    [Fact]
    public void ALargeOrderSetFitsInOneMebibyte()
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), "global");
        var match = new HostedMatch(map, SessionTestHarness.SeatsFor("HHAAAA"), 1, new SeededRandomSources());
        AgentWars.Core.Views.OwnUnit own = match.ViewFor(new SeatId(1)).Own.Units[0];
        var orders = new OrderSet { Moves = [.. Enumerable.Repeat(new UnitMove(own.Id, own.Cell), 2000)] };

        byte[] line = MessageCodec.Encode<ClientMessage>(new ReadyRequest(1, orders));

        Assert.True(line.Length < SocketLimits.MaxLineBytes, $"{line.Length} bytes");
        Assert.True(DepthOf(line) < MessageCodec.MaxDepth);
        Assert.IsType<ReadyRequest>(MessageCodec.Decode<ClientMessage>(line));
    }

    /// <summary>Nesting past the limit is refused as a bad message, and the log holds only the kind of failure.</summary>
    [Fact]
    public void TooDeepNestingIsRefusedAndTheLogNamesNoInput()
    {
        string hostile = "{\"kind\":\"unready\",\"turnNumber\":1,\"secret-marker-77\":" + new string('[', 5000);

        Assert.Throws<FormatException>(() => MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes(hostile)));

        Assert.DoesNotContain(_lines, line => line.Contains("secret-marker-77", StringComparison.Ordinal));
        Assert.Contains(_lines, line => line.Contains("not a valid message", StringComparison.Ordinal));
    }

    /// <summary>Wrong kinds, invalid UTF-8 and a truncated line are bad messages.</summary>
    /// <param name="line">The bytes, as hexadecimal text.</param>
    [Theory]
    [InlineData("7b226b696e64223a22756e7265616479222c227475726e4e756d626572223a22787878227d")]
    [InlineData("7b226b696e64223a22c328222c227475726e4e756d626572223a317d")]
    [InlineData("7b226b696e64223a22756e7265616479222c22")]
    [InlineData("ff")]
    [InlineData("")]
    public void BadBytesAreBadMessages(string line) =>
        Assert.Throws<FormatException>(() => MessageCodec.Decode<ClientMessage>(Convert.FromHexString(line)));

    /// <summary>A sink that keeps lines.</summary>
    /// <param name="lines">Where the lines go.</param>
    private sealed class Capture(ConcurrentQueue<string> lines) : ILogSink
    {
        /// <summary>Keeps one line.</summary>
        /// <param name="level">The level.</param>
        /// <param name="line">The line.</param>
        public void Write(LogLevel level, string line) => lines.Enqueue(line);
    }
}
