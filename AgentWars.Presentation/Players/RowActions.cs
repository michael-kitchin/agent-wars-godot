namespace AgentWars.Presentation.Players;

/// <summary>What this client may do with one row of the Players tab.</summary>
/// <remarks>
/// <para>Purpose: The flags that the screen reads to show a button.</para>
/// <para>When to use: In a <see cref="PlayersRowView"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="ShowWaitSwitch">Whether the switch "Wait for {name} to rejoin before resolving" is shown.</param>
/// <param name="WaitOn">Whether the switch is on.</param>
/// <param name="CanRelease">Whether Release seat is shown.</param>
/// <param name="CanRemove">Whether Remove player is shown.</param>
/// <param name="CanHandToAi">Whether Give to AI is shown, which it is to the player in control on a seat that the host flagged.</param>
public sealed record RowActions(bool ShowWaitSwitch, bool WaitOn, bool CanRelease, bool CanRemove, bool CanHandToAi = false);
