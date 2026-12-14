namespace AgentWars.Presentation.Panels;

/// <summary>What decides which entries of the game menu work.</summary>
/// <remarks>
/// <para>Purpose: The menu's entries depend on whether the new-game screen is open, whether a turn is resolving and whether a match runs.</para>
/// <para>When to use: When <see cref="GameMenuModel.Create"/> is called.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="NewGameScreenOpen">Whether the new-game screen is open.</param>
/// <param name="Resolving">Whether a turn is resolving or playing back.</param>
public sealed record GameMenuState(bool NewGameScreenOpen, bool Resolving);
