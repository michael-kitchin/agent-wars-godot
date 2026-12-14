using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Diplomacy;

/// <summary>What the match options allow with the sides that are still in the match.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>sideAgreementAvailability.ts</c>.</para>
/// <para>When to use: Through <see cref="Read"/>, when a gate or a limit needs the caps.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Options">The options.</param>
/// <param name="ActiveSeats">The seats still in the match.</param>
/// <param name="OpponentCount">The number of other sides for each side that is in.</param>
/// <param name="Caps">The caps.</param>
/// <param name="OnePerSideKinds">The kinds that allow one agreement for each partner.</param>
/// <param name="Kinds">The kinds that are offered.</param>
public sealed record AgreementAvailability(AgreementOptions Options, ImmutableArray<SeatId> ActiveSeats, int OpponentCount, AgreementCaps Caps, IReadOnlySet<AgreementKind> OnePerSideKinds, IReadOnlyList<AgreementKind> Kinds)
{
    /// <summary>Reads the availability from a match.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the seats that are still in the match and applies the options to that count.</para>
    /// <para>When to use: When a gate or a limit needs to know which kinds are offered.</para>
    /// <para>Expected outcome: The availability for the state's options and seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    public static AgreementAvailability Read(MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Trace("Reading which agreements are available");
        ImmutableArray<SeatId> active = [.. state.Seats.Where(seat => seat.IsActive).Select(seat => seat.Id)];
        int opponents = Math.Max(0, active.Length - 1);
        AgreementOptions options = state.Settings.Diplomacy.Agreements;
        AgreementCaps caps = AgreementCapRules.Caps(options, opponents);
        return new AgreementAvailability(options, active, opponents, caps, AgreementCapRules.OnePerSideKinds(options), AgreementCapRules.AvailableKinds(caps));
    }

    /// <summary>The limits of this availability.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the caps and one-per-side kinds in the form that recording and enforcement take.</para>
    /// <para>When to use: When agreements are recorded or enforced.</para>
    /// <para>Expected outcome: The caps with the one-per-side kinds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AgreementLimitSet Limits => new(Caps, OnePerSideKinds);
}
