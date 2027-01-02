using AgentWars.Godot.Battles;
using AgentWars.Godot.Replay;
using AgentWars.Godot.Terrain;
using AgentWars.Godot.Chrome;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Replay;

namespace AgentWars.Godot.Play;

/// <summary>What the match gives the stage of past battles of its playback.</summary>
internal sealed record PlaybackStagingLinks
{
    /// <summary>The node that a past battle's scene goes under.</summary>
    public required global::Godot.Node Parent { get; init; }

    /// <summary>The world map.</summary>
    public required MatchMap World { get; init; }

    /// <summary>The map and session that the start made.</summary>
    public required Started Start { get; init; }

    /// <summary>The launch options.</summary>
    public required MapLaunchOptions Options { get; init; }

    /// <summary>The player's saved display choices.</summary>
    public required ClientSettings Settings { get; init; }

    /// <summary>The match's chrome.</summary>
    public required MatchChrome Chrome { get; init; }

    /// <summary>The tip layer, or null.</summary>
    public TooltipLayer? Tips { get; init; }

    /// <summary>Gives the live view that the world map shows, or null.</summary>
    public required Func<PlaybackRunner.PendingView?> Shown { get; init; }
}

/// <summary>Gives the stage of past battles what it needs from a running match.</summary>
/// <remarks>
/// <para>Purpose: A past battle is drawn with the match's map, settings and chrome, and seen by whoever looks at the live view.</para>
/// <para>When to use: When playback makes its stage.</para>
/// <para>Expected outcome: The parts of the stage.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class PlaybackStaging
{
    /// <summary>Gives the parts of the stage of past battles.</summary>
    /// <param name="links">What the match gives.</param>
    /// <returns>The parts.</returns>
    public static PastBattleStageParts Parts(PlaybackStagingLinks links) => new()
    {
        Loading = new BattleLoadingParts
        {
            Parent = links.Parent,
            World = links.World,
            Loaded = links.Start.Loaded,
            Gate = links.Start.Gate,
            Relief = () => links.Options.ReliefGiven ? MapLoader.ParseRelief(links.Options.Relief) : links.Settings.Relief,
        },
        Chrome = links.Chrome,
        Settings = links.Settings,
        Tips = links.Tips,
        Seats = () => Seats(links),
    };

    /// <summary>Gives who looks at a past battle, from the live view.</summary>
    /// <param name="links">What the match gives.</param>
    /// <returns>The seats.</returns>
    private static StageSeats Seats(PlaybackStagingLinks links)
    {
        var shown = links.Shown();
        bool observing = shown?.Board.IsObserving ?? links.Options.Observe;
        IReadOnlySet<SeatId> ai = shown?.View.Seats.Where(seat => seat.Kind == SeatKind.Ai).Select(seat => seat.Id).ToHashSet() ?? [];
        return new StageSeats(observing ? null : shown?.Viewer, observing, ai);
    }
}
