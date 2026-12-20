using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.BattleMatch;

/// <summary>Builds the state of a step of a match with battles, with the battle that was open at that step.</summary>
/// <remarks>
/// <para>Purpose: Adds to <see cref="AiStates.Build"/> what its tables leave to the battle readers: the options of the match's battles, the open battle's snapshot, its callback stash and its transport baseline.</para>
/// <para>When to use: By the tests that play a turn, a battle or a beat from the tables of a step.</para>
/// <para>Expected outcome: A state whose battle, stash and baseline equal what the reference held at that step.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> for a table that cannot be read.</para>
/// </remarks>
internal static class BattleMatchStates
{
    /// <summary>The config keys that hold the open battle, its stash and its baseline.</summary>
    /// <remarks>
    /// <para>Purpose: Names the three rows that the reference writes for an open battle.</para>
    /// <para>When to use: By <see cref="Build"/> and the comparisons of the open battle.</para>
    /// <para>Expected outcome: The snapshot, stash and baseline keys, in that order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly (string Snapshot, string Stash, string Baseline) Keys =
        ("tactical_battle_snapshot_json_v1", "tactical_callback_stash_json_v1", "tactical_transport_baseline_json_v1");

    /// <summary>Reads one config value of the tables.</summary>
    /// <remarks>
    /// <para>Purpose: Finds a row of <c>game_config</c> by its key.</para>
    /// <para>When to use: By this class and the tests that compare the open battle.</para>
    /// <para>Expected outcome: The value, or null when the table has no such key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tables">The tables.</param>
    /// <param name="key">The config key.</param>
    public static string? Config(AiTables tables, string key) =>
        tables.Of("game_config").Where(row => AiStates.Text(row, "key") == key).Select(row => AiStates.Text(row, "value")).FirstOrDefault();

    /// <summary>Gives the state the options of the match's battles.</summary>
    /// <remarks>
    /// <para>Purpose: The exported matches offer battles by a mode and end them at a beat limit, and the port reads both from the match's settings.</para>
    /// <para>When to use: Before a turn is paused for its offers, and before a beat is resolved.</para>
    /// <para>Expected outcome: The state with its battle settings. A match with a human seat offers battles against an AI side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="setup">The match's setup.</param>
    public static MatchState WithSettings(MatchState state, JsonElement setup)
    {
        int? limit = setup.TryGetProperty("beatLimit", out JsonElement value) && value.ValueKind == JsonValueKind.Number ? value.GetInt32() : null;
        AiOnlyBattles mode = AiOnlyBattleModes.ForRequest(setup.TryGetProperty("battles", out JsonElement text) ? text.GetString() : null);
        bool human = setup.GetProperty("kinds").EnumerateArray().Any(kind => kind.GetString() == "human");
        return state with { Settings = state.Settings with { Battles = new BattleSettings(mode, limit, human ? HumanBattles.HumanAgainstAi : HumanBattles.Off) } };
    }

    /// <summary>Builds the state of a step's tables with its open battle.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the state that a beat or an end starts from.</para>
    /// <para>When to use: By the tests of the beats and ends of the exported matches.</para>
    /// <para>Expected outcome: The state of the tables, with the battle, the stash and the baseline when the tables hold a battle.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a table that cannot be read.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="start">The match's opening state.</param>
    /// <param name="match">The exported match.</param>
    /// <param name="tables">The tables of the step.</param>
    public static MatchState Build(GameMap map, MatchState start, ExportedAiMatch match, AiTables tables)
    {
        string[] names = AiStates.NamesOf(match);
        MatchState state = WithSettings(AiDiplomacyStates.With(map, AiStates.Build(map, start, names, tables), names, tables), match.Setup);
        if (Config(tables, Keys.Snapshot) is not { } text)
        {
            return state;
        }

        using JsonDocument snapshot = ReferenceBattleSnapshots.ToExported(text);
        Battle battle = ExportedBattleSnapshots.WithOrigins(ExportedBattleSnapshots.Read(snapshot.RootElement, start, names), state, snapshot.RootElement, map);
        battle = battle with { QuietBeatStreak = snapshot.RootElement.TryGetProperty("quietBeatStreak", out JsonElement quiet) && quiet.ValueKind == JsonValueKind.Number ? quiet.GetInt32() : null };
        return state with
        {
            Battle = battle,
            TransportBaseline = Baseline(tables),
            CallbackStash = Stash(start, names, tables),
        };
    }

    /// <summary>Reads the transport baseline of the tables.</summary>
    /// <remarks>
    /// <para>Purpose: The links between land units and ships that held when the battle began.</para>
    /// <para>When to use: By <see cref="Build"/> and the comparison of a started battle.</para>
    /// <para>Expected outcome: The links, or null when the tables hold none.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
    /// </remarks>
    /// <param name="tables">The tables.</param>
    public static ImmutableArray<TransportLink>? Baseline(AiTables tables) =>
        Config(tables, Keys.Baseline) is { } text
            ? [.. JsonDocument.Parse(text).RootElement.EnumerateArray().Select(row => new TransportLink(CombatStates.Id(row.GetProperty("landUnitId")), CombatStates.Id(row.GetProperty("navalUnitId"))))]
            : null;

    /// <summary>Reads the callback stash of the tables.</summary>
    /// <remarks>
    /// <para>Purpose: The subscriptions that the AI parties of the battle gave up while it was open.</para>
    /// <para>When to use: By <see cref="Build"/> and the comparison of a started battle.</para>
    /// <para>Expected outcome: The stash, or null when the tables hold none.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a row that cannot be read.</para>
    /// </remarks>
    /// <param name="opening">The match's opening state.</param>
    /// <param name="names">The export's seat names.</param>
    /// <param name="tables">The tables.</param>
    public static CallbackStash? Stash(MatchState opening, string[] names, AiTables tables)
    {
        if (Config(tables, Keys.Stash) is not { } text)
        {
            return null;
        }

        JsonElement root = JsonDocument.Parse(text).RootElement;
        List<JsonElement> rows = [root];
        if (root.TryGetProperty("leadSeat", out JsonElement lead) && lead.ValueKind == JsonValueKind.Object)
        {
            rows.Add(lead);
        }

        return new CallbackStash([.. rows.Select(row => new SeatCallbacks(
            CombatStates.OwnerOf(opening, names, row.GetProperty("seatId").GetString()).Seat ?? throw new InvalidDataException("A stash names a seat."),
            [.. row.GetProperty("subscriptions").EnumerateArray().Select(item => new CallbackSubscription(item.GetProperty("event").GetString() ?? string.Empty, item.GetProperty("params").GetRawText(), item.GetProperty("subscribedTurn").GetInt32()))]))]);
    }

    /// <summary>Writes the stash and the baseline as lines that can be compared.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the port's stash and baseline with the reference's, in both directions.</para>
    /// <para>When to use: After a battle has started.</para>
    /// <para>Expected outcome: One line for each subscription and each link, in an order that does not depend on the order of the rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stash">The stash.</param>
    /// <param name="baseline">The baseline.</param>
    public static IEnumerable<string> Lines(CallbackStash? stash, ImmutableArray<TransportLink>? baseline) =>
        (stash?.Seats.SelectMany(seat => seat.Callbacks.Select(item => $"stash|{seat.Seat}|{item.EventType}|{item.Parameters}|{item.SubscribedTurn}")) ?? [])
            .Concat((baseline ?? []).Select(link => $"baseline|{link.Land}|{link.Naval}"))
            .Order(StringComparer.Ordinal);
}
