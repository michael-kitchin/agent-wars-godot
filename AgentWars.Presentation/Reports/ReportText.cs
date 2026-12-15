using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Reports;

/// <summary>A report as sections of lines.</summary>
/// <remarks>
/// <para>Purpose: What the toast and the Reports tab both draw, built once from a turn's facts. Unlike the reference, nothing is marked up and parsed again.</para>
/// <para>When to use: As the result of the report builders.</para>
/// <para>Expected outcome: An immutable value with a few formatting helpers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Sections">The sections in order.</param>
public sealed record ReportText(ImmutableArray<ReportSection> Sections)
{
    /// <summary>Whether the report has no line.</summary>
    public bool IsEmpty => Sections.All(section => section.Lines.IsEmpty);

    /// <summary>Makes a report of one untitled line.</summary>
    /// <remarks>
    /// <para>Purpose: A notice is one block of text.</para>
    /// <para>When to use: For a knockout notice.</para>
    /// <para>Expected outcome: One section with an empty title and one line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    public static ReportText Plain(string text) => new([new ReportSection(string.Empty, null, [ReportLine.Of(text)])]);

    /// <summary>Gives the unit runs their origin codes.</summary>
    /// <remarks>
    /// <para>Purpose: A lost unit is gone from the view, so the caller looks its origin up from the view before the turn.</para>
    /// <para>When to use: Once, when a report is filed.</para>
    /// <para>Expected outcome: A report whose unit runs hold the origin that the lookup gives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="originOf">Gives a unit's origin code, or null.</param>
    public ReportText WithOrigins(Func<UnitId, string?> originOf)
    {
        ArgumentNullException.ThrowIfNull(originOf);
        return new([.. Sections.Select(section => section with { Lines = [.. section.Lines.Select(line => new ReportLine([.. line.Runs.Select(run => run.Kind == ReportRunKind.Unit && run.Unit is { } unit ? run with { OriginCode = originOf(unit) } : run)]))] })]);
    }

    /// <summary>Joins parts with the serial comma.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>joinWithSerialComma</c>.</para>
    /// <para>When to use: For lists in a sentence.</para>
    /// <para>Expected outcome: "A", "A and B" or "A, B, and C".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parts">The parts.</param>
    public static string Join(IEnumerable<string> parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        string[] list = [.. parts];
        return list.Length <= 1 ? string.Concat(list) : list.Length == 2 ? $"{list[0]} and {list[1]}" : $"{string.Join(", ", list[..^1])}, and {list[^1]}";
    }

    /// <summary>Lists hex codes for a sentence.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatTurnReportHexList</c>: known codes once each in code-unit order, then "an unidentified hex" when any is unknown.</para>
    /// <para>When to use: In strike and fortification sentences.</para>
    /// <para>Expected outcome: The joined list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="codes">The codes, with null for an unknown hex.</param>
    public static string HexList(IEnumerable<string?> codes)
    {
        ArgumentNullException.ThrowIfNull(codes);
        SortedSet<string> known = new(StringComparer.Ordinal);
        bool unknown = false;
        foreach (string? code in codes)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                unknown = true;
            }
            else
            {
                known.Add(code.Trim());
            }
        }

        List<string> parts = [.. known];
        if (unknown)
        {
            parts.Add("an unidentified hex");
        }

        return Join(parts);
    }

    /// <summary>Writes a count with its noun.</summary>
    /// <remarks>
    /// <para>Purpose: "1 hit" or "2 hits".</para>
    /// <para>When to use: In sentences that count things.</para>
    /// <para>Expected outcome: The count and the singular or the plural.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">The count.</param>
    /// <param name="singular">The singular.</param>
    /// <param name="plural">The plural.</param>
    public static string Count(int count, string singular, string plural) => string.Create(CultureInfo.InvariantCulture, $"{count} {(count == 1 ? singular : plural)}");
}
