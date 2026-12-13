using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Storage;

/// <summary>Tests that every member of the match state is stored.</summary>
/// <remarks>
/// <para>Purpose: Two tests work together. The first needs every member of the state, and of every type it holds, to vary across the sample states. The second needs every sample to survive a write and a read. A new member fails the first until a sample sets it, and then fails the second until a table or a config group stores it. Both run over every member, so neither needs a list that someone could forget to update.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StoredStateCoverageTests
{
    /// <summary>Members that cannot vary, each with the reason. Aim for an empty list.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a member be left out on purpose and never by accident.</para>
    /// <para>When to use: Add a line only with a reason that a reviewer can check.</para>
    /// <para>Expected outcome: Empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Dictionary<string, string> CannotVary = new(StringComparer.Ordinal);

    /// <summary>Every member varies across the samples.</summary>
    /// <remarks>
    /// <para>Purpose: A member that is the same in every sample would pass the round trip without proving it is stored.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Each member has two different values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryMemberVariesAcrossTheSamples()
    {
        Dictionary<string, HashSet<string>> values = new(StringComparer.Ordinal);
        foreach ((_, _, MatchState state) in StoredStates.All())
        {
            foreach (StateLeaf leaf in StateWalker.Walk(state))
            {
                if (!values.TryGetValue(leaf.Member, out HashSet<string>? seen))
                {
                    values[leaf.Member] = seen = new HashSet<string>(StringComparer.Ordinal);
                }

                seen.Add(leaf.Text);
            }
        }

        string[] fixedMembers = [.. values.Where(pair => pair.Value.Count < 2 && !CannotVary.ContainsKey(pair.Key)).Select(pair => pair.Key).Order(StringComparer.Ordinal)];
        Assert.True(
            fixedMembers.Length == 0,
            "These members have one value in every sample. Give each a value in StoredStates, and store it in a table or a config group: " + string.Join(", ", fixedMembers));
        Assert.Contains("StandingOrder.WaypointIndex", values.Keys);
        Assert.Contains("HireOrder.ReservedCredits", values.Keys);
        Assert.Contains("TurnReport.Refunded", values.Keys);
        Assert.Contains("HexIntel.LastSeenTurn", values.Keys);
        Assert.Contains("MatchUnit.IsMercenary", values.Keys);
    }

    /// <summary>Every sample survives a write and a read.</summary>
    /// <remarks>
    /// <para>Purpose: A member that is not stored fails with its path.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No leaf differs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EverySampleSurvivesAWriteAndARead()
    {
        foreach ((string name, GameMap map, MatchState state) in StoredStates.All())
        {
            MatchState read = StoredStates.RoundTrip(map, state);
            string? difference = StateWalker.FirstDifference(state, read);
            Assert.True(difference is null, $"{name}: {difference}. A member that is not stored needs a table or a config group.");
        }
    }

    /// <summary>A match played for several turns survives, and the next turn resolves the same from the copy.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a real state, with orders and reports it earned, carries everything the rules read.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The copy equals the state, and the turn after it equals the turn after the original.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PlayedMatchResolvesTheSameFromItsCopy()
    {
        (GameMap map, MatchState opening) = MercenaryFixture.StartOn("caribbean", true, SeatKind.Human, SeatKind.Ai, SeatKind.Human, SeatKind.Ai);
        MatchState played = opening;
        for (int turn = 1; turn <= 4; turn++)
        {
            played = StrategicTurn.Resolve(played, map, MovesFor(map, played), new SeededRandomSources()).State;
        }

        MatchState copy = StoredStates.RoundTrip(map, played);
        Assert.Null(StateWalker.FirstDifference(played, copy));
        TurnResult fromOriginal = StrategicTurn.Resolve(played, map, MovesFor(map, played), new SeededRandomSources());
        TurnResult fromCopy = StrategicTurn.Resolve(copy, map, MovesFor(map, copy), new SeededRandomSources());
        Assert.Null(StateWalker.FirstDifference(fromOriginal.State, fromCopy.State));
        Assert.Null(StateWalker.FirstDifference(fromOriginal.Reports, fromCopy.Reports));
    }

    /// <summary>Gives each seat a move for its first infantry unit that can move.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the turns change something.</para>
    /// <para>When to use: By the played match test.</para>
    /// <para>Expected outcome: The moves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    private static Dictionary<SeatId, ImmutableArray<UnitMove>> MovesFor(GameMap map, MatchState state)
    {
        var ground = new MovementGround(map, state.Infrastructure);
        Dictionary<SeatId, ImmutableArray<UnitMove>> moves = [];
        foreach (MatchSeat seat in state.Seats)
        {
            foreach (MatchUnit unit in state.Units.Where(unit => unit.Owner == Owner.Of(seat.Id) && unit.Type == UnitType.Infantry))
            {
                HexCell[] options = [.. OneTurnMoves.Destinations(ground, UnitType.Infantry, unit.Cell).Where(cell => cell != unit.Cell)];
                if (options.Length > 0)
                {
                    moves[seat.Id] = [new UnitMove(unit.Id, options[(state.TurnNumber + seat.Id.Number) % options.Length])];
                    break;
                }
            }
        }

        return moves;
    }
}
