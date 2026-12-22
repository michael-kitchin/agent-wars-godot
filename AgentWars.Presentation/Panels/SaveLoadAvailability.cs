using AgentWars.Presentation.Players;

namespace AgentWars.Presentation.Panels;

/// <summary>Decides whether Save game and Load game may be used, and what their tips say.</summary>
/// <remarks>
/// <para>Purpose: Every enabled state and tip of the two entries is decided here, once, for the game menu and the new-game screen alike. The sentences are the reference's, and the two for a match between computers are the port's own.</para>
/// <para>When to use: Each time the game menu opens or the new-game bar is shown.</para>
/// <para>Expected outcome: The first rule that applies wins, in the reference's order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SaveLoadAvailability
{
    /// <summary>The tip of Save game when no match is loaded.</summary>
    public const string NoMatchToSave = "There is no match to save.";

    /// <summary>The tip of Save game while the new-game screen covers a live match.</summary>
    public const string CloseNewGameToSave = "Close the new-game screen to save the match under it.";

    /// <summary>The tip of Save game for a guest of a match between computers.</summary>
    public const string OnlyHostSaves = "Only the player who hosts this match can save it.";

    /// <summary>The tip of Save game while a turn or beat resolves.</summary>
    public const string SaveWhileResolving = "Save game is available again once this turn or beat finishes resolving.";

    /// <summary>The tip of Save game for a match that has ended.</summary>
    public const string SaveFinished = "Save this finished match to a file, to load and replay it later.";

    /// <summary>The tip of Save game when it can be clicked.</summary>
    public const string SaveTip = "Save this match to a file.";

    /// <summary>The tip of Load game for a guest of a match between computers.</summary>
    public const string LoadGuest = "Only the player who hosts this match can load a saved match.";

    /// <summary>The tip of Load game for the host of a match between computers that has not ended.</summary>
    public const string LoadHosted = "Open a saved game from a file. This match ends for everyone and the saved match opens in a new lobby.";

    /// <summary>The tip of Load game while a turn or beat resolves.</summary>
    public const string LoadWhileResolving = "Load game is available again once this turn or beat finishes resolving.";

    /// <summary>The tip of Load game over a live match.</summary>
    public const string LoadReplaces = "Open a saved game from a file. The match in progress is replaced.";

    /// <summary>The tip of Load game otherwise.</summary>
    public const string LoadTip = "Open a saved game from a file.";

    /// <summary>Decides Save game.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the reference's order: no match, the new-game screen over a live match, a guest, resolving, a finished match, and the plain tip.</para>
    /// <para>When to use: By the game menu.</para>
    /// <para>Expected outcome: Enabled only for the last two tips.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null input.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    public static Availability Save(SaveLoadInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (!input.MatchLoaded)
        {
            return new Availability(false, NoMatchToSave);
        }

        if (input.NewGameScreenOver && !input.MatchOver)
        {
            return new Availability(false, CloseNewGameToSave);
        }

        if (input.Kind == LeaveKind.Guest)
        {
            return new Availability(false, OnlyHostSaves);
        }

        if (Resolves(input))
        {
            return new Availability(false, SaveWhileResolving);
        }

        return new Availability(true, input.MatchOver ? SaveFinished : SaveTip);
    }

    /// <summary>Decides Load game.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the reference's order, with the port's rules for a match between computers: a guest cannot load, and a host can, which ends the match for everyone. It stays enabled while the new-game screen is open, because the screen's own Load game uses it.</para>
    /// <para>When to use: By the game menu and the new-game bar.</para>
    /// <para>Expected outcome: Disabled for a guest and while a turn or beat resolves.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null input.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    public static Availability Load(SaveLoadInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.MatchLoaded && input.Kind == LeaveKind.Guest)
        {
            return new Availability(false, LoadGuest);
        }

        if (input.MatchLoaded && Resolves(input))
        {
            return new Availability(false, LoadWhileResolving);
        }

        if (input.MatchLoaded && input.IsHost && !input.MatchOver)
        {
            return new Availability(true, LoadHosted);
        }

        return new Availability(true, NeedsConfirm(input) ? LoadReplaces : LoadTip);
    }

    /// <summary>Says whether a load must ask before it replaces the match.</summary>
    /// <remarks>
    /// <para>Purpose: The reference asks "Load a saved game?" only over a live match. A host asks its own question after the seat dialog instead, so this is false for a host.</para>
    /// <para>When to use: When the player chooses a file to load.</para>
    /// <para>Expected outcome: True when a match is loaded and has not ended.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null input.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    public static bool NeedsConfirm(SaveLoadInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        return input.MatchLoaded && !input.MatchOver && !input.IsHost;
    }

    /// <summary>Says whether the host must be asked before its running match is ended for a load.</summary>
    /// <remarks>
    /// <para>Purpose: A host's load asks after the seat dialog, and only while the match has not ended, because a finished match has nothing left to end.</para>
    /// <para>When to use: When the host confirmed the seat dialog.</para>
    /// <para>Expected outcome: True for a loaded, unfinished match that this computer hosts.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null input.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    public static bool AsksHostedQuestion(SaveLoadInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        return input.MatchLoaded && input.IsHost && !input.MatchOver;
    }

    /// <summary>Says whether a turn or beat resolves, which a replay never does.</summary>
    private static bool Resolves(SaveLoadInput input) => input.Resolving && !input.ReplayOn;
}
