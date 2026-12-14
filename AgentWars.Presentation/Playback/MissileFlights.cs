using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Playback;

/// <summary>Finds which missile each launch of a turn used.</summary>
/// <remarks>
/// <para>Purpose: The reference flies the missile's own icon to its target and stands it there until the strike's losses have shown (<c>buildMissilePlaybackMoves</c>), and a <see cref="PlaybackLaunch"/> does not name the missile.</para>
/// <para>When to use: By <see cref="PlaybackScript"/>, when it builds the units of a turn.</para>
/// <para>Expected outcome: One one-way flight per launch whose missile can be told.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class MissileFlights
{
    /// <summary>Pairs launches with missiles.</summary>
    /// <remarks>
    /// <para>Purpose: A launched missile stood on the launch hex before the turn, belongs to the launching side and is gone after it.</para>
    /// <para>When to use: Once per turn.</para>
    /// <para>Expected outcome: One-way flights by missile. A launch with no known start, or with no missile to match, has none and keeps only its line or mark. Missiles of one side in one hex look the same, so the first by display order goes first. A missile that was destroyed is never taken.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="playback">What the turn showed.</param>
    /// <param name="before">The units before the turn.</param>
    /// <param name="after">The units after it.</param>
    public static Dictionary<UnitId, PlaybackFlight> Find(TurnPlayback playback, IEnumerable<BoardUnit> before, IReadOnlyDictionary<UnitId, BoardUnit> after)
    {
        Dictionary<UnitId, PlaybackFlight> flights = [];
        if (!playback.Launches.Any(launch => launch.From is not null))
        {
            return flights;
        }

        HashSet<UnitId> lost = [.. playback.Losses.Select(loss => loss.Unit)];
        List<BoardUnit> spent =
        [
            .. before.Where(unit => unit.Type == UnitType.Missile && !after.ContainsKey(unit.Id) && !lost.Contains(unit.Id))
                .OrderBy(unit => unit.DisplayOrder)
                .ThenBy(unit => unit.Id),
        ];
        foreach (PlaybackLaunch launch in playback.Launches)
        {
            if (launch.From is { } from && spent.FirstOrDefault(unit => unit.Owner == launch.Owner && unit.Cell == from) is { } missile)
            {
                spent.Remove(missile);
                flights[missile.Id] = new PlaybackFlight(missile.Id, launch.Owner, from, launch.Target, false, []);
            }
        }

        return flights;
    }
}
