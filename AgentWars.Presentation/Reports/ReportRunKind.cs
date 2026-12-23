namespace AgentWars.Presentation.Reports;

/// <summary>What a piece of report text stands for.</summary>
/// <remarks>
/// <para>Purpose: Lets the toast and the Reports tab draw a unit name with its flag, a group with its type icon, and a hex code in its own style, without parsing marked-up text.</para>
/// <para>When to use: In <see cref="ReportRun"/>.</para>
/// <para>Expected outcome: Four values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ReportRunKind
{
    /// <summary>Plain text.</summary>
    Plain,

    /// <summary>The name of one unit, drawn with its origin flag.</summary>
    Unit,

    /// <summary>A collapsed group such as "4x Infantry", drawn with the type's icon.</summary>
    Group,

    /// <summary>A hex code.</summary>
    Hex,

    /// <summary>A side's name, drawn after the side's numbered flag when it has a seat.</summary>
    Side,
}
