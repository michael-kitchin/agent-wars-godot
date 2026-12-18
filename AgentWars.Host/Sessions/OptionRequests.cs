using AgentWars.Core.State;
using AgentWars.Core.Battles;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions.Battles;
using AgentWars.Host.Saving;

namespace AgentWars.Host.Sessions;

/// <summary>Answers a request to change the options for messages and agreements.</summary>
/// <remarks>
/// <para>Purpose: Keeps the rule of who may change the options, and the check of the values, apart from the session's loop.</para>
/// <para>When to use: One for a session. The loop calls <see cref="Change"/> for each such request.</para>
/// <para>Expected outcome: Only the client that holds the host seat changes them, in any phase of that seat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="match">The match whose options change.</param>
/// <param name="hostSeat">The seat that may change them, or null when no seat may.</param>
/// <param name="keeper">The keeper that is told of each change.</param>
internal sealed class OptionRequests(HostedMatch match, SeatId? hostSeat, SessionKeeper keeper)
{
    /// <summary>Tells whether the holder of a seat may change the options.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a view tell the client whether to offer the controls.</para>
    /// <para>When to use: When a view is made for a client.</para>
    /// <para>Expected outcome: True when the seat is the host seat. With no human seat, only the local observer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat the client holds, or null.</param>
    /// <param name="localObserver">Whether the client is the observer that the host's own process made. With no human seat there is no host seat, and that observer counts as the host, as the reference's watcher can change options. A socket never makes one.</param>
    public bool MayChange(SeatId? seat, bool localObserver = false) => hostSeat is { } host ? seat == host : localObserver;

    /// <summary>Applies or refuses a request.</summary>
    /// <remarks>
    /// <para>Purpose: Checks who sent it and what it holds, then changes the match.</para>
    /// <para>When to use: For a change request, with the seat that the connection holds.</para>
    /// <para>Expected outcome: Null when the options changed. Otherwise the rejection to send, and nothing changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat the connection holds, or null.</param>
    /// <param name="localObserver">Whether the connection is the host's own observer.</param>
    /// <param name="request">The request.</param>
    public RequestRejected? Change(SeatId? seat, bool localObserver, ChangeOptionsRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!MayChange(seat, localObserver))
        {
            return new RequestRejected(RejectionReason.NotHostSeat, "Only the host seat can change the options.");
        }

        if (!IsValid(request.Agreements))
        {
            return new RequestRejected(RejectionReason.InvalidOptions, "The options are missing a value.");
        }

        if (request.BeatLimit is { } limit && limit != AiOnlyBeatLimit.Unlimited && AiOnlyBeatLimit.FromStored(limit) is null)
        {
            return new RequestRejected(RejectionReason.InvalidOptions, "The beat limit must be 20, 30, 40, 50, 100 or unlimited.");
        }

        if ((request.AiOnlyBattles is { } mode && !Enum.IsDefined(mode)) || (request.HumanBattles is { } humans && !Enum.IsDefined(humans)))
        {
            return new RequestRejected(RejectionReason.InvalidOptions, "The battle options are not known.");
        }

        if (HumanOptionChange.Check(request) is { } refusal)
        {
            return new RequestRejected(RejectionReason.InvalidOptions, refusal);
        }

        GameLog.Debug("The host seat changes the options");
        DiplomacyChoice choice = new(request.AiMessages, request.Agreements);
        Func<MatchState, MatchState> change = state => HumanOptionChange.Apply(SightCueOptionChange.Apply(BattleOptionChange.Apply(DiplomacyOptionChange.Apply(state, choice), request), request.SightCues), request);
        match.ChangeOptions(change);
        keeper.Changed("options", change);
        return null;
    }

    /// <summary>Tells whether every allowance is a known value.</summary>
    /// <remarks>
    /// <para>Purpose: A process can send an allowance that no name stands for, which a socket never carries.</para>
    /// <para>When to use: Before the options are applied.</para>
    /// <para>Expected outcome: False for a missing set or an undefined allowance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The allowances, or null.</param>
    private static bool IsValid(AgreementOptions? options) =>
        options is not null && Enum.GetValues<AgreementKind>().All(kind => Enum.IsDefined(options.For(kind)));
}
