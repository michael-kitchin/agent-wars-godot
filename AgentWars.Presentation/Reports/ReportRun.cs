using AgentWars.Core.Seats;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Reports;

/// <summary>One piece of a report line.</summary>
/// <remarks>
/// <para>Purpose: Text with what it stands for, and the unit or the type that a unit name or a group names.</para>
/// <para>When to use: In <see cref="ReportLine"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">What the text stands for.</param>
/// <param name="Text">The text.</param>
/// <param name="Unit">The unit that a Unit run names, or null.</param>
/// <param name="Type">The type that a Unit or Group run names, or null.</param>
/// <param name="OriginCode">The origin of the unit that a Unit run names, which picks its flag, or null.</param>
/// <param name="Seat">The seat that a Side run names, which picks its numbered flag, or null.</param>
public sealed record ReportRun(ReportRunKind Kind, string Text, UnitId? Unit = null, UnitType? Type = null, string? OriginCode = null, SeatId? Seat = null)
{
    /// <summary>Makes a plain run.</summary>
    /// <remarks>
    /// <para>Purpose: The common case.</para>
    /// <para>When to use: For every word that is not a unit, a group or a hex.</para>
    /// <para>Expected outcome: A plain run.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    public static ReportRun Plain(string text) => new(ReportRunKind.Plain, text);
}
