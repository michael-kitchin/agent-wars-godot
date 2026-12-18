using AgentWars.Core.State;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Logging;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Host.Saving;

namespace AgentWars.Host.Sessions;

/// <summary>Answers a request to change the victory rule, the turn limit and the bonuses.</summary>
/// <remarks>
/// <para>Purpose: Keeps the check of who may change the rules, and of the values, apart from the session's loop. It uses the same right as <see cref="OptionRequests"/> and the same rejections.</para>
/// <para>When to use: One for a session. The loop calls <see cref="Change"/> for each such request.</para>
/// <para>Expected outcome: Only the host seat, or the local observer of a match with no human seat, changes the rules. A turn limit may not be earlier than the current turn, and the values must be offered ones. The request runs on the loop's thread between resolutions, so a change that arrives while a turn resolves counts for the turn after.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="match">The match whose rules change.</param>
/// <param name="options">The rule of who may change options.</param>
/// <param name="keeper">The keeper that is told of each change.</param>
internal sealed class RuleRequests(HostedMatch match, OptionRequests options, SessionKeeper keeper)
{
    /// <summary>Applies or refuses a request.</summary>
    /// <remarks>
    /// <para>Purpose: Checks who sent it and what it holds, then changes the match.</para>
    /// <para>When to use: For a change of the rules, with the seat that the connection holds.</para>
    /// <para>Expected outcome: Null when the rules changed. Otherwise the rejection to send, and nothing changes. Under Deathmatch the limit is dropped.</para>
    /// <para>Exceptions: An argument null exception when the request is null.</para>
    /// </remarks>
    /// <param name="seat">The seat the connection holds, or null.</param>
    /// <param name="localObserver">Whether the connection is the host's own observer.</param>
    /// <param name="request">The request.</param>
    public RequestRejected? Change(SeatId? seat, bool localObserver, ChangeRulesRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!options.MayChange(seat, localObserver))
        {
            return new RequestRejected(RejectionReason.NotHostSeat, "Only the host seat can change the options.");
        }

        if (request.Bonuses is not { } levels || !Enum.IsDefined(request.Rule) || !IsLevel(levels.Origin) || !IsLevel(levels.Terrain) || !IsLevel(levels.Weather) || !IsLevel(levels.Tech))
        {
            return new RequestRejected(RejectionReason.InvalidOptions, "The options are missing a value.");
        }

        if (request.Rule == VictoryRule.MostCityHexesAtTurnLimit)
        {
            if (request.TurnLimit is not { } limit || !VictorySettings.IsOffered(limit))
            {
                return new RequestRejected(RejectionReason.InvalidOptions, "The turn limit is not one of the offered limits.");
            }

            int turn = match.State.TurnNumber;
            if (limit < turn)
            {
                return new RequestRejected(RejectionReason.InvalidOptions, $"The turn limit cannot be earlier than the current turn, {turn}.");
            }
        }

        GameLog.Debug("The host seat changes the rules");
        VictorySettings victory = VictorySettings.ForRequest(request.Rule, request.TurnLimit);
        var bonuses = new MatchBonuses(levels.Origin, levels.Terrain, levels.Weather, levels.Tech, 1);
        Func<MatchState, MatchState> change = state => RuleOptionChange.Apply(state, victory, bonuses);
        match.ChangeOptions(change);
        keeper.Changed("rules", change);
        return null;
    }

    /// <summary>Tells whether a value is one of the bonus levels.</summary>
    /// <remarks>
    /// <para>Purpose: An unlisted level is refused and never replaced by a default.</para>
    /// <para>When to use: For each of the four levels.</para>
    /// <para>Expected outcome: True for Off, Low or High.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="level">The level.</param>
    private static bool IsLevel(BonusLevel level) => Enum.IsDefined(level);
}
