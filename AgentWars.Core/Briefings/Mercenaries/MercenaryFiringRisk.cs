using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using System.Globalization;
using AgentWars.Core.Briefings;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Production;
using AgentWars.Core.State;
using AgentWars.Core.Prompts;
using AgentWars.Core.Text;

namespace AgentWars.Core.Briefings.Mercenaries;

/// <summary>Writes the Firing Risk table of the mercenary section.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>briefingSectionsMercenaryFiring.ts</c>: the home hexes where firing a mercenary hands the hex to Neutral, and what it would do to the seat's standing.</para>
/// <para>When to use: By the mercenary section when the seat has mercenaries.</para>
/// <para>Expected outcome: The block with its heading, or an empty text when no home hex is at risk.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MercenaryFiringRisk
{
    /// <summary>The mercenary rows shown in a table of the section.</summary>
    public const int MaxRows = 10;

    /// <summary>The most unit IDs written in one table cell.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a hex with many mercenaries from making the table too wide.</para>
    /// <para>When to use: By IdsCell.</para>
    /// <para>Expected outcome: The number 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int MaxIdsPerCell = 4;

    /// <summary>Builds the block.</summary>
    /// <remarks>
    /// <para>Purpose: Lists each home hex that the seat controls without fortifications and where it holds a mercenary, refused rows first.</para>
    /// <para>When to use: By the mercenary section.</para>
    /// <para>Expected outcome: The block, or an empty text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    public static string Build(ConsultWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        MatchState state = workspace.State;
        MatchSeat own = state.Seats.First(seat => seat.Id == workspace.Seat);
        if (!own.IsActive)
        {
            return string.Empty;
        }

        Owner owner = Owner.Of(own.Id);
        HashSet<HexCell> neutral = [.. state.Units.Where(unit => unit.Owner == Owner.Neutral).Select(unit => unit.Cell)];
        Dictionary<HexCell, List<string>> mercenaries = [];
        HashSet<HexCell> regular = [];
        foreach (MatchUnit unit in state.Units.Where(unit => unit.Owner == owner && unit.Carrier is null))
        {
            if (unit.IsMercenary)
            {
                if (!mercenaries.TryGetValue(unit.Cell, out List<string>? ids))
                {
                    ids = [];
                    mercenaries[unit.Cell] = ids;
                }

                ids.Add(Storage.StoredText.Of(unit.Id));
            }
            else
            {
                regular.Add(unit.Cell);
            }
        }

        List<(HexCell Cell, int Cells, string[] Ids, string Effect, bool Refused)> rows = [];
        foreach (HexCell cell in own.Home.Hexes)
        {
            if (!mercenaries.TryGetValue(cell, out List<string>? ids) || state.Control.GetValueOrDefault(cell) != owner || Fortifications.FortifiedCount(state, cell) > 0)
            {
                continue;
            }

            bool refused = FireRisk.WouldKnockOut(workspace.Map, state, own.Id, cell, neutral);
            bool othersStay = regular.Contains(cell) || ids.Count > 1;
            string effect = refused ? "refused: knocks you out" : othersStay ? "fights your units there; Neutral takes it if it wins" : "Neutral takes it at the end of the turn";
            rows.Add((cell, workspace.Map.Hexes.TryGetValue(cell, out StrategicHex? hex) ? hex.Infrastructure.UrbanCells : 0, [.. ids.Order(StringComparer.Ordinal)], effect, refused));
        }

        if (rows.Count == 0)
        {
            return string.Empty;
        }

        var sorted = rows.OrderByDescending(row => row.Refused).ThenByDescending(row => row.Cells).ThenBy(row => row.Cell.ToString(), StringComparer.Ordinal).ToList();
        var shown = sorted.Take(MaxRows).ToList();
        string table = string.Join('\n', MarkdownTables.Lines(["Home Hex", "Original Urban Cells", "Your Mercenaries", "If Fired"], [.. shown.Select(row => (IReadOnlyList<object?>)[workspace.View.Codes.Code(row.Cell), row.Cells, IdsCell(row.Ids), row.Effect])], ["—", "—", "—", "—"]));
        int hidden = sorted.Count - shown.Count;
        string body = hidden > 0 ? string.Create(CultureInfo.InvariantCulture, $"{table}\n…and {hidden} more.") : table;
        return $"{HeadingText.Sub("Firing Risk")}\n\n{Opening(workspace, own, neutral)}\n\n{body}";
    }

    /// <summary>Writes the paragraph above the Firing Risk table.</summary>
    /// <remarks>
    /// <para>Purpose: Explains what a fired mercenary does to a home hex and how close the seat is to a knockout, counting hexes Neutral units already stand in.</para>
    /// <para>When to use: By Build.</para>
    /// <para>Expected outcome: The paragraph, worded for the every-hex rule or for the urban cell rule of the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="own">The seat.</param>
    /// <param name="neutral">The hexes that hold Neutral units.</param>
    private static string Opening(ConsultWorkspace workspace, MatchSeat own, HashSet<HexCell> neutral)
    {
        HomeLossProgress loss = FireRisk.Progress(workspace.Map, workspace.State, own, neutral);
        const string Lead = "A fired mercenary left alone in one of these home hexes hands it to Neutral at the end of the turn.";
        return loss.EveryHexRule
            ? string.Create(CultureInfo.InvariantCulture, $"{Lead} Other sides and Neutral hold {loss.LostHexes} of your {loss.TotalHexes} home hexes, counting home hexes Neutral units already stand in. You are knocked out if they hold all of them.")
            : string.Create(CultureInfo.InvariantCulture, $"{Lead} Other sides and Neutral hold {loss.LostUrbanCells} of your home's {loss.TotalUrbanCells} original urban cells, counting home hexes Neutral units already stand in. You are knocked out if they reach {loss.NeededUrbanCells}.");
    }

    /// <summary>Writes the mercenary IDs of one hex for a table cell.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens a long list so the table stays readable.</para>
    /// <para>When to use: By Build.</para>
    /// <para>Expected outcome: The first IDs in the order given, with "+N more" when there are more than the limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ids">The IDs of the hex, in order.</param>
    private static string IdsCell(string[] ids)
    {
        string shown = string.Join(", ", ids.Take(MaxIdsPerCell));
        return ids.Length > MaxIdsPerCell ? string.Create(CultureInfo.InvariantCulture, $"{shown}, +{ids.Length - MaxIdsPerCell} more") : shown;
    }
}
