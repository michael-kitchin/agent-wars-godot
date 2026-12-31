using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.Service;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Storage;

/// <summary>The database text of each enum and ID, and its parse.</summary>
/// <remarks>
/// <para>Purpose: Writes the reference's values and never <c>enum.ToString()</c>, so the order and names in the code do not become part of the file.</para>
/// <para>When to use: By every table and config group that stores an enum or an ID.</para>
/// <para>Expected outcome: Each <c>Of</c> and its <c>Parse</c> round-trip every value. An unknown text throws.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for an unknown text.</para>
/// </remarks>
internal static class StoredText
{
    /// <summary>The text of a seat, such as <c>seat2</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Stores a seat.</para>
    /// <para>When to use: For every seat column.</para>
    /// <para>Expected outcome: <c>seat1</c> to <c>seat6</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public static string Of(SeatId seat) => seat.ToString();

    /// <summary>The text of an owner.</summary>
    /// <remarks>
    /// <para>Purpose: Stores a hex or unit owner.</para>
    /// <para>When to use: For every owner column.</para>
    /// <para>Expected outcome: A seat text, or <c>neutral</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The owner.</param>
    public static string Of(Owner owner) => owner.Seat is { } seat ? Of(seat) : "neutral";

    /// <summary>The text of a unit type.</summary>
    /// <remarks>
    /// <para>Purpose: Stores a unit type.</para>
    /// <para>When to use: For every unit type column.</para>
    /// <para>Expected outcome: <c>infantry</c>, <c>armor</c>, <c>naval</c>, <c>air</c> or <c>missile</c>.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a unit type.</exception>
    /// <param name="type">The unit type.</param>
    public static string Of(UnitType type) => type switch
    {
        UnitType.Infantry => "infantry",
        UnitType.Armor => "armor",
        UnitType.Naval => "naval",
        UnitType.Air => "air",
        UnitType.Missile => "missile",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Not a unit type."),
    };

    /// <summary>The text of a queue item.</summary>
    /// <remarks>
    /// <para>Purpose: Stores a queue item.</para>
    /// <para>When to use: For the build queue columns.</para>
    /// <para>Expected outcome: The unit names, <c>fortification</c> or <c>credits</c>.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a queue item.</exception>
    /// <param name="item">The queue item.</param>
    public static string Of(QueueItem item) => BuildRules.ItemName(item);

    /// <summary>The text of a standing order type.</summary>
    /// <remarks>
    /// <para>Purpose: Stores an order type.</para>
    /// <para>When to use: For the standing order column.</para>
    /// <para>Expected outcome: <c>defend</c>, <c>march</c>, <c>pursue</c>, <c>patrol</c> or <c>hold_fire</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The order type.</param>
    public static string Of(StandingOrderType type) => StandingOrderMessages.Name(type);

    /// <summary>The text of a standing order status.</summary>
    /// <remarks>
    /// <para>Purpose: Stores an order status.</para>
    /// <para>When to use: For the standing order column.</para>
    /// <para>Expected outcome: <c>en_route</c> and its siblings.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a status.</exception>
    /// <param name="status">The status.</param>
    public static string Of(StandingOrderStatus status) => status switch
    {
        StandingOrderStatus.EnRoute => "en_route",
        StandingOrderStatus.Holding => "holding",
        StandingOrderStatus.Patrolling => "patrolling",
        StandingOrderStatus.Closing => "closing",
        StandingOrderStatus.Blocked => "blocked",
        StandingOrderStatus.Contact => "contact",
        StandingOrderStatus.TargetOutOfRange => "target_out_of_range",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Not a standing order status."),
    };

    /// <summary>The text of a reason a seat is out.</summary>
    /// <remarks>
    /// <para>Purpose: Stores a knockout reason.</para>
    /// <para>When to use: For the seat's reasons.</para>
    /// <para>Expected outcome: <c>home_control</c>, <c>no_city_hexes</c> or <c>home_cities_destroyed</c>.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a reason.</exception>
    /// <param name="reason">The reason.</param>
    public static string Of(SeatOutReason reason) => reason switch
    {
        SeatOutReason.HomeControl => "home_control",
        SeatOutReason.NoCityHexes => "no_city_hexes",
        SeatOutReason.HomeCitiesDestroyed => "home_cities_destroyed",
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Not a reason a seat is out."),
    };

    /// <summary>The text of a reason a game ended.</summary>
    /// <remarks>
    /// <para>Purpose: Stores the end of a match.</para>
    /// <para>When to use: For the result.</para>
    /// <para>Expected outcome: <c>last_side_standing</c> and its siblings.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a reason.</exception>
    /// <param name="reason">The reason.</param>
    public static string Of(GameEndReason reason) => reason switch
    {
        GameEndReason.LastSideStanding => "last_side_standing",
        GameEndReason.TurnLimit => "turn_limit",
        GameEndReason.MutualElimination => "mutual_elimination",
        GameEndReason.EndedByHuman => "ended_by_human",
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Not a reason a game ended."),
    };

    /// <summary>The text of a win rule.</summary>
    /// <remarks>
    /// <para>Purpose: Stores the victory rule.</para>
    /// <para>When to use: For the match settings.</para>
    /// <para>Expected outcome: <c>last_side_standing</c> or <c>most_city_hexes_at_turn_limit</c>.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a rule.</exception>
    /// <param name="rule">The rule.</param>
    public static string Of(VictoryRule rule) => rule switch
    {
        VictoryRule.LastSideStanding => "last_side_standing",
        VictoryRule.MostCityHexesAtTurnLimit => "most_city_hexes_at_turn_limit",
        _ => throw new ArgumentOutOfRangeException(nameof(rule), rule, "Not a victory rule."),
    };

    /// <summary>The text of a game size.</summary>
    /// <remarks>
    /// <para>Purpose: Stores the size of the match.</para>
    /// <para>When to use: For the match settings.</para>
    /// <para>Expected outcome: <c>small</c>, <c>medium</c> or <c>large</c>.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a size.</exception>
    /// <param name="size">The size.</param>
    public static string Of(GameSize size) => size switch
    {
        GameSize.Small => "small",
        GameSize.Medium => "medium",
        GameSize.Large => "large",
        _ => throw new ArgumentOutOfRangeException(nameof(size), size, "Not a game size."),
    };

    /// <summary>The text of a seat kind.</summary>
    /// <remarks>
    /// <para>Purpose: Stores whether a seat is human or AI.</para>
    /// <para>When to use: For the seats table.</para>
    /// <para>Expected outcome: <c>human</c> or <c>ai</c>.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a kind.</exception>
    /// <param name="kind">The kind.</param>
    public static string Of(SeatKind kind) => kind switch
    {
        SeatKind.Human => "human",
        SeatKind.Ai => "ai",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a seat kind."),
    };

    /// <summary>The text of a doctrine choice.</summary>
    /// <remarks>
    /// <para>Purpose: Stores what the seat asked for.</para>
    /// <para>When to use: For the seats table.</para>
    /// <para>Expected outcome: <c>aggressive</c>, <c>balanced</c>, <c>cautious</c> or <c>random</c>.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a choice.</exception>
    /// <param name="choice">The choice.</param>
    public static string Of(DoctrineChoice choice) => choice switch
    {
        DoctrineChoice.Aggressive => "aggressive",
        DoctrineChoice.Balanced => "balanced",
        DoctrineChoice.Cautious => "cautious",
        DoctrineChoice.Random => "random",
        _ => throw new ArgumentOutOfRangeException(nameof(choice), choice, "Not a doctrine choice."),
    };

    /// <summary>The text of a doctrine.</summary>
    /// <remarks>
    /// <para>Purpose: Stores the doctrine a seat plays.</para>
    /// <para>When to use: For the seats table.</para>
    /// <para>Expected outcome: <c>aggressive</c>, <c>balanced</c> or <c>cautious</c>.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a doctrine.</exception>
    /// <param name="doctrine">The doctrine.</param>
    public static string Of(Doctrine doctrine) => doctrine switch
    {
        Doctrine.Aggressive => "aggressive",
        Doctrine.Balanced => "balanced",
        Doctrine.Cautious => "cautious",
        _ => throw new ArgumentOutOfRangeException(nameof(doctrine), doctrine, "Not a doctrine."),
    };

    /// <summary>The text of a hire kind.</summary>
    /// <remarks>
    /// <para>Purpose: Stores a hire order's kind.</para>
    /// <para>When to use: For the hire orders table.</para>
    /// <para>Expected outcome: <c>raise</c> or <c>rehire</c>.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a kind.</exception>
    /// <param name="kind">The kind.</param>
    public static string Of(HireOrigin origin) => origin switch
    {
        HireOrigin.None => "none",
        HireOrigin.Raised => "raised",
        HireOrigin.HiredFromNeutral => "hired_from_neutral",
        _ => throw new ArgumentOutOfRangeException(nameof(origin), origin, "Not a hire origin."),
    };

    public static HireOrigin ParseHireOrigin(string text) => Find<HireOrigin>(text, Of);

    public static string Of(HireKind kind) => kind switch
    {
        HireKind.Raise => "raise",
        HireKind.Rehire => "rehire",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a hire kind."),
    };

    /// <summary>The text of a reason a queue is paused.</summary>
    /// <remarks>
    /// <para>Purpose: Stores a pause reason.</para>
    /// <para>When to use: For the paused queues.</para>
    /// <para>Expected outcome: <c>occupation</c>, <c>allCellsFortified</c> or <c>unitCap</c>.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a reason.</exception>
    /// <param name="reason">The reason.</param>
    public static string Of(QueuePauseReason reason) => reason switch
    {
        QueuePauseReason.Occupation => "occupation",
        QueuePauseReason.AllCellsFortified => "allCellsFortified",
        QueuePauseReason.UnitCap => "unitCap",
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Not a queue pause reason."),
    };

    /// <summary>The text of a map role, null for none.</summary>
    /// <remarks>
    /// <para>Purpose: Stores the role of a strategic hex.</para>
    /// <para>When to use: For the hexes table.</para>
    /// <para>Expected outcome: <c>member_land</c>, <c>sea</c>, <c>neutral_border</c>, or null for <see cref="HexRole.None"/>.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a role.</exception>
    /// <param name="role">The role.</param>
    public static string? Of(HexRole role) => role switch
    {
        HexRole.None => null,
        HexRole.MemberLand => "member_land",
        HexRole.Sea => "sea",
        HexRole.NeutralBorder => "neutral_border",
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, "Not a hex role."),
    };

    /// <summary>The text of a terrain kind.</summary>
    /// <remarks>
    /// <para>Purpose: Stores a terrain kind.</para>
    /// <para>When to use: For terrain columns.</para>
    /// <para>Expected outcome: The name from <see cref="TerrainKindNames"/>.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a kind.</exception>
    /// <param name="kind">The kind.</param>
    public static string Of(TerrainKind kind) => TerrainKindNames.Of(kind);

    /// <summary>The text of a turn phase.</summary>
    /// <remarks>
    /// <para>Purpose: Stores the phase the match is in.</para>
    /// <para>When to use: For the turn state. An ended match is stored as planning with a flag in the config, so <see cref="MatchPhase.Ended"/> has no text here.</para>
    /// <para>Expected outcome: <c>planning</c> or <c>resolution</c>.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is <see cref="MatchPhase.Ended"/> or is not a phase.</exception>
    /// <param name="phase">The phase.</param>
    public static string Of(MatchPhase phase) => phase switch
    {
        MatchPhase.Planning => "planning",
        MatchPhase.Resolving => "resolution",
        _ => throw new ArgumentOutOfRangeException(nameof(phase), phase, "This phase has no stored text."),
    };

    /// <summary>The text of a hex cell.</summary>
    /// <remarks>
    /// <para>Purpose: Stores an H3 cell.</para>
    /// <para>When to use: For every cell column.</para>
    /// <para>Expected outcome: The lower-case hex text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    public static string Of(HexCell cell) => cell.ToString();

    /// <summary>The text of a unit ID.</summary>
    /// <remarks>
    /// <para>Purpose: Stores a unit ID.</para>
    /// <para>When to use: For every unit column.</para>
    /// <para>Expected outcome: Text such as <c>h1-i3</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit ID.</param>
    public static string Of(UnitId unit) => unit.ToString();

    /// <summary>Reads a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(SeatId)"/>.</para>
    /// <para>When to use: On every seat column.</para>
    /// <para>Expected outcome: The seat.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is unknown.</exception>
    /// <param name="text">The stored text.</param>
    public static SeatId ParseSeat(string text) => SeatId.TryParse(text) ?? throw Unknown("seat", text);

    /// <summary>Reads an owner.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(Owner)"/>.</para>
    /// <para>When to use: On every owner column.</para>
    /// <para>Expected outcome: The owner.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is unknown.</exception>
    /// <param name="text">The stored text.</param>
    public static Owner ParseOwner(string text) => string.Equals(text, "neutral", StringComparison.Ordinal) ? Owner.Neutral : Owner.Of(ParseSeat(text));

    /// <summary>Reads a hex cell.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(HexCell)"/>.</para>
    /// <para>When to use: On every cell column.</para>
    /// <para>Expected outcome: The cell.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is unknown.</exception>
    /// <param name="text">The stored text.</param>
    public static HexCell ParseCell(string text) => HexCell.TryParse(text) ?? throw Unknown("hex", text);

    /// <summary>Reads a unit ID.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(UnitId)"/>.</para>
    /// <para>When to use: On every unit column.</para>
    /// <para>Expected outcome: The unit ID.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is unknown.</exception>
    /// <param name="text">The stored text.</param>
    public static UnitId ParseUnit(string text) => UnitId.TryParse(text) ?? throw Unknown("unit", text);

    /// <summary>Reads a unit type.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(UnitType)"/>.</para>
    /// <para>When to use: On every unit type column.</para>
    /// <para>Expected outcome: The unit type.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is unknown.</exception>
    /// <param name="text">The stored text.</param>
    public static UnitType ParseUnitType(string text) => Find<UnitType>(text, Of);

    /// <summary>Reads a queue item.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(QueueItem)"/>.</para>
    /// <para>When to use: On the build queue columns.</para>
    /// <para>Expected outcome: The queue item.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is unknown.</exception>
    /// <param name="text">The stored text.</param>
    public static QueueItem ParseQueueItem(string text) => Find<QueueItem>(text, Of);

    /// <summary>Reads a standing order type.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(StandingOrderType)"/>.</para>
    /// <para>When to use: On the standing order column.</para>
    /// <para>Expected outcome: The type.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is unknown.</exception>
    /// <param name="text">The stored text.</param>
    public static StandingOrderType ParseOrderType(string text) => Find<StandingOrderType>(text, Of);

    /// <summary>Reads a standing order status.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(StandingOrderStatus)"/>.</para>
    /// <para>When to use: On the standing order column.</para>
    /// <para>Expected outcome: The status.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is unknown.</exception>
    /// <param name="text">The stored text.</param>
    public static StandingOrderStatus ParseOrderStatus(string text) => Find<StandingOrderStatus>(text, Of);

    /// <summary>Reads a reason a seat is out.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(SeatOutReason)"/>.</para>
    /// <para>When to use: On the seat's reasons.</para>
    /// <para>Expected outcome: The reason.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is unknown.</exception>
    /// <param name="text">The stored text.</param>
    public static SeatOutReason ParseOutReason(string text) => Find<SeatOutReason>(text, Of);

    /// <summary>Reads a reason a game ended.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(GameEndReason)"/>.</para>
    /// <para>When to use: On the result.</para>
    /// <para>Expected outcome: The reason.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is unknown.</exception>
    /// <param name="text">The stored text.</param>
    public static GameEndReason ParseEndReason(string text) => Find<GameEndReason>(text, Of);

    /// <summary>Reads a win rule.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(VictoryRule)"/>.</para>
    /// <para>When to use: On the match settings.</para>
    /// <para>Expected outcome: The rule.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is unknown.</exception>
    /// <param name="text">The stored text.</param>
    public static VictoryRule ParseVictoryRule(string text) => Find<VictoryRule>(text, Of);

    /// <summary>Reads a game size.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(GameSize)"/>.</para>
    /// <para>When to use: On the match settings.</para>
    /// <para>Expected outcome: The size.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is unknown.</exception>
    /// <param name="text">The stored text.</param>
    public static GameSize ParseSize(string text) => Find<GameSize>(text, Of);

    /// <summary>Reads a seat kind.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(SeatKind)"/>.</para>
    /// <para>When to use: On the seats table.</para>
    /// <para>Expected outcome: The kind.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is unknown.</exception>
    /// <param name="text">The stored text.</param>
    public static SeatKind ParseSeatKind(string text) => Find<SeatKind>(text, Of);

    /// <summary>Reads a doctrine choice.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(DoctrineChoice)"/>.</para>
    /// <para>When to use: On the seats table.</para>
    /// <para>Expected outcome: The choice.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is unknown.</exception>
    /// <param name="text">The stored text.</param>
    public static DoctrineChoice ParseDoctrineChoice(string text) => Find<DoctrineChoice>(text, Of);

    /// <summary>Reads a doctrine.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(Doctrine)"/>.</para>
    /// <para>When to use: On the seats table.</para>
    /// <para>Expected outcome: The doctrine.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is unknown.</exception>
    /// <param name="text">The stored text.</param>
    public static Doctrine ParseDoctrine(string text) => Find<Doctrine>(text, Of);

    /// <summary>Reads a hire kind.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(HireKind)"/>.</para>
    /// <para>When to use: On the hire orders table.</para>
    /// <para>Expected outcome: The kind.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is unknown.</exception>
    /// <param name="text">The stored text.</param>
    public static HireKind ParseHireKind(string text) => Find<HireKind>(text, Of);

    /// <summary>Reads a reason a queue is paused.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(QueuePauseReason)"/>.</para>
    /// <para>When to use: On the paused queues.</para>
    /// <para>Expected outcome: The reason.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is unknown.</exception>
    /// <param name="text">The stored text.</param>
    public static QueuePauseReason ParsePauseReason(string text) => Find<QueuePauseReason>(text, Of);

    /// <summary>Reads a map role, where null is none.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(HexRole)"/>.</para>
    /// <para>When to use: On the hexes table.</para>
    /// <para>Expected outcome: The role.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is unknown.</exception>
    /// <param name="text">The stored text, or null.</param>
    public static HexRole ParseRole(string? text) => text is null ? HexRole.None : Find<HexRole>(text, role => Of(role) ?? string.Empty);

    /// <summary>Reads a terrain kind.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(TerrainKind)"/>.</para>
    /// <para>When to use: On terrain columns.</para>
    /// <para>Expected outcome: The kind.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is unknown.</exception>
    /// <param name="text">The stored text.</param>
    public static TerrainKind ParseTerrain(string text) => Find<TerrainKind>(text, Of);

    /// <summary>Reads a turn phase.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(MatchPhase)"/>.</para>
    /// <para>When to use: On the turn state.</para>
    /// <para>Expected outcome: <see cref="MatchPhase.Planning"/> or <see cref="MatchPhase.Resolving"/>.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is unknown.</exception>
    /// <param name="text">The stored text.</param>
    public static MatchPhase ParsePhase(string text) => Find<MatchPhase>(text, phase => phase == MatchPhase.Ended ? string.Empty : Of(phase));

    /// <summary>Finds the value whose text is the given one.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses an <c>Of</c> by looking through every value of the enum, so a new value with text is found without another edit.</para>
    /// <para>When to use: By the <c>Parse</c> methods of enums here and in <see cref="StoredCombatText"/>.</para>
    /// <para>Expected outcome: The matching value.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">No value matches.</exception>
    /// <typeparam name="T">The enum.</typeparam>
    /// <param name="text">The stored text.</param>
    /// <param name="name">Gives the text of a value.</param>
    internal static T Find<T>(string text, Func<T, string> name)
        where T : struct, Enum
    {
        GameLog.Trace("Reading stored {0} text", typeof(T).Name);
        foreach (T value in Enum.GetValues<T>())
        {
            if (string.Equals(name(value), text, StringComparison.Ordinal))
            {
                return value;
            }
        }

        throw Unknown(typeof(T).Name, text);
    }

    /// <summary>Makes the exception for a text that no value has.</summary>
    /// <remarks>
    /// <para>Purpose: Names the kind and the value so a damaged file can be understood.</para>
    /// <para>When to use: By every parse.</para>
    /// <para>Expected outcome: A <see cref="MatchStorageException"/> naming the value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">What was being read.</param>
    /// <param name="text">The text that did not match.</param>
    private static MatchStorageException Unknown(string kind, string text) =>
        new($"The match file holds an unknown {kind} value '{text}'.");
}
