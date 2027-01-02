using AgentWars.Godot.Battles;
using AgentWars.Godot.Replay;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Replay;

namespace AgentWars.Godot.Play;

/// <summary>What the match gives the playback of its past battles.</summary>
internal sealed partial class PlayedMatch
{
    /// <summary>Gives the parts of the stage of past battles.</summary>
    private PastBattleStageParts PastBattleParts() => new()
    {
        Loading = new BattleLoadingParts
        {
            Parent = this,
            World = _map!,
            Loaded = Start.Loaded,
            Gate = Start.Gate,
            Relief = () => Options.ReliefGiven ? MapLoader.ParseRelief(Options.Relief) : Settings.Relief,
        },
        Chrome = _chrome!,
        Settings = Settings,
        Tips = Tips,
        Seats = PlaybackSeats,
    };

    /// <summary>Gives who looks at a past battle, from the live view.</summary>
    private StageSeats PlaybackSeats()
    {
        bool observing = _live!.Shown?.Board.IsObserving ?? Options.Observe;
        IReadOnlySet<AgentWars.Core.Seats.SeatId> ai = _live!.Shown?.View.Seats.Where(seat => seat.Kind == AgentWars.Core.Seats.SeatKind.Ai).Select(seat => seat.Id).ToHashSet() ?? [];
        return new StageSeats(observing ? null : _live!.Shown?.Viewer, observing, ai);
    }

    /// <summary>Gives the loads of battle scenes that may still read the elevation pack, after ending the playback's.</summary>
    private Task? PlaybackWorkers()
    {
        Task[] running = [.. new[] { _battles?.Workers, _replay?.CloseStage() }.OfType<Task>()];
        return running.Length == 0 ? null : Task.WhenAll(running);
    }
}
