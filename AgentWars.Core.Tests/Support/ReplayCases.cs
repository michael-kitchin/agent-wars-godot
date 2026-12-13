using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Support;

/// <summary>One reference turn, ready to be replayed.</summary>
/// <remarks>
/// <para>Purpose: Holds the state before the turn's combat, each owner's orders in the recorded order, and the recorded result to compare with.</para>
/// <para>When to use: By the replay tests.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Label">Names the case in a failure.</param>
/// <param name="Map">The map.</param>
/// <param name="State">The state before the combat.</param>
/// <param name="Orders">Each owner's orders, in the recorded order.</param>
/// <param name="Result">The recorded facts.</param>
/// <param name="Names">The owner names in seat order.</param>
/// <param name="CombatSeed">The recorded seed of the combat stream, when the file has one.</param>
internal sealed record ReplayCase(string Label, GameMap Map, MatchState State, IReadOnlyList<(Owner Owner, OrderSet Orders)> Orders, JsonElement Result, string[] Names, uint? CombatSeed);

/// <summary>Builds the cases of the recorded and exported turns.</summary>
/// <remarks>
/// <para>Purpose: One list of 87 cases: 27 recorded turns and 60 exported ones.</para>
/// <para>When to use: By the replay tests.</para>
/// <para>Expected outcome: States with units, cargo, rubble, fortifications, queues, bonuses and intel of the turn.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
/// </remarks>
internal static class ReplayCases
{
    /// <summary>Gives the exported turns.</summary>
    /// <remarks>
    /// <para>Purpose: 60 turns of one human and one or two AI seats.</para>
    /// <para>When to use: By the replay tests.</para>
    /// <para>Expected outcome: 60 cases.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<ReplayCase> Exported() =>
        [.. ExportedCombat.Turns().Select((recorded, index) =>
        {
            (GameMap map, MatchState start) = CombatStates.Start(recorded.Args[0], (uint)recorded.Number(1));
            MatchState before = CombatStates.With(map, start, recorded.Answer.GetProperty("before"));
            return new ReplayCase($"exported {index} (seed {recorded.Number(1)}, {recorded.Args[0].GetProperty("mapId")})", map, before, OrdersOf(before, CombatStates.NamesOf(before.Seats.Length), recorded.Answer), recorded.Answer, CombatStates.NamesOf(before.Seats.Length), null);
        })];

    /// <summary>Gives the recorded turns of both matches.</summary>
    /// <remarks>
    /// <para>Purpose: 14 turns without fog and 13 with it.</para>
    /// <para>When to use: By the replay tests.</para>
    /// <para>Expected outcome: 27 cases.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> when the two files do not line up.</para>
    /// </remarks>
    public static IReadOnlyList<ReplayCase> Recorded() => [.. Of("fog-off", RecordedMatches.FogOff(), RecordedCombat.FogOff()), .. Of("fog-on", RecordedMatches.FogOn(), RecordedCombat.FogOn())];

    /// <summary>Gives every case.</summary>
    /// <remarks>
    /// <para>Purpose: Recorded turns first, then exported ones.</para>
    /// <para>When to use: By the replay tests.</para>
    /// <para>Expected outcome: 87 cases.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<ReplayCase> All() => [.. Recorded(), .. Exported()];

    /// <summary>Builds the cases of one recorded match.</summary>
    /// <remarks>
    /// <para>Purpose: The combat file has the units, cargo, rubble, fortifications and queues. The other file has the control, the map and the intel.</para>
    /// <para>When to use: By <see cref="Recorded"/>.</para>
    /// <para>Expected outcome: One case for each turn.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> when the turns do not line up.</para>
    /// </remarks>
    /// <param name="name">The match.</param>
    /// <param name="turns">The recorded turns.</param>
    /// <param name="combat">The combat facts.</param>
    private static IEnumerable<ReplayCase> Of(string name, IReadOnlyList<RecordedTurn> turns, IReadOnlyList<RecordedCombatTurn> combat)
    {
        for (int index = 0; index < turns.Count; index++)
        {
            RecordedTurn turn = turns[index];
            RecordedCombatTurn facts = combat[index];
            if (turn.Turn != facts.Turn)
            {
                throw new InvalidDataException($"The {name} files differ at {index}.");
            }

            GameMap map = RecordedStates.MapOf(turn.Match.GetProperty("mapId").GetString() ?? string.Empty);
            MatchState opening = RecordedStates.Start(turn);
            JsonElement bonuses = facts.Match;
            BonusLevel Level(string key) => Enum.Parse<BonusLevel>(bonuses.GetProperty(key).GetString() ?? string.Empty, true);
            MatchState start = opening with { Settings = opening.Settings with { Bonuses = new MatchBonuses(Level("origin"), Level("terrain"), Level("weather"), Level("tech"), bonuses.GetProperty("startMonth").GetInt32()) } };
            string[] names = [.. turn.Match.GetProperty("seats").EnumerateArray().Select(seat => seat[0].GetString() ?? string.Empty)];
            MatchState state = CombatStates.With(map, start, facts.Result, names, turn.Result.GetProperty("control"), turn.Turn);
            if (turn.HasFog)
            {
                state = RecordedStates.WithIntel(turn, state, turn.HexIntelBefore, RecordedStates.UnitIntelBefore(turn));
            }

            state = WithNeutralOrders(state, facts.Result, turn.Turn);
            List<(Owner Owner, OrderSet Orders)> orders = OrdersOf(state, names, facts.Result);
            orders.Add((Owner.Neutral, StandingOrderActions.Generate(map, state, Owner.Neutral).Orders));
            yield return new ReplayCase($"{name} turn {turn.Turn}", map, state, orders, facts.Result, names, facts.Result.GetProperty("combatSeed").GetUInt32());
        }
    }

    /// <summary>Gives Neutral's units the standing orders that the recording holds.</summary>
    /// <remarks>
    /// <para>Purpose: Neutral's units defend where they stand, and fire on their own under that order. Its orders come last in the list.</para>
    /// <para>When to use: By <see cref="Recorded"/>.</para>
    /// <para>Expected outcome: One defend order for each recorded row.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a type other than defend.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="result">The recorded facts.</param>
    /// <param name="turn">The turn.</param>
    private static MatchState WithNeutralOrders(MatchState state, JsonElement result, int turn)
    {
        ImmutableSortedDictionary<UnitId, StandingOrder>.Builder orders = state.StandingOrders.ToBuilder();
        foreach (JsonElement row in result.GetProperty("neutralOrders").EnumerateArray())
        {
            if (row[1].GetString() != "defend")
            {
                throw new InvalidDataException($"Neutral has an order of type {row[1].GetString()}.");
            }

            MatchUnit unit = state.Units.First(candidate => candidate.Id.ToString() == row[0].GetString());
            orders[unit.Id] = NewUnitOrders.Defend(unit.Id, Owner.Neutral, unit.Cell, turn);
        }

        return state with { StandingOrders = orders.ToImmutable() };
    }

    /// <summary>Reads each owner's orders in the recorded order.</summary>
    /// <remarks>
    /// <para>Purpose: The draws depend on the order of the lists, so it is kept.</para>
    /// <para>When to use: By the builders above.</para>
    /// <para>Expected outcome: One row for each owner that gave orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state with the seats.</param>
    /// <param name="names">The seat names.</param>
    /// <param name="result">The recorded facts.</param>
    private static List<(Owner Owner, OrderSet Orders)> OrdersOf(MatchState state, string[] names, JsonElement result) =>
        [.. result.GetProperty("orders").EnumerateArray().Select(row => (CombatStates.OwnerOf(state, names, row[0].GetString()), RecordedOrderSets.SetOf(row[1])))];
}
