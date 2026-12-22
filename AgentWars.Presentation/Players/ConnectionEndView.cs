namespace AgentWars.Presentation.Players;

/// <summary>The words for a connection that ended.</summary>
/// <remarks>
/// <para>Purpose: What a banner and a dialog say, and which way out they offer.</para>
/// <para>When to use: Produced by <see cref="ConnectionEndText"/>.</para>
/// <para>Expected outcome: A title, a sentence that says what happened and what the player may do next, the label of the way out, and whether trying again makes sense.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Title">The short statement, such as "The host left the game."</param>
/// <param name="Text">What it means and what to do.</param>
/// <param name="LeaveLabel">The label of the button that leaves.</param>
/// <param name="CanRetry">Whether the player may try to connect again.</param>
public sealed record ConnectionEndView(string Title, string Text, string LeaveLabel, bool CanRetry);
