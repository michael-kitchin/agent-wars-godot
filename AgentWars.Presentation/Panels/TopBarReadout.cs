namespace AgentWars.Presentation.Panels;

/// <summary>One numeric readout in the top bar.</summary>
/// <remarks>
/// <para>Purpose: A caption, a value and a dimmer suffix, as the reference's Production, Credits, Forces, Your home, Enemy homes and Cities readouts.</para>
/// <para>When to use: Listed by <see cref="TopBarModel.Readouts"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Caption">The word above the number on a wide window.</param>
/// <param name="Value">The number, with its symbol.</param>
/// <param name="Suffix">The dimmer text after the number, such as "/turn" or "/72".</param>
/// <param name="Tip">What the readout counts, shown when the pointer rests on it.</param>
public sealed record TopBarReadout(string Caption, string Value, string Suffix = "", string Tip = "");
