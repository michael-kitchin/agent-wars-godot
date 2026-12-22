using AgentWars.Core.Geometry;
using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Storage.Tables;

/// <summary>Writes and reads the battle options and the battle that is being fought.</summary>
/// <remarks>
/// <para>Purpose: Keeps the three battle options, the active battle, its transport baseline and callback stash, and the counts of the turn in the match file, so that a match that is saved during a battle can be read again. The keys of the reference are kept where it has one.</para>
/// <para>When to use: By the match file's writer and reader.</para>
/// <para>Expected outcome: A write followed by a read gives equal options, battle, baseline, stash and counts.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> when a stored value is not one.</para>
/// </remarks>
internal sealed class BattleConfig : IConfigGroup
{
    /// <summary>The key of the AI-only battle option.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's key.</para>
    /// <para>When to use: By the writer and reader.</para>
    /// <para>Expected outcome: <c>ai_only_battles</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string AiOnlyKey = "ai_only_battles";

    /// <summary>The key of the beat limit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's key.</para>
    /// <para>When to use: By the writer and reader.</para>
    /// <para>Expected outcome: <c>ai_only_beat_limit</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string BeatLimitKey = "ai_only_beat_limit";

    /// <summary>The key of the option for humans.</summary>
    /// <remarks>
    /// <para>Purpose: The port's own key, for the option that lets several humans fight.</para>
    /// <para>When to use: By the writer and reader.</para>
    /// <para>Expected outcome: <c>human_battles</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string HumanKey = "human_battles";

    /// <summary>The key of the beat limit of a battle between two humans.</summary>
    /// <remarks>
    /// <para>Purpose: Names the stored limit.</para>
    /// <para>When to use: By <see cref="Write"/> and <see cref="Read"/>.</para>
    /// <para>Expected outcome: A frozen key. A file without it reads as the default limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string HumanBeatKey = "human_beat_limit";

    /// <summary>The key of the battle.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's key.</para>
    /// <para>When to use: By the writer and reader.</para>
    /// <para>Expected outcome: <c>tactical_battle_snapshot_json_v1</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string BattleKey = "tactical_battle_snapshot_json_v1";

    /// <summary>The key of the transport baseline.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's key.</para>
    /// <para>When to use: By the writer and reader.</para>
    /// <para>Expected outcome: <c>tactical_transport_baseline_json_v1</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string BaselineKey = "tactical_transport_baseline_json_v1";

    /// <summary>The key of the callback stash.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's key.</para>
    /// <para>When to use: By the writer and reader.</para>
    /// <para>Expected outcome: <c>tactical_callback_stash_json_v1</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string StashKey = "tactical_callback_stash_json_v1";

    /// <summary>The key of the humans who have fought this turn.</summary>
    /// <remarks>
    /// <para>Purpose: The port's own key.</para>
    /// <para>When to use: By the writer and reader.</para>
    /// <para>Expected outcome: <c>battle_fought_this_turn</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string FoughtKey = "battle_fought_this_turn";

    /// <summary>The key of the count of battles this turn.</summary>
    /// <remarks>
    /// <para>Purpose: The port's own key.</para>
    /// <para>When to use: By the writer and reader.</para>
    /// <para>Expected outcome: <c>battles_this_turn</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string CountKey = "battles_this_turn";

    /// <summary>The key of the hexes the units stood in before their latest move.</summary>
    /// <remarks>
    /// <para>Purpose: The port's own key.</para>
    /// <para>When to use: By the writer and reader.</para>
    /// <para>Expected outcome: <c>strategic_previous_hexes_json_v1</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string PreviousKey = "strategic_previous_hexes_json_v1";

    /// <inheritdoc />
    public IEnumerable<KeyValuePair<string, string>> Write(GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        BattleSettings settings = state.Settings.Battles;
        yield return new(AiOnlyKey, AiOnlyBattleModes.ToStored(settings.AiOnly));
        yield return new(BeatLimitKey, AiOnlyBeatLimit.ToStored(settings.BeatLimit));
        yield return new(HumanKey, HumanText(settings.WithHumans));
        yield return new(HumanBeatKey, HumanBeatLimits.ToStored(settings.HumanBeatLimit));
        yield return new(FoughtKey, StoredJson.Write(state.FoughtThisTurn.Select(StoredText.Of).ToArray()));
        yield return new(CountKey, ConfigValues.Text(state.BattlesThisTurn));
        yield return new(PreviousKey, StoredJson.Write(state.PreviousHexes.Select(pair => new[] { StoredText.Of(pair.Key), StoredText.Of(pair.Value) }).ToArray()));
        if (state.Battle is { } battle)
        {
            yield return new(BattleKey, BattleJson.Write(battle));
        }

        if (state.TransportBaseline is { } baseline)
        {
            yield return new(BaselineKey, StoredJson.Write(baseline.Select(link => new StoredLink(StoredText.Of(link.Land), StoredText.Of(link.Naval))).ToArray()));
        }

        if (state.CallbackStash is { } stash)
        {
            yield return new(StashKey, StoredJson.Write(new StoredStash(stash.Seats.Select(seat => new StoredSeatCallbacks(StoredText.Of(seat.Seat), [.. seat.Callbacks])).ToArray())));
        }
    }

    /// <inheritdoc />
    public MatchState Read(IReadOnlyDictionary<string, string> values, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(state);
        var settings = new BattleSettings(
            AiOnlyBattleModes.FromStored(values.GetValueOrDefault(AiOnlyKey)),
            AiOnlyBeatLimit.FromStored(values.GetValueOrDefault(BeatLimitKey)),
            ParseHuman(values.GetValueOrDefault(HumanKey)))
        {
            HumanBeatLimit = ParseHumanBeatLimit(values.GetValueOrDefault(HumanBeatKey)),
        };
        return state with
        {
            Settings = state.Settings with { Battles = settings },
            Battle = values.TryGetValue(BattleKey, out string? battle) ? BattleJson.Read(battle) : null,
            TransportBaseline = values.TryGetValue(BaselineKey, out string? baseline)
                ? [.. StoredJson.Read<StoredLink[]>(baseline).Select(link => new TransportLink(StoredText.ParseUnit(link.Land), StoredText.ParseUnit(link.Naval)))]
                : null,
            CallbackStash = values.TryGetValue(StashKey, out string? stash)
                ? new CallbackStash([.. StoredJson.Read<StoredStash>(stash).Seats.Select(seat => new SeatCallbacks(StoredText.ParseSeat(seat.SeatId), [.. seat.Subscriptions]))])
                : null,
            FoughtThisTurn = values.TryGetValue(FoughtKey, out string? fought) ? [.. StoredJson.Read<string[]>(fought).Select(StoredText.ParseSeat)] : [],
            BattlesThisTurn = ConfigValues.OptionalInt(values, CountKey) ?? 0,
            PreviousHexes = values.TryGetValue(PreviousKey, out string? previous)
                ? StoredJson.Read<string[][]>(previous).ToImmutableSortedDictionary(pair => StoredText.ParseUnit(pair[0]), pair => StoredText.ParseCell(pair[1]))
                : ImmutableSortedDictionary<UnitId, HexCell>.Empty,
        };
    }

    /// <summary>Gives the stored text of the human battle option.</summary>
    /// <remarks>
    /// <para>Purpose: Names the option in the match file.</para>
    /// <para>When to use: By the writer.</para>
    /// <para>Expected outcome: <c>off</c>, <c>human_against_ai</c> or <c>every</c>.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a value that is not an option.</para>
    /// </remarks>
    /// <param name="option">The option.</param>
    private static string HumanText(HumanBattles option) => option switch
    {
        HumanBattles.Off => "off",
        HumanBattles.HumanAgainstAi => "human_against_ai",
        HumanBattles.Every => "every",
        _ => throw new ArgumentOutOfRangeException(nameof(option), option, "Not a human battle option."),
    };

    /// <summary>Reads the stored limit of a battle between two humans.</summary>
    /// <remarks>
    /// <para>Purpose: A missing key is the default of 50, which <see cref="AiOnlyBeatLimit.FromStored"/> would read as no limit.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: The limit, or null for no limit.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a text that is not an offered limit.</para>
    /// </remarks>
    /// <param name="text">The stored text, or null.</param>
    private static int? ParseHumanBeatLimit(string? text)
    {
        try
        {
            return HumanBeatLimits.FromStored(text);
        }
        catch (FormatException)
        {
            throw new MatchStorageException($"The match file has '{text}' for '{HumanBeatKey}', which is not an offered limit.");
        }
    }

    /// <summary>Reads the stored human battle option.</summary>
    /// <remarks>
    /// <para>Purpose: The inverse of <see cref="HumanText"/>.</para>
    /// <para>When to use: By the reader.</para>
    /// <para>Expected outcome: The option, and Off for a missing value.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a value that is not an option.</para>
    /// </remarks>
    /// <param name="text">The stored text, or null.</param>
    private static HumanBattles ParseHuman(string? text) =>
        text is null
            ? HumanBattles.Off
            : Enum.GetValues<HumanBattles>().Where(option => string.Equals(HumanText(option), text, StringComparison.Ordinal)).Select(option => (HumanBattles?)option).FirstOrDefault()
              ?? throw new MatchStorageException($"The match file has '{text}' for '{HumanKey}', which is not an option.");

    /// <summary>The stored form of a transport link.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>landUnitId</c> and <c>navalUnitId</c> row.</para>
    /// <para>When to use: In the baseline text.</para>
    /// <para>Expected outcome: Plain data.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="LandUnitId">The land unit.</param>
    /// <param name="NavalUnitId">The carrier.</param>
    private sealed record StoredLink(string LandUnitId, string NavalUnitId)
    {
        /// <summary>The land unit's text.</summary>
        /// <remarks>
        /// <para>Purpose: Shortens the reading above.</para>
        /// <para>When to use: By the reader.</para>
        /// <para>Expected outcome: The same text as <c>LandUnitId</c>.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public string Land => LandUnitId;

        /// <summary>The carrier's text.</summary>
        /// <remarks>
        /// <para>Purpose: Shortens the reading above.</para>
        /// <para>When to use: By the reader.</para>
        /// <para>Expected outcome: The same text as <c>NavalUnitId</c>.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public string Naval => NavalUnitId;
    }

    /// <summary>The stored form of one seat's callbacks.</summary>
    /// <remarks>
    /// <para>Purpose: One entry of the stash's text.</para>
    /// <para>When to use: In the stash text.</para>
    /// <para>Expected outcome: Plain data.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="SeatId">The seat.</param>
    /// <param name="Subscriptions">Its callbacks.</param>
    private sealed record StoredSeatCallbacks(string SeatId, CallbackSubscription[] Subscriptions);

    /// <summary>The stored form of the callback stash.</summary>
    /// <remarks>
    /// <para>Purpose: The stash's text.</para>
    /// <para>When to use: By the writer and reader.</para>
    /// <para>Expected outcome: Plain data.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Seats">The seats' callbacks.</param>
    private sealed record StoredStash(StoredSeatCallbacks[] Seats);
}
