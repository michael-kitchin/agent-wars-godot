namespace AgentWars.Core.Production;

/// <summary>Why a build queue paused.</summary>
/// <remarks>
/// <para>Purpose: Names the three reasons that the reference reports, in the order it reports them.</para>
/// <para>When to use: In the production report.</para>
/// <para>Expected outcome: One of three values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum QueuePauseReason
{
    /// <summary>The hex has neither a home, a unit nor a fortified cell of its controller.</summary>
    /// <remarks>
    /// <para>Purpose: A hex must be occupied or fortified to produce.</para>
    /// <para>When to use: When the hex is not buildable for its controller.</para>
    /// <para>Expected outcome: Listed first when several reasons apply.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Occupation,

    /// <summary>Every city cell of the hex is fortified.</summary>
    /// <remarks>
    /// <para>Purpose: A fortification item has no cell left to fortify.</para>
    /// <para>When to use: When the next item is a fortification and none can be built.</para>
    /// <para>Expected outcome: Listed second.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    AllCellsFortified,

    /// <summary>The seat holds as many units of the type as it may.</summary>
    /// <remarks>
    /// <para>Purpose: A unit would break the seat's cap.</para>
    /// <para>When to use: When the next item is a unit type at its cap.</para>
    /// <para>Expected outcome: Listed last.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    UnitCap,
}
