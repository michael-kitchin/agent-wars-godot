using System.Collections.Immutable;
using System.Globalization;

namespace AgentWars.Presentation.Lobby;

/// <summary>Words what the lobby waits for.</summary>
/// <remarks>
/// <para>Purpose: Turns the host's facts into the sentences of the lobby's footer, so that wording lives here and is tested without the host.</para>
/// <para>When to use: By the lobby screen for each state it receives.</para>
/// <para>Expected outcome: One sentence for each reason, in the order the host sent them. The sentences name a player by name and a seat by number.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LobbyWaiting
{
    /// <summary>The heading of the question before a start with empty seats.</summary>
    public const string ConfirmHeading = "Start with empty seats?";

    /// <summary>The label of the question's confirming button, which differs from the Start button under it.</summary>
    public const string ConfirmLabel = "Start without them";

    /// <summary>The sentence of one reason.</summary>
    /// <remarks>
    /// <para>Purpose: Words a single fact.</para>
    /// <para>When to use: By <see cref="Describe"/>.</para>
    /// <para>Expected outcome: A sentence with no final full stop, as the footer shows it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The reason.</param>
    /// <param name="dedicated">Whether the host has no player of its own, which changes what to do about an empty seat.</param>
    public static string Sentence(LobbyWaitInput reason, bool dedicated)
    {
        ArgumentNullException.ThrowIfNull(reason);
        string who = string.IsNullOrWhiteSpace(reason.Name) ? "the player" : reason.Name;
        return reason.Kind switch
        {
            WaitingKind.NeedsHome => $"Waiting for {who} to pick a home region",
            WaitingKind.PlayerAway => $"Waiting for {who} to come back, or for the seat to be released",
            WaitingKind.SeatEmpty => dedicated
                ? string.Create(CultureInfo.InvariantCulture, $"Seat {reason.Seat} has no player and will be left out")
                : string.Create(CultureInfo.InvariantCulture, $"Seat {reason.Seat} has no player. Close it or give it to an AI commander"),
            WaitingKind.NeedsTwoSides => "At least two sides are needed",
            _ => "The match cannot start yet",
        };
    }

    /// <summary>The sentences of every reason, each kind said once.</summary>
    /// <remarks>
    /// <para>Purpose: Words the whole footer. Empty seats, players who still pick a home and players who are away are each one sentence that names all of them, so the footer does not repeat itself for each seat.</para>
    /// <para>When to use: By the lobby screen.</para>
    /// <para>Expected outcome: One sentence for each kind of reason, in the order of the first reason of each kind. An empty list when nothing holds the start back. A kind with one reason reads as <see cref="Sentence"/> does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reasons">The reasons.</param>
    /// <param name="dedicated">Whether the host has no player of its own.</param>
    public static ImmutableArray<string> Describe(IEnumerable<LobbyWaitInput> reasons, bool dedicated)
    {
        ArgumentNullException.ThrowIfNull(reasons);
        ImmutableArray<string>.Builder lines = ImmutableArray.CreateBuilder<string>();
        foreach (IGrouping<WaitingKind, LobbyWaitInput> group in reasons.GroupBy(reason => reason.Kind))
        {
            LobbyWaitInput[] members = [.. group];
            lines.Add(members.Length == 1 ? Sentence(members[0], dedicated) : Group(group.Key, members, dedicated));
        }

        return lines.ToImmutable();
    }

    private static string Group(WaitingKind kind, LobbyWaitInput[] members, bool dedicated)
    {
        string names = Listed([.. members.Select(reason => string.IsNullOrWhiteSpace(reason.Name) ? "a player" : reason.Name)]);
        switch (kind)
        {
            case WaitingKind.NeedsHome:
                return $"Waiting for {names} to pick a home region";
            case WaitingKind.PlayerAway:
                return $"Waiting for {names} to come back, or for their seats to be released";
            case WaitingKind.SeatEmpty:
                string seats = Listed([.. members.Select(reason => reason.Seat.ToString(CultureInfo.InvariantCulture))]);
                return dedicated
                    ? $"Seats {seats} have no player and will be left out"
                    : $"Seats {seats} have no player. Close them or give them to an AI commander";
            default:
                return Sentence(members[0], dedicated);
        }
    }

    /// <summary>Joins items as "a, b and c".</summary>
    private static string Listed(string[] items) =>
        items.Length == 1 ? items[0] : string.Join(", ", items[..^1]) + " and " + items[^1];

    /// <summary>The question that a start with empty seats asks.</summary>
    /// <remarks>
    /// <para>Purpose: On a dedicated host the person in control confirms before empty human seats are left out, and the question names them.</para>
    /// <para>When to use: When the host says that the start needs a confirmation.</para>
    /// <para>Expected outcome: A question with the seat numbers, in the order given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reasons">The reasons, of which the empty seats are named.</param>
    /// <param name="loaded">Whether the match is a saved one, whose empty seats stay and play their standing orders.</param>
    public static string ConfirmQuestion(IEnumerable<LobbyWaitInput> reasons, bool loaded = false)
    {
        ArgumentNullException.ThrowIfNull(reasons);
        int[] seats = [.. reasons.Where(reason => reason.Kind == WaitingKind.SeatEmpty).Select(reason => reason.Seat)];
        string list = string.Join(", ", seats.Select(seat => seat.ToString(CultureInfo.InvariantCulture)));
        if (loaded)
        {
            return seats.Length == 1
                ? $"Seat {list} has no player. It plays its standing orders until somebody takes it. Start now?"
                : $"Seats {list} have no player. They play their standing orders until somebody takes them. Start now?";
        }

        return seats.Length == 1
            ? $"Seat {list} has no player. Start without it? That side is left out of the match, and the seats after it move up."
            : $"Seats {list} have no player. Start without them? Those sides are left out of the match, and the seats after them move up.";
    }
}
