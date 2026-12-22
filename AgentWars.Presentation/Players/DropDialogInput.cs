namespace AgentWars.Presentation.Players;

/// <summary>What the drop dialog is made from.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="DropDialogModel"/>.</para>
/// <para>When to use: Built by the client's adapter.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Name">The dropped player's name.</param>
/// <param name="Turn">The turn that waits.</param>
/// <param name="StandInAvailable">Whether a stand-in commander is set up.</param>
/// <param name="StandInDescription">The stand-in's model and doctrine, or null.</param>
/// <param name="InBattle">Whether the seat is in a battle that has paused.</param>
/// <param name="Asker">Who the dialog is for.</param>
public sealed record DropDialogInput(string Name, int Turn, bool StandInAvailable, string? StandInDescription, bool InBattle, DropAsker Asker);
