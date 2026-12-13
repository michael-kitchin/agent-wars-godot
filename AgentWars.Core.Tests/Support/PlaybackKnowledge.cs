using System.Text.Json;
using AgentWars.Core.Combat;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Support;

/// <summary>Checks a seat's playback of a resolved turn against what the seat could know.</summary>
/// <remarks>
/// <para>Purpose: The scripted match and the crowded turns share this one leak check, so every kind of order is covered by it.</para>
/// <para>When to use: After a turn is resolved, once for each seat's playback.</para>
/// <para>Expected outcome: A failed assertion for any hidden hex or unit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class PlaybackKnowledge
{
    /// <summary>Fails when a playback holds a hex, a unit or a carrier that the seat could not know, and counts the rows of other owners.</summary>
    /// <remarks>
    /// <para>Purpose: Searches the serialized text, which is what a client could read. A hex is known when it is visible before or after the turn, when the seat had a unit or a loss there, or when the seat struck it with a missile. A unit is known when the seat sees it before or after the turn, or when its report names the loss. The start of a move must have been visible before the turn.</para>
    /// <para>When to use: By the tests that resolve whole turns.</para>
    /// <para>Expected outcome: The number of moves, flights and shots of other owners.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="before">The state before the turn.</param>
    /// <param name="result">The resolved turn.</param>
    /// <param name="seatPlayback">The playback to check.</param>
    public static int Check(GameMap map, MatchState before, TurnResult result, SeatPlayback seatPlayback)
    {
        Owner me = Owner.Of(seatPlayback.Seat);
        SeatPerspective seenBefore = SeatPerspective.For(map, before, seatPlayback.Seat);
        SeatPerspective seenAfter = SeatPerspective.For(map, result.State, seatPlayback.Seat);
        CombatReport report = result.Reports.First(row => row.Seat == seatPlayback.Seat).Combat;
        UnitLoss[] losses = [.. report.OwnLosses, .. report.EnemyLosses];
        TurnPlayback playback = seatPlayback.Playback;
        HashSet<HexCell> cells = [.. seenBefore.Visible, .. seenAfter.Visible, .. seenBefore.Units.Concat(seenAfter.Units).Select(unit => unit.Cell), .. losses.Select(loss => loss.Cell), .. report.MissileStrikes.Select(strike => strike.Target), .. playback.Moves.Where(move => move.Owner == me).SelectMany(move => move.Path)];
        HashSet<UnitId> units = [.. seenBefore.Units.Concat(seenAfter.Units).Select(unit => unit.Id), .. losses.Select(loss => loss.Unit)];
        string text = JsonSerializer.Serialize(playback with
        {
            // The seat knows every hex of its own orders, such as the hidden target of its ranged fire or of its air drop.
            Flights = [.. playback.Flights.Where(flight => flight.Owner != me)],
            Shots = [.. playback.Shots.Where(shot => shot.Owner != me)],
            AirDice = [.. playback.AirDice.Where(die => die.Owner != me)],
            RangedDice = [.. playback.RangedDice.Where(die => die.Owner != me)],
        }, ViewJson.Options);

        Assert.All(map.Hexes.Keys.Where(cell => !cells.Contains(cell)), cell => Assert.DoesNotContain(cell.ToString(), text, StringComparison.Ordinal));
        Assert.All(before.Units.Concat(result.State.Units).Select(unit => unit.Id).Where(unit => !units.Contains(unit)), unit => Assert.DoesNotContain($"\"{unit}\"", text, StringComparison.Ordinal));
        PlaybackMove[] moves = [.. playback.Moves.Where(move => move.Owner != me)];
        Assert.All(moves, move => Assert.True(move.Carrier is null && (move.From is not { } from || seenBefore.Visible.Contains(from)), $"The move of {move.Unit} tells {seatPlayback.Seat} too much."));
        PlaybackFlight[] flights = [.. playback.Flights.Where(flight => flight.Owner != me)];
        Assert.All(flights, flight => Assert.Empty(flight.Aboard));
        return moves.Length + flights.Length + playback.Shots.Count(shot => shot.Owner != me);
    }
}
