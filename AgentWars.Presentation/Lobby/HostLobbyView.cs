using System.Collections.Immutable;

namespace AgentWars.Presentation.Lobby;

/// <summary>Everything the multiplayer lobby shows, worked out.</summary>
/// <remarks>
/// <para>Purpose: The texts, rows and role flags of the lobby for one client, so the screen only draws them.</para>
/// <para>When to use: Built by <see cref="HostLobbyModel.Of"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Title">The title.</param>
/// <param name="Role">The line at the top right: who hosts.</param>
/// <param name="SeatsHeader">The right side of the Seats header.</param>
/// <param name="Rows">The seat rows.</param>
/// <param name="Options">The option rows.</param>
/// <param name="DefaultsNote">The note under the options, or null.</param>
/// <param name="AiNote">The note about AI commanders, or null when no seat is AI.</param>
/// <param name="WaitSentences">The reasons that hold Start back, in words.</param>
/// <param name="Footer">The footer sentence.</param>
/// <param name="StartLabel">The label of the Start button.</param>
/// <param name="StartEnabled">Whether Start works.</param>
/// <param name="StartQuestion">The question to ask first, or null.</param>
/// <param name="StatusLine">The line at the bottom left.</param>
/// <param name="Hint">The line at the bottom right.</param>
/// <param name="Chat">The chat lines as "Name: text" with the writer apart.</param>
/// <param name="Controls">The role flags.</param>
/// <param name="AddSeat">The Add a seat control, or null when this client may not add one.</param>
/// <param name="ForcesRows">The game size and starting month in words, empty when the host sent no setup.</param>
/// <param name="GameRows">Victory, fog of war and agreements in words, empty when the host sent no setup.</param>
public sealed record HostLobbyView(
    string Title,
    string Role,
    string SeatsHeader,
    ImmutableArray<LobbySeatRow> Rows,
    ImmutableArray<HostLobbyOptionRow> Options,
    string? DefaultsNote,
    string? AiNote,
    ImmutableArray<string> WaitSentences,
    string Footer,
    string StartLabel,
    bool StartEnabled,
    string? StartQuestion,
    string StatusLine,
    string Hint,
    ImmutableArray<LobbyChatLineInput> Chat,
    LobbyRoleControls Controls,
    AddSeatRow? AddSeat = null,
    ImmutableArray<HostLobbySetupRow> ForcesRows = default,
    ImmutableArray<HostLobbySetupRow> GameRows = default);
