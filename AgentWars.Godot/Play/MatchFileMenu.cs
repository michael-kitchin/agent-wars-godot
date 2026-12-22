using AgentWars.Host.Replay;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Players;
using AgentWars.Presentation.Replay;

namespace AgentWars.Godot.Play;

/// <summary>What the client lets the played match do with files.</summary>
/// <remarks>
/// <para>Purpose: Carries the one action that lies outside the match, opening the Load game flow, and the name of the file the match was loaded from.</para>
/// <para>When to use: Made by the client for each match and handed to the played match.</para>
/// <para>Expected outcome: A plain record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Load">Opens Load game….</param>
/// <param name="LoadedName">The name of the file that the match was loaded from, or null for a match that was not loaded.</param>
internal sealed record MatchFileLinks(Action Load, string? LoadedName);

/// <summary>What the game menu reads and does for the replay of the match.</summary>
/// <remarks>
/// <para>Purpose: Names the replay's signals once, so the menu and the P key decide from the same facts.</para>
/// <para>When to use: Made by the played match when the game menu is built.</para>
/// <para>Expected outcome: A plain record of functions.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="On">Whether replay is on.</param>
/// <param name="InBattle">Whether a tactical battle is open.</param>
/// <param name="Toggle">Turns replay on, or off when it is on.</param>
/// <param name="Leave">Leaves replay, and does nothing when it is off.</param>
internal sealed record ReplayLinks(Func<bool> On, Func<bool> InBattle, Action Toggle, Action Leave)
{
    /// <summary>Gets what the battle screen says about the replay of its beats: whether the scene is on screen, and whether it is busy, or null while no battle host exists.</summary>
    public Func<(bool Shows, bool Busy)>? Battle { get; init; }
}

/// <summary>What the file entries of the game menu read from the played match.</summary>
/// <remarks>
/// <para>Purpose: Names the signals once, so Save game, Load game and the replay all decide from the same facts.</para>
/// <para>When to use: Made by the played match when the game menu is built.</para>
/// <para>Expected outcome: A plain record of functions.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Busy">Whether a turn or beat is playing back, a battle opens or ends, or the host is thinking. A battle whose beat is being planned on screen is not busy.</param>
/// <param name="Ready">The state of the Ready button, which is the battle's while a battle is on screen.</param>
/// <param name="MatchOver">Whether the match has ended or the connection closed.</param>
/// <param name="NewGameOpen">Whether the new-game screen is open over the match.</param>
/// <param name="Kind">Whether the match is solo, or this player is a guest or the host of other players.</param>
/// <param name="SuggestedName">The file name that the Save dialog suggests, from the map, the turn and the beat of an open battle.</param>
internal sealed record MatchFileSources(Func<bool> Busy, Func<ReadyState?> Ready, Func<bool> MatchOver, Func<bool> NewGameOpen, Func<LeaveKind> Kind, Func<string> SuggestedName)
{
    /// <summary>Gets the links to the client, or null when the match has none.</summary>
    public MatchFileLinks? Links { get; init; }

    /// <summary>Gets the replay's signals, or null when the match has no replay.</summary>
    public ReplayLinks? Replay { get; init; }

    /// <summary>Gets whether this computer hosts the network game of the match, or null for solo play.</summary>
    public Func<bool>? Hosted { get; init; }
}

/// <summary>Decides and runs the game menu's file entries for a played match.</summary>
/// <remarks>
/// <para>Purpose: Turns the match's signals into the input records of the Presentation rules, and opens the Save dialog.</para>
/// <para>When to use: One for each played match, given to the game menu.</para>
/// <para>Expected outcome: The menu shows each entry's state and tip from <see cref="SaveLoadAvailability"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class MatchFileMenu
{
    /// <summary>The signals of the match.</summary>
    private readonly MatchFileSources _sources;

    /// <summary>The match's session, which holds the access to the file.</summary>
    private readonly IMatchSession _session;

    /// <summary>Opens the Save dialog, which the chrome owns and frees.</summary>
    private readonly Action _openSaving;

    /// <summary>Opens Load game…, or null when the client gave no link.</summary>
    private readonly Action? _load;

    /// <summary>Sets the menu's file entries up.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the Save flow and keeps the signals.</para>
    /// <para>When to use: When the match's chrome is built.</para>
    /// <para>Expected outcome: The flow is a child of the chrome.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="chrome">The match's chrome, which holds the flow and shows its toast.</param>
    /// <param name="session">The match's session.</param>
    /// <param name="settings">This computer's settings.</param>
    /// <param name="sources">The signals of the match.</param>
    public MatchFileMenu(MatchChrome chrome, IMatchSession session, ClientSettings settings, MatchFileSources sources)
    {
        _sources = sources;
        _session = session;
        var saving = new SaveGameFlow(settings, () => _session.Files, sources.SuggestedName, chrome.Toast);
        chrome.AddChild(saving);
        _openSaving = saving.Open;
        _load = sources.Links?.Load;
        if (sources.Links?.LoadedName is { } loaded)
        {
            chrome.Toast(SaveLoadMessages.Loaded(loaded));
        }
    }

    /// <summary>Says whether a turn or beat is resolving, which holds Save game and Load game.</summary>
    /// <remarks>
    /// <para>Purpose: The one function that every entry uses, so none disagrees. It is true while a playback runs, a battle opens or ends, or this seat has pressed Ready for the turn or the beat on screen, or every seat has. A beat that is being planned does not count, so a player may save while giving a battle's orders, as in the reference. After the match has ended the Ready button no longer says anything about a turn, so only the playback counts.</para>
    /// <para>When to use: When the menu opens.</para>
    /// <para>Expected outcome: True while the match is busy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Resolving() => _sources.Busy() || (!_sources.MatchOver() && _sources.Ready()?.Mode is ReadyMode.Unready or ReadyMode.Resolving);

    /// <summary>Gives the input of the Save and Load rules.</summary>
    /// <remarks>
    /// <para>Purpose: Copies the match's signals into the Presentation record.</para>
    /// <para>When to use: When the menu opens.</para>
    /// <para>Expected outcome: A record for <see cref="SaveLoadAvailability"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SaveLoadInput SaveLoad() => new(true, _sources.MatchOver(), Resolving(), _sources.NewGameOpen(), _sources.Kind(), _sources.Replay?.On() == true) { Hosted = _sources.Hosted?.Invoke() == true };

    /// <summary>Gives the input of the Playback rules.</summary>
    /// <remarks>
    /// <para>Purpose: Copies the match's signals into the Presentation record, the same one that the P key reads.</para>
    /// <para>When to use: When the menu opens and when replay is asked for.</para>
    /// <para>Expected outcome: A record for <see cref="ReplayAvailability"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ReplayInput ReplayFacts() => new(_sources.Replay?.InBattle() == true, Resolving(), _sources.MatchOver() && _session.Files is null, _sources.Replay?.On() == true) { ShowsBattle = _sources.Replay?.Battle?.Invoke().Shows == true, BeatBusy = _sources.Replay?.Battle?.Invoke().Busy == true };

    /// <summary>Leaves replay before a menu entry that changes or saves the match.</summary>
    /// <remarks>
    /// <para>Purpose: Save game…, Load game… and New game… leave replay first and then run, as the reference's do.</para>
    /// <para>When to use: Before those entries act.</para>
    /// <para>Expected outcome: Replay is off and the present is shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void LeaveReplay() => _sources.Replay?.Leave();

    /// <summary>Turns replay on or off.</summary>
    /// <remarks>
    /// <para>Purpose: Runs Playback… of the game menu, which is the same as the P key.</para>
    /// <para>When to use: When the menu entry is chosen.</para>
    /// <para>Expected outcome: Replay starts, or its refusal shows as a toast, or replay is left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Playback() => _sources.Replay?.Toggle();

    /// <summary>Opens Load game….</summary>
    /// <remarks>
    /// <para>Purpose: Runs Load game… of the game menu.</para>
    /// <para>When to use: When the menu entry is chosen.</para>
    /// <para>Expected outcome: The client's flow opens when the rules allow a load.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Load()
    {
        if (SaveLoadAvailability.Load(SaveLoad()).Enabled)
        {
            LeaveReplay();
            _load?.Invoke();
        }
    }

    /// <summary>Opens the Save dialog.</summary>
    /// <remarks>
    /// <para>Purpose: Runs Save game….</para>
    /// <para>When to use: When the menu entry is chosen.</para>
    /// <para>Expected outcome: The system's dialog opens when the rules allow the save.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Save()
    {
        if (SaveLoadAvailability.Save(SaveLoad()).Enabled && _session.Files is not null)
        {
            LeaveReplay();
            _openSaving();
        }
    }
}
