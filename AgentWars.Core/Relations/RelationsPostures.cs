using AgentWars.Core.Campaigns;
using AgentWars.Core.Memories;
using AgentWars.Core.Operations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;

namespace AgentWars.Core.Relations;

/// <summary>Reads the posture of each AI side after a turn and whether its lead activity ran.</summary>
/// <remarks>
/// <para>Purpose: Follows the reference's readPostureReports and postureActing, which the port's state does not hold from turn to turn.</para>
/// <para>When to use: By <see cref="RelationsRecorder"/>, once for each turn that resolves.</para>
/// <para>Expected outcome: One entry for each AI side still in the match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class RelationsPostures
{
    /// <summary>Reads one entry for each AI side still in the match.</summary>
    /// <remarks>
    /// <para>Purpose: A seat with no stored posture is on the default and has not declared one.</para>
    /// <para>When to use: After a turn resolves.</para>
    /// <para>Expected outcome: The entries in seat order. The human seats and the seats that are out get none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state after the turn.</param>
    /// <param name="turn">The turn that ended.</param>
    /// <param name="playback">The playback of the turn, which lists the missile launches, or null.</param>
    /// <returns>The entries.</returns>
    public static IEnumerable<PostureEntry> Read(MatchState state, int turn, TurnPlayback? playback)
    {
        foreach (MatchSeat seat in state.Seats.Where(candidate => candidate.Kind == SeatKind.Ai && candidate.IsActive))
        {
            Posture posture = seat.Memory.Posture?.Posture ?? Postures.Default;
            bool launched = playback is not null && playback.Launches.Any(launch => launch.Owner == Owner.Of(seat.Id));
            yield return new PostureEntry(seat.Id, turn, posture, seat.Memory.Posture is not null, Acting(posture, seat.Memory, launched));
        }
    }

    /// <summary>Tells whether the activity that a posture leads ran.</summary>
    /// <remarks>
    /// <para>Purpose: Overland leads with the land campaign assaulting, maritime with a sea operation in transit or assault, blitz with an air operation and strangle with a missile launch.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: True when the lead activity ran.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="posture">The posture.</param>
    /// <param name="memory">The seat's memory after the turn.</param>
    /// <param name="launched">Whether the seat launched a missile in the turn.</param>
    /// <returns>Whether it ran.</returns>
    private static bool Acting(Posture posture, CommanderMemory memory, bool launched) => posture switch
    {
        Posture.Overland => memory.Campaign is { Phase: CampaignPhase.Assault } campaign && campaign.ApproachOrLand == CampaignApproach.Land,
        Posture.Maritime => memory.Operations.Any(operation => operation.Method == OperationMethod.Sea && operation.Phase is OperationPhase.Transit or OperationPhase.Assault),
        Posture.Blitz => memory.Operations.Any(operation => operation.Method == OperationMethod.Air),
        _ => launched,
    };
}
