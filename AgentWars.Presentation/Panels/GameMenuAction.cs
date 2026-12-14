namespace AgentWars.Presentation.Panels;

/// <summary>What a game menu entry does.</summary>
/// <remarks>
/// <para>Purpose: Names the entries of the game menu, with the lines between them.</para>
/// <para>When to use: In <see cref="GameMenuItem"/>.</para>
/// <para>Expected outcome: One value for each entry and one for a line.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum GameMenuAction
{
    /// <summary>Leaves the match and opens the new-game screen.</summary>
    NewGame,

    /// <summary>Saves the match to a file. Not built yet.</summary>
    SaveGame,

    /// <summary>Loads a match from a file. Not built yet.</summary>
    LoadGame,

    /// <summary>A line between groups of entries.</summary>
    Separator,

    /// <summary>Opens or closes the replay of the match's turns. Not built yet.</summary>
    Playback,

    /// <summary>Opens or closes the match charts. Not built yet.</summary>
    Charts,

    /// <summary>Chooses whether Ready offers tactical battles. Not built yet.</summary>
    OfferBattles,

    /// <summary>Opens the guide in the browser. Not built yet.</summary>
    HowToPlay,

    /// <summary>Ends the match and opens the new-game screen.</summary>
    LeaveMatch,

    /// <summary>Closes the program.</summary>
    Quit,
}
