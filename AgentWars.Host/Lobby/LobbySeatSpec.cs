using AgentWars.Host.Protocol;

namespace AgentWars.Host.Lobby;

/// <summary>What the lobby is given for one seat.</summary>
/// <remarks>
/// <para>Purpose: Holds the starting state of a seat, including what a settings file fixed.</para>
/// <para>When to use: When a lobby is made, from a dedicated host's settings file, from a new match's defaults or from a saved match.</para>
/// <para>Expected outcome: The lobby starts with the seat as described.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record LobbySeatSpec
{
    /// <summary>Who plays the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies who plays the seat.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatSpec"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LobbySeatKind Kind { get; init; }

    /// <summary>A name that the settings file fixed, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies a name that the settings file fixed, or null.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatSpec"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? FixedName { get; init; }

    /// <summary>A home region that the settings file fixed, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies a home region that the settings file fixed, or null.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatSpec"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? FixedHome { get; init; }

    /// <summary>The name an AI seat is shown with.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the name an AI seat is shown with.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatSpec"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string CommanderName { get; init; } = "";

    /// <summary>The model that leads an AI seat, or null. Never a key.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the model that leads an AI seat, or null. Never a key.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatSpec"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Model { get; init; }

    /// <summary>Whether the seat of a saved match was out when it was saved.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the seat of a saved match was out when it was saved.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatSpec"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool KnockedOut { get; init; }

    /// <summary>A home picked at the start, or null. A saved match gives each seat its home.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies a home picked at the start, or null. A saved match gives each seat its home.</para>
    /// <para>When to use: Set it when a <see cref="LobbySeatSpec"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Home { get; init; }
}
