using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Diplomacy;

namespace AgentWars.Presentation.Charts;

/// <summary>The fixed sentences of the charts dialog and the words of the relationship stacks.</summary>
/// <remarks>
/// <para>Purpose: Every word that the dialog shows comes from here, copied from the reference, so Godot only draws them.</para>
/// <para>When to use: By the charts dialog.</para>
/// <para>Expected outcome: Constants and pure functions.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ChartsText
{
    /// <summary>The dialog's title.</summary>
    /// <remarks>
    /// <para>Purpose: The header.</para>
    /// <para>When to use: By the dialog.</para>
    /// <para>Expected outcome: Charts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Title = "Charts";

    /// <summary>The sentence shown when no turn is recorded.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the body.</para>
    /// <para>When to use: When <see cref="ChartsSnapshot.IsEmpty"/>.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoTurns = "No turns have been recorded yet.";

    /// <summary>The sentence shown when the charts cannot be read.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the body when a read fails.</para>
    /// <para>When to use: By the replay, when a recording's charts cannot be read.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string LoadFailed = "The charts could not be loaded.";

    /// <summary>The title of the relationship stacks block.</summary>
    /// <remarks>
    /// <para>Purpose: A block heading.</para>
    /// <para>When to use: By the dialog.</para>
    /// <para>Expected outcome: Relationships.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string RelationshipsBlock = "Relationships";

    /// <summary>The title of the stance strip block.</summary>
    /// <remarks>
    /// <para>Purpose: A block heading.</para>
    /// <para>When to use: By the dialog.</para>
    /// <para>Expected outcome: Stance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string StanceBlock = "Stance";

    /// <summary>The title of the agreement strip block.</summary>
    /// <remarks>
    /// <para>Purpose: A block heading.</para>
    /// <para>When to use: By the dialog.</para>
    /// <para>Expected outcome: Agreements.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string AgreementsBlock = "Agreements";

    /// <summary>The title of the posture strip block.</summary>
    /// <remarks>
    /// <para>Purpose: A block heading.</para>
    /// <para>When to use: By the dialog.</para>
    /// <para>Expected outcome: Posture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string PostureBlock = "Posture";

    /// <summary>The label of the stance strip's dropdown.</summary>
    /// <remarks>
    /// <para>Purpose: Names the side whose standing the strip shows.</para>
    /// <para>When to use: By the stance block.</para>
    /// <para>Expected outcome: How they see.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string HowTheySee = "How they see";

    /// <summary>The tip of the stance strip's dropdown.</summary>
    /// <remarks>
    /// <para>Purpose: A control tip.</para>
    /// <para>When to use: By the stance block.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string SubjectTip = "Choose the side whose standing with each commander the strip shows.";

    /// <summary>The key under the agreement strip.</summary>
    /// <remarks>
    /// <para>Purpose: Says what the cells, hatching, dashes and corners mean.</para>
    /// <para>When to use: Under the agreement strip.</para>
    /// <para>Expected outcome: One line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string AgreementLegend = "N: active · +N: proposed · Dashed edge: a proposal · Red hatching, !: a breach · Amber corner: the other side does not record it";

    /// <summary>The key under the posture strip.</summary>
    /// <remarks>
    /// <para>Purpose: Says what solid, light and outlined cells mean.</para>
    /// <para>When to use: Under the posture strip, after the posture swatches.</para>
    /// <para>Expected outcome: One line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string PostureLegend = "· Solid: acting · Light: idle · Colored outline: never declared · Gray outline: not recorded";

    /// <summary>The tip of the agreement kind dropdown.</summary>
    /// <remarks>
    /// <para>Purpose: A control tip.</para>
    /// <para>When to use: On the dropdown.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string KindTip = "Choose which kind of agreement the agreement strip counts.";

    /// <summary>The tip of the agreement counterpart dropdown.</summary>
    /// <remarks>
    /// <para>Purpose: A control tip.</para>
    /// <para>When to use: On the dropdown.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string WithTip = "Choose the side whose agreements with each commander the strip counts, or all sides.";

    /// <summary>The sentence of a stack or strip with no reporter.</summary>
    /// <remarks>
    /// <para>Purpose: Shown in place of a graph or strip.</para>
    /// <para>When to use: When a side has no AI commander to report on it.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoReporterOnSide = "No AI commander reports on this side.";

    /// <summary>The sentence of the relationship block when no side has a reporter.</summary>
    /// <remarks>
    /// <para>Purpose: Shown in place of the stacks.</para>
    /// <para>When to use: When <see cref="RelationshipRules.Subjects"/> is empty.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoReporterOnAnySide = "No AI commander reports on any side.";

    /// <summary>The words of a missing report.</summary>
    /// <remarks>
    /// <para>Purpose: A stance pill and a spoke node.</para>
    /// <para>When to use: When a reporter has not reported.</para>
    /// <para>Expected outcome: no report.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoReport = "no report";

    /// <summary>The column headings of a row card.</summary>
    /// <remarks>
    /// <para>Purpose: The table header.</para>
    /// <para>When to use: By the relationship stack.</para>
    /// <para>Expected outcome: Side, Stance, Trust, Threat, Taken, As of.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<string> RowCardHeadings { get; } = ["Side", "Stance", "Trust", "Threat", "Taken", "As of"];

    /// <summary>The tip of the Taken column.</summary>
    /// <remarks>
    /// <para>Purpose: Names the window.</para>
    /// <para>When to use: By the relationship stack.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string TakenTip => string.Create(CultureInfo.InvariantCulture, $"Hexes taken from this side in the last {RelationshipRules.HexesTakenWindowTurns} turns");

    /// <summary>The heading of a relationship stack.</summary>
    /// <remarks>
    /// <para>Purpose: "How they see you" for the viewer's own side and "How they see {name}" for any other. With an observer and no seat, every stack uses a name.</para>
    /// <para>When to use: By the relationship stack.</para>
    /// <para>Expected outcome: The heading.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="subjectName">The name of the side.</param>
    /// <param name="subjectIsViewer">Whether the side is the viewer's own.</param>
    /// <returns>The heading.</returns>
    public static string StackHeading(string subjectName, bool subjectIsViewer) => subjectIsViewer ? "How they see you" : "How they see " + subjectName;

    /// <summary>The hover sentence of a spoke.</summary>
    /// <remarks>
    /// <para>Purpose: Names a commander's stance, scores and report turn, or says it has not reported.</para>
    /// <para>When to use: When the pointer is over a spoke node.</para>
    /// <para>Expected outcome: One sentence, with a dash for a missing score.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The commander's name.</param>
    /// <param name="row">The row.</param>
    /// <returns>The sentence.</returns>
    public static string SpokeSentence(string name, RelationshipRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return row.Stance is not { } stance || row.Age == ReportAge.None
            ? name + ": no report yet"
            : string.Create(CultureInfo.InvariantCulture, $"{name}: {StanceNames.Of(stance)}, trust {Number(row.Trust)}, threat {Number(row.Threat)}, reported turn {Number(row.ReportedTurn)}");
    }

    /// <summary>The "As of" cell of a row.</summary>
    /// <remarks>
    /// <para>Purpose: The turn of the report, with "(old)" for an old one.</para>
    /// <para>When to use: By the row card.</para>
    /// <para>Expected outcome: A dash, or "turn N", or "turn N (old)".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <returns>The cell text.</returns>
    public static string AsOf(RelationshipRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return row.ReportedTurn is not { } turn ? "–" : string.Create(CultureInfo.InvariantCulture, $"turn {turn}{(row.Age == ReportAge.Old ? " (old)" : string.Empty)}");
    }

    /// <summary>The "Taken" cell of a row.</summary>
    /// <remarks>
    /// <para>Purpose: The hexes taken in the window, or a dash.</para>
    /// <para>When to use: By the row card.</para>
    /// <para>Expected outcome: A dash or "N hexes".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <returns>The cell text.</returns>
    public static string Taken(RelationshipRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return row.HexesTaken is { } hexes ? string.Create(CultureInfo.InvariantCulture, $"{hexes} hexes") : "–";
    }

    /// <summary>The text of a stance pill.</summary>
    /// <remarks>
    /// <para>Purpose: The stance, or "no report".</para>
    /// <para>When to use: By the row card.</para>
    /// <para>Expected outcome: A stance name or "no report".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <returns>The pill text.</returns>
    public static string StancePill(RelationshipRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return row.Age == ReportAge.None || row.Stance is not { } stance ? NoReport : StanceNames.Of(stance);
    }

    /// <summary>The tooltip of one turn of the stance strip.</summary>
    /// <remarks>
    /// <para>Purpose: "Turn n" and a line for each commander: "no report", or the stance and whether it was reported this turn or comes from an earlier turn.</para>
    /// <para>When to use: When the pointer is over a turn.</para>
    /// <para>Expected outcome: The heading and the lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="strip">The strip.</param>
    /// <param name="index">The turn's index.</param>
    /// <param name="nameOf">Names a side.</param>
    /// <returns>The heading and the lines.</returns>
    public static (string Heading, ImmutableArray<string> Lines) StanceTooltip(StanceStrip strip, int index, Func<AgentWars.Core.Seats.SeatId, string> nameOf)
    {
        ArgumentNullException.ThrowIfNull(strip);
        ArgumentNullException.ThrowIfNull(nameOf);
        return (
            string.Create(CultureInfo.InvariantCulture, $"Turn {strip.Turns[index]}"),
            [
                .. strip.Rows.Select(row =>
                {
                    StanceStripCell cell = row.Cells[index];
                    return cell.Stance is { } stance
                        ? $"{nameOf(row.Reporter)}: {StanceNames.Of(stance)} ({(cell.ReportedThisTurn ? "reported this turn" : "from an earlier turn")})"
                        : $"{nameOf(row.Reporter)}: no report";
                }),
            ]);
    }

    /// <summary>The tip of a unit-type dropdown.</summary>
    /// <remarks>
    /// <para>Purpose: A control tip.</para>
    /// <para>When to use: By a units chart.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="chartTitle">The chart's title.</param>
    /// <returns>The tip.</returns>
    public static string UnitTypeTip(string chartTitle) => "Show the total or one unit type for " + chartTitle.ToLowerInvariant() + ".";

    /// <summary>Prints a number or a dash.</summary>
    /// <remarks>
    /// <para>Purpose: A missing score reads as a dash.</para>
    /// <para>When to use: By the sentences.</para>
    /// <para>Expected outcome: The number or "–".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static string Number(int? value) => value is { } number ? number.ToString(CultureInfo.InvariantCulture) : "–";
}
