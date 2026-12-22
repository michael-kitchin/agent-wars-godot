namespace AgentWars.Presentation.Players;

/// <summary>Whether this client is connected to the host.</summary>
/// <remarks>
/// <para>Purpose: The presentation's own copy of the connection's stages that matter to a banner.</para>
/// <para>When to use: In a <see cref="BannerConnection"/>.</para>
/// <para>Expected outcome: Connected, reconnecting or ended.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ConnectionStateInput
{
    /// <summary>The connection is up.</summary>
    Connected,

    /// <summary>The connection was lost and is being made again.</summary>
    Reconnecting,

    /// <summary>The connection ended for good, with a reason.</summary>
    Ended,
}
