using System.Collections.Immutable;
using AgentWars.Core.Views;

namespace AgentWars.Host.Sessions;

/// <summary>Says which watchers may not read other sides' service records, and takes those records out.</summary>
/// <remarks>
/// <para>Purpose: A knocked-out player who watches every side while another human still plays is still a player of the match, so the records of the sides that play on stay hidden until it ends. That player has no units left, so no record is theirs to read.</para>
/// <para>When to use: Before a view or births built for an observer are sent.</para>
/// <para>Expected outcome: Every other observer, and everyone once the match has ended, reads every record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ServiceRecordAccess
{
    /// <summary>Tells whether an observing client must get no records.</summary>
    /// <param name="match">The match.</param>
    /// <param name="claims">The seat claims.</param>
    /// <param name="client">The observing client.</param>
    public static bool IsHiddenFrom(HostedMatch match, SeatClaims claims, ClientConnection client) =>
        match.State.Result is null
        && claims.SeatOf(client) is not null
        && match.State.Seats.Any(seat => seat.CountsAsHuman && seat.IsActive);

    /// <summary>Takes the records off the units of a view.</summary>
    /// <param name="view">A view, which carries a watched seat's records on its own units.</param>
    public static MatchView Without(MatchView view) =>
        view with { Own = view.Own with { Units = [.. view.Own.Units.Select(unit => unit with { Service = null })] } };

    /// <summary>Takes the records off births.</summary>
    /// <param name="births">The births.</param>
    public static ImmutableArray<UnitBirth> Without(ImmutableArray<UnitBirth> births) =>
        [.. births.Select(birth => birth with { Service = null })];
}
