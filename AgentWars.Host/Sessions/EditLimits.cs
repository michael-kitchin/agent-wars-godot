using AgentWars.Core.Edits;

namespace AgentWars.Host.Sessions;

/// <summary>Bounds the lists that an edit may put into the match.</summary>
/// <remarks>
/// <para>Purpose: Every edit comes from a client and stays in the match, in its file and in the seat's view. Without a bound, a client could fill the host's memory and make a view too long to send.</para>
/// <para>When to use: On each edit of a person, before the rules look at it.</para>
/// <para>Expected outcome: Null for an edit that the rules may look at, or the refusal text. The bounds are far above what a player needs, so nobody meets them by playing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class EditLimits
{
    /// <summary>The most waypoints of one patrol.</summary>
    public const int MaxWaypoints = 64;

    /// <summary>The most entries of one build queue.</summary>
    public const int MaxQueueEntries = 100;

    /// <summary>Checks the length of an edit's list.</summary>
    /// <remarks>
    /// <para>Purpose: Names the list that is too long, so a player who meets the bound knows what to shorten.</para>
    /// <para>When to use: By <see cref="SeatRequests"/>.</para>
    /// <para>Expected outcome: Null, or one sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edit">The edit, or null when the client sent none, which the rules refuse.</param>
    public static string? Refusal(SeatEdit? edit) => edit switch
    {
        AssignOrderEdit { Waypoints: { IsDefault: false, Length: > MaxWaypoints } } => $"A patrol can have at most {MaxWaypoints} waypoints.",
        SetQueueEdit { Entries: { IsDefault: false, Length: > MaxQueueEntries } } => $"A build queue can have at most {MaxQueueEntries} entries.",
        _ => null,
    };
}
