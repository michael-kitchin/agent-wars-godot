namespace AgentWars.Presentation.Tooltips;

/// <summary>A tip about the order that the pointer's hex would give.</summary>
/// <remarks>
/// <para>Purpose: Carries the text of a blocked or an effects tip and tells the screen how long to keep it.</para>
/// <para>When to use: Built by <see cref="OrderTips.Describe"/>.</para>
/// <para>Expected outcome: A text, and whether it goes away a short time after the pointer stops.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Text">The words.</param>
/// <param name="Transient">True for a blocked tip, which hides itself after the pointer stops. An effects tip stays while the pointer is on the hex.</param>
public sealed record OrderTip(TipText Text, bool Transient);
