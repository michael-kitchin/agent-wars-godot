namespace AgentWars.Core.Consultations;

/// <summary>Which of a commander's four jobs a model run was.</summary>
/// <remarks>
/// <para>Purpose: Tells a summary of the strategic orders from one of a talk or of a beat.</para>
/// <para>When to use: In <see cref="ConsultSummary"/>.</para>
/// <para>Expected outcome: Stored by name.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ConsultKind
{
    /// <summary>The strategic orders of a turn.</summary>
    Orders,

    /// <summary>The talk before a turn's orders.</summary>
    Talk,

    /// <summary>The orders of a battle's beat.</summary>
    BeatOrders,

    /// <summary>The talk before a beat's orders.</summary>
    BeatTalk,
}
