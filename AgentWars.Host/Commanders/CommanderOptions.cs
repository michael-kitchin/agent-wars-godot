using AgentWars.Core.Consultations;
using AgentWars.Core.Seats;

namespace AgentWars.Host.Commanders;

/// <summary>What a session needs to change its commanders during a match.</summary>
/// <remarks>
/// <para>Purpose: Groups the choices that only a client that can change commanders makes, so the session's options stay short.</para>
/// <para>When to use: Set on the session's options by the local match and by tests. The console program leaves it out.</para>
/// <para>Expected outcome: Without calls, a seat cannot be given a model during the match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record CommanderOptions
{
    /// <summary>The calls that a seat given a model during the match is led through.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that gets its first model later needs a commander built.</para>
    /// <para>When to use: Set it when the match may change commanders.</para>
    /// <para>Expected outcome: Null means that no seat can be given a model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IModelCalls? Calls { get; init; }

    /// <summary>What each led seat was set up with at the start.</summary>
    /// <remarks>
    /// <para>Purpose: A change is compared with it, so a setup that is the same restarts nothing.</para>
    /// <para>When to use: Set it with the led seats.</para>
    /// <para>Expected outcome: A seat missing here counts as changed by any setup.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyDictionary<SeatId, CommanderSetup>? Setups { get; init; }

    /// <summary>The board that keeps the status of each commander.</summary>
    /// <remarks>
    /// <para>Purpose: The seats that a model leads report their costs, tool uses and lines to it, and the session sets their states.</para>
    /// <para>When to use: Set it with the news queue that the client reads.</para>
    /// <para>Expected outcome: Null means that nothing is reported.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal CommanderStatusBoard? Board { get; init; }

    /// <summary>The consultation mode of a seat given a model during the match.</summary>
    /// <remarks>
    /// <para>Purpose: The same default as the seats led from the start.</para>
    /// <para>When to use: Leave it out.</para>
    /// <para>Expected outcome: Events.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConsultMode Mode { get; init; } = ConsultMode.Events;

    /// <summary>Whether the models plan when the match starts.</summary>
    /// <remarks>
    /// <para>Purpose: The Auto-start AI choice of the new-game screen.</para>
    /// <para>When to use: Set it from that choice.</para>
    /// <para>Expected outcome: True by default. Planning is also off when no seat has a model and a key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool PlanningOn { get; init; } = true;
}
