namespace AgentWars.Presentation.Network;

/// <summary>One line of the recent games on the title screen.</summary>
/// <remarks>
/// <para>Purpose: The words and the action of one remembered host.</para>
/// <para>When to use: Built by <see cref="RecentGameRows.Of"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Index">The position in the list the model was given, for the screen to find the entry again.</param>
/// <param name="Title">The host, as the player typed it, with the port when it is not the usual one.</param>
/// <param name="Detail">The name used there and when it was last used.</param>
/// <param name="Action">What the button does.</param>
/// <param name="ButtonLabel">Rejoin or Join.</param>
public sealed record RecentGameRow(int Index, string Title, string Detail, RecentGameAction Action, string ButtonLabel);
