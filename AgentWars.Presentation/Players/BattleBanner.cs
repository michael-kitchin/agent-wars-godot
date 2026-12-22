namespace AgentWars.Presentation.Players;

/// <summary>The words of a battle banner.</summary>
/// <remarks>
/// <para>Purpose: The title, text and button of the banner about another player's battle.</para>
/// <para>When to use: Built by <see cref="BattleBannerText.Of"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Title">The first sentence.</param>
/// <param name="Text">The second sentence.</param>
/// <param name="ShowWatch">Whether Watch is shown, which it is only for a seat that sees the battle.</param>
public sealed record BattleBanner(string Title, string Text, bool ShowWatch);
