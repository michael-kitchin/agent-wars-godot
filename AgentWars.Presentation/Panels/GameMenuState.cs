namespace AgentWars.Presentation.Panels;

/// <summary>What decides which entries of the game menu work.</summary>
/// <remarks>
/// <para>Purpose: The menu's entries depend on whether the new-game screen is open and on whether the charts may open.</para>
/// <para>When to use: When <see cref="GameMenuModel.Create"/> is called.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="NewGameScreenOpen">Whether the new-game screen is open.</param>
/// <param name="ChartsAvailable">Whether a match is loaded and no dialog that needs a choice is open, so the charts may open.</param>
/// <param name="ChartsOpen">Whether the charts dialog is open, which checks the entry.</param>
public sealed record GameMenuState(bool NewGameScreenOpen, bool ChartsAvailable = false, bool ChartsOpen = false);
