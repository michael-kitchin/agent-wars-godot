namespace AgentWars.Presentation.Lobby;

/// <summary>What this client may do with one seat.</summary>
/// <remarks>
/// <para>Purpose: The role rules of the lobby, worked out once, so that the screen enables a control by reading a flag.</para>
/// <para>When to use: In a <see cref="LobbySeatRow"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record LobbySeatControls
{
    /// <summary>Whether this client may take the seat, which is an open human seat.</summary>
    /// <remarks>
    /// <para>Purpose: Offers Take seat to a client that has no seat yet.</para>
    /// <para>When to use: Set by <see cref="LobbySeatRows.Of"/>, and read by the Godot client's <c>NetworkLobbyRows</c> to enable the Take seat button and by the Godot client's <c>NetworkSeatTable</c> to decide whether the rows have an actions column.</para>
    /// <para>Expected outcome: True for a human seat that no player holds, when this client holds no seat. False for every other seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanTake { get; init; }

    /// <summary>Whether this client may give up the seat, which is its own.</summary>
    /// <remarks>
    /// <para>Purpose: Offers Leave seat to a joiner on its own seat.</para>
    /// <para>When to use: Set by <see cref="LobbySeatRows.Of"/>, and read by the Godot client's <c>NetworkLobbyRows</c> to enable the Leave seat button.</para>
    /// <para>Expected outcome: True only for this client's own human seat while it holds it and is not the host player. The host player cannot leave a seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanLeave { get; init; }

    /// <summary>Whether this client may pick the seat's home region.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a player choose where their side starts, while the home is not fixed.</para>
    /// <para>When to use: Set by <see cref="LobbySeatRows.Of"/>. The Godot client's <c>NetworkSeatTable</c> lists the choices with <see cref="LobbyHomeChoices.For"/> when it is true, and the Godot client's <c>NetworkLobbyRows</c> draws a picker in place of the home's name.</para>
    /// <para>Expected outcome: True only for this client's own human seat while it holds it, the host has not fixed its home, and the match is not loaded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanPickHome { get; init; }

    /// <summary>Whether this client may change the name of the seat's player.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the name field for this client's own seat.</para>
    /// <para>When to use: Set by <see cref="LobbySeatRows.Of"/>, and read by the Godot client's <c>NetworkSeatTable</c>, which shows the name row for the seat where it is true.</para>
    /// <para>Expected outcome: True only for this client's own human seat while it holds it and the host has not fixed its name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanRename { get; init; }

    /// <summary>Whether this client may switch the seat between human, AI and closed.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the seat kind drop-down of a new match to the host player.</para>
    /// <para>When to use: Set by <see cref="LobbySeatRows.Of"/>, and read by <see cref="HostSeatKindChoices.ForRow"/>, which lists the kinds the drop-down offers.</para>
    /// <para>Expected outcome: True for the host player of a lobby that is not dedicated, on every seat but its own, in a new match. False in a loaded match, where <see cref="CanHandToAi"/> applies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanChangeKind { get; init; }

    /// <summary>Whether this client may only hand the seat, a human seat, to the AI, as in a loaded match.</summary>
    /// <remarks>
    /// <para>Purpose: Offers Give to AI for a human seat of a saved match, whose seats are otherwise fixed.</para>
    /// <para>When to use: Set by <see cref="LobbySeatRows.Of"/>, and read by <see cref="HostSeatKindChoices.ForRow"/>, which then offers the loaded match's choices.</para>
    /// <para>Expected outcome: True for the host player of a lobby that is not dedicated, on every human seat but its own, in a loaded match. False otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanHandToAi { get; init; }

    /// <summary>Whether this client may set the commander of the seat, which is an AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the commander button on AI seats to the host player.</para>
    /// <para>When to use: Set by <see cref="LobbySeatRows.Of"/>, and read by the Godot client's <c>NetworkSeatTable</c>, which asks for a commander button for the seat when it is true.</para>
    /// <para>Expected outcome: True for the host player of a lobby that is not dedicated on an AI seat. False otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanSetCommander { get; init; }

    /// <summary>Whether this client may release the seat from its away player.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the person in control free a seat whose player dropped, so that someone else can take it.</para>
    /// <para>When to use: Set by <see cref="LobbySeatRows.Of"/>, and read by the Godot client's <c>NetworkLobbyRows</c> to enable Release and by the Godot client's <c>NetworkSeatTable</c> for the actions column.</para>
    /// <para>Expected outcome: True for the client in control, on a held human seat other than its own whose player is away. False otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanRelease { get; init; }

    /// <summary>Whether this client may remove the seat's player, connected or away.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the person in control remove a player from the lobby.</para>
    /// <para>When to use: Set by <see cref="LobbySeatRows.Of"/>, and read by the Godot client's <c>NetworkLobbyRows</c> to enable Remove player and by the Godot client's <c>NetworkSeatTable</c> for the actions column.</para>
    /// <para>Expected outcome: True for the client in control, on a held human seat other than its own. False otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanRemove { get; init; }
}
