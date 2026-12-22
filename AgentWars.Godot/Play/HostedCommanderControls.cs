using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Host.Commanders;
using AgentWars.Host.Hosting;

namespace AgentWars.Godot.Play;

/// <summary>The commander controls of the host player of a hosted game.</summary>
/// <remarks>
/// <para>Purpose: The user decided that the keys, the activity log and the commander controls belong to the host only, so the host player plays the Command tab of a hosted match as in a solo match. The controls read the match that the hosted game runs at the time, which changes with each new match, and do nothing while no match runs. A guest has none of this.</para>
/// <para>When to use: By <see cref="HostingMatchSession"/>, built when the host player attaches to the game.</para>
/// <para>Expected outcome: Each request is queued on the host and never blocks a frame. A key travels only inside this process, from the commander pop-over to the host's queue.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="game">The hosted game.</param>
internal sealed class HostedCommanderControls(HostedGame game) : ICommanderControls
{
    /// <summary>The controls of the match that runs now, or null before one has started.</summary>
    private CommanderControls? Controls => game.Run?.Commanders;

    /// <inheritdoc />
    public bool PlanningOn => Controls?.PlanningOn == true;

    /// <inheritdoc />
    public bool AnySideHasModel => Controls?.AnySideHasModel == true;

    /// <inheritdoc />
    public void TogglePlanning()
    {
        if (Controls is not { } controls)
        {
            return;
        }

        if (controls.PlanningOn)
        {
            controls.Stop();
        }
        else if (controls.AnySideHasModel)
        {
            controls.Start();
        }
    }

    /// <inheritdoc />
    public void ChangeTools(ImmutableArray<string> groups, bool events) => Controls?.ChangeTools(groups, events);

    /// <inheritdoc />
    public void ChangeCommander(SeatId seat, CommanderSetup setup) => Controls?.Change(seat, setup);

    /// <inheritdoc />
    public void DescribeCommander(SeatId seat, AgentWars.Core.State.SeatDoctrine? doctrine, string? nickname) => Controls?.Describe(seat, doctrine, nickname);

    /// <inheritdoc />
    public bool TryReadNews(out CommanderNewsItem? item) => game.News.TryRead(out item);
}
