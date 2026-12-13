namespace AgentWars.Presentation.Panels;

/// <summary>The words of the knocked-out dialog.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>formatHumanKnockoutDialog</c> of the reference: a title, a lead naming who knocked the seat out or why, and the place.</para>
/// <para>When to use: Returned by <see cref="EndDialogs.KnockedOut"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Title">The title, "You're out".</param>
/// <param name="Lead">The first sentence.</param>
/// <param name="PlaceLine">The place sentence.</param>
public sealed record KnockedOutText(string Title, string Lead, string PlaceLine);
