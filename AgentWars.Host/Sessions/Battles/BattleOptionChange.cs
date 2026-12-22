using AgentWars.Core.Battles;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions.Battles;

/// <summary>Applies the battle options of a change request to the state.</summary>
/// <remarks>
/// <para>Purpose: As the reference lets its Game Options dialog change AI-only battles and the beat limit during a match, and the port adds the mode of battles with humans. A request that names none changes nothing.</para>
/// <para>When to use: By the host seat's change of options, after the request is checked.</para>
/// <para>Expected outcome: The state holds the new settings, which count from the next offer, and the beat limit from the next beat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class BattleOptionChange
{
    /// <summary>Applies the options the request names.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves each option the request does not name as it was.</para>
    /// <para>When to use: By <see cref="OptionRequests"/>.</para>
    /// <para>Expected outcome: The changed state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="request">The checked request.</param>
    public static MatchState Apply(MatchState state, ChangeOptionsRequest request)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(request);
        BattleSettings now = state.Settings.Battles;
        int? limit = request.BeatLimit is null ? now.BeatLimit : AiOnlyBeatLimit.FromStored(request.BeatLimit);
        BattleSettings next = now with { AiOnly = request.AiOnlyBattles ?? now.AiOnly, BeatLimit = limit, WithHumans = request.HumanBattles ?? now.WithHumans };
        return next == now ? state : state with { Settings = state.Settings with { Battles = next } };
    }
}
