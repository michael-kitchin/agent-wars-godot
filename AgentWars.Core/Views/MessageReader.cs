namespace AgentWars.Core.Views;

/// <summary>The row of the visibility table that a client reads by.</summary>
/// <remarks>
/// <para>Purpose: Names the three kinds of reader that <see cref="MessageVisibility"/> tells apart.</para>
/// <para>When to use: As the row of a client while it holds a seat, observes, or after the match.</para>
/// <para>Expected outcome: One value for each client at a time.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum MessageReader
{
    /// <summary>A human seat during the match, in it or out of it, fog on or off. It reads Public, its own lines and every line between two AI seats.</summary>
    Player,

    /// <summary>A client that observes, which the host allows only when no human plays.</summary>
    Watcher,

    /// <summary>Everyone, after the match.</summary>
    Everyone,
}
