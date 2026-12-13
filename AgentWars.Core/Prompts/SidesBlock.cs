using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Prompts;

/// <summary>One row of the Sides table.</summary>
/// <remarks>
/// <para>Purpose: Carries what the table shows for one side.</para>
/// <para>When to use: Built from the match's seats by the system prompt.</para>
/// <para>Expected outcome: A positional record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Code">The side's unit id prefix</param>
/// <param name="HomeRegion">The name of the side's home region</param>
/// <param name="OutTurn">The turn on which the side was knocked out, or null while it is active</param>
public sealed record SidesPromptSeat(SideCode Code, string HomeRegion, int? OutTurn);

/// <summary>The Sides table of the system prompt.</summary>
/// <remarks>
/// <para>Purpose: Tells a commander which side owns which unit id prefix.</para>
/// <para>When to use: Read by the system prompt.</para>
/// <para>Expected outcome: A static method.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SidesBlock
{
    /// <summary>The status of the Neutral row.</summary>
    /// <remarks>
    /// <para>Purpose: Explains how garrisons behave.</para>
    /// <para>When to use: Part of the table.</para>
    /// <para>Expected outcome: One sentence run.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string NeutralStatus = "Garrisons hold their hexes and fire on any unit in range. A loaded ship sails to a landing, unloads, and then holds.";

    /// <summary>Writes the Sides table.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the seat first, then the others in seat order.</para>
    /// <para>When to use: Called when the system prompt is written.</para>
    /// <para>Expected outcome: A sub heading and a table, or an empty string when there are no seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="own">The commander's own unit id prefix</param>
    /// <param name="seats">Every seat in seat order</param>
    /// <param name="includeNeutral">Whether a Neutral row is written</param>
    /// <param name="includeMercenaryNote">Whether the rehire note is written</param>
    public static string Build(SideCode own, ImmutableArray<SidesPromptSeat> seats, bool includeNeutral, bool includeMercenaryNote)
    {
        GameLog.Debug("Writing the Sides table of {0} for {1} seats", own, seats.Length);
        if (seats.IsDefaultOrEmpty)
        {
            return string.Empty;
        }

        IEnumerable<SidesPromptSeat> rows = seats.Where(seat => seat.Code == own).Concat(seats.Where(seat => seat.Code != own));
        var lines = new List<string>
        {
            HeadingText.Sub(SectionHeadings.Sides),
            string.Empty,
            "| Side | Code (unit id prefix) | Home region | Status |",
            "| --- | --- | --- | --- |",
        };
        foreach (SidesPromptSeat seat in rows)
        {
            string side = seat.Code == own ? $"{seat.HomeRegion} (you)" : seat.HomeRegion;
            string status = seat.OutTurn is { } turn
                ? string.Create(CultureInfo.InvariantCulture, $"Out since turn {turn}; its units are now neutral")
                : "Active";
            lines.Add($"| {side} | {seat.Code} | {seat.HomeRegion} | {status} |");
        }

        if (includeNeutral)
        {
            lines.Add($"| Neutral | (keeps the prefix of the side it came from) | none | {NeutralStatus} |");
        }

        if (includeMercenaryNote)
        {
            lines.Add(string.Empty);
            lines.Add(MercenaryRuleText.IdPrefixNote);
        }

        return string.Join('\n', lines);
    }
}
