using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;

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
internal sealed class OptionRequests(HostedMatch match, SeatId? hostSeat)
{
    /// <summary>Tells whether the holder of a seat may change the options.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a view tell the client whether to offer the controls.</para>
    /// <para>When to use: When a view is made for a client.</para>
    /// <para>Expected outcome: True when the seat is the host seat. A vacant host seat has no holder, so nobody can.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat the client holds, or null.</param>
    public bool MayChange(SeatId? seat) => hostSeat is { } host && seat == host;

    /// <summary>Applies or refuses a request.</summary>
    /// <remarks>
    /// <para>Purpose: Checks who sent it and what it holds, then changes the match.</para>
    /// <para>When to use: For a change request, with the seat that the connection holds.</para>
    /// <para>Expected outcome: Null when the options changed. Otherwise the rejection to send, and nothing changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat the connection holds, or null.</param>
    /// <param name="request">The request.</param>
    public RequestRejected? Change(SeatId? seat, ChangeOptionsRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!MayChange(seat))
        {
            return new RequestRejected(RejectionReason.NotHostSeat, "Only the host seat can change the options.");
        }

        if (!IsValid(request.Agreements))
        {
            return new RequestRejected(RejectionReason.InvalidOptions, "The options are missing a value.");
        }

        GameLog.Debug("The host seat changes the options");
        match.ChangeOptions(new DiplomacyChoice(request.AiMessages, request.Agreements));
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
