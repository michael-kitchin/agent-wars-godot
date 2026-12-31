namespace AgentWars.Presentation.Selection;

/// <summary>The facts about a click on the map.</summary>
/// <remarks>
/// <para>Purpose: The input of <see cref="MapGesture.Click"/>.</para>
/// <para>When to use: Built by the map input for each left click.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="SelectionEnabled">Whether selection works now: planning, not Ready, no popup that needs a choice, and not observing.</param>
/// <param name="AimOn">Whether an aim button is on.</param>
/// <param name="HitCoin">Whether the pointer was over a drawn coin.</param>
/// <param name="Shift">Whether Shift is held.</param>
/// <param name="SelectableInHex">How many of this seat's selectable units (not aboard a carrier) stand in the hex.</param>
/// <param name="UnitsInHex">How many units the clicked piece stands for, of any owner, units aboard a carrier included.</param>
public readonly record struct ClickInput(bool SelectionEnabled, bool AimOn, bool HitCoin, bool Shift, int SelectableInHex, int UnitsInHex);
