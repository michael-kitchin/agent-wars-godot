namespace AgentWars.Core.Turns;

/// <summary>The stages of a resolved turn, in the order they play.</summary>
/// <remarks>
/// <para>Purpose: Tells the client which stage a loss belongs to, so it can show the loss when that stage ends.</para>
/// <para>When to use: In <see cref="PlaybackLoss"/> and by the combat ledger's stage ends.</para>
/// <para>Expected outcome: Five values in engine order. The order is the playback order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum PlaybackStage
{
    /// <summary>Missile launches.</summary>
    Missiles,

    /// <summary>Air strikes and air drops.</summary>
    Air,

    /// <summary>Ranged fire, return fire and sieges by ranged units.</summary>
    Ranged,

    /// <summary>Marches and ferries.</summary>
    Movement,

    /// <summary>Melee, sieges and everything lost after the last combat step.</summary>
    Melee,
}
