using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Panels;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>What the client hands to a match screen when a match has started.</summary>
/// <remarks>
/// <para>Purpose: Groups the client's own parts, so that <see cref="MatchLaunch.Build"/> needs two arguments.</para>
/// <para>When to use: Built by the game client once, at its setup.</para>
/// <para>Expected outcome: Every part is set.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record MatchLaunchContext
{
    /// <summary>The launch options.</summary>
    public required MapLaunchOptions Options { get; init; }

    /// <summary>The player's saved display choices.</summary>
    public required ClientSettings Settings { get; init; }

    /// <summary>The control that the interface is added to.</summary>
    public required Control InterfaceRoot { get; init; }

    /// <summary>The keys, model list and last game of the commanders.</summary>
    public required CommanderDesk Commanders { get; init; }

    /// <summary>The new-game screen.</summary>
    public required LobbyScreen Lobby { get; init; }

    /// <summary>The layer that shows every tip, or null.</summary>
    public TooltipLayer? Tips { get; init; }

    /// <summary>Opens and closes the new-game screen over a match.</summary>
    public required NewGameOverMatch OverMatch { get; init; }

    /// <summary>Tells whether a match is on screen now.</summary>
    public required Func<bool> HasMatch { get; init; }

    /// <summary>What to do when the player leaves the match for the new-game screen.</summary>
    public required Action Leave { get; init; }

    /// <summary>What a hosted match needs from this computer, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The door's launch limit and the stand-in for the Players tab.</para>
    /// <para>When to use: Set by the client.</para>
    /// <para>Expected outcome: Null in solo play and for a guest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public NetworkPlay? Network { get; init; }

    /// <summary>Gets the links to the client's file flows, or null.</summary>
    public MatchFileLinks? FileLinks { get; init; }
}

/// <summary>Makes the match screen of a started match, and checks the options that start one by themselves.</summary>
/// <remarks>
/// <para>Purpose: Keeps the game client short. Nothing here holds state.</para>
/// <para>When to use: By <see cref="GameClient"/>, when a start has finished or when the installed maps are known.</para>
/// <para>Expected outcome: A match screen, a sentence or a model to start.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class MatchLaunch
{
    /// <summary>Makes the match screen of a started match.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the screen the started match, the options and the client's parts, and hooks up the three ways out of it.</para>
    /// <para>When to use: When a start has finished with no failure.</para>
    /// <para>Expected outcome: A node that the caller adds to the tree.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="started">The finished start.</param>
    /// <param name="chosen">The new-game screen's model at the time of Start, or null.</param>
    /// <param name="context">The client's parts.</param>
    public static PlayedMatch Build(Started started, LobbyModel? chosen, MatchLaunchContext context)
    {
        string relief = context.Options.ReliefGiven ? context.Options.Relief : ClientSettings.NameOf(context.Settings.Relief);
        var played = new PlayedMatch
        {
            Name = "PlayedMatch",
            Start = started,
            Options = context.Options,
            Relief = relief,
            Settings = context.Settings,
            InterfaceRoot = context.InterfaceRoot,
            Look = context.Options.Look is string look ? AgentWars.Core.Geometry.HexCell.TryParse(look) : null,
            Desk = context.Commanders,
            CommanderSeeds = !started.Seeds.IsDefault ? started.Seeds : chosen is not null && context.Options.Match is null ? context.Commanders.SeedsOf(chosen) : default,
            RememberCommanders = (last, key) => context.Commanders.Remember(last, key, context.Lobby),
            Tips = context.Tips,
            Network = context.Network,
            FileLinks = context.FileLinks,
            NewGameIsOpen = () => context.Lobby.Visible && context.Lobby.OverMatch,
            ResultAside = context.OverMatch.SetAside,
        };
        played.LeaveChosen += context.Leave;
        played.NewGameRequested += () => context.OverMatch.Open(context.HasMatch());
        played.ResultReady += result => context.OverMatch.ShowResult(context.HasMatch(), result);
        return played;
    }

    /// <summary>Gives the sentence for a start that failed.</summary>
    /// <remarks>
    /// <para>Purpose: Logs the failure and chooses the words. A load names no path, neither in the sentence nor in the log.</para>
    /// <para>When to use: When the worker's start has faulted.</para>
    /// <para>Expected outcome: One sentence for the loading screen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="start">The faulted start.</param>
    /// <param name="loading">Whether the start was a load of a saved match.</param>
    public static string FailureSentence(Task<Started> start, bool loading)
    {
        Exception error = start.Exception?.GetBaseException() ?? new InvalidOperationException("The start failed");
        if (!loading)
        {
            AgentWars.Core.Logging.GameLog.Error(error, "The match could not be started");
            return Presentation.Diagnostics.FailureTexts.ForStart(start.Exception);
        }

        string sentence = Presentation.Diagnostics.FailureTexts.ForLoad(start.Exception);
        AgentWars.Core.Logging.GameLog.Error(new InvalidOperationException(sentence), "The saved match could not be loaded ({0})", error.GetType().Name);
        return sentence;
    }

    /// <summary>Checks the map and the number of sides of <c>match=</c> against what is installed.</summary>
    /// <remarks>
    /// <para>Purpose: A launch option that cannot be carried out is a sentence and not a crash.</para>
    /// <para>When to use: When the worker's read of the installed maps has finished and <c>match=</c> was given.</para>
    /// <para>Expected outcome: The model to start, or null with the sentence that says why not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The launch options.</param>
    /// <param name="maps">The installed maps.</param>
    /// <param name="refusal">The sentence when there is no model.</param>
    public static LobbyModel? ModelOf(MapLaunchOptions options, ImmutableArray<MapSummary> maps, out string? refusal)
    {
        string id = options.Match!;
        MapSummary? summary = maps.FirstOrDefault(map => string.Equals(map.Id, id, StringComparison.Ordinal));
        refusal = null;
        if (summary is null)
        {
            refusal = $"The map '{id}' is not installed.";
            return null;
        }

        if (options.Sides > summary.MaxSides)
        {
            refusal = $"The map '{id}' takes at most {summary.MaxSides} sides, and sides={options.Sides} was given.";
            return null;
        }

        LobbyModel model = LobbyModel.Create(maps, id);
        while (model.Rows.Length < options.Sides)
        {
            model = model.AddSide();
        }

        return options.Battles.Applied(options.Observe ? model.WithObserveOnly(true) : model);
    }
}
