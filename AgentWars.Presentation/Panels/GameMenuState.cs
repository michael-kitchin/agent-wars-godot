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
public sealed record GameMenuState(bool NewGameScreenOpen, bool ChartsAvailable = false, bool ChartsOpen = false)
{
    /// <summary>Whether "Offer tactical battles" can be used.</summary>
    /// <remarks>
    /// <para>Purpose: Only a played seat in a match that allows battles with humans has a list to switch.</para>
    /// <para>When to use: Set by the game menu host.</para>
    /// <para>Expected outcome: False by default, which leaves the entry disabled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool OfferAvailable { get; init; }

    /// <summary>Whether "Offer tactical battles" is ticked.</summary>
    /// <remarks>
    /// <para>Purpose: The remembered setting.</para>
    /// <para>When to use: Set by the game menu host.</para>
    /// <para>Expected outcome: False by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool OfferOn { get; init; }

    /// <summary>Whether the match is played between computers.</summary>
    /// <remarks>
    /// <para>Purpose: A new solo game would end the match for every other player, so New game waits and Leave match is the way out, with its own question.</para>
    /// <para>When to use: Set by the game menu host.</para>
    /// <para>Expected outcome: False by default, for a solo match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool NetworkMatch { get; init; }

    /// <summary>Gets the facts for Save game and Load game, or null when the menu does not know them.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the model decide the two entries with <see cref="SaveLoadAvailability"/>.</para>
    /// <para>When to use: Set by the game menu's host each time the menu opens.</para>
    /// <para>Expected outcome: With null, both entries show disabled as not available in this version.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SaveLoadInput? SaveLoad { get; init; }

    /// <summary>Gets the facts for Playback, or null when the menu does not know them.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the model decide the entry with <see cref="Replay.ReplayAvailability"/>.</para>
    /// <para>When to use: Set by the game menu's host each time the menu opens.</para>
    /// <para>Expected outcome: With null, the entry shows disabled as not available in this version.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Replay.ReplayInput? Replay { get; init; }
}
