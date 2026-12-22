using System.Collections.Immutable;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using AgentWars.Core.Combat;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;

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
        new(typeof(SeatSummary), nameof(SeatSummary.IsStandIn), "Every side sees the stand-in mark of a seat whose player dropped, as the multiplayer document says."),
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

    /// <summary>Finds the marks of a hidden fact in what a client received.</summary>
    /// <remarks>
    /// <para>Purpose: Judges a view without a partner. The two runs of a difference test change facts of one seat to values that nothing else holds, so a client that may not know them must not receive them in any view, paired or not.</para>
    /// <para>When to use: For the views that <see cref="HiddenStateRecord.UnpairedViews"/> lists, with the marks of the changed facts.</para>
    /// <para>Expected outcome: One line for each mark found, naming the seat and the mark. A mark of digits counts only as a whole number. Empty when none is found.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="seat">The seat that received the texts.</param>
    /// <param name="texts">The encoded messages.</param>
    /// <param name="marks">The values of the hidden facts: a text, a name or a number.</param>
    public static IReadOnlyList<string> MarkLeaks(SeatId seat, IReadOnlyList<string> texts, IReadOnlyList<string> marks)
    {
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentNullException.ThrowIfNull(marks);
        string all = string.Join('\n', texts);
        return [.. marks
            .Where(mark => mark.All(char.IsAsciiDigit) ? Regex.IsMatch(all, $@"(?<![\d.]){mark}(?![\d.])") : all.Contains(mark, StringComparison.Ordinal))
            .Select(mark => $"Seat {seat.Number.ToString(CultureInfo.InvariantCulture)} received {mark}, a fact that only seat 3 may know, in a view that the other run's client has no equal of.")];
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

    /// <summary>The words that name a fact about a unit that only its owner may know.</summary>
    /// <remarks>
    /// <para>Purpose: <c>doc/multiplayer-v1.md</c> lets another seat see only a unit's id, owner, hex and display order. The cargo, the mercenary mark, the standing order and the next move are the owner's. The birth record of a unit that a seat sees (it holds the turn the unit was formed) is public by design, with its hired mark, so an object that holds that turn is left out. An empty list is no fact.</para>
    /// <para>When to use: By <see cref="UnitFactLeaks"/>.</para>
    /// <para>Expected outcome: The names as the encoded messages spell them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] OwnersUnitFacts = ["carrier", "cargo", "aboard", "isMercenary", "mercenary", "standingOrder", "order", "nextMove"];

    /// <summary>Cuts a client's messages at the history that the host sends again when the match ends.</summary>
    /// <remarks>
    /// <para>Purpose: By design the host sends every client its messages and its statistics again, restarted, just before the end of the match, and then they show more (every message to or from an AI side). The strict rules apply to what came before.</para>
    /// <para>When to use: Before encoding the messages of a client for <see cref="Leaks"/> and the rules of this file.</para>
    /// <para>Expected outcome: The messages before the first of the two final restarts, without the end message. A kind with one restart only (the first history) cuts nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="received">Everything that the client received, in order.</param>
    public static IReadOnlyList<HostMessage> BeforeTheEnd(IReadOnlyList<HostMessage> received)
    {
        ArgumentNullException.ThrowIfNull(received);
        int ending = received.Count;
        foreach (Func<HostMessage, bool> restart in new Func<HostMessage, bool>[] { message => message is StatisticsUpdate { IsRestart: true }, message => message is MessagesUpdate { IsRestart: true } })
        {
            if (received.Count(restart) >= 2)
            {
                ending = Math.Min(ending, received.ToList().FindLastIndex(message => restart(message)));
            }
        }

        return [.. received.Take(ending).Where(message => message is not MatchEnded)];
    }

    /// <summary>Finds a fact about another seat's unit, in any object that names that unit.</summary>
    /// <remarks>
    /// <para>Purpose: A seen unit may be known by id, owner, hex and display order, and nothing else.</para>
    /// <para>When to use: On the encoded text of the messages that a client received, before the match ends.</para>
    /// <para>Expected outcome: One leak for each object that holds the id of a unit of another owner and one of the owner's facts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The receiving seat.</param>
    /// <param name="texts">The encoded messages.</param>
    /// <param name="states">The host's stored states, which say who owns each unit.</param>
    public static IReadOnlyList<string> UnitFactLeaks(SeatId seat, IReadOnlyList<string> texts, IReadOnlyList<MatchState> states)
    {
        ArgumentNullException.ThrowIfNull(texts);
        ArgumentNullException.ThrowIfNull(states);
        Owner me = Owner.Of(seat);
        HashSet<string> foreign = [.. states.SelectMany(state => state.Units).Where(unit => unit.Owner != me).Select(unit => unit.Id.ToString())];
        List<string> leaks = [];
        foreach (string text in texts)
        {
            using JsonDocument document = JsonDocument.Parse(text);
            Walk(document.RootElement);
        }

        return leaks;

        static string Clip(JsonElement element) => element.GetRawText() is { Length: > 240 } raw ? raw[..240] : element.GetRawText();

        void Walk(JsonElement element)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.Object:
                    JsonProperty[] properties = [.. element.EnumerateObject()];
                    string? named = properties.Where(property => property.Value.ValueKind == JsonValueKind.String && property.Name is "id" or "unit").Select(property => property.Value.GetString()).FirstOrDefault(value => value is not null && foreign.Contains(value));
                    if (named is not null && !properties.Any(property => property.Name == "formedTurn"))
                    {
                        leaks.AddRange(properties.Where(property => OwnersUnitFacts.Contains(property.Name, StringComparer.Ordinal) && property.Value.ValueKind is not (JsonValueKind.Null or JsonValueKind.False) && !(property.Value.ValueKind == JsonValueKind.Array && property.Value.GetArrayLength() == 0))
                            .Select(property => $"Seat {seat.Number.ToString(CultureInfo.InvariantCulture)} received the {property.Name} of the unit {named}, which only its owner may know, in `{Clip(element)}`."));
                    }

                    foreach (JsonProperty property in properties)
                    {
                        Walk(property.Value);
                    }

                    break;
                case JsonValueKind.Array:
                    foreach (JsonElement item in element.EnumerateArray())
                    {
                        Walk(item);
                    }

                    break;
            }
        }
    }

    /// <summary>Finds a hex, a unit or a fact in a turn playback that the seat could not know.</summary>
    /// <remarks>
    /// <para>Purpose: The playback of a turn tells a seat where things moved and fired. It may name only hexes and units that the seat saw before or after the turn, that its own orders used, or that its report names.</para>
    /// <para>When to use: For each <see cref="TurnPlayed"/> that a client received, with the states at the start and the end of that turn.</para>
    /// <para>Expected outcome: One leak for each hex or unit outside what the seat knew, and for each cargo or hidden start of another owner's move or flight.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map of the match.</param>
    /// <param name="seat">The receiving seat.</param>
    /// <param name="playback">The playback that the seat received.</param>
    /// <param name="before">The stored state at the start of the turn.</param>
    /// <param name="after">The stored state after the turn.</param>
    public static IReadOnlyList<string> PlaybackLeaks(GameMap map, SeatId seat, TurnPlayback playback, MatchState before, MatchState after)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(playback);
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        Owner me = Owner.Of(seat);
        SeatPerspective seenBefore = SeatPerspective.For(map, before, seat);
        SeatPerspective seenAfter = SeatPerspective.For(map, after, seat);
        CombatReport report = after.Seats.First(candidate => candidate.Id == seat).LastTurn?.Combat ?? new CombatReport();
        UnitLoss[] losses = [.. report.OwnLosses, .. report.EnemyLosses];
        HashSet<HexCell> cells = [.. seenBefore.Visible, .. seenAfter.Visible, .. seenBefore.Units.Concat(seenAfter.Units).Select(unit => unit.Cell), .. losses.Select(loss => loss.Cell), .. report.MissileStrikes.Select(strike => strike.Target), .. playback.Moves.Where(move => move.Owner == me).SelectMany(move => move.Path)];
        HashSet<UnitId> units = [.. seenBefore.Units.Concat(seenAfter.Units).Select(unit => unit.Id), .. losses.Select(loss => loss.Unit)];

        // The seat knows every hex of its own orders, such as the hidden target of its ranged fire or of its air drop.
        string text = JsonSerializer.Serialize(playback with
        {
            Flights = [.. playback.Flights.Where(flight => flight.Owner != me)],
            Shots = [.. playback.Shots.Where(shot => shot.Owner != me)],
            AirDice = [.. playback.AirDice.Where(die => die.Owner != me)],
            RangedDice = [.. playback.RangedDice.Where(die => die.Owner != me)],
        }, ViewJson.Options);
        string who = $"Seat {seat.Number.ToString(CultureInfo.InvariantCulture)}";
        List<string> leaks = [];
        leaks.AddRange(map.Hexes.Keys.Where(cell => !cells.Contains(cell) && text.Contains(cell.ToString(), StringComparison.Ordinal)).Select(cell => $"{who} received the hex {cell} in a playback, which it did not see."));
        leaks.AddRange(before.Units.Concat(after.Units).Select(unit => unit.Id).Distinct().Where(unit => !units.Contains(unit) && text.Contains($"\"{unit}\"", StringComparison.Ordinal)).Select(unit => $"{who} received the unit {unit} in a playback, which it did not see."));
        leaks.AddRange(playback.Moves.Where(move => move.Owner != me && (move.Carrier is not null || (move.From is { } from && !seenBefore.Visible.Contains(from)))).Select(move => $"{who} received the move of {move.Unit} with a carrier or a start it did not see."));
        leaks.AddRange(playback.Flights.Where(flight => flight.Owner != me && !flight.Aboard.IsDefaultOrEmpty).Select(flight => $"{who} received the cargo of the flight of {flight.Unit}."));
        return leaks;
    }

    /// <summary>Finds a battle message that a seat which does not fight and does not see the hex may not have.</summary>
    /// <remarks>
    /// <para>Purpose: That seat gets one notice when a battle starts and one when it ends, and never a view or a beat's playback, so that it cannot count the beats.</para>
    /// <para>When to use: On the battle updates that a client outside the battle received, with the number of battles that it did not see.</para>
    /// <para>Expected outcome: A leak for each update that is not a notice, and one when there are more notices than two for each battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The receiving seat.</param>
    /// <param name="updates">The battle updates that it received.</param>
    /// <param name="battles">The number of battles that took place outside its sight.</param>
    public static IReadOnlyList<string> BattleLeaks(SeatId seat, IReadOnlyList<BattleUpdate> updates, int battles)
    {
        ArgumentNullException.ThrowIfNull(updates);
        string who = $"Seat {seat.Number.ToString(CultureInfo.InvariantCulture)}";
        List<string> leaks = [.. updates.Where(update => update.View is not null || update.Playback is not null || update.Notice is null).Select(_ => $"{who} received a battle view or a beat outside its sight.")];
        if (updates.Count > 2 * battles)
        {
            leaks.Add($"{who} received {updates.Count.ToString(CultureInfo.InvariantCulture)} battle updates for {battles.ToString(CultureInfo.InvariantCulture)} battles outside its sight, which is more than a start and an end for each.");
        }

        return leaks;
    }

    /// <summary>Finds the statistics of another human that a client received during a match.</summary>
    /// <remarks>
    /// <para>Purpose: During a match the numbers of the AI sides and of the receiving seat are public, and those of another human are not.</para>
    /// <para>When to use: On the statistics updates before the match ends.</para>
    /// <para>Expected outcome: One leak for each row of a human other than the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The receiving seat.</param>
    /// <param name="updates">The statistics updates that it received.</param>
    /// <param name="state">A stored state that says which seats are human.</param>
    public static IReadOnlyList<string> StatisticsLeaks(SeatId seat, IReadOnlyList<StatisticsUpdate> updates, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(updates);
        ArgumentNullException.ThrowIfNull(state);
        HashSet<SeatId> humans = [.. state.Seats.Where(candidate => candidate.Kind == SeatKind.Human && candidate.Id != seat).Select(candidate => candidate.Id)];
        string who = $"Seat {seat.Number.ToString(CultureInfo.InvariantCulture)}";
        return
        [
            .. updates.SelectMany(update => update.Sides).Where(row => humans.Contains(row.Seat)).Select(row => $"{who} received the statistics of the human seat {row.Seat.Number.ToString(CultureInfo.InvariantCulture)}."),
            .. updates.SelectMany(update => update.Taken).Where(row => humans.Contains(row.By)).Select(row => $"{who} received the hexes that the human seat {row.By.Number.ToString(CultureInfo.InvariantCulture)} took."),
        ];
    }
}
