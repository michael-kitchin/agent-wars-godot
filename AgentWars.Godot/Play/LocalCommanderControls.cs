using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Host.Commanders;
using AgentWars.Host.Runner;

namespace AgentWars.Godot.Play;

/// <summary>The commander controls of a match that runs in this process.</summary>
/// <remarks>
/// <para>Purpose: Forwards the Start and Stop button, the tool groups, the commander popover and the reports to the match's own <see cref="CommanderControls"/> and news.</para>
/// <para>When to use: By <see cref="MatchSession"/> for a match that this process hosts.</para>
/// <para>Expected outcome: Every request is queued on the host and never blocks a frame.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="match">The running match.</param>
internal sealed class LocalCommanderControls(LocalMatch match) : ICommanderControls
{
    /// <inheritdoc />
    public bool PlanningOn => match.Commanders.PlanningOn;

    /// <inheritdoc />
    public bool AnySideHasModel => match.Commanders.AnySideHasModel;

    /// <inheritdoc />
    public void TogglePlanning()
    {
        if (match.Commanders.PlanningOn)
        {
            match.Commanders.Stop();
        }
        else if (match.Commanders.AnySideHasModel)
        {
            match.Commanders.Start();
        }
    }

    /// <inheritdoc />
    public void ChangeTools(ImmutableArray<string> groups, bool events) => match.Commanders.ChangeTools(groups, events);

    /// <inheritdoc />
    public void ChangeCommander(SeatId seat, CommanderSetup setup) => match.Commanders.Change(seat, setup);

    /// <inheritdoc />
    public void DescribeCommander(SeatId seat, AgentWars.Core.State.SeatDoctrine? doctrine, string? nickname) => match.Commanders.Describe(seat, doctrine, nickname);

    /// <inheritdoc />
    public bool TryReadNews(out CommanderNewsItem? item) => match.News.TryRead(out item);
}
