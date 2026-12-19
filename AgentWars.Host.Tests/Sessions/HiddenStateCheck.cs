using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>A field of a public record, with the reason that every seat may know it.</summary>
/// <remarks>
/// <para>Purpose: One row of <see cref="HiddenStateCheck.PublicFields"/>.</para>
/// <para>When to use: When a field is sent to every client on purpose.</para>
/// <para>Expected outcome: The type, the member name and a reason.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Owner">The record type.</param>
/// <param name="Name">The member's name.</param>
/// <param name="Reason">Why every seat may know it.</param>
internal sealed record PublicField(Type Owner, string Name, string Reason);

/// <summary>A word that a seat wrote to one other seat, which no third seat may read.</summary>
/// <remarks>
/// <para>Purpose: The marker of the words rule.</para>
/// <para>When to use: When a player writes a direct message.</para>
/// <para>Expected outcome: The text, its sender and its recipient.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Text">The marker text.</param>
/// <param name="From">The sender.</param>
/// <param name="To">The recipient.</param>
internal sealed record SecretWord(string Text, SeatId From, SeatId To);

/// <summary>The rules that say what a client may have received, checked against what the host's own states let it know.</summary>
/// <remarks>
/// <para>Purpose: Finds a hidden fact in an encoded message, without cutting sections out first and without taking the allowed units from the message itself.</para>
/// <para>When to use: After a match with real play, on what each client received, with the states that the store kept.</para>
/// <para>Expected outcome: An empty list when nothing leaked, otherwise one sentence for each leak that names the rule and the seat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static partial class HiddenStateCheck
{
    /// <summary>The fields that are sent to every client on purpose, and the reason for each.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that allows a public field. Another check reads the same list.</para>
    /// <para>When to use: Edit it when a new field is sent to every client.</para>
    /// <para>Expected outcome: Exactly the fields of the listed types, by reflection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<PublicField> PublicFields { get; } =
    [
        new(typeof(SeatSummary), nameof(SeatSummary.Id), "The seat list of a match is public."),
        new(typeof(SeatSummary), nameof(SeatSummary.Kind), "Every side sees whether another side is a person or the AI."),
        new(typeof(SeatSummary), nameof(SeatSummary.Code), "The side code names the side in every table."),
        new(typeof(SeatSummary), nameof(SeatSummary.HomeId), "The home of a side is on the map for all."),
        new(typeof(SeatSummary), nameof(SeatSummary.Nickname), "The reference shows each side's name to all."),
        new(typeof(SeatSummary), nameof(SeatSummary.Knockout), "A knock-out is announced to all."),
        new(typeof(SeatSummary), nameof(SeatSummary.Place), "The place is shown after a side is out or the match ends."),
        new(typeof(SeatSummary), nameof(SeatSummary.RevealedDoctrine), "A doctrine is shown only when the match reveals it."),
        new(typeof(SeatCityCount), nameof(SeatCityCount.Seat), "The city hex count is the standings table, which is public."),
        new(typeof(SeatCityCount), nameof(SeatCityCount.CityHexes), "The city hex count is the standings table, which is public."),
    ];

    /// <summary>Compares the list with the types by reflection.</summary>
    /// <remarks>
    /// <para>Purpose: A field that is added to a public record must be allowed on purpose, in one place.</para>
    /// <para>When to use: In the test of the list.</para>
    /// <para>Expected outcome: An empty list when the list and the types agree, otherwise one sentence for each field that is not listed or no longer exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<string> PublicFieldProblems()
    {
        List<string> problems = [];
        foreach (Type type in PublicFields.Select(field => field.Owner).Distinct())
        {
            string[] actual = [.. type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(property => property.Name != "EqualityContract").Select(property => property.Name)];
            string[] listed = [.. PublicFields.Where(field => field.Owner == type).Select(field => field.Name)];
            problems.AddRange(actual.Except(listed, StringComparer.Ordinal).Select(name => $"{type.Name}.{name} is sent to every client and is not in HiddenStateCheck.PublicFields. Add it there with the reason why every seat may know it, or hide it in the host's view."));
            problems.AddRange(listed.Except(actual, StringComparer.Ordinal).Select(name => $"{type.Name}.{name} is listed in HiddenStateCheck.PublicFields and no longer exists. Remove it from the list."));
        }

        return problems;
    }

    /// <summary>Finds the hidden facts in what one client received.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the rules of units, credits and words.</para>
    /// <para>When to use: For each client, with the messages that arrived before the match ended.</para>
    /// <para>Expected outcome: One sentence for each leak.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat of the client.</param>
    /// <param name="texts">The encoded messages that the client received, as text.</param>
    /// <param name="states">The states that the host stored.</param>
    /// <param name="words">The direct messages that players wrote.</param>
    /// <param name="fogOn">Whether fog of war was on, which makes units public when it is off.</param>
    public static IReadOnlyList<string> Leaks(SeatId seat, IReadOnlyList<string> texts, IReadOnlyList<MatchState> states, IReadOnlyList<SecretWord> words, bool fogOn)
    {
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentNullException.ThrowIfNull(states);
        ArgumentNullException.ThrowIfNull(words);
        List<string> leaks = [];
        string all = string.Join('\n', texts);
        if (fogOn)
        {
            leaks.AddRange(UnitLeaks(seat, all, states));
        }

        leaks.AddRange(CreditLeaks(seat, all, states));
        leaks.AddRange(WordLeaks(seat, all, words));
        return leaks;
    }

    /// <summary>Matches the quoted ID of a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Finds every unit ID in an encoded message, wherever the message keeps it.</para>
    /// <para>When to use: By <see cref="UnitLeaks"/>.</para>
    /// <para>Expected outcome: Matches such as <c>"h2-i4"</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex("\"([a-z]\\d+-[a-z]+\\d+)\"")]
    private static partial Regex UnitIds();

    /// <summary>Finds the IDs of other seats' units that the host's state does not let the seat know.</summary>
    /// <remarks>
    /// <para>Purpose: The units rule.</para>
    /// <para>When to use: With fog on.</para>
    /// <para>Expected outcome: One sentence for each ID of a unit of another owner that is in no stored intel of the seat and in no loss that the seat's report names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat of the client.</param>
    /// <param name="all">Everything that the client received.</param>
    /// <param name="states">The stored states.</param>
    private static IEnumerable<string> UnitLeaks(SeatId seat, string all, IReadOnlyList<MatchState> states)
    {
        Owner me = Owner.Of(seat);
        Dictionary<string, Owner> owners = states.SelectMany(state => state.Units).GroupBy(unit => unit.Id.ToString(), StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.First().Owner, StringComparer.Ordinal);
        HashSet<string> allowed = [];
        foreach (MatchSeat own in states.Select(state => state.Seats.First(candidate => candidate.Id == seat)))
        {
            allowed.UnionWith(own.Intel.Units.Keys.Select(id => id.ToString()));
            allowed.UnionWith((own.LastTurn?.Combat.OwnLosses ?? []).Select(loss => loss.Unit.ToString()));
            allowed.UnionWith((own.LastTurn?.Combat.EnemyLosses ?? []).Select(loss => loss.Unit.ToString()));
        }

        return UnitIds().Matches(all).Select(match => match.Groups[1].Value).Distinct(StringComparer.Ordinal)
            .Where(id => owners.TryGetValue(id, out Owner owner) && owner != me && !allowed.Contains(id))
            .Select(id => $"Seat {seat.Number.ToString(CultureInfo.InvariantCulture)} received the unit {id} of another owner, which the host's state does not let it know.");
    }

    /// <summary>Finds the credits of another seat in what the client received.</summary>
    /// <remarks>
    /// <para>Purpose: The credits rule: the seats start with amounts that no other seat has, and every later value is followed through the stored states.</para>
    /// <para>When to use: In every match.</para>
    /// <para>Expected outcome: One sentence for each amount of another seat, of one million or more, that appears as a number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat of the client.</param>
    /// <param name="all">Everything that the client received.</param>
    /// <param name="states">The stored states.</param>
    private static IEnumerable<string> CreditLeaks(SeatId seat, string all, IReadOnlyList<MatchState> states)
    {
        HashSet<int> mine = [.. states.Select(state => state.Seats.First(candidate => candidate.Id == seat).Credits)];
        foreach (MatchSeat other in states.SelectMany(state => state.Seats).Where(candidate => candidate.Id != seat && candidate.Kind == SeatKind.Human).DistinctBy(candidate => (candidate.Id, candidate.Credits)))
        {
            Match found = other.Credits >= 1_000_000 && !mine.Contains(other.Credits) ? Regex.Match(all, $@"(?<![\d.]){other.Credits.ToString(CultureInfo.InvariantCulture)}(?![\d.])") : Match.Empty;
            if (found.Success)
            {
                string context = all[Math.Max(0, found.Index - 80)..Math.Min(all.Length, found.Index + 20)].Replace('\n', ' ');
                yield return $"Seat {seat.Number.ToString(CultureInfo.InvariantCulture)} received {other.Credits.ToString(CultureInfo.InvariantCulture)} credits of seat {other.Id.Number.ToString(CultureInfo.InvariantCulture)}, in `{context}`.";
            }
        }
    }

    /// <summary>Finds a direct message that a third seat received.</summary>
    /// <remarks>
    /// <para>Purpose: The words rule.</para>
    /// <para>When to use: In every match where players write direct messages.</para>
    /// <para>Expected outcome: One sentence for each marker word that a seat that is neither its sender nor its recipient received.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat of the client.</param>
    /// <param name="all">Everything that the client received.</param>
    /// <param name="words">The direct messages.</param>
    private static IEnumerable<string> WordLeaks(SeatId seat, string all, IReadOnlyList<SecretWord> words) =>
        words.Where(word => word.From != seat && word.To != seat && all.Contains(word.Text, StringComparison.Ordinal))
            .Select(word => $"Seat {seat.Number.ToString(CultureInfo.InvariantCulture)} received the direct message {word.Text} between seats {word.From.Number.ToString(CultureInfo.InvariantCulture)} and {word.To.Number.ToString(CultureInfo.InvariantCulture)}.");
}
