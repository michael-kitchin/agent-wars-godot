using System.Globalization;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Briefings.Mercenaries;

/// <summary>One credits queue that still has items to pay out.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>CreditsQueueRow</c>.</para>
/// <para>When to use: Built by <see cref="TreasuryForecast.QueueRows"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="RemainingItems">The items left in the next entry.</param>
/// <param name="StoredPoints">The points already stored.</param>
/// <param name="PointsPerTurn">The points the hex makes each turn.</param>
public sealed record CreditsQueueRow(int RemainingItems, int StoredPoints, int PointsPerTurn);

/// <summary>What the treasury will do in the coming turns.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>buildTreasuryForecast</c> and its text: how many turns the treasury covers mercenary upkeep, counting what the credits queues will add.</para>
/// <para>When to use: Once for each briefing, by the mercenary section and the attention flags.</para>
/// <para>Expected outcome: An immutable forecast, with a null cover count when the treasury never runs out in the horizon.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Credits">The treasury.</param>
/// <param name="UpkeepPerTurn">The mercenary upkeep.</param>
/// <param name="QueuedCredits">The credits that the queues will still pay.</param>
/// <param name="CoverTurns">The turns of upkeep the treasury covers, or null.</param>
public sealed record TreasuryForecast(int Credits, int UpkeepPerTurn, int QueuedCredits, int? CoverTurns)
{
    /// <summary>The cover at or below which the briefing warns.</summary>
    public const int RunOutWarningTurns = 5;

    /// <summary>The turns of upkeep above which the treasury counts as deep.</summary>
    public const int HoardUpkeepTurns = 40;

    /// <summary>The treasury floor for each step of game size.</summary>
    public const int HoardFloorPerSize = 500;

    /// <summary>The share of the combined cap below which the hoard text urges mercenaries.</summary>
    public const double HoardBuiltCapShare = 0.5;

    /// <summary>The turns the forecast looks ahead.</summary>
    public const int HorizonTurns = 100;

    /// <summary>The unit types whose built count the hoard text compares with the caps.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves out missiles and any other type that the combined cap does not cover.</para>
    /// <para>When to use: By HoardAttention when it counts built units and sums the caps.</para>
    /// <para>Expected outcome: The types infantry, armor, naval and air.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly UnitType[] HoardTypes = [UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Air];

    /// <summary>Builds the forecast of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the seat's credits, its mercenary upkeep and its credits queues.</para>
    /// <para>When to use: By the briefing.</para>
    /// <para>Expected outcome: The forecast.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat.</param>
    public static TreasuryForecast For(GameMap map, MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        MatchSeat own = state.Seats.First(candidate => candidate.Id == seat);
        (int upkeep, _) = HireFees.Upkeep(map, state, seat);
        // A credits item keeps the map's unadjusted infantry price on purpose, also with step losses.
        (int? cover, int queued) = Project(own.Credits, upkeep, QueueRows(map, state, seat), map.Profile.Rules.InfantryCost, BuildRules.CreditsPerItem, HorizonTurns);
        return new TreasuryForecast(own.Credits, upkeep, queued, cover);
    }

    /// <summary>Lists the credits queues that are paying.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>creditsQueueRowsForSeat</c>: controlled hexes whose next entry is credits, that are not paused, with items left.</para>
    /// <para>When to use: By <see cref="For"/>.</para>
    /// <para>Expected outcome: The rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat.</param>
    public static IReadOnlyList<CreditsQueueRow> QueueRows(GameMap map, MatchState state, SeatId seat)
    {
        List<CreditsQueueRow> rows = [];
        foreach ((HexCell cell, HexProduction production) in state.Production)
        {
            if (state.Control.GetValueOrDefault(cell) != Owner.Of(seat) || production.Queue.IsDefaultOrEmpty || production.Queue[0].Item != QueueItem.Credits)
            {
                continue;
            }

            if (!BuildRules.IsBuildable(state, seat, cell))
            {
                continue;
            }

            int remaining = production.Queue[0].Count;
            if (remaining < 1)
            {
                continue;
            }

            bool border = map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Role == HexRole.NeutralBorder;
            rows.Add(new CreditsQueueRow(remaining, Math.Max(0, production.StoredPoints), border ? 0 : Math.Max(0, state.Infrastructure.GetValueOrDefault(cell).UrbanCells)));
        }

        return rows;
    }

    /// <summary>Plays the credits queues forward turn by turn.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>projectCreditsQueues</c>.</para>
    /// <para>When to use: By <see cref="For"/>.</para>
    /// <para>Expected outcome: The cover in turns, or null when it lasts through the horizon or there is no upkeep, and the credits still queued.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="credits">The treasury.</param>
    /// <param name="upkeep">The upkeep for each turn.</param>
    /// <param name="rows">The credits queues.</param>
    /// <param name="itemCost">The production points of one credits item.</param>
    /// <param name="creditsPerItem">The credits one item pays.</param>
    /// <param name="horizon">The turns to look ahead.</param>
    public static (int? CoverTurns, int QueuedCredits) Project(int credits, int upkeep, IReadOnlyList<CreditsQueueRow> rows, int itemCost, int creditsPerItem, int horizon)
    {
        ArgumentNullException.ThrowIfNull(rows);
        long[] points = [.. rows.Select(row => (long)row.StoredPoints)];
        long[] left = [.. rows.Select(row => row.PointsPerTurn > 0 ? row.RemainingItems : Math.Min(row.RemainingItems, row.StoredPoints / itemCost))];
        int queued = (int)left.Sum(item => item * creditsPerItem);
        if (upkeep <= 0)
        {
            return (null, queued);
        }

        long treasury = Math.Max(0, credits);
        for (int turn = 1; turn <= horizon; turn++)
        {
            for (int index = 0; index < rows.Count; index++)
            {
                points[index] += rows[index].PointsPerTurn;
                long bought = Math.Min(left[index], points[index] / itemCost);
                points[index] -= bought * itemCost;
                left[index] -= bought;
                treasury += bought * creditsPerItem;
            }

            if (treasury < upkeep)
            {
                return (turn - 1, queued);
            }

            treasury -= upkeep;
            if (left.All(item => item == 0))
            {
                return ((int)(turn + (treasury / upkeep)), queued);
            }
        }

        return (null, queued);
    }

    /// <summary>Reports whether the treasury holds far more than it needs.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>isTreasuryDeep</c>: at least forty turns of upkeep, and at least 500 credits for each step of game size.</para>
    /// <para>When to use: By the section and the attention flags.</para>
    /// <para>Expected outcome: True for a deep treasury.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="size">The game size.</param>
    public bool IsDeep(GameSize size) => Credits >= Math.Max(HoardUpkeepTurns * UpkeepPerTurn, HoardFloorPerSize * UnitCaps.Multiplier(size));

    /// <summary>Writes the sentence about the credits queues and the treasury.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatTreasuryForecastSentence</c>.</para>
    /// <para>When to use: By the mercenary section.</para>
    /// <para>Expected outcome: The sentence, possibly empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="deep">True when the treasury is deep and production is on.</param>
    public string Sentence(bool deep)
    {
        string baseText = BaseSentence();
        if (!deep)
        {
            return baseText;
        }

        string spend = string.Create(CultureInfo.InvariantCulture, $"Your {Credits} credits are more than you need: spend them on mercenaries before you queue more credits, and queue units instead of credits where a city can still build them.");
        return baseText.Length == 0 ? spend : $"{baseText} {spend}";
    }

    /// <summary>Writes the attention bullet for a treasury that runs out.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatTreasuryRunOutAttention</c>.</para>
    /// <para>When to use: By the attention flags.</para>
    /// <para>Expected outcome: The bullet without its dash, or null when the cover is long enough.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? RunOutAttention()
    {
        if (CoverTurns is not { } cover || cover > RunOutWarningTurns)
        {
            return null;
        }

        const string Tail = "Queue more credits, with a larger count or in more cities, raise no more mercenaries, or fire the ones you can spare. Otherwise random mercenaries desert to Neutral.";
        return cover == 0
            ? string.Create(CultureInfo.InvariantCulture, $"Treasury: your {Credits} credits and this turn's credits cannot pay this turn's {UpkeepPerTurn} credits of mercenary upkeep. {Tail}")
            : string.Create(CultureInfo.InvariantCulture, $"Treasury: your {Credits} credits and the {QueuedCredits} credits still queued pay your {UpkeepPerTurn} credits of mercenary upkeep for only {MoreTurns(cover)}. {Tail}");
    }

    /// <summary>Writes the attention bullet for a treasury that is far too deep.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatTreasuryHoardAttention</c>.</para>
    /// <para>When to use: By the attention flags.</para>
    /// <para>Expected outcome: The bullet without its dash, or null for a treasury that is not deep.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat.</param>
    public string? HoardAttention(MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (!IsDeep(state.Settings.Size))
        {
            return null;
        }

        UnitCaps caps = UnitCaps.ForSize(state.Settings.Size);
        Owner own = Owner.Of(seat);
        int built = HoardTypes.Sum(type => state.Units.Count(unit => unit.Owner == own && !unit.IsMercenary && unit.Type == type));
        int capTotal = HoardTypes.Sum(caps.For);
        string held = UpkeepPerTurn > 0
            ? string.Create(CultureInfo.InvariantCulture, $"{Credits} credits, {Credits / UpkeepPerTurn} turns of mercenary upkeep")
            : string.Create(CultureInfo.InvariantCulture, $"{Credits} credits and no mercenary upkeep");
        string lead = string.Create(CultureInfo.InvariantCulture, $"Treasury: {held}, while you field {built} infantry, armor, naval, and air units against a combined cap of {capTotal}. ");
        return built < capTotal * HoardBuiltCapShare
            ? $"{lead}Raise mercenaries where Raise Options under Mercenaries lists a cell, and queue units instead of credits where a city can still build them."
            : $"{lead}Mercenaries do not count toward those caps: raise them where Raise Options under Mercenaries lists a cell.";
    }

    /// <summary>Writes a count of turns.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>moreTurnsText</c>.</para>
    /// <para>When to use: By the sentences.</para>
    /// <para>Expected outcome: <c>1 more turn</c> or <c>N more turns</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turns">The turns.</param>
    private static string MoreTurns(int turns) => turns == 1 ? "1 more turn" : string.Create(CultureInfo.InvariantCulture, $"{turns} more turns");

    /// <summary>Writes the sentence without the spend advice.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>forecastBaseSentence</c>.</para>
    /// <para>When to use: By <see cref="Sentence"/>.</para>
    /// <para>Expected outcome: The sentence, possibly empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private string BaseSentence()
    {
        int queued = QueuedCredits;
        if (UpkeepPerTurn == 0)
        {
            return queued == 0 ? string.Empty : string.Create(CultureInfo.InvariantCulture, $"Your credits queues hold {queued} more credits.");
        }

        if (queued == 0)
        {
            return CoverTurns is >= 1 ? string.Create(CultureInfo.InvariantCulture, $"No credits are queued, so the treasury covers upkeep for {MoreTurns(CoverTurns.Value)}.") : "No credits are queued, and the treasury cannot cover this turn's upkeep.";
        }

        return CoverTurns switch
        {
            null => string.Create(CultureInfo.InvariantCulture, $"Your credits queues hold {queued} more credits. With them, the treasury covers upkeep for at least {HorizonTurns} more turns."),
            0 => string.Create(CultureInfo.InvariantCulture, $"Your credits queues hold {queued} more credits, but the treasury cannot cover this turn's upkeep."),
            { } turns => string.Create(CultureInfo.InvariantCulture, $"Your credits queues hold {queued} more credits. With them, the treasury covers upkeep for {MoreTurns(turns)}."),
        };
    }
}
