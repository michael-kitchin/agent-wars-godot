using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.RecordedReplay.Support;

/// <summary>The tables of a turn that the file's own state frame holds.</summary>
/// <remarks>
/// <para>Purpose: Independent of the snapshots, these tables say what a turn really looked like.</para>
/// <para>When to use: As the expected side of <see cref="ReplayComparison"/>.</para>
/// <para>Expected outcome: Rows as texts and numbers, with the owners in the Electron game's own texts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Units">Each unit's ID, owner and hex.</param>
/// <param name="Control">Each controlled hex and its controller.</param>
/// <param name="Infrastructure">Each hex with its urban cells, airports, seaports and fortified cells.</param>
public sealed record ExpectedTables(
    ImmutableArray<(string Id, string Owner, string Cell)> Units,
    ImmutableArray<(string Cell, string Owner)> Control,
    ImmutableArray<(string Cell, int Urban, int Airports, int Seaports, int Fortified)> Infrastructure);

/// <summary>Compares what the port reads with what the file's own tables say.</summary>
/// <remarks>
/// <para>Purpose: Shared by the test on the committed extract and the test on the user's real files, so both prove the same thing.</para>
/// <para>When to use: By the replay tests.</para>
/// <para>Expected outcome: Each method throws an assertion failure that names the turn and never a path or a text of the file.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ReplayComparison
{
    /// <summary>Compares units, territory, damage and fortifications of one turn.</summary>
    /// <remarks>
    /// <para>Purpose: Exact equality in both directions, so a dropped row cannot pass.</para>
    /// <para>When to use: For each turn.</para>
    /// <para>Expected outcome: Returns when the view equals the tables.</para>
    /// <para>Exceptions: Assertion failures.</para>
    /// </remarks>
    /// <param name="turn">The turn that was read.</param>
    /// <param name="expected">The tables of the file.</param>
    /// <param name="owner">Maps the file's owner text to an owner.</param>
    /// <param name="map">The map of the match.</param>
    public static void CompareTurn(RecordingTurn turn, ExpectedTables expected, Func<string, Owner> owner, GameMap map)
    {
        ArgumentNullException.ThrowIfNull(turn);
        ArgumentNullException.ThrowIfNull(map);
        MatchView view = turn.View;
        Assert.True(
            expected.Units.Select(row => $"{row.Id}|{owner(row.Owner)}|{row.Cell}").Order(StringComparer.Ordinal)
                .SequenceEqual(view.OtherUnits.Select(unit => $"{unit.Id}|{unit.Owner}|{unit.Cell}").Order(StringComparer.Ordinal)),
            $"Turn {turn.TurnNumber}: the units differ.");
        Assert.True(
            expected.Control.Select(row => $"{row.Cell}|{owner(row.Owner)}").Order(StringComparer.Ordinal)
                .SequenceEqual(view.Controllers.Select(row => $"{row.Cell}|{row.Owner}").Order(StringComparer.Ordinal)),
            $"Turn {turn.TurnNumber}: the territory differs.");
        var fortified = new List<string>();
        var damaged = new List<string>();
        foreach ((string text, int urban, int airports, int seaports, int fortifiedCount) in expected.Infrastructure)
        {
            HexCell cell = HexCell.Parse(text);
            if (fortifiedCount > 0)
            {
                fortified.Add($"{cell}|{fortifiedCount}");
            }

            var counts = new HexInfrastructure(urban, airports, seaports);
            if (counts != map.Hexes[cell].Infrastructure)
            {
                damaged.Add($"{cell}|{counts}");
            }
        }

        Assert.True(
            fortified.Order(StringComparer.Ordinal).SequenceEqual(view.Fortifications.Select(row => $"{row.Cell}|{row.Count}").Order(StringComparer.Ordinal)),
            $"Turn {turn.TurnNumber}: the fortifications differ.");
        Assert.True(
            damaged.Order(StringComparer.Ordinal).SequenceEqual(view.Damage.Select(row => $"{row.Cell}|{row.Infrastructure}").Order(StringComparer.Ordinal)),
            $"Turn {turn.TurnNumber}: the damage differs.");
    }

    /// <summary>Finds the changes of a playback that nothing explains.</summary>
    /// <remarks>
    /// <para>Purpose: Every removed unit needs a loss, and every unit that changes its hex needs a move or a flight. A launched missile is no loss, and a unit that appears is not a change of hex.</para>
    /// <para>When to use: For each turn that has a playback.</para>
    /// <para>Expected outcome: A list of problems, empty when all is explained.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The turn.</param>
    /// <param name="removed">The IDs that the turn's result removes.</param>
    /// <param name="launched">The IDs of the missiles that it launches.</param>
    public static List<string> Unexplained(RecordingTurn turn, IEnumerable<string> removed, ISet<string> launched)
    {
        ArgumentNullException.ThrowIfNull(turn);
        var problems = new List<string>();
        TurnPlayback playback = turn.Playback!;
        HashSet<string> lost = [.. playback.Losses.Select(loss => loss.Unit.ToString())];
        problems.AddRange(removed.Where(id => !launched.Contains(id) && !lost.Contains(id)).Select(id => $"turn {turn.TurnNumber}: {id} is removed and has no loss"));
        Dictionary<UnitId, HexCell> before = turn.ViewBefore!.OtherUnits.ToDictionary(unit => unit.Id, unit => unit.Cell);
        HashSet<UnitId> explained =
        [
            .. playback.Moves.Select(move => move.Unit),
            .. playback.Flights.SelectMany(flight => flight.Landed),
            .. playback.Flights.Where(flight => flight.Unit is not null).Select(flight => flight.Unit!.Value),
        ];
        problems.AddRange(turn.View.OtherUnits
            .Where(unit => before.TryGetValue(unit.Id, out HexCell was) && was != unit.Cell && !explained.Contains(unit.Id))
            .Select(unit => $"turn {turn.TurnNumber}: {unit.Id} changed its hex and has no move or flight"));
        return problems;
    }
}
