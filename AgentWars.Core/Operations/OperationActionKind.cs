namespace AgentWars.Core.Operations;

/// <summary>The kinds of change that a step of an operation asks for.</summary>
/// <remarks>
/// <para>Purpose: Names what the turn flow must do to a unit for an operation.</para>
/// <para>When to use: In an <see cref="OperationAction"/>.</para>
/// <para>Expected outcome: One of the kinds.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum OperationActionKind
{
    /// <summary>Give the unit a march order.</summary>
    March,

    /// <summary>Give the unit an order to defend a hex.</summary>
    Defend,

    /// <summary>Put the unit aboard a carrier on its hex.</summary>
    Embark,

    /// <summary>Take the unit off its carrier.</summary>
    Unload,

    /// <summary>Cancel the unit's standing order.</summary>
    CancelOrder,

    /// <summary>Give the unit a hold fire order.</summary>
    HoldFire,
}
