using System.Text;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Geometry;
using AgentWars.Core.Memories;
using AgentWars.Core.Production;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Plays one match twice, with only seat 3's hidden things changed, and requires that seats 1 and 2 receive exactly the same text.</summary>
/// <remarks>
/// <para>Purpose: The rules of the hidden state check find only what somebody listed. This finds a leak in a field that nobody thought of, because any field that depends on a hidden fact differs between the two runs.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: The two runs deliver the same messages to seats 1 and 2 until the view of the second turn has arrived.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map that the matches are played on.</param>
public sealed class HiddenStateDifferenceTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Gets the ways to run the quiet first turn.</summary>
    /// <remarks>
    /// <para>Purpose: Fog on and off, in process and over sockets.</para>
    /// <para>When to use: As data of the test.</para>
    /// <para>Expected outcome: Four rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TheoryData<bool, bool> Runs => new() { { true, false }, { true, true }, { false, false }, { false, true } };

    /// <summary>Changes only what belongs to seat 3, in the state that the second run starts from.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the second run everything that seat 3 alone may know: its credits, a message draft, a doctrine, a memory entry and, with fog on, one more unit on its own hex with a standing order, and stored points of its home hex. With fog off the unit is public, so it, the queue and the standing order are left out, as the doc says which of seat 3's things stay hidden.</para>
    /// <para>When to use: In the preparation of the second run.</para>
    /// <para>Expected outcome: The state with those changes, and no unit of seat 3 on a hex where it could fight.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The opening state.</param>
    /// <param name="fogOn">Whether fog of war is on.</param>
    internal static MatchState ChangeSeatThree(MatchState state, bool fogOn)
    {
        MatchState changed = state.WithSeat(new SeatId(3), seat => seat with
        {
            Credits = seat.Credits + 987_654,
            Doctrine = new SeatDoctrine(DoctrineChoice.Aggressive, Doctrine.Aggressive),
            Memory = seat.Memory with { Entries = [new MemoryEntry("seat_three_note", "THEMEMORYOFTHREE", MemoryTier.Persistent, 1)] },
        });
        changed = changed with { Diplomacy = changed.Diplomacy with { Drafts = [new MessageDraft(new SeatId(3), new SeatId(1), "THEDRAFTOFTHREE")] } };
        if (fogOn)
        {
            HexCell home = state.Units.First(unit => unit.Owner == Owner.Of(new SeatId(3))).Cell;
            changed = BattleScenes.With(changed, home, 3, UnitType.Infantry);
            MatchUnit extra = changed.Units[^1];
            changed = changed with
            {
                Production = changed.Production.SetItem(home, (changed.Production.GetValueOrDefault(home) ?? new HexProduction([], 0, null)) with { StoredPoints = 4321 }),
                StandingOrders = changed.StandingOrders.SetItem(extra.Id, new StandingOrder
                {
                    Unit = extra.Id,
                    Owner = extra.Owner,
                    Type = StandingOrderType.Defend,
                    Status = StandingOrderStatus.Holding,
                    Origin = extra.Cell,
                    CreatedTurn = 1,
                    Target = extra.Cell,
                    TargetUnit = null,
                    MaxDistance = null,
                    AvoidsEnemies = false,
                    Waypoints = [],
                    WaypointIndex = 0,
                    TurnEnds = [],
                    TurnsRemaining = 0,
                    NextMove = null,
                }),
            };
        }

        return changed;
    }

    private async Task<string[][]> PlayAsync(bool changed, bool fogOn, bool overSockets)
    {
        MatchState Prepare(MatchState opening)
        {
            MatchState state = opening with { Settings = opening.Settings with { FogOfWar = fogOn } };
            return changed ? ChangeSeatThree(state, fogOn) : state;
        }

        await using var harness = new SessionTestHarness(maps.Map, "HHH", turnLimit: 3, prepare: Prepare, topology: overSockets ? new SocketTopology() : null);
        TestClient three = await harness.ConnectSeatedClientAsync(3);
        await three.WaitForViewAsync(update => update.View.TurnNumber == 1);
        TestClient one = await harness.ConnectSeatedClientAsync(1);
        await one.WaitForViewAsync(update => update.View.TurnNumber == 1 && update.Seats.Count(status => status.Phase != SeatPhase.Vacant) == 2);
        TestClient two = await harness.ConnectSeatedClientAsync(2);
        await two.WaitForViewAsync(update => update.View.TurnNumber == 1 && update.Seats.All(status => status.Phase != SeatPhase.Vacant));
        await one.WaitForViewAsync(update => update.View.TurnNumber == 1 && update.Seats.All(status => status.Phase != SeatPhase.Vacant));
        await three.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await one.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 3) == SeatPhase.Ready);
        await two.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 3) == SeatPhase.Ready);
        await one.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await two.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Ready);
        await two.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await one.WaitForViewAsync(update => update.View.TurnNumber == 2);
        await two.WaitForViewAsync(update => update.View.TurnNumber == 2);
        return [UntilSecondTurn(one), UntilSecondTurn(two), UntilSecondTurn(three)];
    }

    /// <summary>Encodes what a client received up to the first view of the second turn.</summary>
    /// <remarks>
    /// <para>Purpose: Cuts the record where the plan says to stop.</para>
    /// <para>When to use: By <see cref="PlayAsync"/>.</para>
    /// <para>Expected outcome: The encoded messages, the view of turn 2 included.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    private static string[] UntilSecondTurn(TestClient client)
    {
        HostMessage[] received = [.. client.Received];
        int stop = Array.FindIndex(received, message => message is SeatViewUpdate { View.TurnNumber: 2 });
        return [.. received.Take(stop + 1).Select(message => Encoding.UTF8.GetString(MessageCodec.Encode(message)))];
    }

    /// <summary>Compares two records of messages and names the first difference.</summary>
    /// <remarks>
    /// <para>Purpose: Reports where a hidden fact reached a client.</para>
    /// <para>When to use: After both runs.</para>
    /// <para>Expected outcome: Null when the records are the same, otherwise the number of the message and the place where its text first differs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="first">The messages of the first run.</param>
    /// <param name="second">The messages of the second run.</param>
    internal static string? FirstDifference(string[] first, string[] second)
    {
        for (int index = 0; index < Math.Max(first.Length, second.Length); index++)
        {
            string left = index < first.Length ? first[index] : "(no message)";
            string right = index < second.Length ? second[index] : "(no message)";
            if (string.Equals(left, right, StringComparison.Ordinal))
            {
                continue;
            }

            int at = 0;
            while (at < left.Length && at < right.Length && left[at] == right[at])
            {
                at++;
            }

            return $"Message {index + 1} differs at column {at + 1}: `{left[Math.Max(0, at - 60)..Math.Min(left.Length, at + 60)]}` against `{right[Math.Max(0, at - 60)..Math.Min(right.Length, at + 60)]}`";
        }

        return null;
    }

    /// <summary>Seats 1 and 2 receive the same text whatever seat 3 hides.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that nothing that depends on seat 3's credits, draft, doctrine or unseen unit reaches another human.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: No difference for either seat, and a difference for seat 3, which proves that the change took effect.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fogOn">Whether fog is on.</param>
    /// <param name="overSockets">Whether the clients connect over sockets.</param>
    [Theory]
    [MemberData(nameof(Runs))]
    public async Task AQuietFirstTurnIsTheSameWhateverSeatThreeHides(bool fogOn, bool overSockets)
    {
        string[][] plain = await PlayAsync(false, fogOn, overSockets);
        string[][] other = await PlayAsync(true, fogOn, overSockets);

        Assert.Null(FirstDifference(plain[0], other[0]));
        Assert.Null(FirstDifference(plain[1], other[1]));
        Assert.NotNull(FirstDifference(plain[2], other[2]));
    }

    /// <summary>The comparison names a field that carries a hidden value.</summary>
    /// <remarks>
    /// <para>Purpose: A comparison that cannot fail proves nothing.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: One more field with seat 3's credits, put into a copy of a message, is found at the right message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheComparisonNamesAnExtraField()
    {
        string[] plain = ["""{"kind":"seatView","turn":1}""", """{"kind":"seatView","turn":2}"""];
        string[] leaking = ["""{"kind":"seatView","turn":1}""", """{"kind":"seatView","turn":2,"treasury":7300003}"""];

        string? difference = FirstDifference(plain, leaking);

        Assert.NotNull(difference);
        Assert.StartsWith("Message 2 differs", difference, StringComparison.Ordinal);
        Assert.Contains("treasury", difference, StringComparison.Ordinal);
    }
}
