using System.Collections.Immutable;

namespace AgentWars.Presentation.Lobby;

/// <summary>Everything the multiplayer lobby shows, worked out.</summary>
/// <remarks>
/// <para>Purpose: The texts, rows and role flags of the lobby for one client, so the screen only draws them.</para>
/// <para>When to use: Built by <see cref="HostLobbyModel.Of"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record HostLobbyView
{
    /// <summary>The title.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the title.</para>
    /// <para>When to use: Set it when a <see cref="HostLobbyView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Title { get; init; }

    /// <summary>The line at the top right: who hosts.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the line at the top right: who hosts.</para>
    /// <para>When to use: Set it when a <see cref="HostLobbyView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Role { get; init; }

    /// <summary>The right side of the Seats header.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the right side of the Seats header.</para>
    /// <para>When to use: Set it when a <see cref="HostLobbyView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string SeatsHeader { get; init; }

    /// <summary>The seat rows.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the seat rows.</para>
    /// <para>When to use: Set it when a <see cref="HostLobbyView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<LobbySeatRow> Rows { get; init; }

    /// <summary>The option rows.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the option rows.</para>
    /// <para>When to use: Set it when a <see cref="HostLobbyView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<HostLobbyOptionRow> Options { get; init; }

    /// <summary>The note under the options, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the note under the options, or null.</para>
    /// <para>When to use: Set it when a <see cref="HostLobbyView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? DefaultsNote { get; init; }

    /// <summary>The note about AI commanders, or null when no seat is AI.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the note about AI commanders, or null when no seat is AI.</para>
    /// <para>When to use: Set it when a <see cref="HostLobbyView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? AiNote { get; init; }

    /// <summary>The reasons that hold Start back, in words.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the reasons that hold Start back, in words.</para>
    /// <para>When to use: Set it when a <see cref="HostLobbyView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<string> WaitSentences { get; init; }

    /// <summary>The footer sentence.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the footer sentence.</para>
    /// <para>When to use: Set it when a <see cref="HostLobbyView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Footer { get; init; }

    /// <summary>The label of the Start button.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the label of the Start button.</para>
    /// <para>When to use: Set it when a <see cref="HostLobbyView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string StartLabel { get; init; }

    /// <summary>Whether Start works.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether Start works.</para>
    /// <para>When to use: Set it when a <see cref="HostLobbyView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool StartEnabled { get; init; }

    /// <summary>The question to ask first, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the question to ask first, or null.</para>
    /// <para>When to use: Set it when a <see cref="HostLobbyView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? StartQuestion { get; init; }

    /// <summary>The line at the bottom left.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the line at the bottom left.</para>
    /// <para>When to use: Set it when a <see cref="HostLobbyView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string StatusLine { get; init; }

    /// <summary>The line at the bottom right.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the line at the bottom right.</para>
    /// <para>When to use: Set it when a <see cref="HostLobbyView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Hint { get; init; }

    /// <summary>The chat lines as "Name: text" with the writer apart.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the chat lines as "Name: text" with the writer apart.</para>
    /// <para>When to use: Set it when a <see cref="HostLobbyView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<LobbyChatLineInput> Chat { get; init; }

    /// <summary>The role flags.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the role flags.</para>
    /// <para>When to use: Set it when a <see cref="HostLobbyView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LobbyRoleControls Controls { get; init; }

    /// <summary>The Add a seat control, or null when this client may not add one.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the Add a seat control, or null when this client may not add one.</para>
    /// <para>When to use: Set it when a <see cref="HostLobbyView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AddSeatRow? AddSeat { get; init; }

    /// <summary>The game size and starting month in words, empty when the host sent no setup.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the game size and starting month in words, empty when the host sent no setup.</para>
    /// <para>When to use: Set it when a <see cref="HostLobbyView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HostLobbySetupRow> ForcesRows { get; init; }

    /// <summary>Victory, fog of war and agreements in words, empty when the host sent no setup.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies victory, fog of war and agreements in words, empty when the host sent no setup.</para>
    /// <para>When to use: Set it when a <see cref="HostLobbyView"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HostLobbySetupRow> GameRows { get; init; }
}
