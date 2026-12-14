using AgentWars.Core.Briefings;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Talk;

/// <summary>The lines that warn a seat about units that share a hex with those of a pact partner.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>pactContactLines.ts</c> of the reference. Units of two sides in the same hex fight at the end of every turn, whatever the two sides have agreed, so the prompt says where that is about to happen.</para>
/// <para>When to use: By the Messages section of the orders prompt, while agreements are in play.</para>
/// <para>Expected outcome: A block with one line for each partner that shares hexes with the seat, or null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PactContactLines
{
    /// <summary>The most hexes that a line names for one partner.</summary>
    public const int MaxHexesPerSide = 6;

    /// <summary>Writes the block for a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>readPactContactLines</c>. It reads every unit of the match, as the reference does, because the hexes that it names are hexes that hold a unit of the seat, so nothing hidden is shown.</para>
    /// <para>When to use: By the Messages section.</para>
    /// <para>Expected outcome: The block, or null when no partner shares a hex or there is no partner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map, which gives the hex codes.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The commander's seat.</param>
    /// <param name="sideName">Writes the name of a side as it is shown, such as "Label (a2)".</param>
    public static string? Read(GameMap map, MatchState state, SeatId seat, Func<SeatId, string> sideName)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(sideName);
        GameLog.Trace("Reading the pact contact lines of {0}", seat);
        IReadOnlySet<SeatId> partners = CampaignPactPartners.PartnersOf(state, seat);
        if (partners.Count == 0)
        {
            return null;
        }

        List<SeatId> ordered = [.. CommanderDiplomacy.For(state, seat).Agreements.Select(row => row.Counterpart).Where(partners.Contains).Distinct()];
        MapCodes codes = MapCodes.For(map);
        return Format(SharedHexes(seat, ordered, state.Units), sideName, cell => codes.Code(cell));
    }

    /// <summary>Finds the hexes where the seat's units and a partner's units stand together.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>sharedHexesWithPactPartners</c>. A unit aboard a carrier stands nowhere.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: For each partner that shares a hex, its hexes in the order of their H3 text. A partner with no shared hex is left out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="own">The commander's seat.</param>
    /// <param name="partners">The partners, in the order to show.</param>
    /// <param name="units">Every unit of the match.</param>
    public static IReadOnlyList<(SeatId Partner, IReadOnlyList<HexCell> Hexes)> SharedHexes(SeatId own, IEnumerable<SeatId> partners, IEnumerable<MatchUnit> units)
    {
        ArgumentNullException.ThrowIfNull(partners);
        ArgumentNullException.ThrowIfNull(units);
        List<MatchUnit> standing = [.. units.Where(unit => unit.Carrier is null)];
        HashSet<HexCell> ownHexes = [.. standing.Where(unit => unit.Owner.Seat == own).Select(unit => unit.Cell)];
        List<(SeatId, IReadOnlyList<HexCell>)> shared = [];
        foreach (SeatId partner in partners)
        {
            List<HexCell> hexes = [.. standing.Where(unit => unit.Owner.Seat == partner && ownHexes.Contains(unit.Cell)).Select(unit => unit.Cell).Distinct().OrderBy(cell => cell.ToString(), StringComparer.Ordinal)];
            if (hexes.Count > 0)
            {
                shared.Add((partner, hexes));
            }
        }

        return shared;
    }

    /// <summary>Writes the lines for the hexes that are shared.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatPactContactLines</c>. A hex with no code is left out, and a long list stops at six codes and counts the rest.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: The heading and one line for each partner, or null when no line remains.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shared">The shared hexes of each partner.</param>
    /// <param name="sideName">Writes the name of a side.</param>
    /// <param name="hexCode">Gives the code of a hex, or null when it has none.</param>
    public static string? Format(IEnumerable<(SeatId Partner, IReadOnlyList<HexCell> Hexes)> shared, Func<SeatId, string> sideName, Func<HexCell, string?> hexCode)
    {
        ArgumentNullException.ThrowIfNull(shared);
        ArgumentNullException.ThrowIfNull(sideName);
        ArgumentNullException.ThrowIfNull(hexCode);
        List<string> lines = [];
        foreach ((SeatId partner, IReadOnlyList<HexCell> hexes) in shared)
        {
            List<string> names = [.. hexes.Select(hexCode).OfType<string>()];
            if (names.Count == 0)
            {
                continue;
            }

            int rest = names.Count - MaxHexesPerSide;
            string more = rest > 0 ? $" and {rest} more" : string.Empty;
            lines.Add($"- {sideName(partner)}: your units and theirs are both in {string.Join(", ", names.Take(MaxHexesPerSide))}{more}. Units in the same hex fight at the end of every turn until one side leaves.");
        }

        return lines.Count > 0 ? string.Join('\n', ["Contact with sides you have an active agreement with:", .. lines]) : null;
    }
}
