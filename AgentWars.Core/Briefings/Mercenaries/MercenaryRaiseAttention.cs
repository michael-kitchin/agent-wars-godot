using System.Globalization;
using AgentWars.Core.Briefings;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.State;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.Briefings.Mercenaries;

/// <summary>One hex and what to raise there.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>MercenaryRaiseCell</c>.</para>
/// <para>When to use: Built by <see cref="MercenaryRaiseAttention.Plan"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex.</param>
/// <param name="Option">The unit type to raise.</param>
/// <param name="Count">How many to raise.</param>
/// <param name="Resumes">True when the raise restarts a paused queue.</param>
public sealed record MercenaryRaiseCell(HexCell Cell, RaiseOption Option, int Count, bool Resumes);

/// <summary>Plans the raises that the attention flags suggest.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>mercenaryRaiseAttention.ts</c>: the cheapest raise in each of up to six hexes that still leaves twenty turns of upkeep in the treasury.</para>
/// <para>When to use: By the attention flags, and by the standing order of the production orders.</para>
/// <para>Expected outcome: The planned cells and the attention bullet.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MercenaryRaiseAttention
{
    /// <summary>The turns of upkeep the treasury must still cover after the raises.</summary>
    public const int UpkeepReserveTurns = 20;

    /// <summary>The hexes named in the bullet.</summary>
    public const int MaxCells = 6;

    /// <summary>The order that breaks ties between raise options of the same fee.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the choice of the cheapest option stable, in the order infantry, armor, naval, air.</para>
    /// <para>When to use: By Plan when it picks the cheapest option of a hex.</para>
    /// <para>Expected outcome: The four hireable types in tie-break order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly UnitType[] HireableOrder = [UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Air];

    /// <summary>Plans the raises.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>planMercenaryRaises</c>. Hexes that restart a paused queue come first, then hexes outside the home, then home hexes.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: Up to six cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="credits">The treasury.</param>
    /// <param name="upkeepPerTurn">The upkeep.</param>
    /// <param name="rows">The raise rows, already cut to the briefing's length.</param>
    /// <param name="home">The seat's home hexes.</param>
    public static IReadOnlyList<MercenaryRaiseCell> Plan(int credits, int upkeepPerTurn, IReadOnlyList<RaiseOptionRow> rows, IReadOnlySet<HexCell> home)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(home);
        List<MercenaryRaiseCell> cells = [];
        int left = credits;
        int upkeep = upkeepPerTurn;
        IEnumerable<RaiseOptionRow> ordered = [.. rows.Where(row => row.Resumes), .. rows.Where(row => !row.Resumes && !home.Contains(row.Cell)), .. rows.Where(row => !row.Resumes && home.Contains(row.Cell))];
        foreach (RaiseOptionRow row in ordered)
        {
            if (cells.Count >= MaxCells)
            {
                break;
            }

            RaiseOption? cheapest = row.Options
                .Where(option => left - option.Fee >= UpkeepReserveTurns * (upkeep + option.Upkeep))
                .OrderBy(option => option.Fee)
                .ThenBy(option => Array.IndexOf(HireableOrder, option.Type))
                .Cast<RaiseOption?>()
                .FirstOrDefault();
            if (cheapest is not { } option)
            {
                continue;
            }

            double byCredits = Math.Floor((left - (UpkeepReserveTurns * upkeep)) / (double)(option.Fee + (UpkeepReserveTurns * option.Upkeep)));
            int count = (int)Math.Min(byCredits, Math.Min(Math.Floor(row.CapacityLeft / (double)option.UnitCost), MercenaryPrices.MaxCount));
            if (count < 1)
            {
                continue;
            }

            cells.Add(new MercenaryRaiseCell(row.Cell, option, count, row.Resumes));
            left -= count * option.Fee;
            upkeep += count * option.Upkeep;
        }

        return cells;
    }

    /// <summary>Writes the attention bullet.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatMercenaryRaiseAttention</c>.</para>
    /// <para>When to use: By the attention flags.</para>
    /// <para>Expected outcome: The bullet without its dash, or null when no raise is planned, and the planned cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="campaignTarget">The campaign's target hex, or null.</param>
    public static (string? Text, IReadOnlyList<MercenaryRaiseCell> Cells) Build(ConsultWorkspace workspace, HexCell? campaignTarget)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        MatchSeat own = workspace.State.Seats.First(seat => seat.Id == workspace.Seat);
        (int upkeep, _) = HireFees.Upkeep(workspace.Map, workspace.State, workspace.Seat);
        IReadOnlyList<RaiseOptionRow> rows = [.. RaiseOptionRows.For(workspace, campaignTarget).Take(MercenaryFiringRisk.MaxRows)];
        IReadOnlyList<MercenaryRaiseCell> cells = Plan(own.Credits, upkeep, rows, new HashSet<HexCell>(own.Home.Hexes));
        if (cells.Count == 0)
        {
            return (null, cells);
        }

        int total = cells.Sum(cell => cell.Count);
        int fees = cells.Sum(cell => cell.Count * cell.Option.Fee);
        string parts = string.Join("; ", cells.Select(cell => string.Create(CultureInfo.InvariantCulture, $"{cell.Count} {Storage.StoredText.Of(cell.Option.Type)} at {workspace.View.Codes.Code(cell.Cell)}{(cell.Resumes ? " (restarts its paused queue)" : string.Empty)}")));
        string text = string.Create(CultureInfo.InvariantCulture, $"Mercenaries: your treasury of {own.Credits} credits can raise {total} {Counted.Word(total, "mercenary", "mercenaries")} this turn for {fees} credits and still keep {UpkeepReserveTurns} turns of upkeep: {parts}. ") + "Add one raise_mercenaries row per cell, with that count.";
        return (text, cells);
    }
}
