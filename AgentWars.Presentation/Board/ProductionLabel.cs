namespace AgentWars.Presentation.Board;

/// <summary>The production label of one hex.</summary>
/// <remarks>
/// <para>Purpose: Carries the text and the two style choices of the reference's production overlay.</para>
/// <para>When to use: In a <see cref="HexOverlay"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Text">The text, such as the production sign and 3, or with a slash and a turn count.</param>
/// <param name="Bold">Whether the text is bold, which it is for a hex that the viewer holds with a capacity above zero.</param>
/// <param name="Lowered">Whether the text sits on the lower band, as it does while T is held or when the hex has units or infrastructure.</param>
public sealed record ProductionLabel(string Text, bool Bold, bool Lowered);
