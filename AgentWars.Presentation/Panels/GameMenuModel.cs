using System.Collections.Immutable;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Panels;

/// <summary>The entries of the game menu.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's game menu: New game, Save game, Load game, a line, Playback and Charts with their keys, a line, Offer tactical battles, How to play, a line, and Quit. Leave match is new in the port. Playback, Offer tactical battles, Save and Load are disabled until what they do is built, and each says so in its tip. How to play always opens the guide in the web browser.</para>
/// <para>When to use: When the menu opens.</para>
/// <para>Expected outcome: The entries in order, with their states.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class GameMenuModel
{
    /// <summary>The tip of a New game entry that can be used.</summary>
    public const string NewGameTip = "Open the new-game screen. The current match keeps going underneath; close the screen to return to it, or start a new match to replace it.";

    /// <summary>The tip of the New game entry while the new-game screen is open.</summary>
    public const string NewGameOpenTip = "The new-game screen is already open.";

    /// <summary>The tip of the New game entry in a match between computers.</summary>
    public const string NewGameNetworkTip = "Leave the match first. A new game here would end this match for the other players.";

    /// <summary>The tip of Leave match.</summary>
    public const string LeaveTip = "End this match and open the new-game screen. It is saved, and Load game opens it again.";

    /// <summary>The tip of Quit.</summary>
    public const string QuitTip = "Close Agent Wars.";

    /// <summary>The tip of the "Offer tactical battles" tick, from the reference.</summary>
    /// <remarks>
    /// <para>Purpose: Says what unticking does.</para>
    /// <para>When to use: On the entry while it can be used.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OfferTip = "Leave this checked if you want Ready to let you fight one melee. Uncheck it to skip that list and resolve melee as Ignore.";

    /// <summary>The tip of the Charts entry.</summary>
    /// <remarks>
    /// <para>Purpose: Says what the entry opens.</para>
    /// <para>When to use: When the Charts entry is enabled.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ChartsTip = "Open or close the charts: each side's statistics, stances, agreements and postures, turn by turn.";

    /// <summary>The tip of the menu's button.</summary>
    public const string ButtonTip = "Open the game menu to start a new game, choose whether Ready offers tactical battles, or quit.";

    /// <summary>Lists the entries.</summary>
    /// <remarks>
    /// <para>Purpose: The order and states of the menu.</para>
    /// <para>When to use: When the menu opens.</para>
    /// <para>Expected outcome: Twelve entries, three of them lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">What decides the states.</param>
    public static ImmutableArray<GameMenuItem> Create(GameMenuState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        bool busy = state.NewGameScreenOpen;
        string newGameTip = state.NewGameScreenOpen ? NewGameOpenTip : state.NetworkMatch ? NewGameNetworkTip : NewGameTip;
        return
        [
            new(GameMenuAction.NewGame, "New game…", null, false, false, !busy && !state.NetworkMatch) { Tip = newGameTip },
            state.SaveLoad is { } saveLoad ? Entry(GameMenuAction.SaveGame, "Save game…", SaveLoadAvailability.Save(saveLoad)) : Waiting(GameMenuAction.SaveGame, "Save game…", null, false),
            state.SaveLoad is { } loadFacts ? Entry(GameMenuAction.LoadGame, "Load game…", SaveLoadAvailability.Load(loadFacts)) : Waiting(GameMenuAction.LoadGame, "Load game…", null, false),
            Line(),
            state.Replay is { } replay ? Entry(GameMenuAction.Playback, "Playback…", AgentWars.Presentation.Replay.ReplayAvailability.Playback(replay), "P", true, replay.ReplayOn) : Waiting(GameMenuAction.Playback, "Playback…", "P", true),
            state.ChartsAvailable
                ? new GameMenuItem(GameMenuAction.Charts, "Charts…", "C", true, state.ChartsOpen, true) { Tip = ChartsTip }
                : Waiting(GameMenuAction.Charts, "Charts…", "C", true),
            Line(),
            state.OfferAvailable
                ? new GameMenuItem(GameMenuAction.OfferBattles, "Offer tactical battles", null, true, state.OfferOn, true) { Tip = OfferTip }
                : Waiting(GameMenuAction.OfferBattles, "Offer tactical battles", null, true),
            new(GameMenuAction.HowToPlay, "How to play", null, false, false, true) { Tip = HowToPlayGuide.Tip },
            Line(),
            new(GameMenuAction.LeaveMatch, "Leave match", null, false, false, !state.NewGameScreenOpen) { Tip = LeaveTip },
            new(GameMenuAction.Quit, "Quit", null, false, false, true) { Tip = QuitTip },
        ];
    }

    /// <summary>Makes an entry that is not built yet.</summary>
    /// <remarks>
    /// <para>Purpose: The entry shows in its place, disabled, with the reference's sentence for a control this version does not offer.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: A disabled entry, unchecked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="action">What it will do.</param>
    /// <param name="label">The words.</param>
    /// <param name="key">The key, or null.</param>
    /// <param name="checkbox">Whether it is a checkbox.</param>
    private static GameMenuItem Entry(GameMenuAction action, string label, Availability availability, string? key = null, bool checkbox = false, bool isChecked = false) =>
        new(action, label, key, checkbox, isChecked, availability.Enabled) { Tip = availability.Tip };

    private static GameMenuItem Waiting(GameMenuAction action, string label, string? key, bool checkbox) =>
        new(action, label, key, checkbox, false, false) { Tip = ControlTips.Unavailable(label.TrimEnd('…')) };

    /// <summary>Makes a line.</summary>
    /// <remarks>
    /// <para>Purpose: Groups the entries.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: An entry that does nothing and has no words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static GameMenuItem Line() => new(GameMenuAction.Separator, string.Empty, null, false, false, false) { Tip = string.Empty };
}
