namespace AgentWars.Presentation.Panels;

/// <summary>One button of the title screen.</summary>
/// <remarks>
/// <para>Purpose: The words of a button: its name and the dimmer line at its right.</para>
/// <para>When to use: In <see cref="TitleModel"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Action">What the button does.</param>
/// <param name="Label">The name.</param>
/// <param name="Caption">The dimmer words at the right, or empty.</param>
public sealed record TitleEntry(TitleAction Action, string Label, string Caption);
