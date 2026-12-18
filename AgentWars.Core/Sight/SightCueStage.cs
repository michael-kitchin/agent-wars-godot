using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Sight;

/// <summary>The step of a turn that works out the sight cues and keeps their memory.</summary>
/// <remarks>
/// <para>Purpose: A port of the reference's <c>buildSightCuesForReady</c>: it runs only when the option and fog of war are both on, and rewrites the memory every turn, also while humans play.</para>
/// <para>When to use: Once at the start of resolving a strategic turn, on the state that is about to be resolved.</para>
/// <para>Expected outcome: The lines of every active AI seat, and the state with the new memory. A fault is logged and the turn goes on without lines and with the memory unchanged.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SightCueStage
{
    /// <summary>Runs the step.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the whole rule in one place, so the host adds a single call.</para>
    /// <para>When to use: Before <c>NeutralTransports.Prepare</c> or anything else moves a unit.</para>
    /// <para>Expected outcome: No lines and the same state when the option or fog is off, or no AI seat is active. Otherwise the lines and the state with the memory. It draws no random number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state about to be resolved.</param>
    public static (MatchState State, ImmutableArray<SightBeam> Beams) Run(GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        if (!state.Settings.SightCues || !state.Settings.FogOfWar)
        {
            return (state, []);
        }

        ImmutableArray<SeatId> spotters = [.. state.Seats.Where(seat => seat.Kind == SeatKind.Ai && seat.IsActive).Select(seat => seat.Id)];
        if (spotters.IsEmpty)
        {
            return (state, []);
        }

#pragma warning disable CA1031 // A fault in the computation must not stop the turn, whatever went wrong.
        try
        {
            SightCueResult result = SightCues.Compute(map, state, spotters);
            return (state with { SightCueMemory = result.Memory }, result.Beams);
        }
        catch (Exception exception)
#pragma warning restore CA1031
        {
            GameLog.Error(exception, "The sight cues of turn {0} could not be worked out, so this turn has none", state.TurnNumber);
            return (state, []);
        }
    }
}
