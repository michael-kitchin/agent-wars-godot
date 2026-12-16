using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Battles.Offers;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Turns;

/// <summary>Lists the hexes where melee would take place, with who is on them.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>listMeleeCandidateHexes</c> and <c>buildMeleeInterceptCandidateRows</c>. It draws nothing and changes nothing.</para>
/// <para>When to use: When a turn pauses before melee.</para>
/// <para>Expected outcome: One candidate for each contested hex in cell order. Its parties are in seat order with Neutral last.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class MeleeCandidates
{
    private static readonly UnitType[] CategoryOrder = [UnitType.Air, UnitType.Armor, UnitType.Infantry, UnitType.Naval, UnitType.Missile];

    /// <summary>Finds the candidates of a ledger after the moves.</summary>
    /// <remarks>
    /// <para>Purpose: The contested hexes of melee, as the reference's pause lists them.</para>
    /// <para>When to use: Once, when the turn pauses.</para>
    /// <para>Expected outcome: The candidates.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The ledger after the moves.</param>
    public static ImmutableArray<MeleeCandidate> Of(CombatLedger ledger)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        MatchState state = ledger.State;
        (_, SortedDictionary<HexCell, List<MatchUnit>> contested) = Melee.Contest(ledger);
        return [.. contested.Select(pair => new MeleeCandidate(pair.Key, Parties(state, pair.Value)))];
    }

    private static ImmutableArray<MeleeParty> Parties(MatchState state, List<MatchUnit> units) =>
    [
        .. units.Select(unit => unit.Owner).Distinct()
            .OrderBy(owner => owner.Seat is { } seat ? state.Seats.ToList().FindIndex(candidate => candidate.Id == seat) : int.MaxValue)
            .Select(owner => new MeleeParty(owner, Summary(units.Where(unit => unit.Owner == owner)))),
    ];

    private static string Summary(IEnumerable<MatchUnit> units)
    {
        MatchUnit[] here = [.. units];
        return string.Join(", ", CategoryOrder
            .Select(type => (Type: type, Count: here.Count(unit => unit.Type == type)))
            .Where(row => row.Count > 0)
            .Select(row => string.Create(CultureInfo.InvariantCulture, $"{row.Count} {row.Type.ToString().ToLowerInvariant()}")));
    }
}
