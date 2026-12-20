namespace AgentWars.Presentation.Lobby;

/// <summary>What this client may do with one seat.</summary>
/// <remarks>
/// <para>Purpose: The role rules of the lobby, worked out once, so that the screen enables a control by reading a flag.</para>
/// <para>When to use: In a <see cref="LobbySeatRow"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="CanTake">Take this open human seat.</param>
/// <param name="CanLeave">Give up this seat, which is the client's own.</param>
/// <param name="CanPickHome">Pick the home region of this seat.</param>
/// <param name="CanRename">Change the name of the player of this seat.</param>
/// <param name="CanChangeKind">Swap Human, AI and closed.</param>
/// <param name="CanHandToAi">Only the swap of a human seat to an AI seat, as in a loaded match.</param>
/// <param name="CanSetCommander">Set the commander of this AI seat.</param>
/// <param name="CanRelease">Release this seat from its away player.</param>
/// <param name="CanRemove">Remove the connected or away player of this seat.</param>
public sealed record LobbySeatControls(bool CanTake, bool CanLeave, bool CanPickHome, bool CanRename, bool CanChangeKind, bool CanHandToAi, bool CanSetCommander, bool CanRelease, bool CanRemove);
