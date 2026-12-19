using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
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

/// <summary>The rules for what a seen unit, a turn playback, a battle and the statistics may tell a client.</summary>
/// <remarks>
/// <para>Purpose: Completes the rules of <see cref="HiddenStateCheck"/> with the rows that read typed messages or one object of the encoded text. Each rule returns the leaks it found and never asserts, so that a test can feed it a made-up message and expect the leak.</para>
/// <para>When to use: By the tests of hidden state, over the messages that a client received.</para>
/// <para>Expected outcome: An empty list when the messages obey the rule.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static partial class HiddenStateCheck
{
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
