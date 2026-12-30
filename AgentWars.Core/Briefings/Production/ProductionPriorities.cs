using System.Text.Json.Nodes;
using AgentWars.Core.Campaigns;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Geometry;
using AgentWars.Core.Production;
using AgentWars.Core.State;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.Briefings.Production;

/// <summary>Writes the Production Priorities bullets.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>productionPriorities.ts</c>: the best city to build a missile that reaches an enemy city, a ship when an enemy city is on the coast, and credits when the treasury is low.</para>
/// <para>When to use: Once for each briefing, over the rows of query_production.</para>
/// <para>Expected outcome: Up to three bullets.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ProductionPriorities
{
    /// <summary>The share of the naval cap the naval bullet aims for.</summary>
    public const double NavalCapShare = 0.5;

    /// <summary>The city cells per game size a credits city needs.</summary>
    public const int CreditsCityMinUrbanPerSize = 12;

    /// <summary>The turns of treasury above which no credits bullet is written.</summary>
    public const int CreditsTreasuryCeilingTurns = 10;

    /// <summary>Writes the bullets.</summary>
    /// <remarks>
    /// <para>Purpose: Each bullet picks its best builder by the reference's tie rules, the lower hex winning a tie.</para>
    /// <para>When to use: By the production briefing.</para>
    /// <para>Expected outcome: The bullet lines, each starting with a dash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="queues">The controlled hex rows of query_production.</param>
    /// <param name="credits">The seat's credits.</param>
    /// <param name="settings">The seat's posture settings.</param>
    public static IReadOnlyList<string> Lines(CommanderView view, IReadOnlyList<JsonObject> queues, int credits, PostureSettings settings)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(queues);
        ArgumentNullException.ThrowIfNull(settings);
        MatchState state = view.State;
        UnitCaps caps = UnitCaps.ForSize(state.Settings.Size);
        Owner own = Owner.Of(view.Seat);
        int Count(UnitType type) => state.Units.Count(unit => unit.Owner == own && !unit.IsMercenary && unit.Type == type);
        List<(HexCell Cell, int Urban)> enemies = EnemyInfrastructure(view);
        List<string> lines = [];
        string? missile = MissileLine(view, queues, settings, Count(UnitType.Missile), caps.Missile, enemies);
        if (missile is not null)
        {
            lines.Add(missile);
        }

        string? naval = NavalLine(view, queues, Count(UnitType.Naval), caps.Naval, settings, enemies);
        if (naval is not null)
        {
            lines.Add(naval);
        }

        string? treasury = CreditsLine(view, queues, credits, settings, caps);
        if (treasury is not null)
        {
            lines.Add(treasury);
        }

        return lines;
    }

    /// <summary>Lists the explored enemy cities and ports.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>enemyInfrastructureHexes</c>: hexes with a city cell, an airport or a seaport that another seat controls and the seat has explored.</para>
    /// <para>When to use: By the priority bullets.</para>
    /// <para>Expected outcome: The hexes with their city cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    public static List<(HexCell Cell, int Urban)> EnemyInfrastructure(CommanderView view) =>
    [
        .. view.State.Infrastructure
            .Where(pair => pair.Value.UrbanCells > 0 || pair.Value.Airports > 0 || pair.Value.Seaports > 0)
            .Where(pair => view.State.Control.TryGetValue(pair.Key, out Owner controller) && controller.Seat is { } seat && seat != view.Seat)
            .Where(pair => view.Perspective.Explored.Contains(pair.Key))
            .Select(pair => (pair.Key, pair.Value.UrbanCells)),
    ];

    /// <summary>Writes the missile bullet.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the builder and target with the most city cells, then the fewest turns, then the lowest hexes.</para>
    /// <para>When to use: By <see cref="Lines"/>.</para>
    /// <para>Expected outcome: The bullet, or null when no pair qualifies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="queues">The controlled hex rows.</param>
    /// <param name="settings">The posture settings.</param>
    /// <param name="have">The seat's missiles.</param>
    /// <param name="cap">The missile cap.</param>
    /// <param name="enemies">The enemy cities and ports.</param>
    private static string? MissileLine(CommanderView view, IReadOnlyList<JsonObject> queues, PostureSettings settings, int have, int cap, List<(HexCell Cell, int Urban)> enemies)
    {
        bool everyCity = settings.MissilePriorityEveryCity;
        int queued = queues.Sum(row => IsPaused(row) ? 0 : Entries(row).Count(entry => JsonFields.Text(entry, "unitType") == "missile"));
        bool room = everyCity ? have + queued < cap : have < cap;
        if (!room || !everyCity && TypeIsQueued(queues, "missile"))
        {
            return null;
        }

        (int Urban, int Turns, HexCell Builder, HexCell Target)? best = null;
        foreach (JsonObject row in queues)
        {
            if (everyCity && QueuesItem(row, "missile") || Builder(view, row, "missile") is not { } builder)
            {
                continue;
            }

            int turns = BuildTurns(view, row, UnitType.Missile, "missile", builder.Urban);
            HashSet<HexCell> reach = [.. HexGrid.Disk(builder.Cell, view.Map.Profile.Rules.MissileRangeHexes)];
            foreach ((HexCell target, int urban) in enemies)
            {
                if (urban <= 0 || !reach.Contains(target))
                {
                    continue;
                }

                bool better = best is not { } held || urban > held.Urban || urban == held.Urban && (turns < held.Turns || turns == held.Turns && (builder.Cell < held.Builder || builder.Cell == held.Builder && target < held.Target));
                if (better)
                {
                    best = (urban, turns, builder.Cell, target);
                }
            }
        }

        if (best is not { } chosen)
        {
            return null;
        }

        string cells = Counted.Word(chosen.Urban, "city cell", "city cells");
        return $"- Missile: {view.Codes.Code(chosen.Builder)} can build one in {TurnsWord(chosen.Turns)} and reaches {view.Codes.Code(chosen.Target)}, a {OwnerName(view, chosen.Target)} city with {chosen.Urban} {cells}.";
    }

    /// <summary>Writes the naval bullet.</summary>
    /// <remarks>
    /// <para>Purpose: Applies when the seat has fewer ships than its share of the cap and none queued, and an enemy city has a water neighbor.</para>
    /// <para>When to use: By <see cref="Lines"/>.</para>
    /// <para>Expected outcome: The bullet, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="queues">The controlled hex rows.</param>
    /// <param name="have">The seat's ships.</param>
    /// <param name="cap">The naval cap.</param>
    /// <param name="settings">The posture settings.</param>
    /// <param name="enemies">The enemy cities and ports.</param>
    private static string? NavalLine(CommanderView view, IReadOnlyList<JsonObject> queues, int have, int cap, PostureSettings settings, List<(HexCell Cell, int Urban)> enemies)
    {
        int ceiling = (int)Math.Ceiling(cap * settings.NavalPriorityCapShare);
        if (have >= ceiling || TypeIsQueued(queues, "naval"))
        {
            return null;
        }

        int coastal = enemies.Count(row => row.Urban > 0 && AssessHexTool.CountNeighbors(view.Map, row.Cell, false).Water > 0);
        if (coastal == 0)
        {
            return null;
        }

        (int Turns, HexCell Cell)? best = null;
        foreach (JsonObject row in queues)
        {
            if (Builder(view, row, "naval") is not { } builder)
            {
                continue;
            }

            int turns = BuildTurns(view, row, UnitType.Naval, "naval", builder.Urban);
            if (best is not { } held || turns < held.Turns || turns == held.Turns && builder.Cell < held.Cell)
            {
                best = (turns, builder.Cell);
            }
        }

        if (best is not { } chosen)
        {
            return null;
        }

        string coast = coastal == 1 ? "1 enemy city is on the coast" : $"{coastal} enemy cities are on the coast";
        return $"- Naval: {view.Codes.Code(chosen.Cell)} can build one in {TurnsWord(chosen.Turns)}. {coast}, where a ship can shell them and land ground units.";
    }

    /// <summary>Writes the credits bullet.</summary>
    /// <remarks>
    /// <para>Purpose: Applies when no city produces credits next and the treasury is below the ceiling, and names the smallest large-enough city whose unit types are all at their caps.</para>
    /// <para>When to use: By <see cref="Lines"/>.</para>
    /// <para>Expected outcome: The bullet, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="queues">The controlled hex rows.</param>
    /// <param name="credits">The seat's credits.</param>
    /// <param name="settings">The posture settings.</param>
    /// <param name="caps">The unit caps.</param>
    private static string? CreditsLine(CommanderView view, IReadOnlyList<JsonObject> queues, int credits, PostureSettings settings, UnitCaps caps)
    {
        int minUrban = CreditsCityMinUrbanPerSize * UnitCaps.Multiplier(view.State.Settings.Size) * settings.CreditsCityUrbanFactor;
        bool creditsNext = queues.Any(row => !IsPaused(row) && ProductionAttention.NextEntry(Entries(row)) is { } next && JsonFields.Text(next, "unitType") == ProductionAttention.Credits);
        if (creditsNext || credits >= minUrban * CreditsTreasuryCeilingTurns)
        {
            return null;
        }

        Owner own = Owner.Of(view.Seat);
        HashSet<string> maxed = [.. Enum.GetValues<UnitType>().Where(type => view.State.Units.Count(unit => unit.Owner == own && !unit.IsMercenary && unit.Type == type) >= caps.For(type)).Select(Storage.StoredText.Of)];
        (int Urban, HexCell Cell)? best = null;
        foreach (JsonObject row in queues)
        {
            if (Builder(view, row, ProductionAttention.Credits) is not { } builder || builder.Urban < minUrban || !JsonFields.Texts(row, "availableUnitTypes").Where(ProductionAttention.IsUnitType).All(maxed.Contains))
            {
                continue;
            }

            if (best is not { } held || builder.Urban < held.Urban || builder.Urban == held.Urban && builder.Cell < held.Cell)
            {
                best = (builder.Urban, builder.Cell);
            }
        }

        return best is { } chosen ? $"- Credits: no city is producing credits. Queue credits in {view.Codes.Code(chosen.Cell)}, where every unit type it can build is at its cap." : null;
    }

    /// <summary>Finds the hex of a row that can build an item.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>builderFor</c>: the row must not be paused, must have city cells and must list the item.</para>
    /// <para>When to use: By the bullets.</para>
    /// <para>Expected outcome: The hex and its city cells, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="row">The controlled hex row.</param>
    /// <param name="item">The item name.</param>
    private static (HexCell Cell, int Urban)? Builder(CommanderView view, JsonObject row, string item)
    {
        if (JsonFields.Flag(row, "buildPaused") || IsPaused(row) || view.Codes.TryCell(JsonFields.Text(row, "hexCode")) is not { } cell)
        {
            return null;
        }

        int urban = (int)JsonFields.Number(row, "urbanHexCount");
        return urban > 0 && JsonFields.Texts(row, "availableUnitTypes").Contains(item) ? (cell, urban) : null;
    }

    /// <summary>Counts the turns a hex needs to build one item.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildTurns</c>: the cost less the stored points, over the city cells, at least one turn. Stored points count only when the item builds next.</para>
    /// <para>When to use: By the bullets.</para>
    /// <para>Expected outcome: The turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="row">The controlled hex row.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="item">The item name.</param>
    /// <param name="urban">The hex's city cells.</param>
    private static int BuildTurns(CommanderView view, JsonObject row, UnitType type, string item, int urban)
    {
        IReadOnlyList<JsonObject> entries = Entries(row);
        JsonObject? next = ProductionAttention.NextEntry(entries);
        double stored = entries.Count == 0 || JsonFields.Text(next, "unitType") == item ? JsonFields.Number(row, "storedPoints") : 0;
        int cost = BuildRules.UnitCost(view.Map.Profile.Rules, view.State.Settings, type);
        return (int)Math.Max(1, Math.Ceiling(Math.Max(0, cost - stored) / urban));
    }

    /// <summary>Writes a turn count.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>turnsWord</c>.</para>
    /// <para>When to use: By the bullets.</para>
    /// <para>Expected outcome: <c>1 turn</c> or <c>N turns</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turns">The turns.</param>
    private static string TurnsWord(int turns) => turns == 1 ? "1 turn" : $"{turns} turns";

    /// <summary>Names the side that holds a hex by its home region.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>ownerName</c>.</para>
    /// <para>When to use: By the missile bullet.</para>
    /// <para>Expected outcome: The home region's display name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="cell">The hex.</param>
    private static string OwnerName(CommanderView view, HexCell cell) =>
        view.State.Control.TryGetValue(cell, out Owner controller) && view.State.Seats.FirstOrDefault(seat => Owner.Of(seat.Id) == controller) is { } holder ? holder.Home.DisplayName : string.Empty;

    /// <summary>Reports whether a row's queue is paused.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>rowIsPaused</c>: any pause reason pauses the row.</para>
    /// <para>When to use: By the bullets.</para>
    /// <para>Expected outcome: True when the row lists a reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The controlled hex row.</param>
    private static bool IsPaused(JsonObject row) => JsonFields.Texts(row, "pausedReasons").Count > 0;

    /// <summary>Reads a row's queue entries.</summary>
    /// <remarks>
    /// <para>Purpose: A short name for the entries field.</para>
    /// <para>When to use: By the bullets.</para>
    /// <para>Expected outcome: The entries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The controlled hex row.</param>
    private static IReadOnlyList<JsonObject> Entries(JsonObject row) => JsonFields.Objects(row, "entries");

    /// <summary>Reports whether a row queues an item.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>rowQueuesItem</c>.</para>
    /// <para>When to use: By the bullets.</para>
    /// <para>Expected outcome: True when any entry is of the item.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The controlled hex row.</param>
    /// <param name="item">The item name.</param>
    private static bool QueuesItem(JsonObject row, string item) => Entries(row).Any(entry => JsonFields.Text(entry, "unitType") == item);

    /// <summary>Reports whether any unpaused row queues an item.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>typeIsQueued</c>.</para>
    /// <para>When to use: By the bullets.</para>
    /// <para>Expected outcome: True when an unpaused row queues the item.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="queues">The controlled hex rows.</param>
    /// <param name="item">The item name.</param>
    private static bool TypeIsQueued(IReadOnlyList<JsonObject> queues, string item) => queues.Any(row => !IsPaused(row) && QueuesItem(row, item));
}
