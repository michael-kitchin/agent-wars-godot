using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Turns;

/// <summary>Works out in which continents a seat did not see a fight.</summary>
/// <remarks>
/// <para>Purpose: Electron tells a player "Unknown battle observed in Africa, Europe." when combat happened on hexes that it neither saw nor took part in. Only the host knows where the fights were, so the host works the continents out and the client writes the sentence.</para>
/// <para>When to use: Once for each seat when a turn resolved, after the ledger of the turn is complete.</para>
/// <para>Expected outcome: Continent names only, never a hex, a side or a count, sorted and without repeats. A hex that no continent covers gives one empty text, which the client reads as "an unidentified continent". Nothing when fog of war is off, because every hex is in sight then.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class UnseenBattles
{
    /// <summary>Finds the continents of the fights that a seat did not see.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>deriveCombatVisibilityClassification</c> and <c>collectUnknownBattleContinentNames</c>. A fight hex counts when it is not in the seat's sight before or after the turn and the seat had no unit, shot, die or loss there.</para>
    /// <para>When to use: By <see cref="TurnPlaybacks.For"/>.</para>
    /// <para>Expected outcome: The sorted continent names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map, for the continents.</param>
    /// <param name="ledger">The ledger of the turn.</param>
    /// <param name="seen">Whether a hex was in the seat's sight or in a fight of its own.</param>
    /// <param name="viewer">The seat as an owner.</param>
    public static ImmutableArray<string> For(GameMap map, CombatLedger ledger, Func<HexCell, bool> seen, Owner viewer)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(ledger);
        ArgumentNullException.ThrowIfNull(seen);
        HashSet<HexCell> own =
        [
            .. ledger.Losses.Where(loss => loss.By == viewer || loss.Owner == viewer).Select(loss => loss.Cell),
            .. ledger.Shots.Where(shot => shot.Owner == viewer).Select(shot => shot.To),
            .. ledger.AirDice.Concat(ledger.RangedDice).Concat(ledger.MeleeDice).Where(die => die.Owner == viewer).Select(die => die.Cell),
        ];
        IEnumerable<HexCell> fights =
        [
            .. ledger.Shots.Select(shot => shot.To),
            .. ledger.AirDice.Concat(ledger.RangedDice).Concat(ledger.MeleeDice).Select(die => die.Cell),
            .. ledger.Losses.Select(loss => loss.Cell),
        ];
        SortedSet<string> names = new(StringComparer.InvariantCulture);
        foreach (HexCell cell in fights.Distinct().Where(cell => !seen(cell) && !own.Contains(cell)))
        {
            if (map.Places.TryGetValue(cell, out HexPlace? place) && place.Continents.Length > 0)
            {
                names.UnionWith(place.Continents.Select(name => name.Trim()).Where(name => name.Length > 0));
            }
            else
            {
                names.Add(string.Empty);
            }
        }

        return [.. names];
    }
}
